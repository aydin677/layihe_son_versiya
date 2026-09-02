$ErrorActionPreference = "Continue"
dotnet build Eiphorus.sln 2>&1 | Out-File -FilePath "build_test_output.txt" -Encoding UTF8
Write-Host "Build completed. Check build_test_output.txt for results."
