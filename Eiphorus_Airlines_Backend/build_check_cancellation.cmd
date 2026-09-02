@echo off
dotnet build Eiphorus_Airlines.csproj > build_cancel_check.txt 2>&1
type build_cancel_check.txt
