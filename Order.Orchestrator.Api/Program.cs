using Microsoft.Extensions.Diagnostics.HealthChecks;
using Order.Orchestrator.Api.BackgroundServices;
using Order.Orchestrator.Api.Services;
using Order.Orchestrator.Api.Services.Interfaces;
using Polly;
using Polly.Extensions.Http;
using Shared.Contracts;
using Shared.Contracts.Interfaces;
using System.Net.Http.Headers;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

builder.Services.AddSingleton<IOrderQueue, ChannelOrderQueue>();
builder.Services.AddSingleton<IOrderOrchestrator, OrderOrchestrator>();
builder.Services.AddHttpClient<IOmsClient, OmsClient>(client =>
{
    client.BaseAddress = new Uri(builder.Configuration.GetValue<string>("Oms:BaseUrl") ?? "http://localhost:5001");
    client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
})
.AddPolicyHandler(GetRetryPolicy());

builder.Services.AddHttpClient<IInventoryClient, InventoryClient>(client =>
{
    client.BaseAddress = new Uri(builder.Configuration.GetValue<string>("Inventory:BaseUrl") ?? "http://localhost:5003");
    client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
})
.AddPolicyHandler(GetRetryPolicy());

builder.Services.AddHostedService<PaymentConfirmedQueueWorker>();

builder.Services.AddHealthChecks()
    .AddCheck<QueueHealthCheck>("queue")
    .AddCheck<OmsHealthCheck>("oms")
    .AddCheck<InventoryHealthCheck>("inventory");

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.UseAuthorization();
app.MapControllers();
app.MapHealthChecks("/health");

app.Run();

static IAsyncPolicy<HttpResponseMessage> GetRetryPolicy()
{
    return HttpPolicyExtensions
        .HandleTransientHttpError()
        .WaitAndRetryAsync(new[] { TimeSpan.FromSeconds(1), TimeSpan.FromSeconds(2), TimeSpan.FromSeconds(4) });
}

class QueueHealthCheck : IHealthCheck
{
    private readonly IOrderQueue _queue;

    public QueueHealthCheck(IOrderQueue queue)
    {
        _queue = queue;
    }

    public Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        return Task.FromResult(HealthCheckResult.Healthy("In-memory queue is available."));
    }
}

class OmsHealthCheck : IHealthCheck
{
    private readonly IOmsClient _omsClient;

    public OmsHealthCheck(IOmsClient omsClient)
    {
        _omsClient = omsClient;
    }

    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        try
        {
            await _omsClient.GetPendingOrdersAsync(cancellationToken);
            return HealthCheckResult.Healthy("OMS reachable.");
        }
        catch (Exception ex)
        {
            return HealthCheckResult.Unhealthy("OMS health check failed.", ex);
        }
    }
}

class InventoryHealthCheck : IHealthCheck
{
    private readonly IInventoryClient _inventoryClient;

    public InventoryHealthCheck(IInventoryClient inventoryClient)
    {
        _inventoryClient = inventoryClient;
    }

    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        try
        {
            await _inventoryClient.AllocateAsync(new InventoryAllocationRequest("health-check", []), cancellationToken);
            return HealthCheckResult.Healthy("Inventory reachable.");
        }
        catch (Exception ex)
        {
            return HealthCheckResult.Degraded("Inventory health check failed.", ex);
        }
    }
}

public partial class Program { }
