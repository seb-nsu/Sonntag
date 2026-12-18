# Sonntag – Entwicklungskonzept (Zeitschleife)

Gepflegte Fassung als Claude-Doc: https://claude.ai/artifact/WjhiwkpbPhNiqQxP29HcjZ

Dec 18, 2026 · @Sebastian

## 1. Pitch und Leitplanken

**Auf deinem Tisch liegt, was die Stadt heute verliert. Um 16 Uhr bricht die Brücke. Morgen ist wieder heute.** Sonntag ist ein Deduktionsspiel für einen Spieler. Ein Fundbeamter erlebt denselben Sonntag immer wieder, liest aus Fundstücken, was in der Stadt geschieht, und ändert den Tag mit wenigen Anrufen.

| Eckdaten | Festlegung |
| --- | --- |
| Titel | Arbeitstitel „Sonntag“, englischer Titel offen \[Offen E-01\] |
| Genre | Deduktion, Mystery, Zeitschleife |
| Spieler | 1 |
| Plattform | PC über Steam, Steam Deck |
| Eine Schleife | 7:00 bis 16:30 Uhr Spielzeit, 12 bis 18 Minuten echte Zeit |
| Spielzeit | 3 bis 4 Stunden, drei Akte, 3 bis 5 Enden |
| Technik | Godot 4.7.2 .NET, C#, Kern ohne Engine |
| Sprachen | Englisch zuerst, Deutsch |
| Preis | 12 bis 15 € |
| Laufende Kosten | keine: keine Server, kein Sprachmodell im Spiel |

**Leitplanken für jede Entscheidung**

1. **Fundstücke sind Indizien.** Sie erzählen, was passiert ist. Ein fehlender Gegenstand kann gute oder schlechte Nachricht sein.
2. **Die Verbindung läuft nur über Verlorenes.** Du erreichst nur Menschen, deren Gegenstand schon einmal auf deinem Tisch lag, und kannst nur über das sprechen, was er verrät.
3. **Jede Veränderung hat eine nachvollziehbare Ursache.** Das Spiel kann jederzeit zeigen, warum etwas geschah.
4. **Verstehen schlägt Probieren.** Blindes Durchprobieren darf nicht zum Ziel führen. Fortschritt ist, was man erklären kann.
5. **Fair vor überraschend.** Was man nicht erschließen kann, kommt nicht ins Spiel.
6. **Kleine Stadt, klare Figuren.** Lieber 10 Bewohner, die man kennt, als 100 Statisten.
7. **Gefühl über Dinge.** Folgen werden durch das erzählt, was auftaucht oder fehlt, nicht durch Zwischensequenzen.

**Kennzeichnung:** **\[Fest\]** gilt verbindlich. **\[Startwert\]** ist eine Zahl zum Ausbalancieren und liegt in Daten. **\[Offen E-xx\]** entscheidet Sebastian, bis dahin gilt die Empfehlung aus Abschnitt 9. Grundlage sind das frühere Entwicklungskonzept „Sonntag“ (Wochenform, Repository Lost-Property), die Gutachten von Fable 5.2 und die externe Prüfung 1 vom 18.12.2026. Aus dem alten Konzept bleiben Stadt, Bewohner, Simulation, Spuren und der Referenzfall. Wochenform, Generator und Sonntagskiste entfallen.

## 2. Spielablauf

Das Spiel besteht aus Schleifen desselben Sonntags. Wissen bleibt, Anrufe und ihre Folgen nicht. Drei Akte erweitern die Stadt, fünf Enden belohnen auch Teilerfolge.

### Ablauf einer Schleife \[Fest\]

1. **7:00 Uhr:** Der Tisch ist leer, das Notizbuch voll mit dem, was man aus früheren Schleifen weiß.
2. **Die Zeit läuft:** Eine Spielminute dauert 1,5 Sekunden echte Zeit \[Startwert\]. Die Uhr lässt sich anhalten, solange man Gegenstände untersucht. Beim Telefonieren läuft sie weiter.
3. **Fundstücke erscheinen** zur Minute ihres Verlusts auf dem Tisch, mit einem leisen Klingeln.
4. **Untersuchen:** Mit der Lupe werden Spuren sichtbar. Jede neue Spur wird zur Hinweiskarte.
5. **Anrufen:** Wer erreichbar ist, Anliegen und Hinweiskarte wählen. Der Tag wird ab der Minute des Anrufs neu berechnet. Was schon verloren ist, bleibt verloren \[Fest\]. Der Zeitpunkt eines Anrufs ist also Teil des Rätsels.
6. **16:00 Uhr:** Die Brücke bricht oder hält. Um 16:30 endet der Tag mit einem der Enden.
7. **Notizbuch:** Zwischen zwei Schleifen trägt der Spieler Erklärungen in Lückensätze ein. Richtig ausgefüllte Ketten werden bestätigt.
8. **Neue Schleife:** zurück auf 7:00 Uhr, mit der Zeitleiste als Abkürzung.

### Akte

