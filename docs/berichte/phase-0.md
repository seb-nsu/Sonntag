# Phase 0: Gerüst und „Die nasse Uhr“

Stand 23.12.2026. Der erste Auftrag aus Abschnitt 7 des Konzepts ist umgesetzt, dazu das Notizbuch für diesen Fall.

## Was jeder Anruf bewirkt

| Anruf | Auf dem Tisch am Abend |
| --- | --- |
| keiner | Uhr (8:14), nasser Fahrschein (8:22) |
| Yilmaz erinnern: Leine, bis 7:49 | nichts |
| Brandt warnen: Stadtpark, bis 7:59 | Hundehalsband (8:20) |
| Brandt aufhalten: 8:00, 8:14 oder 8:20, bis 7:59 | Hundehalsband (8:20), trockener Fahrschein (8:45) |
| Brandt erinnern: Uhr, bis 8:13 | nasser Fahrschein (8:22) |
| Yilmaz warnen: Stadtpark | wie ohne Anruf |

## Geprüft

- 52 Tests bestehen. Abdeckung zusammen mit dem Textspiel 92,6 %, verlangt sind 85 %.
- Für alle denkbaren Einzelanrufe zwischen 7:00 und 8:39 Uhr bleibt der Tag bis zum Anruf gleich, und jede Spur verweist auf
  ein Ereignis im Protokoll.
- Das Godot-Projekt baut ohne Warnungen und lädt im Editor ohne Fehler. Der CI-Ablauf ist auf GitHub noch nicht gelaufen.

## Was beim Spielen auffällt

1. **Der Fall braucht zwei bis drei Schleifen.** Frau Yilmaz ist erst erreichbar, wenn Brandt gewarnt wurde und dadurch
   Bellos Halsband auftaucht.
2. **Die Kartei verrät viel.** „Geht um 8:00 Uhr durch den Stadtpark“ gibt die Karte für die erste Lösung direkt her. Als Einstieg
   passt das, für spätere Ketten wäre es zu leicht.
3. **Ab 8:22 Uhr ist der Tag leer**, bis um 16 Uhr die Brücke bricht. Das füllt sich erst mit den nächsten Ketten.
4. **F3 (höchstens 3 % lösende Anrufe) ist noch nicht geprüft.** Mit nur einer Kette sagt der Wert wenig.

## Nächster Schritt

Phase 1: Rosa Finks quietschendes Rad und der verpasste Bus als zweite und dritte Kette, sechs Bewohner, Fairness-Regeln als
Programm. Danach der Test mit fünf Fremden.
