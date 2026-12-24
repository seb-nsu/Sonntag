"""Lage der Papiere auf dem Druckbogen (game/textures/druckbogen.png). Maße in Metern, 3200 Bildpunkte je Meter."""
SEITE = 2048
JE_METER = 3200
MASSE = {
    "bild": (0.24, 0.17), "absagebrief": (0.22, 0.14), "abholschein": (0.18, 0.12), "terminkarte": (0.17, 0.11), "fahrkarte": (0.17, 0.085),
    "lieferliste": (0.14, 0.20), "fundzettel": (0.15, 0.20), "bestellzettel": (0.13, 0.19), "fahrschein": (0.10, 0.17), "besucherzettel": (0.12, 0.15),
    "notenschild": (0.11, 0.06), "stockzettel": (0.06, 0.08), "becherzettel": (0.06, 0.07), "dienstschild": (0.15, 0.05), "zifferblatt": (0.076, 0.076),
}


def lage() -> dict[str, tuple[int, int, int, int]]:
    """Name -> x, y, Breite, Höhe in Bildpunkten. Reihe für Reihe, hohe zuerst, mit Abstand gegen Überlaufen."""
    x = y = zeile = 0
    ergebnis = {}
    for name, (b, h) in sorted(MASSE.items(), key=lambda e: -e[1][1]):
        pb, ph = round(b * JE_METER), round(h * JE_METER)
        if x + pb > SEITE:
            x, y, zeile = 0, y + zeile + 8, 0
        ergebnis[name] = (x, y, pb, ph)
        x += pb + 8
        zeile = max(zeile, ph)
    assert y + zeile <= SEITE, "Der Druckbogen ist voll"
    return ergebnis