| Akt | Stadt | Anrufe pro Schleife | Ziel | Dauer |
| --- | --- | --- | --- | --- |
| 1 Morgen | 4 Bewohner, Bahnhof, Park, Bäckerei | 3 | Referenzfall „Die nasse Uhr“ und zwei kleine Ketten, die Brücke ist nur ein Gerücht | 30–45 min |
| 2 Die Stadt | 8–10 Bewohner, alle Orte | 4 | die drei Bedingungen des Brückeneinsturzes verstehen | 1,5–2 h |
| 3 Der Fundbeamte | wie Akt 2 | 5 | Brücke und persönliche Schicksale lösen, die Ursache der Schleife finden | 45–60 min |

Anrufzahlen sind \[Startwert\]. Der Wechsel in den nächsten Akt geschieht, wenn alle Ketten des Akts im Notizbuch bestätigt sind.

### Enden

| Ende | Bedingung | Bedeutung |
| --- | --- | --- |
| Katastrophe | Brücke bricht, Menschen darauf | erneute Schleife, kein Abspann |
| Gerettet | Brücke bricht, niemand darauf | Abspann, die Stadt trauert um die Brücke |
| Gehalten | Brücke hält, Fest fällt aus | technischer Erfolg |
| Fest | Brücke hält, Fest findet statt | sehr gutes Ende |
| Vollständig | Fest und alle persönlichen Ketten gelöst, eigener Gegenstand verstanden | wahres Ende, die Schleife endet |

Jedes Ende außer der Katastrophe beendet die Partie mit Abspann. Danach kann der Spieler weiterschleifen, um bessere Enden zu erreichen \[Fest\].

### Zeitleiste

- **Überspringen:** Zu jeder Uhrzeit springen, zu der in einer früheren Schleife etwas geschah.
- **Gespeicherte Anrufketten:** Eine Folge von Anrufen mit Uhrzeiten speichern und mit einem Klick wiederholen. Sie gilt bis zum ersten Unterschied im Tagesverlauf.
- **Vergleich:** zwei Schleifen nebeneinander, Veränderungen hervorgehoben.
- **Freischaltung:** Die Zeitleiste ist ab Schleife 3 verfügbar. Sie deckt nur auf, was der Spieler schon gesehen hat.

## 3. Regelwerk

Das Spiel kennt drei Werkzeuge: den Tisch mit Fundstücken, das Telefon und das Notizbuch. Alles, was der Spieler sieht, entsteht aus einem Ereignisprotokoll und ist wahr.

### Was auf dem Tisch passiert \[Fest\]

| Veränderung nach einem Anruf | Bedeutung |
| --- | --- |
| Gegenstand erscheint später, anders oder mit anderen Spuren | Er geht weiter verloren, aber anders |
| Gegenstand erscheint nicht | Der Verlust wurde verhindert |
| Neuer Gegenstand erscheint | Der Anruf hat eine Nebenfolge ausgelöst |
| Nichts ändert sich | Der Anruf hat keinen Verlust beeinflusst |

Ein Gegenstand, der vor dem Anruf schon auf dem Tisch lag, bleibt liegen. Nur künftige Verluste können sich ändern.

### Spuren und Hinweiskarten

Jedes Fundstück trägt 3 bis 5 Spuren, die aus dem Ereignisprotokoll erzeugt werden.

| Art | Beantwortet | Beispiele |
| --- | --- | --- |
| Besitz | Wem gehört es? | Gravur, Kundenkarte, Kinderzeichnung mit Namen |
| Zeit | Wann ging es verloren? | stehengebliebene Uhr, Fahrschein, Kassenbon |
| Ort | Wo war es? | Algen, Mehl, Ölfleck, Konfetti vom Festplatz |
| Ursache | Was geschah? | Hundehaare, Reifenabdruck, Kaffeefleck |

Jede Spur wird zur Hinweiskarte mit stabiler Kennung, etwa `ort:stadtpark` oder `zeit:08:14`. Dazu kommen Karten aus Kartei, Fahrplan und Stadtplan, die immer offen sind. Eine Spur, die zu mehreren Orten oder Personen passt, ergibt keine Karte, nur eine Notiz \[Fest\].

### Wer erreichbar ist \[Fest\]

Du erreichst nur Menschen, deren Gegenstand schon einmal auf deinem Tisch lag, in irgendeiner Schleife. Diese Verbindung bleibt über alle Schleifen bestehen. Polizei, Feuerwehr und Rathaus sind nicht erreichbar, weil das Telefon nur über Verlorenes verbindet. Das ist eine Regel der Welt und Teil des Rätsels um den Fundbeamten.

### Anrufe

Ein Anruf besteht aus **Person, Anliegen, Hinweiskarte und Uhrzeit**. Er wirkt ab der Minute, in der er geführt wird.

| Anliegen | Braucht | Wirkung |
| --- | --- | --- |
| Warnen | Ortkarte | Die Person meidet den Ort für den Rest des Tages und nimmt die nächste sinnvolle Alternative. Pflichttermine dort finden trotzdem statt. |
| Erinnern | Gegenstandskarte | Die Person hat den Gegenstand sicher und in Ordnung bei sich |
| Aufhalten | Zeitkarte | Der Weg, auf dem die Person zu dieser Zeit unterwegs wäre, beginnt 30 Minuten später \[Startwert\] |
| Verbinden | Personenkarte | Beide treffen sich in der nächsten gemeinsamen freien Zeit, etwa um Taschen zurückzutauschen |

