using Payment.Gateway.Api.Services;
using Payment.Gateway.Api.Services.Interfaces;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

builder.Services.AddHttpClient<IOrderQueuePublisher, OrderQueuePublisher>(client =>
{
    client.BaseAddress = new Uri(builder.Configuration.GetValue<string>("Orchestrator:BaseUrl") ?? "http://localhost:5002");
});

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.UseAuthorization();
app.MapControllers();

app.Run();
