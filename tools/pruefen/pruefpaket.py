#!/usr/bin/env python3
"""Prüfpaket für fremde KI-Modelle bauen (Gemini, ChatGPT, Claude in frischer Sitzung), damit sie das Spiel bewerten.

    py -3 tools/pruefen/pruefpaket.py docs/pruefpaket/paket.yaml build/pruefpaket [--ohne-zip]

Kopie aus der Spiele-Basis, Stand 29.12.2026, ohne den Teil für Pixel-Animationen. Braucht Pillow und PyYAML.

Was ins Paket kommt, steht in einer YAML-Datei im Spiel-Repo. In Sonntag:
docs/pruefpaket/paket.yaml. Relative Pfade gelten ab dem Ordner „wurzel“ (Standard: Ordner der YAML-Datei).

Regeln, die sich bewährt haben:
- Höchstens 10 Dateien je Nachricht (Grenze im Gemini-Web), darum prüft „hoechstens“ die Zahl je Ordner.
- Texte als .txt oder .md, Bilder einzeln als PNG. ChatGPT liest in PDF-Dateien nur den Text.
- Bögen höchstens 2048 px, größere verkleinern die Modelle selbst. Pixel-Art nur ganzzahlig vergrößern.
- Blind bewerten lassen: Preis, eigene Noten und frühere Prüfungen erst in einer zweiten Stufe zeigen.
  „verboten“ bricht den Bau ab, wenn eines dieser Wörter in einem Text der Stufe steht.
"""
from __future__ import annotations

import argparse
import math
import re
import shutil
import subprocess
import sys
import tempfile
import zipfile
from datetime import date
from pathlib import Path

import yaml
from PIL import Image, ImageDraw, ImageFont

MAX_SEITE = 2048
HELL, TINTE = (236, 236, 238, 255), (20, 20, 24, 255)
TEXTARTEN = {".txt", ".md", ".csv", ".json", ".yaml", ".yml"}


def schrift(groesse: int):
    for name in ("DejaVuSans.ttf", "arial.ttf"):
        try:
            return ImageFont.truetype(name, groesse)
        except OSError:
            continue
    return ImageFont.load_default(groesse)


def finden(wurzel: Path, muster: str | list[str]) -> list[Path]:
    """Dateien in der angegebenen Reihenfolge; ein Muster ohne Treffer ist ein Fehler."""
    aus: list[Path] = []
    for m in [muster] if isinstance(muster, str) else muster:
        treffer = sorted(p for p in wurzel.glob(m) if p.is_file())
        if not treffer:
            sys.exit(f"Nichts gefunden: {m} (ab {wurzel})")
        aus += [p for p in treffer if p not in aus]
    return aus


def sammeltext(wurzel: Path, ziel: Path, angabe: dict, kopf: str) -> None:
    """Mehrere Texte hintereinander in eine Datei. „ohne“ lässt Zeilen weg, auf die der Ausdruck passt."""
    ohne = re.compile(angabe["ohne"]) if angabe.get("ohne") else None
    teile = [kopf]
    for p in finden(wurzel, angabe["quellen"]):
        text = p.read_text(encoding="utf-8")
        if ohne:
            text = "\n".join(z for z in text.splitlines() if not ohne.search(z))
        teile.append(f"\n\n{'=' * 78}\n{p.relative_to(wurzel).as_posix()}\n{'=' * 78}\n\n{text.strip()}\n")
    ziel.write_text("".join(teile), encoding="utf-8")