- **Indiz-Pflicht:** Die Karte muss zum Anliegen und zur Person passen. Zur Person passt sie, wenn sie aus einem Gegenstand dieser Person stammt oder ihr Kartei-Eintrag sie nennt. Sonst lässt die Oberfläche den Anruf nicht zu.
- **Anzahl:** 3, 4 und 5 Anrufe pro Schleife in den drei Akten \[Startwert\].
- **Keine Vorschau:** Ein Anruf ist endgültig, bis die Schleife endet.
- **Direkte Warnung vor der Brücke:** Wer „Warnen: Brücke“ bei jemandem anruft, der zum Fest will, löst eine Nebenfolge aus. Die Person erzählt es weiter, das Fest zieht auf den Marktplatz, und dort gibt es ein neues Unglück (Akt 3). Der Spieler lernt, dass die direkte Lösung nicht reicht.

### Notizbuch

- **Lückensätze pro Kette**, zum Beispiel: „\[Bello\] sprang um \[8:10\] in den \[Teich\], weil \[die Leine riss\]. \[Herr Brandt\] rettete ihn und verlor seine \[Uhr\].“ Die Lücken werden mit Begriffen aus gesehenen Spuren gefüllt.
- **Bestätigung:** Sind alle Lücken einer Kette richtig, wird sie bestätigt. Bei zwei oder drei Fehlern gibt es keine Rückmeldung, bei genau einem Fehler den Hinweis „Eines stimmt noch nicht“ (wie bei Golden Idol) \[Fest\].
- **Wirkung:** Eine bestätigte Kette schaltet Gewissheit, einen Zeitleisten-Sprung zu ihrem Anfang und die Anzeige ihrer Ursachenkette frei. Sie schaltet keine neuen Anrufe frei \[Fest\].
- **Widerlegte Hypothesen** merkt sich das Notizbuch automatisch: Anrufe ohne Wirkung werden mit Uhrzeit vermerkt.

### Gewicht eines Verlusts

| Gewicht | Beispiel | Folge |
| --- | --- | --- |
| Harmlos | Regenschirm | keine |
| Wichtig | Gutachten, Ersatzbolzen-Lieferschein | verändert den Verlauf zur Brücke |
| Glücklich | ein Absagebrief, der nie ankommt | Verhindern schadet jemandem |
| Persönlich | Kindermütze, Foto | zählt für das vollständige Ende |

### Fairness-Regeln für jede Kette \[Fest\], Grenzwerte \[Startwert\]

| Nr. | Regel | Grenzwert |
| --- | --- | --- |
| F1 | Der Verlust tritt ohne Anruf ein | immer |
| F2 | Es gibt mindestens eine lösende Anrufkombination innerhalb des Anruflimits | mindestens 1 |
| F3 | Blindes Probieren löst nicht | höchstens 3 % aller erlaubten Einzelanrufe lösen |
| F4 | Jede nötige Hinweiskarte ist vor dem nötigen Anrufzeitpunkt auffindbar, spätestens in einer früheren Schleife | immer |
| F5 | Besitzer und Auslöser sind über getrennte Spuren erschließbar | je mindestens 2 |
| F6 | Ein naheliegender falscher Anruf verändert den Tisch sichtbar und führt auf die richtige Spur | mindestens 1 |
| F7 | Kettenlänge vom Auslöser bis zum Verlust | 3 bis 5 Glieder |
| F8 | Jede Voraussetzung (etwa „Leine geflickt“) steht sichtbar in der Kartei | immer |
| F9 | Fundstücke pro Stunde Spielzeit | 1 bis 4 |
| F10 | Ein Fairness-Bot ohne Vorwissen löst die Brücke nicht vor Schleife 4 | immer |
| F11 | Kein Anruf löst allein mehr als eine Bedingung der Brücke | immer |

Die Bot-Rechnung (180 Einzelanrufe, 16.110 Paare, 955.860 Dreierkombinationen) zeigt nur, dass blindes Probieren nicht trägt. Ob Menschen die richtigen Schlüsse ziehen, zeigt erst der Test mit Menschen.

## 4. Inhalt

Die erste Fassung hat 10 Bewohner und ein Kind, 9 Orte, 14 Ketten und eine Katastrophe. Alle Ketten werden von Hand gebaut, die Simulation prüft sie nur.

### Orte

Bahnhof mit Fundbüro, Stadtpark mit Teich, Bäckerei, Café, Rathaus, Werkstatt, Wohnviertel, Hauptstraße, Festplatz am Fluss mit der Fußgängerbrücke.

### Bewohner

