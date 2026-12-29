# Leistung: was das Bild kostet und was sich sparen lässt

Stand: 29.12.2026, Entwurf zur Entscheidung. **Am Spiel ist nichts verändert, alle Versuche sind aus.**

## Kurz

- Auf der Grafik im Prozessor des Spiele-PCs braucht der volle Tisch **37,8 ms je Bild (26 Bilder/s)**. Ziel sind 12 ms.
- Vier Versuche zusammen (`ao`, `ohne-schatten-sonne`, `msaa2`, `aufloesung-75`) bringen ihn auf **13,5 ms (71 Bilder/s)**.
  Das Raster verdeckt den Unterschied fast ganz, nur Umrisse und kleine Schrift im Zimmer werden etwas gröber.
- Mit weniger Kantenglättung oder ohne Glow käme er zusätzlich unter 12 ms. Das sieht man eher.
- Die Versuche legen 9 MB ins Spiel (`buero_ao.glb` und zwei Bilder). Ein abgelehnter Versuch wird samt Dateien gelöscht.
- Auf der RX 7900 XT kostet das Bild weniger als eine Millisekunde. Dort lohnt sich keiner der Schalter.

![Heute und mit allen vier Versuchen, 15:59 Uhr](bilder/versuch-sparsam.webp)
![Heute und mit allen vier Versuchen, 12:00 Uhr](bilder/versuch-sparsam-mittag.webp)

Auf allen Vergleichsbildern steht links der heutige Stand, rechts der Versuch.

## Szenen

Zeit der Grafikkarte, Grafik im Prozessor (AMD Radeon Graphics), je 2 Sekunden.

| Szene | Fenster | heute | mit den vier Versuchen |
| --- | --- | --- | --- |
| Tisch in Akt 3 um 15:59 Uhr (am vollsten) | 1280 × 720 | 37,8 ms | 13,5 ms |
| Tisch in Akt 1 um 12:00 Uhr | 1280 × 720 | 35,8 ms | 12,5 ms |
| Lupe | 1280 × 720 | 41,0 ms | 18,6 ms |
| Notizbuch | 1280 × 720 | 37,3 ms | 13,5 ms |
| Tisch in Akt 3 | 1920 × 1080 | 88,5 ms | 28,3 ms |

Die Vorbewertung nannte 24,8 ms. Woher der Unterschied kommt, ist nicht geklärt. Auch dort waren MSAA, SSAO und Schatten die größten Posten.

## Was die heutigen Effekte kosten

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

Einschalten: `powershell -ExecutionPolicy Bypass -File tools\spielen.ps1 -- --versuch=ao,msaa2`. Der Code steht in `game/src/Trials.cs`.

| Schalter | Spart im Prozessor | Bild | Vorschlag |
| --- | --- | --- | --- |
| `ao` gebackene AO statt SSAO | 6,1 ms | fast gleich, Nischen etwas dunkler. Unter Fundstücken fehlt der weiche Rand | annehmen |
| `ohne-schatten-sonne` | 4,9 ms | kein Unterschied zu erkennen, das Fensterkreuz kommt vom anderen Licht | annehmen |
| `msaa2` Kantenglättung 2× statt 4× | 7,9 ms | kaum zu sehen | annehmen für schwache Karten |
| `aufloesung-75` Zimmer mit 75 % der Auflösung | 14,0 ms | Umrisse und kleine Schrift gröber, Oberfläche bleibt scharf | annehmen für schwache Karten |
| `ohne-schatten-fenster` | 1,4 ms | das Fensterlicht verschwindet, der Tisch wird braun und flach | ablehnen |
| `ohne-schatten-lampe` | nichts messbar | kaum anders | ablehnen, bringt nichts. Godot zeichnet diesen Schatten nur neu, wenn sich etwas bewegt |
| `sonne-einfach` eine Schattenstufe statt vier | nichts messbar | gleich | nur, falls der Schatten der Sonne bleibt: 170 Zeichenaufrufe weniger |
| `rauheit` Flecken auf Messing und Lack | kostet höchstens 1 ms | unter dem Raster nicht zu sehen, ohne Raster nur am Lampenfuß | ablehnen, solange das Raster bleibt |
| `durchlicht` Vorhang, Pflanze, Papier | kostet höchstens 1 ms | nicht zu erkennen | ablehnen |
| `spiegelung` ReflectionProbe | kostet 1,9 ms | Telefon tiefer schwarz mit klarerem Glanz, sonst fast gleich | Geschmackssache, für schwache Karten nicht |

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

| Wert | Startwert | voller Tisch heute |
| --- | --- | --- |
| Zeit der Grafikkarte, schwächster Zielrechner | 12 ms | 37,8 ms |
| Zeichenaufrufe mit Schatten | 500 | 657, ohne Sonnenschatten 376 |
| Dreiecke mit Schatten | 750.000 | 594.000 |
| Lichter mit Schatten | 2 | 3 |

## Weitere Ideen, nicht ausprobiert

- Hinter Notizbuch und Lupe steht das Zimmer still und wird trotzdem jedes Bild neu gerechnet. Es einzufrieren spart dort
  vermutlich am meisten und ändert am Bild nichts.
- Bildrate auf 60 begrenzen: spart Strom und Lüfter, macht aber kein Bild schneller.

## Selbst messen

```
py -3 tools/pruefen/leistung.py --projekt game --faelle tisch-voll,lupe --sekunden 2 --effekte alle --gpu-index 1 --aufloesung 1280x720
```

Dabei darf nichts anderes auf derselben Karte rechnen, sonst verdoppeln sich die Werte. Nach Änderungen an `buero.glb` erst
`tools/buero/ao_backen.py` laufen lassen, sonst passt die gebackene AO nicht zum Zimmer.

## Was offen ist

- Der schwächste Zielrechner ist eine Annahme: die Grafik im Prozessor des Spiele-PCs. Auf einem Steam Deck, einem Laptop
  oder einer Karte von Intel oder Nvidia ist nichts gemessen.
- Jeder Wert ist einmal gemessen. Ohne Änderung lag der volle Tisch in achtzehn Durchgängen zwischen 36,9 und 38,3 ms, kleinere
  Unterschiede als etwa 1 ms sagen also wenig.
- Die Bilder hat Claude verglichen, in Bewegung hat sie niemand angesehen.
