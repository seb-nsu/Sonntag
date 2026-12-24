"""Lage der Papiere auf dem Druckbogen (game/textures/druckbogen.png). Maße in Metern, 3200 Bildpunkte je Meter."""
SEITE = 2048
JE_METER = 3200
MASSE = {
    "bild": (0.24, 0.17), "absagebrief": (0.22, 0.14), "abholschein": (0.18, 0.12), "terminkarte": (0.17, 0.11), "fahrkarte": (0.17, 0.085),
    "lieferliste": (0.14, 0.20), "fundzettel": (0.15, 0.20), "bestellzettel": (0.13, 0.19), "fahrschein": (0.10, 0.17), "besucherzettel": (0.12, 0.15),
    "notenschild": (0.11, 0.06), "stockzettel": (0.06, 0.08), "becherzettel": (0.06, 0.07), "dienstschild": (0.15, 0.05), "zifferblatt": (0.076, 0.076),
    "kuchentafel": (0.15, 0.10), "liederheft": (0.13, 0.17),
}


def lage() -> dict[str, tuple[int, int, int, int]]:
    """Name -> x, y, Breite, Höhe in Bildpunkten. Hohe zuerst, jedes in die erste Reihe mit Platz, mit Abstand gegen Überlaufen."""
    reihen = []                                         # [y, Höhe, belegte Breite]
    ergebnis = {}
    for name, (b, h) in sorted(MASSE.items(), key=lambda e: -e[1][1]):
        pb, ph = round(b * JE_METER), round(h * JE_METER)
        reihe = next((r for r in reihen if r[2] + pb <= SEITE), None)
        if reihe is None:
            reihe = [sum(r[1] + 8 for r in reihen), ph, 0]
            reihen.append(reihe)
        ergebnis[name] = (reihe[2], reihe[0], pb, ph)
        reihe[2] += pb + 8
    assert reihen[-1][0] + reihen[-1][1] <= SEITE, "Der Druckbogen ist voll"
    return ergebnis