| Name | Rolle | Gewohnheit in der Kartei | Akt |
| --- | --- | --- | --- |
| Heinrich Brandt | Uhrmacher im Ruhestand | geht um 8 Uhr durch den Park zum Bus | 1 |
| Aylin Yilmaz | Lehrerin mit Setter Bello | Hunderunde am Morgen, Leine mehrfach geflickt | 1 |
| Karl Moser | Busfahrer | wartet nie länger als zwei Minuten | 1 |
| Rosa Fink | Bäckerin | Lieferfahrrad quietscht seit Tagen | 1 |
| Lotte Fink | Rosas Tochter, 6 Jahre | rote Mütze, will um 15:30 zum Umzug | 2 |
| Lena Hofer | Statikerin, schreibt das Brückengutachten | arbeitet sonntags im Café | 2 |
| Jakob Stern | Kapellmeister des Festumzugs | gleiche Tasche wie Lena Hofer | 2 |
| Tom Keller | Lieferfahrer | Lieferwagen verliert Öl | 2 |
| Greta Wolf | Werkstattmeisterin | hilft immer, kommt deshalb zu spät | 2 |
| Petra Lang | Bürgermeisterin | entscheidet um 12 Uhr über die Festroute | 2 |
| Otto Reiter | Bahnhofsvorsteher | gibt Unabgeholtes nach 10 Minuten zurück | 2 |

### Referenzfall „Die nasse Uhr“ (Akt 1) \[Fest\]

| Zeit | Ereignis ohne Anruf |
| --- | --- |
| 7:50 | Aylin Yilmaz verlässt das Haus, Bellos Leine reißt |
| 8:10 | Bello springt im Stadtpark in den Teich |
| 8:14 | Herr Brandt zieht ihn heraus und verliert seine Uhr |
| 8:20 | Herr Brandt verpasst den Bus, sein nasser Fahrschein bleibt auf der Bank |

Auf dem Tisch: eine Uhr (8:14, Algen, rotbraune Haare, Gravur H. B.) und ein nasser Fahrschein (Linie 2, 8:20). Lösungen: „Erinnern: Leine“ bei Yilmaz vor 7:50 oder „Warnen: Stadtpark“ bei Brandt vor 8:00. Beide sind erst möglich, nachdem Uhr oder Halsband einmal auf dem Tisch lagen.

### Die Katastrophe: Die Brücke bricht um 16:00 \[Fest\]

| Bedingung | Ohne Anruf | Fundstück als Spur | Mögliche Lösung |
| --- | --- | --- | --- |
| Das Gutachten erreicht die Bürgermeisterin nicht | 9:40 vertauschen Lena und Jakob im Café ihre Taschen. Jakob findet um 10:30 die falsche Tasche und lässt sie im Probenraum stehen. | 11:20 Notenmappe mit Kaffeefleck und Café-Bon 9:41 | „Verbinden: Jakob“ bei Lena vor 12:00 oder „Erinnern: Tasche“ bei Lena vor 9:40 |
| Der Umzug führt über die Brücke | 10:15 bleibt Toms Lieferwagen mit Ölverlust auf der Hauptstraße liegen, die Straße wird gesperrt, der Umzug weicht aus | 10:25 Lieferliste mit Ölfleck, Hauptstraße | „Erinnern: Lieferwagen“ bei Tom vor 10:00 |
| Die Ersatzbolzen fehlen | 10:45 reißt Rosas Fahrradkette vor der Bäckerei, Greta hilft und verpasst die Bolzenlieferung um 11:00, Otto schickt sie um 11:10 zurück | 10:52 Gretas Werkzeugrolle mit Mehl, 11:10 Abholschein mit Gretas Namen | „Erinnern: Fahrrad“ bei Rosa vor 10:45 oder „Aufhalten: 10:40“ bei Greta |

Welche Bedingungen gelöst sind, bestimmt das Ende: Gutachten allein ergibt „Gerettet“ (Brücke gesperrt, Fest abgesagt, Brücke bricht leer). Gutachten und Bolzen ergeben „Gehalten“. Alle drei ergeben „Fest“. Werte für diese Zuordnung sind \[Startwert\] und werden im Test geprüft.

### Persönliche Ketten (Auswahl)

| Kette | Kern | Akt |
| --- | --- | --- |
| Die nasse Uhr | Referenzfall | 1 |
| Der verpasste Bus | Karl Moser wartet nicht, Brandt kommt zu spät zum Arzt | 1 |
| Das quietschende Rad | Rosas Fahrrad, Vorstufe zur Bolzen-Bedingung | 1 |
| Die rote Mütze | Lottes Mütze liegt um 16:00 auf dem Tisch. Nach Anrufen wird daraus ein gemaltes Bild vom Umzug. Im besten Ende bleibt sie aus, aus der Ferne ist Kinderlachen zu hören. | 2–3 |
| Die vertauschte Tasche | Gutachten-Bedingung | 2 |
| Der Ölfleck | Umzug-Bedingung | 2 |
| Der Abholschein | Bolzen-Bedingung | 2 |
| Der glückliche Verlust | Petras Absagebrief an Otto: Verhindert man den Verlust, verliert Otto seine Stelle | 2 |
| Die Probe | Jakob verpasst die Probe, die Kapelle spielt schief, eigene kleine Folge | 2 |
| Der Marktplatz | Folge der direkten Brückenwarnung: das Fest zieht um, ein Stand bricht | 3 |
| Der eigene Fundzettel | Um 16:04 liegt ein Fundzettel in der Handschrift des Fundbeamten auf dem Tisch, datiert auf einen Tag, den es noch nicht gibt | 3 |

