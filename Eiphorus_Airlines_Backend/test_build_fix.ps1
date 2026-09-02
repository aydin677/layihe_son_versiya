#!/usr/bin/env pwsh

Write-Host "Building Eiphorus.Application project..." -ForegroundColor Cyan
dotnet build Eiphorus.Application/Eiphorus.Application.csproj

if ($LASTEXITCODE -ne 0) {
    Write-Host "Build failed!" -ForegroundColor Red
    exit 1
}

Write-Host "Build successful!" -ForegroundColor Green
exit 0
