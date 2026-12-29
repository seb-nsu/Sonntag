# Leistung: was das Bild kostet und was eingebaut ist

Stand: 29.12.2026. Sebastian hat am selben Tag entschieden, was bleibt.

## Kurz

- **Für alle Rechner:** Die Sonne wirft keinen eigenen Schatten mehr. Ein Unterschied im Bild war nicht zu erkennen.
- **Einstellung „Sparsame Grafik“:** vorgerechnete Verdeckung statt SSAO, Kantenglättung 2× statt 4×, das Zimmer mit 75 % der Auflösung.
  Solange niemand gewählt hat, ist sie an, wenn die Grafik im Prozessor steckt. Der Code steht in `game/src/SparseGraphics.cs`.
- **Hinter Ansichten, bei denen die Uhr steht** (Notizbuch, Lupe, Menü und andere), wird das Zimmer nur noch einmal gerechnet und dann
  als Bild gezeigt (`game/src/StillRoom.cs`). Am Telefon läuft die Uhr weiter, dort wird laufend gezeichnet.
- Der volle Tisch braucht auf der Grafik im Prozessor jetzt **13,5 ms statt 37,8 ms**. Das Ziel von 12 ms ist dort knapp verfehlt.
- Die übrigen sieben Versuche sind gelöscht. Die Tabelle unten sagt, warum.

![Volle und sparsame Grafik, 15:59 Uhr](bilder/versuch-sparsam.webp)
![Volle und sparsame Grafik, 12:00 Uhr](bilder/versuch-sparsam-mittag.webp)

Auf allen Vergleichsbildern steht links der frühere Stand, rechts der Versuch.

## Szenen

Zeit der Grafikkarte, Grafik im Prozessor (AMD Radeon Graphics), je 2 Sekunden.

| Szene | Fenster | früher | jetzt | jetzt mit sparsamer Grafik |
| --- | --- | --- | --- | --- |
| Tisch in Akt 3 um 15:59 Uhr (am vollsten) | 1280 × 720 | 37,8 ms | 34,7 ms | 13,5 ms |
| Tisch in Akt 1 um 12:00 Uhr | 1280 × 720 | 35,8 ms | 32,8 ms | 12,6 ms |
| Lupe | 1280 × 720 | 41,0 ms | 4,7 ms | 4,5 ms |
| Notizbuch | 1280 × 720 | 37,3 ms | 1,8 ms | 1,8 ms |
| Tisch in Akt 3 | 1920 × 1080 | 88,5 ms | nicht gemessen | 28,8 ms |
| Lupe | 1920 × 1080 | nicht gemessen | nicht gemessen | 7,3 ms |

## Was die Effekte vor der Entscheidung kosteten

Voller Tisch, 1280 × 720, Zeit der Grafikkarte, die ohne den Effekt wegfällt.

| Effekt | Grafik im Prozessor |
| --- | --- |
| MSAA 4× | 15,2 ms |
| SSAO | 7,6 ms |
| Schatten aller drei Lichter | 7,2 ms |
| Glow | 2,2 ms |
| Lichtprojektor (Fensterkreuz) | 1,5 ms |
| Raster und Umrisse | 0,3 ms |
| Farbkorrektur | nicht messbar |

## Die Versuche

Den Code der abgelehnten Versuche zeigt der Commit `f7bb0f4` (`game/src/Trials.cs`).