Im Release kommen 3 weitere Ketten dazu, insgesamt 14 \[Startwert: 12 bis 18\].

### Der Fundbeamte

Er hat keinen Namen auf dem Bildschirm, nur Hand, Stempel und Handschrift. Was ihn in die Schleife gebracht hat, ist offen \[Offen E-04\]. Empfohlen: Er hat einen Gegenstand nie abgeholt, der an diesem Sonntag sein Leben verändert hätte, und die Schleife endet, wenn er ihn findet.

### Textmenge

Kartei-Einträge, Spurtexte, Lückensätze, Zeitungsausschnitte, Abspann. Geschätzt 8.000 bis 12.000 Wörter je Sprache \[Startwert\], also deutlich weniger als die 20.000 der großen Fassung.

## 5. Oberfläche, Grafik und Ton

Das ganze Spiel spielt in einem Raum, dem Fundbüro am Bahnhof. Die Stadt ist nur in Dingen, Geräuschen und auf dem Stadtplan sichtbar.

### Ansichten

| Ansicht | Inhalt |
| --- | --- |
| Tisch | Fundstücke dieser Schleife, Wanduhr, Telefon, Notizbuch, Zeitleiste am unteren Rand |
| Lupe | ein Fundstück in Nahaufnahme, drehbar, Spuren werden beim Überfahren markiert |
| Kartei | Karteikasten mit Bewohnern, Fahrplan, Stadtplan ohne Figuren |
| Telefon | Wählscheibe: Person, Anliegen, Hinweiskarte, dann Wählen. Erreichbare Personen sind mit einem Fundzettel markiert. |
| Notizbuch | Lückensätze pro Kette, Liste widerlegter Anrufe, bestätigte Ketten mit Ursachenkette |
| Zeitleiste | Uhrzeiten mit Ereignissen früherer Schleifen, gespeicherte Anrufketten, Vergleich zweier Schleifen |
| 16 Uhr | Das Licht im Fenster verändert sich, Geräusch der Brücke oder des Festes, dann Füllen des Tisches |

### Wichtige Momente

- **Ein Gegenstand verschwindet:** Er löst sich nicht auf, sein Platz auf dem Tisch bleibt leer, und die Uhr tickt weiter.
- **Ein neuer Gegenstand:** kurzes, höheres Klingeln und ein leichtes Zittern des Tisches.
- **Bestätigte Kette:** Der Fundbeamte stempelt die Seite im Notizbuch.
- **Die rote Mütze:** keine Musik, nur Geräusche. Im besten Ende Kinderlachen von draußen.

### Grafik

- Ein Raum und 40 bis 60 Gegenstände in Nahaufnahme als Blockbench-Modelle mit PS1-Shader. Gegenstände brauchen mehrere Zustände (nass, zerrissen, mit Fleck) als Texturvarianten.
- Keine Figuren, keine Animation außer Händen des Fundbeamten (Stempel, Lupe, Hörer) als kurze Posen.
- Stadtplan und Kartei in Aseprite.
- KI-Bilder dienen als Vorlage für Texturen, nicht als fertige Grafik.

### Ton

| Signal | Bedeutung |
| --- | --- |
| Ticken der Wanduhr | Zeit läuft, stoppt beim Untersuchen |
| Glocken, Bus, Züge | Tageszeit und Ereignisse in der Stadt |
| Blaskapelle | Der Umzug nähert sich ab 15:30, ihre Richtung verrät die Route |
| Krachen um 16:00 | Brücke bricht, oder Jubel, wenn sie hält |
| Stimme am Telefon | kurze Laute statt gesprochener Sätze, Text als Untertitel |

Die Musik von ACE-Step bleibt leise und wird mit jeder Schleife um ein Instrument dünner, bis zum vollständigen Ende. Gesprochene Stimmen sind optional \[Offen E-05\].

### Bedienung

Maus, Steam Deck mit Gamepad und Touch. Leertaste hält die Uhr an, Tab öffnet das Notizbuch, T die Zeitleiste.

## 6. Technik

Aufbau und Regeln folgen `projekte/_vorlage-dotnet` der Spiele-Basis: Godot 4.7.2 .NET, Kern ohne Godot, xUnit, CI mit `-warnaserror` und mindestens 85 % Abdeckung des Kerns. Stadtmodell, Simulation und Spuren aus dem früheren Konzept bleiben, Wochenlogik und Generator entfallen.

**Repository \[Offen E-02\]:** Es gibt `Lost-Property` (altes Konzept) und `Sonntag` (dieses Konzept). Empfehlung: in `Sonntag` neu beginnen und brauchbaren Code aus `Lost-Property` übernehmen. **.NET-Version \[Offen E-03\]:** wie bei Sleeping Giant die aktuelle LTS-Version prüfen.

### Projektstruktur

