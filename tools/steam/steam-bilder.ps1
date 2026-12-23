# Steam-Grafiken und Store-Texte prüfen. Gegenstück: steam-bilder.sh. Aufruf und Optionen: steam_bilder.py --help
# Herkunft: Two behind the wheel (tools/steam-bilder.ps1), übernommen am 10.12.2026. Geändert: erst "py", dann "python",
# weil "python" unter Windows oft nur der Store-Platzhalter ist.
$py = if (Get-Command py -ErrorAction SilentlyContinue) { "py" } else { "python" }
& $py (Join-Path $PSScriptRoot "steam_bilder.py") @args
exit $LASTEXITCODE