| Versuch | Spart im Prozessor | Bild | Entscheidung |
| --- | --- | --- | --- |
| `ao` gebackene AO statt SSAO | 6,1 ms | fast gleich, Nischen etwas dunkler. Unter Fundstücken fehlt der weiche Rand | sparsame Grafik |
| `ohne-schatten-sonne` | 4,9 ms | kein Unterschied zu erkennen, das Fensterkreuz kommt vom anderen Licht | eingebaut für alle |
| `msaa2` Kantenglättung 2× statt 4× | 7,9 ms | kaum zu sehen | sparsame Grafik |
| `aufloesung-75` Zimmer mit 75 % der Auflösung | 14,0 ms | Umrisse und kleine Schrift gröber, Oberfläche bleibt scharf | sparsame Grafik |
| `ohne-schatten-fenster` | 1,4 ms | das Fensterlicht verschwindet, der Tisch wird braun und flach | gelöscht |
| `ohne-schatten-lampe` | nichts messbar | kaum anders | gelöscht, bringt nichts. Godot zeichnet diesen Schatten nur neu, wenn sich etwas bewegt |
| `sonne-einfach` eine Schattenstufe statt vier | nichts messbar | gleich | gelöscht, die Sonne hat keinen Schatten mehr |
| `rauheit` Flecken auf Messing und Lack | kostet höchstens 1 ms | unter dem Raster nicht zu sehen, ohne Raster nur am Lampenfuß | gelöscht |
| `durchlicht` Vorhang, Pflanze, Papier | kostet höchstens 1 ms | nicht zu erkennen | gelöscht |
| `spiegelung` ReflectionProbe | kostet 1,9 ms | Telefon tiefer schwarz mit klarerem Glanz, sonst fast gleich | gelöscht |

Einzelne Ersparnisse lassen sich nicht zusammenzählen. Nur `ao`, `ohne-schatten-sonne` und `msaa2` zusammen: 19,9 ms.

| Versuch | Heute und Versuch |
| --- | --- |
| `ao` | ![ao](bilder/versuch-ao.webp) |
| `ohne-schatten-sonne` | ![ohne-schatten-sonne](bilder/versuch-ohne-schatten-sonne.webp) |
| `msaa2` | ![msaa2](bilder/versuch-msaa2.webp) |
| `aufloesung-75` | ![aufloesung-75](bilder/versuch-aufloesung-75.webp) |
| `ohne-schatten-fenster` | ![ohne-schatten-fenster](bilder/versuch-ohne-schatten-fenster.webp) |
| `ohne-schatten-lampe` | ![ohne-schatten-lampe](bilder/versuch-ohne-schatten-lampe.webp) |
| `sonne-einfach` | ![sonne-einfach](bilder/versuch-sonne-einfach.webp) |
| `rauheit` (ohne Raster) | ![rauheit](bilder/versuch-rauheit.webp) |
| `durchlicht` (ohne Raster) | ![durchlicht](bilder/versuch-durchlicht.webp) |
| `spiegelung` (ohne Raster) | ![spiegelung](bilder/versuch-spiegelung.webp) |

## Startwerte im Vergleich

Aus der Art-Bible-Vorlage, als Empfehlung und nicht als Sperre.

| Wert | Startwert | voller Tisch früher | jetzt |
| --- | --- | --- | --- |
| Zeit der Grafikkarte, schwächster Zielrechner | 12 ms | 37,8 ms | 13,5 ms (sparsam) |
| Zeichenaufrufe mit Schatten | 500 | 657 | 376 |
| Dreiecke mit Schatten | 750.000 | 594.000 | 156.000 |
| Lichter mit Schatten | 2 | 3 | 2 |

## Weitere Ideen, nicht ausprobiert

- Bildrate auf 60 begrenzen: spart Strom und Lüfter, macht aber kein Bild schneller.

## Selbst messen

```
py -3 tools/pruefen/leistung.py --projekt game --faelle tisch-voll,lupe --sekunden 2 --effekte alle --gpu-index 1 --aufloesung 1280x720
```

Mit `--sparsam` misst es die sparsame Grafik.

Dabei darf nichts anderes auf derselben Karte rechnen, sonst verdoppeln sich die Werte. Nach Änderungen an `buero.glb` erst
`tools/buero/ao_backen.py` laufen lassen, sonst passt die gebackene AO nicht zum Zimmer.

## Was offen ist

- Der schwächste Zielrechner ist eine Annahme: die Grafik im Prozessor des Spiele-PCs. Auf einem Steam Deck, einem Laptop
  oder einer Karte von Intel oder Nvidia ist nichts gemessen.
- Jeder Wert ist einmal gemessen. Ohne Änderung lag der volle Tisch in achtzehn Durchgängen zwischen 36,9 und 38,3 ms, kleinere
  Unterschiede als etwa 1 ms sagen also wenig.
- Die Bilder hat Claude verglichen, in Bewegung hat sie niemand angesehen.