def kachelbogen(kacheln: list[tuple[str, Image.Image]], spalten: int, titel: str, grund=HELL) -> Image.Image:
    rand, beschr, kopf = 8, 20, 34
    zb, zh = max(b.width for _, b in kacheln), max(b.height for _, b in kacheln)
    spalten = min(spalten, len(kacheln))
    bogen = Image.new("RGBA", (spalten * (zb + rand) + rand,
                               kopf + math.ceil(len(kacheln) / spalten) * (zh + beschr + rand) + rand), grund)
    d = ImageDraw.Draw(bogen)
    d.text((rand, 8), titel, fill=TINTE, font=schrift(18))
    for i, (name, b) in enumerate(kacheln):
        x, y = rand + (i % spalten) * (zb + rand), kopf + (i // spalten) * (zh + beschr + rand)
        d.text((x, y + 2), name[:max(6, zb // 7)], fill=TINTE, font=schrift(13))
        bogen.alpha_composite(b, (x, y + beschr))
    return bogen


def speichern(bild: Image.Image, ziel: Path) -> None:
    if max(bild.size) > MAX_SEITE:
        bild.thumbnail((MAX_SEITE, MAX_SEITE), Image.LANCZOS)
    bild.convert("RGB").save(ziel)


def bogen(wurzel: Path, ordner: Path, angabe: dict) -> None:
    """Übersichtsbögen aus Einzelbildern. faktor: ganzzahlig vergrößern; breite: auf diese Breite verkleinern."""
    bilder = finden(wurzel, angabe["quellen"])
    je, ziel = int(angabe.get("je_bogen", 60)), Path(angabe["ziel"])
    seiten = math.ceil(len(bilder) / je)
    for nr in range(seiten):
        kacheln = []
        for p in bilder[nr * je:(nr + 1) * je]:
            b = Image.open(p).convert("RGBA")
            if (f := int(angabe.get("faktor", 1))) > 1:
                b = b.resize((b.width * f, b.height * f), Image.NEAREST)
            if (br := angabe.get("breite")) and b.width > br:
                b = b.resize((br, max(1, round(b.height * br / b.width))), Image.LANCZOS)
            kacheln.append((p.stem, b))
        titel = angabe.get("titel", ziel.stem) + (f" ({nr + 1} von {seiten})" if seiten > 1 else "")
        name = ziel.name if seiten == 1 else f"{ziel.stem}_{nr + 1}{ziel.suffix}"
        speichern(kachelbogen(kacheln, int(angabe.get("spalten", 4)), titel), ordner / name)


def stand(wurzel: Path) -> str:
    try:
        return subprocess.run(["git", "-C", str(wurzel), "rev-parse", "--short=8", "HEAD"], capture_output=True,
                              text=True, check=True).stdout.strip()
    except (OSError, subprocess.CalledProcessError):
        return "unbekannt"


def bauen(plan: dict, wurzel: Path, paket: Path) -> None:
    werte = {"DATUM": f"{date.today():%d.%m.%Y}", "STAND": stand(wurzel), **(plan.get("werte") or {})}
    kopf = f"{plan.get('titel', wurzel.name)}. Stand {werte['DATUM']}, Commit {werte['STAND']}.\n"

    for o in plan["ordner"]:
        ordner = paket / o["name"]
        ordner.mkdir(parents=True)
        for m in o.get("dateien") or []:
            for p in finden(wurzel, m):
                if (ordner / p.name).exists():
                    sys.exit(f"{o['name']}: zwei Dateien heißen {p.name}")
                shutil.copyfile(p, ordner / p.name)
        for t in o.get("texte") or []:
            sammeltext(wurzel, ordner / t["ziel"], t, kopf)
        for b in o.get("boegen") or []:
            bogen(wurzel, ordner, b)
        dateien = sorted(ordner.iterdir())
        for p in dateien:
            if p.suffix.lower() in TEXTARTEN and (treffer := re.search(o["verboten"], p.read_text(encoding="utf-8"))
                                                  if o.get("verboten") else None):
                sys.exit(f"{o['name']}/{p.name}: enthält „{treffer.group(0)}“, diese Stufe wäre nicht mehr blind")
        if o.get("hoechstens") and len(dateien) > o["hoechstens"]:
            sys.exit(f"{o['name']}: {len(dateien)} Dateien, erlaubt sind {o['hoechstens']}")
        werte[f"DATEIEN_{o['name'].upper()}"] = "\n".join(f"- `{p.name}`" for p in dateien)
        print(f"{o['name']}: {len(dateien)} Dateien, {sum(p.stat().st_size for p in dateien) / 1e6:.1f} MB")

    if plan.get("prompts"):
        for p in finden(wurzel, plan["prompts"]):
            text = p.read_text(encoding="utf-8")
            for k, v in werte.items():
                text = text.replace("{{" + k + "}}", str(v))
            if rest := re.findall(r"\{\{.*?\}\}", text):
                sys.exit(f"{p.name}: Platzhalter ohne Wert: {', '.join(sorted(set(rest)))}")
            (paket / p.name).write_text(text, encoding="utf-8")


def main() -> int:
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument("plan", type=Path)
    ap.add_argument("ziel", type=Path)
    ap.add_argument("--ohne-zip", action="store_true")
    a = ap.parse_args()
    plan = yaml.safe_load(a.plan.read_text(encoding="utf-8"))
    wurzel = (a.plan.resolve().parent / plan.get("wurzel", ".")).resolve()
    fertig = a.ziel / plan.get("name", "pruefpaket")
    if fertig.exists():
        sys.exit(f"{fertig} gibt es schon, bitte anderen Zielordner wählen oder den alten wegräumen")
    a.ziel.mkdir(parents=True, exist_ok=True)
    # Erst in einem Zwischenordner bauen: Bricht eine Prüfung ab, bleibt kein halbes Paket liegen
    with tempfile.TemporaryDirectory(dir=a.ziel) as tmp:
        paket = Path(tmp) / fertig.name
        bauen(plan, wurzel, paket)
        paket.rename(fertig)
    if not a.ohne_zip:
        with zipfile.ZipFile(f"{fertig}.zip", "w", zipfile.ZIP_DEFLATED) as z:
            for p in sorted(x for x in fertig.rglob("*") if x.is_file()):
                z.write(p, p.relative_to(a.ziel))
    print(f"Paket: {fertig}")
    return 0


if __name__ == "__main__":
    sys.exit(main())
