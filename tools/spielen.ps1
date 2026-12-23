# Baut das Spiel und startet es. Aufruf: powershell -ExecutionPolicy Bypass -File tools\spielen.ps1
$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot 'godot-finden.ps1')
$spiel = Join-Path (Split-Path -Parent $PSScriptRoot) 'game'
dotnet build (Join-Path $spiel 'Sonntag.csproj') -v q --nologo
if ($LASTEXITCODE -ne 0) { exit 1 }
$godot = Find-Godot -Konsole
# Nach geänderten Texten neu importieren, sonst zeigt das Spiel alte Texte oder nackte Schlüssel.
$texte = Join-Path $spiel 'locale\texts.csv'
$stand = Join-Path $spiel 'locale\texts.de.translation'
if (-not (Test-Path (Join-Path $spiel '.godot\imported')) -or -not (Test-Path $stand) -or (Get-Item $texte).LastWriteTime -gt (Get-Item $stand).LastWriteTime) {
    & $godot --headless --path $spiel --import | Out-Null
}
& $godot --path $spiel @args
exit $LASTEXITCODE
