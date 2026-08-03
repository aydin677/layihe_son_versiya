# Apply EF Core migration for TransactionType column

Write-Host "Applying TransactionType migration..." -ForegroundColor Green

# Set environment to Development
$env:ASPNETCORE_ENVIRONMENT = "Development"

# Navigate to the backend directory
Set-Location -Path $PSScriptRoot

# Apply the migration
Write-Host "Running: dotnet ef database update --project Eiphorus.Infrastructure --startup-project Eiphorus_Airlines.csproj" -ForegroundColor Yellow

try {
    # Try to apply the migration
    & dotnet ef database update --project Eiphorus.Infrastructure --startup-project Eiphorus_Airlines.csproj 2>&1
    
    if ($LASTEXITCODE -eq 0) {
        Write-Host "`nMigration applied successfully!" -ForegroundColor Green
        Write-Host "TransactionType column has been added to PaymentTransactions table." -ForegroundColor Green
    } else {
        Write-Host "`nMigration failed with exit code: $LASTEXITCODE" -ForegroundColor Red
        Write-Host "Trying alternative method using SQL script..." -ForegroundColor Yellow
        
        # Try SQL method as fallback
        if (Test-Path "apply_transaction_type_migration.sql") {
            Write-Host "Executing SQL script directly..." -ForegroundColor Yellow
            & sqlcmd -S ".\SQLEXPRESS" -E -i apply_transaction_type_migration.sql
            
            if ($LASTEXITCODE -eq 0) {
                Write-Host "`nSQL script executed successfully!" -ForegroundColor Green
            } else {
                Write-Host "`nSQL execution failed. Please check SQL Server connection." -ForegroundColor Red
            }
        }
    }
} catch {
    Write-Host "`nError: $_" -ForegroundColor Red
}

Write-Host "`nPress any key to continue..."
$null = $Host.UI.RawUI.ReadKey("NoEcho,IncludeKeyDown")
