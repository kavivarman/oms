using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Order.Orchestrator.Api.BackgroundServices;
using Order.Orchestrator.Api.Services;
using Order.Orchestrator.Api.Services.Interfaces;
using Shared.Contracts;
using System.Net.Http.Json;
using Xunit;

namespace Order.Orchestrator.Tests;

public class OrderOrchestratorTests
{
    #region Unit Tests
    [Fact]
    public async Task PingHandler_ReturnsImmediately()
    {
        var orchestratorMock = new Mock<IOrderOrchestrator>();
        orchestratorMock.Setup(x => x.SyncPendingOrdersAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var logger = NullLogger<Api.Controllers.OrdersController>.Instance;
        var controller = new Api.Controllers.OrdersController(orchestratorMock.Object, logger);

        var result = controller.PingPendingOrders(new PendingPingRequest(Guid.NewGuid().ToString()));

        Assert.IsType<Microsoft.AspNetCore.Mvc.AcceptedResult>(result);

        // Wait for background work to be attempted
        await RetryVerifyAsync(() => orchestratorMock.Verify(x => x.SyncPendingOrdersAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Once), TimeSpan.FromSeconds(3));
    }

    [Fact]
    public async Task QueueProcessor_ProcessesOrder_Success()
    {
        var queue = new ChannelOrderQueue();
        var orchestratorMock = new Mock<IOrderOrchestrator>();
        orchestratorMock.Setup(x => x.ProcessPaymentConfirmedAsync(It.IsAny<PaymentConfirmedEvent>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var worker = new PaymentConfirmedQueueWorker(queue, orchestratorMock.Object, NullLogger<PaymentConfirmedQueueWorker>.Instance);
        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(3));

        await queue.EnqueueAsync(new PaymentConfirmedEvent("ORD-300001", "CUS-5", new[] { "Apple-Monitor" }, 25.0m, DateTime.UtcNow), cts.Token);

        var executeTask = Task.Run(() => worker.RunAsync(cts.Token), cts.Token);
        await Task.Delay(500, cts.Token);
        cts.Cancel();
        await executeTask;

        orchestratorMock.Verify(x => x.ProcessPaymentConfirmedAsync(It.IsAny<PaymentConfirmedEvent>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task QueueProcessor_Fails3Times_DeadLetters()
    {
        var queue = new ChannelOrderQueue();
        var orchestratorMock = new Mock<IOrderOrchestrator>();
        orchestratorMock.Setup(x => x.ProcessPaymentConfirmedAsync(It.IsAny<PaymentConfirmedEvent>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Inventory failure"));

        var worker = new PaymentConfirmedQueueWorker(queue, orchestratorMock.Object, NullLogger<PaymentConfirmedQueueWorker>.Instance);
        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(10));

        await queue.EnqueueAsync(new PaymentConfirmedEvent("ORD-300004", "CUS-5", new[] { "Apple-TV" }, 39.0m, DateTime.UtcNow), cts.Token);

        var executeTask = Task.Run(() => worker.RunAsync(cts.Token), cts.Token);
        // Wait longer to ensure all 3 attempts occur (1 initial + 2 retries with 1s delays)
        await Task.Delay(4000, cts.Token);
        cts.Cancel();
        
        try
        {
            await executeTask;
        }
        catch (OperationCanceledException)
        {
            // Expected when cancellation is requested
        }

        orchestratorMock.Verify(x => x.ProcessPaymentConfirmedAsync(It.IsAny<PaymentConfirmedEvent>(), It.IsAny<CancellationToken>()), Times.Exactly(3));
    }
    #endregion

    #region Integration Tests
    [Fact]
    public async Task Flow1_OmsPing_InventoryReceives()
    {
        // Integration test: start the web app and replace OMS/Inventory clients with mocks
        var omsClientMock = new Mock<IOmsClient>();
        var inventoryClientMock = new Mock<IInventoryClient>();

        var pendingOrders = new[]
        {
            new PendingOrder("ORD-300001", "CUS-8", new[] { "Table Fan", "iPhone 18 Pro Max 2TB" }, 199.99m),
            new PendingOrder("ORD-300002", "CUS-9", new[] { "20W LED Light" }, 49.99m)
        };

        omsClientMock
            .Setup(x => x.GetPendingOrdersAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(pendingOrders);

        using var factory = new TestWebApplicationFactory();
        var client = factory.CreateClientWithMocks(omsClientMock.Object, inventoryClientMock.Object);

        // Trigger the pending-ping endpoint which kicks off background sync
        var response = await client.PostAsJsonAsync("/orders/pending-ping", new PendingPingRequest(Guid.NewGuid().ToString()));
        Assert.Equal(System.Net.HttpStatusCode.Accepted, response.StatusCode);

        // Wait for background task to run and verify
        await RetryVerifyAsync(() => omsClientMock.Verify(x => x.GetPendingOrdersAsync(It.IsAny<CancellationToken>()), Times.Once), TimeSpan.FromSeconds(3));

        // Verify inventory received allocation requests for all orders with correct fields
        foreach (var order in pendingOrders)
        {
            inventoryClientMock.Verify(
                x => x.AllocateAsync(
                    It.Is<InventoryAllocationRequest>(r =>
                        r.OrderId == order.OrderId &&
                        r.Items.SequenceEqual(order.Items)),
                    It.IsAny<CancellationToken>()),
                Times.Once);
        }
    }

    [Fact]
    public async Task Flow2_PaymentConfirmed_InventoryReceive()
    {
        var inventoryClientMock = new Mock<IInventoryClient>();
        var omsClientMock = new Mock<IOmsClient>();

        var expectedOrderId = "ORD-600001";
        var expectedCustomerId = "CUS-150";
        var expectedItems = new[] { "2Ton Dikin Air Conditioner" };
        var expectedTotal = 79.99m;
        var expectedPaidAt = new DateTime(2026, 05, 17, 10, 30, 0, DateTimeKind.Utc);

        using var factory = new TestWebApplicationFactory();
        var client = factory.CreateClientWithMocks(omsClientMock.Object, inventoryClientMock.Object);

        var paymentEvent = new PaymentConfirmedEvent(expectedOrderId, expectedCustomerId, expectedItems, expectedTotal, expectedPaidAt);

        // Trigger the queue endpoint which enqueues the payment event
        var response = await client.PostAsJsonAsync("/queue/messages", paymentEvent);
        Assert.Equal(System.Net.HttpStatusCode.Accepted, response.StatusCode);

        // Wait for background worker to process the queued message and verify
        await RetryVerifyAsync(() => inventoryClientMock.Verify(
            x => x.ReserveAsync(
                It.Is<InventoryReserveRequest>(r =>
                    r.OrderId == expectedOrderId &&
                    r.Items.SequenceEqual(expectedItems)),
                It.IsAny<CancellationToken>()),
            Times.Once), TimeSpan.FromSeconds(3));
    }

    [Fact]
    public async Task Queue_StressTest_100MessagesProcessedWithinTargetTime()
    {
        var inventoryClientMock = new Mock<IInventoryClient>();
        var omsClientMock = new Mock<IOmsClient>();

        var expectedOrderIdPrefix = "ORD-6000-";
        var expectedCustomerIdPrefix = "CUS-";
        var expectedItems = new[] { "ITEM-STRESS" };
        var expectedTotal = 99.99m;
        var messageCount = 100;

        // Track all processed order IDs for verification
        var processedOrderIds = new System.Collections.Concurrent.ConcurrentBag<string>();
        inventoryClientMock.Setup(x => x.ReserveAsync(It.IsAny<InventoryReserveRequest>(), It.IsAny<CancellationToken>()))
            .Callback<InventoryReserveRequest, CancellationToken>((request, ct) => processedOrderIds.Add(request.OrderId))
            .Returns(Task.CompletedTask);

        using var factory = new TestWebApplicationFactory();
        var client = factory.CreateClientWithMocks(omsClientMock.Object, inventoryClientMock.Object);

        var startTime = DateTime.UtcNow;

        // Enqueue 100 messages via HTTP endpoint
        var enqueueTasks = new List<Task<HttpResponseMessage>>();
        for (int i = 0; i < messageCount; i++)
        {
            var paymentEvent = new PaymentConfirmedEvent(
                $"{expectedOrderIdPrefix}{i:D3}",
                $"{expectedCustomerIdPrefix}{i}",
                expectedItems,
                expectedTotal,
                DateTime.UtcNow);

            enqueueTasks.Add(client.PostAsJsonAsync("/queue/messages", paymentEvent));
        }

        var responses = await Task.WhenAll(enqueueTasks);

        // Verify all requests were accepted
        foreach (var response in responses)
        {
            Assert.Equal(System.Net.HttpStatusCode.Accepted, response.StatusCode);
        }

        // Wait for all messages to be processed
        var timeout = DateTime.UtcNow.AddSeconds(60);
        while (DateTime.UtcNow < timeout && processedOrderIds.Count < messageCount)
        {
            await Task.Delay(100);
        }

        var elapsedTime = DateTime.UtcNow - startTime;

        // Verify all 100 messages were processed and called with correct fields
        for (int i = 0; i < messageCount; i++)
        {
            var expectedOrderId = $"{expectedOrderIdPrefix}{i:D3}";
            inventoryClientMock.Verify(
                x => x.ReserveAsync(
                    It.Is<InventoryReserveRequest>(r =>
                        r.OrderId == expectedOrderId &&
                        r.Items.SequenceEqual(expectedItems)),
                    It.IsAny<CancellationToken>()),
                Times.Once);
        }

        // Assert processing completed within target (60 seconds)
        Assert.True(elapsedTime < TimeSpan.FromSeconds(60),
            $"Processing took {elapsedTime.TotalSeconds:F1}s, exceeded 60s target");
    }
    #endregion

    #region Private Helpers
    private static async Task RetryVerifyAsync(Action verifyAction, TimeSpan timeout)
    {
        var sw = System.Diagnostics.Stopwatch.StartNew();
        Exception? lastEx = null;
        while (sw.Elapsed < timeout)
        {
            try
            {
                verifyAction();
                return;
            }
            catch (Exception ex)
            {
                lastEx = ex;
                await Task.Delay(50);
            }
        }

        if (lastEx != null) throw lastEx;
    }
    #endregion
}
