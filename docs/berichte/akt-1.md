# Akt 1 als Graubox

Stand 23.12.2026. Drei Fälle, spielbar in Godot und als Textspiel, in Deutsch und Englisch.

![Tisch](bilder/tisch.jpg)
![Lupe](bilder/lupe.jpg)
![Telefon](bilder/telefon.jpg)
![Notizbuch](bilder/notizbuch.jpg)

## Ein Tag ohne Anruf

| Zeit | Fundstück | Fall |
| --- | --- | --- |
| 8:14 | Armbanduhr | Die nasse Uhr |
| 8:20 | Thermosbecher | Der verpasste Bus |
| 8:22 | Fahrschein | Die nasse Uhr |
| 9:32 | Terminkarte | Der verpasste Bus |
| 10:52 | Werkzeugrolle | Das quietschende Rad |
| 11:10 | Abholschein | Das quietschende Rad |

## Geprüft

- Der Klick-Test löst Akt 1 mit Maus, Tastatur und Gamepad-Ereignissen in drei Sonntagen, mit Fenster und ohne.
- F1 bis F7 und F9 gelten für alle drei Fälle. Von 15.960 erlaubten Einzelanrufen lösen je Fall höchstens 2,8 %.
- Der Zufalls-Bot schafft in 200 Partien nie vor dem vierten Sonntag einen Tag ohne Verluste.

## Nicht geprüft

- Wie die berechneten Töne klingen. Geprüft ist nur, dass sie nicht stumm sind und kaum übersteuern.
- Ein exportierter Build. Auf dem Spiele-PC fehlen die Export-Vorlagen für Godot 4.7.2 .NET.
- Ein echtes Gamepad und das Steam Deck. Der CI-Ablauf auf GitHub.
- Ob Menschen die Fälle verstehen.

## Was auffällt

1. **Nach 11:10 Uhr passiert bis 16 Uhr nichts.** Das füllt erst Akt 2.
2. **„Der verpasste Bus“ löst sich mit der nassen Uhr mit.** Wer Brandt oder Yilmaz rechtzeitig anruft, verhindert beides.
   Das passt zur Geschichte, macht den zweiten Fall aber leicht.
3. **Das Notizbuch lässt sich in zwei Sonntagen füllen.** Es fragt, was geschah, nicht, wie man es verhindert.
