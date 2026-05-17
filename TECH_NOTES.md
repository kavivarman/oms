# Technical Notes

## Project overview: 

- ASP.NET Core Web API (.NET 10) that orchestrates order flows by calling external OMS and Inventory services via typed HttpClient implementations and coordinating background processing via a Channel-based in-memory queue and a BackgroundService.
- Tests use WebApplicationFactory + Moq (TestWebApplicationFactory helper) for integration scenarios, with ILogger-based logging for diagnostics.

## Queue choice

This implementation uses an in-memory `Channel<T>` queue inside `Order.Orchestrator.Api`.
- The queue is swappable by DI through the `IOrderQueue` interface.
- The current local setup uses `ChannelOrderQueue` for simple developer flow.
- In production or distributed environments, the queue implementation can be replaced with SQS or RabbitMQ.

## AI agent usage

- Used Claude Code to streamline code review, cleaning up formatting, typos, and redundant code while validating against standard conventions.

## Test targets

- Unit baseline includes 3 tests for:
  - immediate ping acceptance
  - queue processing success
  - dead-letter style retry exhaustion after 3 failed attempts
