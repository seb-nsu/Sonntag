#!/usr/bin/env bash
# Sucht mit Gitleaks in allen Zweigen und der ganzen Historie nach Schlüsseln und Passwörtern.
# Aufruf: tools/ci/geheimnisse.sh <pfad zu gitleaks>. Rückgabe 1 bei einem Fund.
# Das Protokoll der CI ist öffentlich: Gemeldet werden nur Datei, Commit und Regel, nie der Wert.
# Bei einem Fund den Schlüssel beim Anbieter tauschen. Die Historie bleibt, wie sie ist.
set -euo pipefail
bericht="$(mktemp)"
trap 'rm -f "$bericht"' EXIT

code=0
"$1" git --log-opts="--all --full-history" --redact=100 --no-banner --no-color --log-level=error --exit-code=3 \
  --report-format=json --report-path="$bericht" . || code=$?
case "$code" in
  0) echo "Keine Schlüssel gefunden ($(git rev-list --all --count) Commits)" ;;
  3)
    echo "Mögliche Schlüssel gefunden, der Wert wird nicht angezeigt:"
    jq -r '.[] | "  \(.File) in Commit \(.Commit) (Regel \(.RuleID))"' "$bericht" | sort -u
    exit 1 ;;
  *) echo "Gitleaks ist mit Code $code abgebrochen, die Historie ist nicht geprüft"; exit "$code" ;;
esac
