# Startet Sonntag als Textspiel. Aufruf: powershell -ExecutionPolicy Bypass -File tools\textspiel.ps1
dotnet run --project (Join-Path $PSScriptRoot 'Simulation') -- @args
exit $LASTEXITCODE
