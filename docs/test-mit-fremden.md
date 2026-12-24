# Test mit Fremden

Für den ersten Test aus dem Konzept (Abschnitt 7): fünf Personen, die Deduktionsspiele mögen und das Spiel nicht kennen,
je 45 Minuten. Gespielt wird die Demo, also Akt 1. Die Mitschrift bleibt auf diesem PC.

## Vorbereiten

1. Demo bauen: `godot --headless --path game --export-release "Windows Demo" "../build/windows-demo/Sonntag Demo.exe"`
2. Alten Spielstand entfernen: `%APPDATA%\Godot\app_userdata\Sonntag\sonntag-demo.json`
3. Starten: `& "build\windows-demo\Sonntag Demo.exe" -- --mitschrift`
4. Kopfhörer anschließen, Lautstärke prüfen, Sprache im Menü einstellen.

Die Mitschrift liegt danach neben dem Spielstand als `mitschrift-<datum>-<uhrzeit>.csv`. Sie enthält jeden Blick durch die
Lupe, jeden Anruf, jeden Eintrag im Notizbuch und jedes Ende eines Sonntags, mit echter Zeit und Uhrzeit im Spiel.

## Was du sagst

> Das ist ein unfertiges Spiel. Ich teste das Spiel und nicht dich. Sprich bitte laut aus, was du denkst, vor allem vor einem
> Anruf. Ich helfe nicht, auch wenn du fragst. Du kannst jederzeit aufhören.

Danach nichts mehr erklären. Auf Fragen antwortest du: „Was würdest du jetzt versuchen?“

## Beim Zusehen notieren

| Was | Wie |
| --- | --- |
| Begründete Anrufe | bei jedem Anruf ein Strich: mit Grund oder auf gut Glück |
| Erste richtige Vermutung | Uhrzeit, wenn jemand einen Zusammenhang richtig ausspricht |
| „Aha“ | Uhrzeit und Satz |
| Ratlosigkeit | wenn eine Minute lang nichts geschieht: Uhrzeit und Ansicht |
| Hinweise | Hängt der Merkzettel im Weg oder hilft er? Wird die Randnotiz im Notizbuch gelesen, und kommt sie zu früh? |
| Harmlose Dinge | Hält jemand Regenschirm oder Badeente für einen Hinweis, auch nach der Lupe? |
| Vierter Sonntag | freiwillig begonnen? Nicht dazu auffordern |

## Danach fragen

1. Was ist an diesem Morgen passiert? Erzähl es der Reihe nach.
2. Woher wusstest du, wen du anrufen musst?
3. Warum rufst du nicht einfach die Polizei oder das Rathaus an?
4. Was hat dich genervt?
5. Möchtest du wissen, wie es weitergeht?

Bei Frage 1 zeigt sich, ob jemand verstanden oder nur probiert hat.

## Auswerten

| Kriterium | Bestanden, wenn |
| --- | --- |
| Weiterspielen | 3 von 5 den vierten Sonntag freiwillig beginnen |
| Denken | die Personen eigene Vermutungen haben und begründen |
| Kein Raten | niemand Akt 1 vor dem vierten Sonntag durch Raten löst |

Umbauen, wenn jemand nach zwei Sonntagen nicht weiß, was als Nächstes zu tun ist, oder selbst sagt, nur durchprobiert zu haben.
Für jede Person einen Bericht nach `docs/vorlagen/playtest-bericht.md` anlegen, mit Kürzel statt Namen.
