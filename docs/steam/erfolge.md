# Erfolge für Steam

Stand 30.12.2026. Im Spiel sind die Erfolge fertig, bei Steam ist noch nichts angelegt.

| API-Name | Name | Beschreibung | Name (englisch) | Beschreibung (englisch) |
| --- | --- | --- | --- | --- |
| `ERSTER_SATZ` | Fall erklärt | Einen Satz im Notizbuch richtig ausfüllen. | Case Explained | Complete a sentence in the notebook. |
| `TROCKEN` | Trocken geblieben | Einen Sonntag beenden, an dem Heinrich Brandt seine Uhr behält. | Stayed Dry | Get through a Sunday without Heinrich Brandt losing his watch. |
| `MORGEN` | Der Morgen | Alle Fälle des ersten Akts erklären. | The Morning | Explain every case of the first act. |
| `MITTAG` | Der Mittag | Alle Fälle des zweiten Akts erklären. | Midday | Explain every case of the second act. |
| `FUNDBUERO` | Ganz normaler Dienst | Fünf Dinge genau ansehen, die noch am selben Tag abgeholt werden. | All Part of the Job | Look closely at five things that someone collects the same day. |
| `NOCHMAL` | Ich schon wieder | Dieselbe Person an einem Sonntag zweimal anrufen. | Me Again | Call the same person twice on one Sunday. |
| `GUT_GEMEINT` | Gut gemeint | Das Fest verlegen und erleben, dass es auch dort schiefgeht. | Meant Well | Move the festival and see it go wrong there too. |
| `NIEMAND_DRAUF` | Niemand drauf | Die Brücke bricht, aber niemand steht darauf. | No One on It | The bridge collapses, but no one is on it. |
| `BRUECKE_HAELT` | Die Brücke hält | Die Fußgängerbrücke heil durch einen Sonntag bringen. | The Bridge Holds | Get the footbridge through a Sunday in one piece. |
| `FEST` | Das Fest | Die Brücke hält, und das Fest findet statt. | The Festival | The bridge holds and the festival takes place. |
| `FUENF_ANRUFE` | Fünf Anrufe | Am selben Sonntag das Fest, Karl Mosers Besuch und Lottes Holzpferd retten. | Five Calls | Save the festival, Karl Moser’s visit and Lotte’s wooden horse on the same Sunday. |
| `ABFAHRT` | Abfahrt 16:20 Uhr | Den Zug nehmen. | Departure, 16:20 | Take the train. |
| `UEBERSTUNDEN` | Überstunden | Jede Sonderschicht mit einer Aufgabe schaffen. | Overtime | Complete every extra shift that has a task. |

Bei Steam als verborgen anlegen, weil sie das Ende verraten: `GUT_GEMEINT`, `NIEMAND_DRAUF`, `BRUECKE_HAELT`, `FEST`, `FUENF_ANRUFE`, `ABFAHRT`, `UEBERSTUNDEN`.

## Bilder

In [`erfolge/`](erfolge/) liegen je Erfolg zwei Bilder mit 256 x 256 Punkten: `<API-Name>_ACHIEVED.png` und `<API-Name>_UNACHIEVED.png`.
Laut [Steamworks-Anleitung](https://partner.steamgames.com/doc/features/achievements/ach_guide) ordnet Steam sie nach diesem Namen selbst zu.
Neu malen: `Godot --path game -- --erfolgsbilder "--bilder=<ordner>"`.

## Was noch fehlt

1. App-Nummer von Steam. Dafür braucht es ein Steamworks-Konto und die Gebühr für das Spiel.
2. Die dreizehn Erfolge in Steamworks anlegen, mit den Namen aus der Tabelle.
3. Eine Steam-Bibliothek ins Spiel aufnehmen und an `Achievements.Reported` (`game/src/Achievements.cs`) hängen. Am 30.12.2026 war
   `Steamworks.NET.AnyCPU` 2026.165.3 auf NuGet die neueste Fassung. Die Lizenz gehört nach `licenses/`.
4. Nach dem Start einmal `ReportAll()` aufrufen. So kommen auch Erfolge an, die ohne Verbindung erreicht wurden.