```
sonntag/
├─ core/                  Sonntag.Core, enginefrei
│  ├─ Town/               Resident, Place, Route, Timetable, Relation
│  ├─ Plans/              DayPlan, Appointment
│  ├─ Simulation/         DaySimulator, IRule, SimEvent, EventLog
│  ├─ Items/              Item, ItemState, Loss, LossWeight
│  ├─ Clues/              Clue, ClueBuilder, ClueCard
│  ├─ Calls/              Call, CallValidator, Reachability
│  ├─ Loop/               LoopState, LoopEngine, Timeline, SavedCallChain
│  ├─ Notebook/           ChainEntry, Blank, Confirmation
│  ├─ Endings/            BridgeOutcome, Ending
│  ├─ Checks/             ChainChecker (F1–F11), FairnessBot
│  └─ Random/             StableHash
├─ game/
│  ├─ data/               residents.json, places.json, timetable.json, items.json,
│  │                      day.json, chains/*.json, notebook/*.json, balance.json
│  ├─ locale/texts.csv
│  ├─ scenes/             Office.tscn
│  └─ src/                Boot, Desk, Inspect, Index, Phone, Notebook, Timeline, Audio
├─ tests/Sonntag.Core.Tests/
└─ tools/Simulation/      Textspiel, Fairness-Bot, Bericht als CSV
```

### Schnittstellen des Kerns

```csharp
public sealed record Call(int Minute, int ResidentId, CallIntent Intent, string ClueCardId);
public enum CallIntent { Warn, Remind, Delay, Connect }

DayResult SimulateDay(TownState town, ulong seed, IReadOnlyList<Call> calls); // 7:00–16:30
IReadOnlyList<Call> LegalCalls(LoopState loop, int minute);                  // erreichbar + passende Karte
TableState TableAt(DayResult day, int minute);                                // Fundstücke bis zu dieser Minute
TableDiff Compare(DayResult before, DayResult after);
BridgeOutcome Outcome(DayResult day);
bool Confirm(ChainEntry entry, IReadOnlyDictionary<string,string> filledBlanks, out int wrong);
```

- Ein Anruf zur Minute m ändert nur Ereignisse ab m. `SimulateDay` rechnet trotzdem den ganzen Tag neu, das Ergebnis bis m ist identisch (Pflichttest).
- `LoopState` enthält Schleifennummer, Akt, Anrufe dieser Schleife, Verbindungen, bekannte Karten, bestätigte Ketten. Nur Verbindungen, Karten und Notizbuch überleben eine Schleife \[Fest\].

### Datenformate

Alle Dateien sind JSON mit fester numerischer `id` und einem `key`. Bewohner-, Orts-, Fahrplan- und Gegenstandsformate entsprechen dem früheren Konzept. Neu sind:

**chains/nasse-uhr.json**

```json
{ "key": "nasse-uhr", "act": 1, "weight": "harmlos",
  "plans": [ { "actor": 1, "depart": "08:00", "place": "parktor", "ride": { "line": 2, "departure": "08:20" },
               "carry": [ { "item": "uhr", "id": 1001, "marks": { "gravur": "H. B." } } ] } ],
  "preconditions": [ { "item": 2001, "state": "defekt", "note": "leine_geflickt" } ],
  "solutions": [ [ { "latest": "07:49", "resident": 2, "intent": "Remind", "card": "gegenstand:leine" } ],
                  [ { "latest": "07:59", "resident": 1, "intent": "Warn", "card": "ort:stadtpark" } ] ] }
```

`solutions` steht nur für Prüfung und Tests in der Datei. Die Simulation liest sie nie \[Fest\].

**notebook/nasse-uhr.json**

```json
{ "chain": "nasse-uhr",
  "sentence": "[tier] sprang um [zeit] in den [ort], weil [ursache]. [retter] verlor seine [gegenstand].",
  "blanks": { "tier": "bello", "zeit": "08:10", "ort": "teich", "ursache": "leine_gerissen",
              "retter": "brandt", "gegenstand": "uhr" } }
```

**day.json** legt die Brücke fest: Uhrzeit des Bruchs, die drei Bedingungen als Verweise auf Ketten und die Zuordnung zu den Enden.

### Verbindliche Regeln für den Code \[Fest\]

1. **Zufall nur über `StableHash`**, nie über `System.Random` oder `GetHashCode()`.
2. **Reine Funktionen:** `SimulateDay` verändert keine Eingaben.
3. **Jedes Ereignis außer Tagesbeginn und Anruf hat mindestens eine Ursache.**
4. **Spuren entstehen nur aus Ereignissen.** Kein Text behauptet etwas, das nicht im Protokoll steht.
5. **Feste Reihenfolge** beim Durchlaufen von Listen, keine Abhängigkeit von Dictionary-Reihenfolgen.
6. **Speichern** heißt Schleifennummer, Verbindungen, Karten, Notizbuch und laufende Schleife mit ihren Anrufen.

### Fairness-Bot

Der Bot kennt die Regeln, aber keine Lösungen. Er spielt Schleifen, sammelt Karten, ruft nach einfachen Regeln an (verdächtigste Person zuerst, Variante des letzten erfolgreichen Versuchs, zufällige Auswahl) und meldet, in welcher Schleife er die Brücke löst. Er prüft F10 und liefert Hinweise auf zu leichte oder unlösbare Ketten.

### Textspiel

`tools/Simulation` startet mit `--act 1`. Befehle: `uhr <hh:mm>`, `tisch`, `lupe <nr>`, `kartei [name]`, `karten`, `anruf <name> <warnen|erinnern|aufhalten|verbinden> <karte>`, `notiz <kette> <lücke> <wert>`, `schleife` (neu beginnen), `protokoll [ereignis]`. Das Textspiel ist der erste Prototyp.

