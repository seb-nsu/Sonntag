# Entscheidungen

Ergänzungen und Abweichungen zum [Entwicklungskonzept](konzept.md). Neueste oben.

## 23.12.2026, Phase 0

| Thema | Entscheidung | Grund |
| --- | --- | --- |
| E-02 Repository | `Sonntag` | Empfehlung des Konzepts. Aus `Lost-Property` gab es keinen Code zu übernehmen, nur das alte Konzept. Dessen Stadtmodell, Regelkatalog, Verlustregeln und Hash sind die Grundlage des Kerns. |
| E-03 .NET-Version | .NET 10 | Wie bei Sleeping Giant. Build, Import und Laden laufen mit Godot 4.7.2 auf dem Spiele-PC. Ein exportierter Build ist nicht geprüft. |
| Anruf und Minute | Ein Anruf wirkt nach allem, was in derselben Minute geschieht | Was der Spieler in dieser Minute schon auf dem Tisch sieht, darf der Anruf nicht zurückholen. Passt zu „vor 7:50“ und „vor 8:00“ im Referenzfall. |
| Wer schon unterwegs ist | geht seinen Weg zu Ende, Warnen und Aufhalten wirken ab dem nächsten Weg | Folgt aus „vor 8:00“ für Brandt. |
| Fahrschein | liegt um 8:22 auf dem Tisch, nicht um 8:20 | Der Bus fährt um 8:20, Herr Brandt kommt erst um 8:22 an der Bank an. Auf dem Schein steht 8:20. |
| Schrittzähler am Halsband | neu, bleibt bei Nässe stehen (8:10) | Das Notizbuch fragt nach 8:10 Uhr. Ohne diese Spur war die Zeit nirgends zu erschließen (Leitplanke 5). |
| Rest der Leine am Halsband | neu | Macht „die Leine riss“ zu einer Spur und führt zu Frau Yilmaz. |
| Grüne Farbe an der Bank am Parktor | neu | Der Fahrschein braucht eine Ort-Spur. Der Stadtplan nennt die frisch gestrichene Bank. |
| Frau Yilmaz vor dem Park gewarnt | geht zur Hauptstraße, die Leine reißt trotzdem | Kür-Termine haben eine Alternative. Der naheliegende falsche Anruf ändert nichts und landet als „ohne Wirkung“ im Notizbuch. |
| Schule | entfällt | Es ist Sonntag. |
| Protokoll im Textspiel | erst nach einer bestätigten Kette, mit `--entwickler` immer | Das Konzept schaltet die Ursachenkette mit der Bestätigung frei. |
| Notizbuch im Textspiel | jederzeit offen | Das Konzept nennt „zwischen zwei Schleifen“, die Bedienung (Tab) aber jederzeit. |

Noch nicht drin: „Verbinden“ (kommt mit der Taschen-Kette), Zeitleiste, gespeicherte Anrufketten, Speichern, Fairness-Regeln
als Programm, Fairness-Bot, Enden. Die Brücke bricht immer.
