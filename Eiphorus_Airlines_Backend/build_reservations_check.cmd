@echo off
dotnet build Eiphorus_Airlines.csproj > build_reservations_final.txt 2>&1
type build_reservations_final.txt