### Pflichttests

- Referenzfall „Die nasse Uhr“: Ohne Anruf und mit beiden Lösungen entstehen genau die festgelegten Fundstücke.
- Ein Anruf zur Minute m lässt den Verlauf bis m unverändert.
- Gleiche Anrufe ergeben dasselbe Protokoll.
- Nur erreichbare Personen sind anrufbar, Polizei und Rathaus nie.
- Jede Kette in `chains/` besteht F1 bis F9 und F11.
- Der Fairness-Bot löst die Brücke nicht vor Schleife 4 (F10).
- Jede Spur verweist auf ein Ereignis im Protokoll.

## 7. Umsetzung

Der erste Beweis ist ein Textspiel ohne Grafik. Bis zum Release rechnet die externe Prüfung mit 5 bis 8 Monaten, die meiste Zeit geht in Ketten, Texte und Fairness-Tests.

| Phase | Inhalt | Dauer | Ende, wenn |
| --- | --- | --- | --- |
| 0 Gerüst | Repository nach Vorlage, CI, Stadtmodell und Simulation für den Referenzfall | 2 Tage | Referenzfall-Tests grün |
| 1 Textprototyp | 6 Bewohner, 3 Ketten, Anrufe mit Uhrzeit, Erreichbarkeit, Notizbuch, Textspiel | 1 Woche | Textprototyp-Test bestanden |
| 2 Akt 1 spielbar | Godot-Fundbüro, Tisch, Lupe, Telefon, Notizbuch, Zeitleiste, Ton, Akt 1 vollständig | 4–5 Wochen | Akt-1-Test bestanden |
| 3 Steam-Demo | Akt 1 poliert, Steam-Seite, Kapsel, Clip, Englisch | 2–3 Wochen | Demo live, Wunschlisten wachsen |
| 4 Release | Akte 2 und 3, Brücke, 12–18 Ketten, 3–5 Enden, Deutsch, Fairness-Bot in der CI | 3–4 Monate | Release |

### Tests und Abbruchkriterien

**Textprototyp-Test (Ende Phase 1):** 5 Fremde, die Deduktionsspiele mögen, je 45 Minuten, Sebastian beobachtet ohne Hilfe.

- **Bestanden, wenn:** 3 von 5 freiwillig die vierte Schleife starten, die Tester eigene Hypothesen aufstellen und begründen und niemand die Aufgabe vor Schleife 4 durch Raten löst.
- **Gemessen wird:** Zeit bis zur ersten richtigen Hypothese, Anteil der Anrufe mit Begründung, Anzahl „Aha“-Momente, die laut ausgesprochen werden.
- **Abbruch, wenn:** Tester nach zwei Schleifen nicht wissen, was sie als Nächstes tun sollen, oder nur durch Durchprobieren gewinnen und das auch so beschreiben.

**Akt-1-Test (Ende Phase 2):** 8 bis 10 Fremde über ein Playtest-Programm.

- **Bestanden, wenn:** mindestens die Hälfte Akt 1 beendet, die Zeitleiste genutzt wird und Tester nach dem offiziellen Ende weiterspielen.
- **Abbruch oder Umbau, wenn:** Wiederholungen als lästig beschrieben werden, obwohl die Zeitleiste da ist.

### Erster Auftrag an Claude Code

```
Lege im Repository sonntag die Struktur aus Abschnitt 6 des Entwicklungskonzepts an
(docs/konzept.md), nach dem Vorbild von projekte/_vorlage-dotnet der Spiele-Basis.

1. core/ mit Town, Plans, Simulation, Items, Clues, Calls (inkl. Reachability), Loop und Random/StableHash.
2. Daten für den Referenzfall "Die nasse Uhr": residents.json (Brandt, Yilmaz, Moser), places.json
   (Wohnviertel, Stadtpark mit Teich und Bank, Parktor), timetable.json (Linie 2), items.json, chains/nasse-uhr.json.
3. Pflichttests aus Abschnitt 6 für den Referenzfall, Anrufe mit Uhrzeit und Erreichbarkeit.
4. tools/Simulation als Textspiel mit den Befehlen aus Abschnitt 6.
5. CI mit -warnaserror und Abdeckung >= 85 % für core/.

Keine Godot-Szene. Zufall nur über StableHash. Prüfe im Repository Lost-Property, ob sich
Stadtmodell, Simulation oder ClueBuilder übernehmen lassen, und berichte, was du übernommen hast.
```

## 8. Markt und Vermarktung

Deduktionsspiele haben eine hohe Decke und treues Publikum, aber wenige schaffen den Durchbruch. Sonntag braucht erstklassige Rätsel, einen klaren Titel und eine frühe Demo. Stand der Zahlen: 18.12.2026.

