#!/usr/bin/env bash
# Steam-Grafiken und Store-Texte prüfen. Gegenstück: steam-bilder.ps1. Aufruf und Optionen: steam_bilder.py --help
# Herkunft: Two behind the wheel (tools/steam-bilder.sh), übernommen am 10.12.2026, unverändert bis auf diese Zeile.
exec python3 "$(dirname "${BASH_SOURCE[0]}")/steam_bilder.py" "$@"
