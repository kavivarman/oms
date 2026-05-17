@echo off
title Launching Order Processing Platform

echo [1/4] Starting OMS Api on port 5001...
start "OMS Service" cmd /k "dotnet run --project Oms.Api --urls http://localhost:5001"

echo [2/4] Starting Order Orchestrator on port 5002...
start "Order Orchestrator" cmd /k "dotnet run --project Order.Orchestrator.Api --urls http://localhost:5002"

echo [3/4] Starting Inventory Service on port 5003...
start "Inventory Service" cmd /k "dotnet run --project Inventory.Service.Api --urls http://localhost:5003"

echo [4/4] Starting Payment Gateway on port 5004...
start "Payment Gateway" cmd /k "dotnet run --project Payment.Gateway.Api --urls http://localhost:5004"

echo All services have been spun up in separate windows!
pause