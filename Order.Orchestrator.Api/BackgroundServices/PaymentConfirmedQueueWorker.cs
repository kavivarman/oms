using Order.Orchestrator.Api.Services.Interfaces;
using Shared.Contracts;
using Shared.Contracts.Interfaces;

namespace Order.Orchestrator.Api.BackgroundServices;

public class PaymentConfirmedQueueWorker : BackgroundService
{
    private readonly IOrderQueue _queue;
    private readonly IOrderOrchestrator _orchestrator;
    private readonly ILogger<PaymentConfirmedQueueWorker> _logger;
    private const int MaxAttempts = 3;
    private static readonly TimeSpan RetryDelay = TimeSpan.FromSeconds(1);

    public PaymentConfirmedQueueWorker(IOrderQueue queue, IOrderOrchestrator orchestrator, ILogger<PaymentConfirmedQueueWorker> logger)
    {
        _queue = queue;
        _orchestrator = orchestrator;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Queue worker started.");

        while (!stoppingToken.IsCancellationRequested)
        {
            PaymentConfirmedEvent? message = null;
            try
            {
                message = await _queue.DequeueAsync(stoppingToken);
                if (message is null)
                {
                    continue;
                }

                _logger.LogInformation("Dequeued PaymentConfirmed order. Processing OrderId={OrderId}", message.OrderId);

                var attempt = 0;
                var success = false;
                while (attempt < MaxAttempts && !success)
                {
                    attempt++;
                    try
                    {
                        await _orchestrator.ProcessPaymentConfirmedAsync(message, stoppingToken);
                        success = true;
                    }
                    catch (Exception retryEx) when (attempt < MaxAttempts)
                    {
                        _logger.LogWarning(retryEx, "Attempt {Attempt} failed for OrderId={OrderId}; retrying.", attempt, message.OrderId);
                        await Task.Delay(RetryDelay, stoppingToken);
                    }
                }

                if (!success)
                {
                    _logger.LogError("Failed to process PaymentConfirmed event for OrderId={OrderId} after {MaxAttempts} attempts; moving to dead-letter handling.", message.OrderId, MaxAttempts);
                }
            }
            catch (OperationCanceledException)
            {
                _logger.LogInformation("Queue worker received shutdown signal.");
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error reading from queue or handling message. MessageOrderId={OrderOrderId}", message?.OrderId);
                await Task.Delay(TimeSpan.FromSeconds(2), stoppingToken);
            }
        }

        _logger.LogInformation("Queue worker stopped.");
    }

    public Task RunAsync(CancellationToken cancellationToken)
    {
        return ExecuteAsync(cancellationToken);
    }
}
