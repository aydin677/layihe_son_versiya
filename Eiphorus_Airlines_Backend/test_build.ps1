Write-Host "Building Eiphorus Airlines Backend..." -ForegroundColor Cyan
dotnet build Eiphorus_Airlines.csproj -v quiet
if ($LASTEXITCODE -eq 0) {
    Write-Host "Build successful!" -ForegroundColor Green
} else {
    Write-Host "Build failed! See errors above." -ForegroundColor Red
}
