@echo off
echo Building Eiphorus.Application...
cd Eiphorus.Application
dotnet build > ../build_output_app.txt 2>&1
cd ..

echo.
echo Building main project...
dotnet build Eiphorus_Airlines.csproj > build_output_main.txt 2>&1

echo.
echo Build complete. Check build_output_app.txt and build_output_main.txt for results.
type build_output_app.txt
echo.
echo ===========================
echo.
type build_output_main.txt
