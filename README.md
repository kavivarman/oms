# Order Processing Solution

This repository contains a .NET 10 solution for an order processing system with four API projects and a shared contract library.
Also, contains unit test and integration test using xUnit.

## Projects

- `Oms.Api` — stub OMS service with `GET /orders/pending`
- `Order.Orchestrator.Api` — main orchestrator implementing both flows and an in-memory queue
- `Inventory.Service.Api` — inventory endpoint accepting allocation and reserve requests
- `Payment.Gateway.Api` — payment gateway stub publishing confirmed payments to the orchestrator queue
- `Shared.Contracts` — shared domain models and queue contracts
- `Order.Orchestrator.Tests` — baseline unit tests for orchestrator behavior

## Prerequisites

- .NET 10 SDK

## Build and test

```bash
dotnet build OrderProcessing.Solution.sln
dotnet test Order.Orchestrator.Tests\Order.Orchestrator.Tests.csproj
```

## Run services

Run each service in its own terminal with the URLs below or double click the 'LaunchApp.bat' file in the solution folder to run all the service.

```bash
dotnet run --project Oms.Api --urls "http://localhost:5001"
dotnet run --project Order.Orchestrator.Api --urls "http://localhost:5002"
dotnet run --project Inventory.Service.Api --urls "http://localhost:5003"
dotnet run --project Payment.Gateway.Api --urls "http://localhost:5004"
```

## Sample flows

### Flow 1: OMS ping triggers orchestrator sync

```bash
curl -X POST http://localhost:5002/orders/pending-ping \
  -H "Content-Type: application/json" \
  -d '{"correlationId":"1122-33344-55553-123"}'
```

### Flow 2: Payment confirmed publishes to queue

```bash
curl -X POST http://localhost:5004/payment-confirmed \
  -H "Content-Type: application/json" \
  -d '{"orderId":"ORD-123","customerId":"CUS-1","items":["Dell-Laptop","Logi-Wireless-Mouse"],"total":199.99,"paidAt":"2026-01-15T10:30:00Z"}'
```

### Flow 2b: Direct queue message (bypassing Payment Gateway)

```bash
curl -X POST http://localhost:5002/queue/messages \
  -H "Content-Type: application/json" \
  -d '{"orderId":"ORD-456","customerId":"CUS-2","items":["Logi-Wireless-Mouse"],"total":149.00,"paidAt":"2026-01-15T11:00:00Z"}'
```

## Health checks

- `http://localhost:5002/health`

## Notes

The orchestrator currently uses an in-memory channel queue hosted inside `Order.Orchestrator.Api` for local development. The payment gateway publishes events to the orchestrator queue endpoint.