| Titel | Was er zeigt | Zahlen |
| --- | --- | --- |
| The Roottrees are Dead | Deduktion mit Browser-Anfang, später Steam | laut [SteamDB](https://steamdb.info/app/2754380/charts/) 10.858 Rezensionen |
| The Case of the Golden Idol | Lückensätze als Deduktion | rund 10.000 Rezensionen |
| [The Incident at Galley House](https://www.pcgamer.com/games/puzzle/the-follow-up-to-one-of-last-years-best-detective-games-is-off-to-an-overwhelmingly-positive-start-on-steam-after-just-2-days/) | Nachfolger eines Erfolgs, 20 $ | über 600 Rezensionen in zwei Tagen, 97 % |
| [The Forgotten City](https://nodal.gg/game/the-forgotten-city-874260) | Zeitschleife mit Kausalität | 13.737 Rezensionen, 96 % |
| [Twelve Minutes](https://nodal.gg/game/twelve-minutes-1097200) | Zeitschleife, Frust durch Wiederholung | 8.116 Rezensionen, nur 73 % |
| [Lost & Found](https://store.steampowered.com/app/4466940) | Fundbüro, Besitzer ermitteln | angekündigt, nächster Nachbar |

- **Quote:** Puzzlespiele erreichten 2025 nur in 0,34 % der Fälle 1.000 Rezensionen. Für narrative Deduktion ist diese breite Kategorie aber nur begrenzt aussagekräftig.
- **Lehre aus Twelve Minutes:** Die Zeitleiste und gespeicherte Anrufketten sind Pflicht, nicht Komfort.
- **Abgrenzung zu Lost & Found:** Zeitschleife, Katastrophe und Telefon statt Besitzersuche. Titel und Kapsel dürfen nicht nach Fundbüro-Verwaltung aussehen.

### Positionierung

- **Tags:** Mystery, Detective, Time Loop, Puzzle, Narrative.
- **Pitch:** „Auf deinem Tisch liegt, was die Stadt heute verliert. Um 16 Uhr bricht die Brücke. Morgen ist wieder heute.“
- **Kapsel:** eine stehengebliebene Uhr auf 16:00 neben einer roten Kindermütze auf dem Fundbüro-Tresen.
- **Preis:** 12 bis 15 €.

### Plan

1. Kein Browser-Prolog: Godot 4.7 kann C#-Projekte nicht fürs Web exportieren ([Godot-Dokumentation](https://docs.godotengine.org/en/4.7/tutorials/export/exporting_for_web.html)). Stattdessen Akt 1 als kostenlose Steam-Demo.
2. Steam-Seite mit Demo zum Next Fest im Juni 2027 (das Februar-Fest fällt aus).
3. Englische Texte zuerst und in erstklassiger Qualität, deutsche danach.
4. Ansprache von Kanälen für Deduktionsspiele mit der Demo und dem Satz zur Brücke.

## 9. Risiken und offene Entscheidungen

Die größten Risiken sind Rätsel, die Menschen nicht verstehen, und Ermüdung durch Wiederholung. Beides zeigt nur der Test mit Fremden, nicht der Bot.

| Risiko | Gegenmaßnahme | Prüfung |
| --- | --- | --- |
| Spieler wissen nicht, was sie tun sollen | Notizbuch mit Lückensätzen, Indiz-Pflicht für jeden Anruf, kleine Erfolge in Akt 1 | Textprototyp-Test |
| Wiederholung ermüdet | Zeitleiste, gespeicherte Anrufketten, Uhr anhalten beim Untersuchen | Akt-1-Test |
| Rätsel wirken konstruiert („Warum ruft niemand die Polizei?“) | Erreichbarkeit nur über Verlorenes als Regel der Welt, mehrere gültige Enden | Textprototyp-Test, Fragen nach dem Spiel |
| Unfaire Ketten | Fairness-Regeln F1 bis F11 in der CI, Fairness-Bot, Testspieler pro Kette | jede Phase |
| Textmenge in zwei Sprachen | Englisch zuerst, kurze Kartei-Texte statt Dialoge, Obergrenze 12.000 Wörter je Sprache | Phase 4 |
| Verwechslung mit Lost & Found | Zeitschleife und Brücke in Titel und Kapsel | Steam-Seite |

### Offene Entscheidungen

| Nr. | Frage | Empfehlung |
| --- | --- | --- |
| E-01 | Titel | ein Titel, der auch auf Englisch trägt und die Schleife andeutet. „Sonntag“ bleibt Arbeitstitel. |
| E-02 | Repository `Sonntag` oder `Lost-Property` | `Sonntag`, brauchbarer Code aus `Lost-Property` wird übernommen |
| E-03 | .NET 8 oder aktuelle LTS-Version | aktuelle LTS-Version, wenn Godot 4.7.2 sie unterstützt |
| E-04 | Was hat den Fundbeamten in die Schleife gebracht? | ein nie abgeholter Gegenstand, den er am Ende findet. Vor Akt 3 festlegen. |
| E-05 | Gesprochene Stimmen am Telefon | nein, kurze Laute und Untertitel. Fish Audio nur, wenn Tests es verlangen. |
| E-06 | Läuft die Zeit beim Telefonieren weiter? | ja, damit der Zeitpunkt zählt. Pausieren nur beim Untersuchen. |
| E-07 | Anrufzahl pro Akt (3, 4, 5) | nach dem Textprototyp-Test festlegen |
