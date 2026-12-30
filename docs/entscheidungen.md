# Entscheidungen

Ergänzungen und Abweichungen zum [Entwicklungskonzept](konzept.md). Neueste oben.

## 30.12.2026: Umfang

| Thema | Entscheidung | Grund |
| --- | --- | --- |
| Die Streichholzbrücke | neuer Fall in Akt 2. Lena Hofer sucht ab zwölf Uhr 75 Minuten lang nach ihrer Aktentasche mit dem Gutachten und kommt um 13:30 Uhr zum Parktor. Die 3b ist da schon weg, das Modell bleibt liegen. | Die vertauschte Tasche wirkt so über das Rathaus hinaus. |
| Lösung Streichholzbrücke | Aylin Yilmaz mit Lena Hofer verbinden, dann wartet die Klasse. Oder die Tasche retten. Beides geht bis 11:50 Uhr. | „Verbinden“ bekommt eine dritte Wirkung: Jemand wartet (`awaitedBy`). |
| Das Skatblatt | neuer Fall in Akt 3. Behält Heinrich Brandt seine Uhr, klappt die Probe und dauert lange. Otto Reiter wartet um 14:00 Uhr vergeblich, die Karten bleiben am Schalter liegen. Lösung: beide verbinden. | Auch der gute Anruf vom ersten Sonntag hat eine Folge. |
| Geplatzte Probe | Wer zu ihr zu spät kommt, geht gleich weiter | Vorher blieb Brandt allein im Probenraum stehen. |
| Platz | Skatblatt und Taktstock teilen sich einen Platz | Sie kommen nach keinem einzelnen Anruf am selben Tag, das prüft ein Test. |
| Harmlose Fundsachen | fünf neue: Jojo, Kreisel, Kompass, Würfelbecher, Teedose | |
| Sonderschichten | sieben, nach dem wahren Ende, über Abspann oder Menü (`game/data/shifts.json`). Sechs haben eine Aufgabe, der freie Sonntag hat acht Anrufe und keine. | Nach dem Ende war bisher Schluss. |
| Regeln der Schichten | Zahl der Anrufe, früheste Uhrzeit, nur ein Anliegen, Mindestausgang, Höchstzahl verlorener Dinge. Der Beamte fährt an diesen Tagen nicht ab, Randnotizen gibt es keine. | Für jede Aufgabe steht ein Lösungsweg in den Daten. Nur der Test liest ihn und spielt ihn nach. |
| Erfolg „Überstunden“ | verborgen, für alle sechs Aufgaben | |
| Alte Spielstände | Wer schon abgefahren ist, hat die Sonderschichten sofort | |
| Spanisch | dritte Sprache für alle Texte, auch als Vorgabe auf spanischen Rechnern. Die Telefonstimmen bleiben dabei englisch, mit spanischem Untertitel. | Neue Stimmen kosten Geld. Übersetzt hat Claude. Vor dem Verkauf sollte es jemand lesen, der Spanisch als Muttersprache spricht. |

## 30.12.2026: Bedienung

| Thema | Entscheidung | Grund |
| --- | --- | --- |
| Haken am Schild | Ein Fundstück trägt einen roten Haken, wenn alle seine Karten und Begriffe schon bekannt sind (`LoopEngine.Examined`) | Folgt dem Wissen, nicht dem Klick. Ändert ein Anruf die Spuren, fehlt der Haken wieder. |
| Papier auf dem Tisch | ein Viertel dunkler als unter der Lupe (`Models.OnDesk`) | Mittagssonne und Lampe machten daraus weiße Flächen |
| Neue Hinweiskarten | stehen unter der Lupe auf einem Papierstreifen | Sonst merkt man leicht nicht, dass man etwas Neues weiß. |
| Gemerkte Anrufe | lassen sich umbenennen und vergessen, bis 40 Zeichen, kein Name doppelt | |
| Spielstände | drei Plätze. Platz 1 ist die bisherige Datei, die anderen heißen `sonntag-2.json` und `sonntag-3.json`. Beim Wechseln wird die laufende Partie gesichert. | Bestehende Spielstände gelten weiter. Demo und ganzes Spiel merken sich ihren Platz getrennt. |
| Erfolge | gelten für alle Plätze zusammen | wie bei Steam |
| Telefonstimmen | eigener Regler, samt Wählscheibe | |
| Geräusche als Text | Bus, Zug und Kapelle mit Richtung, ab Werk aus | Die Route des Umzugs war bisher nur zu hören. Die Zeile nennt nur links, rechts oder geradeaus, also nicht mehr als der Ton. |

## 30.12.2026: Technik

| Thema | Entscheidung | Grund |
| --- | --- | --- |
| Tempo der Simulation | Die Teile der Ketten (`ChainParts`), Wege, Orte und Abfahrten werden einmal je Stadt ermittelt statt in jeder Minute. Der Kern wird auch im Debug-Build optimiert. | Die Testsuite braucht in der Cloud 53 Sekunden statt 3:40 Minuten. 9.000 zufällige Sonntage ergeben Zeichen für Zeichen dasselbe Protokoll wie vorher. |
| Export | `tools/pruefen/export.py` baut die fertige Fassung und spielt sie durch, auch in der CI | Fehlende Dateien fallen nur dort auf. Linux ist geprüft, die Windows-Fassung hier nur gebaut. |
| Steam Deck und Laptop | weiter ungetestet | Das geht nur am Gerät. Das Deck hat 1280 x 800, das Spiel füllt dort 1280 x 720. |
| Steam | Cloud über Auto-Cloud ohne Code ([Anleitung](steam/cloud.md)), Erfolge warten auf die App-Nummer ([Liste](steam/erfolge.md)) | Ohne App-Nummer lässt sich beides nicht ausprobieren. |

## 24.12.2026: Die Hände des Beamten

| Thema | Entscheidung | Grund |
| --- | --- | --- |
| Hände | eine Hand mit Hörer, Lupe oder Stempel, gebaut in Blender (`tools/buero/haende.py`), im Spiel als stehendes Bild, das hereinkommt und wieder geht (`game/src/Hands.cs`) | So steht es im Konzept. Ein Bild kostet kaum Rechenzeit und passt zum gedruckten Look. |
| Hörer | Die Hand hält ihn, bis aufgelegt ist, oder bis man die nächste Wahl trifft | Die Spalte darunter ist dann leer, der Untertitel bleibt frei. |
| Stempel | Das Notizbuch blättert zum bestätigten Fall, dort setzt der Beamte den Stempel | Vorher stand die Bestätigung oft unterhalb des sichtbaren Teils. |
| Verborgene Erfolge | Sechs Erfolge zeigt die Liste erst, wenn man sie hat | Sie verraten das Ende. |

## 24.12.2026: Der Umweg, Das Holzpferd und Erfolge

| Thema | Entscheidung | Grund |
| --- | --- | --- |
| Der Umweg | neuer Fall in Akt 3. Karl Moser besucht um 14:00 Uhr seine Frau im Haus am Ufer. Ist die Brücke gesperrt, kommt er zu spät und lässt den Blumenstrauß am Empfang. | Das Gutachten zu retten hat damit einen Preis. |
| Das Holzpferd | neuer Fall in Akt 3. Greta hat versprochen, um 14:30 Uhr ein Rad anzuschrauben. Hat sie die Bolzen und ist die Brücke gesperrt, arbeitet sie dort, und Rosa steht vor der Werkstatt. | Der Fall zeigt sich erst, wenn zwei gute Anrufe zusammenkommen. |
| Fünf Anrufe | Das Fest braucht drei, Karl und Rosa je einen. Akt 3 erlaubt genau fünf. | Wer mag, sucht den besten Sonntag. Für das wahre Ende reicht es, beide Fälle zu erklären. |
| Lösung Umweg | Karl vor dem Festplatz warnen (bis 13:20 Uhr) oder mit Lena Hofer verbinden (bis 13:10 Uhr). Er geht dann eine halbe Stunde früher los. | Hält man ihn nur auf, kommt er auch zu spät, nimmt die Blumen aber wieder mit. Sonst stünde auf dem Zettel etwas Falsches. |
| Lösung Holzpferd | Rosa und Greta verbinden, bis 14:20 Uhr. Das Pferd kommt dann zur Brücke. | |
| Hinweise | Wort, das erst nach mehreren Anrufen auftaucht: Der Hinweis nennt den Anruf, der am letzten Sonntag fehlte | Bisher kannte der Hinweis nur einzelne Anrufe. |
| Platz | Strauß und Besucherzettel, Holzpferd und Abholschein teilen sich je einen Platz | Sie kommen nach keinem einzelnen Anruf am selben Tag, das prüft ein Test. |
| Erfolge | zwölf, in der Demo vier. Sie stehen im Menü und in einer Datei neben dem Spielstand. | Das Spiel zeigt sie auch ohne Steam. Der Anschluss braucht eine App-Nummer, siehe [Erfolge für Steam](steam/erfolge.md). |

## 24.12.2026: Der Zug ohne Pfiff

| Thema | Entscheidung | Grund |
| --- | --- | --- |
| Der Zug ohne Pfiff | neuer Fall in Akt 3. Kommt Petras Kündigung bei Otto an, geht er nach Hause. Um 16:20 Uhr gibt niemand das Abfahrtssignal, der Zug bleibt stehen, und Ottos Signalkelle landet auf dem Tisch. | Dritter Fall für den Release. Er verbindet den glücklichen Verlust mit dem eigenen Ende. |
| Wahres Ende | gibt es nur noch, wenn Otto seine Stelle behält und der Fall im Notizbuch erklärt ist | Mein Vorschlag. Sebastian hat „Du kannst weiter bauen“ geschrieben, zu diesem Fall aber nichts Eigenes gesagt. Der Fall steckt deshalb in einem eigenen Commit. |
| Prüfung | Statt einer Lösung durch Anrufe (F2) wird geprüft, dass der Zug am Tag des Festes abfährt | Nach dem Anruf bei Petra hilft kein weiterer mehr. Nur wer sie nicht erinnert, bekommt den Zug. |
| Platz | Die Kelle liegt vorne rechts auf dem Schreibtisch, nicht auf dem Filz | Die 14 Plätze sind belegt. |
| Dienstschild | Darauf steht jetzt „O. Reiter“ statt „Fundbüro“ | Es ist sein Schild. |

## 24.12.2026: Kein Kuchen, und die Folge der Probe

| Thema | Entscheidung | Grund |
| --- | --- | --- |
| Der wacklige Handwagen | neuer Fall in Akt 1 und in der Demo. Heinrich Brandt will um 09:52 Uhr am Parktor ein Rad festziehen. Ohne seine Uhr kommt er eine halbe Stunde zu spät, und Aylin Yilmaz bleibt um 09:55 Uhr mit dem Handwagen stehen | Akt 1 hatte nur drei Fälle. Der neue hängt am ersten und zeigt im Kleinen, was die fehlende Uhr in Akt 2 bei der Probe anrichtet |
| Kein Kuchen | neuer Fall in Akt 2. Tom Keller bringt Rosa um 11:34 Uhr das Mehl. Steht sein Wagen auf der Hauptstraße, gibt sie um 12:10 Uhr auf und lässt ihre Kuchentafel liegen. | Erster der drei Fälle für den Release. Der Ölfleck wirkt so über die Straße hinaus. |
| Lösung | Tom an den Wagen erinnern, oder beide verbinden, solange er liegenbleibt, bis 11:30 Uhr | „Verbinden“ hatte bisher nur einen sinnvollen Einsatz. |
| Telefonieren mit Panne | Wer festsitzt, kann verbunden werden | Vorher kam das Gespräch nie zustande. |
| Die Probe | Platzt sie, spielt die Kapelle beim Umzug schief und zu spät (`kapelle_schief`) | Das Konzept nennt es „eigene kleine Folge“. Der Ausgang des Tages ändert sich nicht. |
| Das Lied | neuer Fall in Akt 2. Aylin sucht Bello jetzt 75 statt 40 Minuten und kommt um 9:11 Uhr zum Üben, die Klasse ist um 9:00 Uhr gegangen. Das Liederheft bleibt in der Bäckerei liegen. | Zweiter Fall für den Release. In Akt 1 wäre Aylin sonst schon am ersten Sonntag erreichbar und „Die nasse Uhr“ zu leicht. |
| Demo | Akt 1 mit eigenem Schluss, als Export „Windows Demo“ mit eigenem Spielstand. Das ganze Spiel übernimmt ihn, wenn es noch keinen eigenen hat. | Plan aus dem Konzept: Akt 1 als kostenlose Demo |
| Vollbild | in den Einstellungen oder mit F11, ab Werk aus | fehlte |
| Schriftgröße | drei Stufen (100, 115, 130 %) in den Einstellungen; Anhänger auf dem Tisch wachsen nur um einen Punkt | bei vollem Tisch überdecken sie sich sonst |
| Tastenbelegung | sieben Aktionen für Tastatur und Gamepad, vergebene Tasten tauschen; Bestätigen, Zurück, Richtungen, Tab und F11 sind fest | niemand soll sich aussperren können |
| Mitschrift | `--mitschrift` schreibt beim Test mit Fremden mit, nur auf diesem PC | Das Konzept misst Zeiten und Anrufe, das geht von Hand nicht nebenbei. |
| Tisch | zwei Reihen zu sieben statt zu sechs Plätzen | Am schlimmsten Abend liegen 14 Dinge da. Damit ist der Tisch voll, ein weiterer Fall muss sich einen Platz teilen. |

## 23.12.2026, Akt 3: der Marktplatz

| Thema | Entscheidung | Grund |
| --- | --- | --- |
| Direkte Warnung | „Warnen: Festplatz“ bei Rosa. Nach einer Stunde weiß es die Stadt, bis spätestens 15:00 Uhr zieht das Fest um. | Rosas Karte stammt aus der roten Mütze. Das Konzept nennt „jemanden, der zum Fest will“. |
| Neues Unglück | Um 15:45 bricht ein Stand, weil Greta ohne ihre Werkzeugrolle baut | Hängt am Verlust aus Akt 1 und lässt sich deshalb verstehen. |
| Ausgang | eigener Ausgang „Viertel vor vier“, zählt wie die Katastrophe nicht als Ende. Hat Greta ihr Werkzeug, ist es „Gerettet“. | Die Brücke bricht auch dann, solange Gutachten und Bolzen fehlen. |
| Fairness | Ketten, die erst ein Anruf auslöst (`provoked`), prüft F1 nach diesem Anruf. F3 und F6 entfallen. | Beide fragen nach blindem Probieren an einem Verlust, den es hier ohne Anruf nicht gibt. |
| E-04 | entschieden, siehe unten | Sebastian am 23.12.2026: „a passt“ |

### Der eigene Fundzettel (E-04)

| Thema | Entscheidung | Grund |
| --- | --- | --- |
| Gegenstand | Seine Fahrkarte, einfache Fahrt, 16:20 Uhr ab Bahnhof. Er wollte zu seiner Tochter. | Von Sebastian gewählt. Die Tochter stand als Vorschlag in derselben Frage. |
| Fundzettel | liegt in Akt 3 jeden Sonntag um 16:04 auf dem Tisch, kein Anruf ändert das | wie im Konzept |
| Fahrkarte | kommt um 16:10, aber nur, wenn das Fest stattfindet. Erst auf ihr steht, wer wartet. | So braucht der letzte Satz im Notizbuch das Fest. |
| Wahres Ende | Fest, und alle Sätze sind bis 16:20 Uhr bestätigt. Dann endet die Partie, ein neuer Sonntag ist nicht mehr möglich. | „Alle persönlichen Ketten gelöst“ heißt verstanden: Mit fünf Anrufen lassen sich nicht alle Verluste verhindern. |
| Zu spät verstanden | Der Zug ist weg, der nächste Sonntag gibt eine neue Gelegenheit | Der Abend sagt das ausdrücklich. |
| Abspann | nach jedem Ende, eine Zeile je Fall über einen Gegenstand (`epilogue`): noch da oder im Fundbüro | Bleibt bei dem, was auf dem Tisch wirklich zu sehen ist. |
| Fairness | nur F1 und F4, angepasst | Die übrigen Regeln fragen nach einer Lösung durch Anrufe. |

Die Lizenztexte stehen im Menü unter „Lizenzen“.

## 23.12.2026, Akt 2: die Brücke

| Thema | Entscheidung | Grund |
| --- | --- | --- |
| Akte | Personen, Orte und Ketten tragen ihren Akt. Der nächste beginnt am Sonntag, nachdem alle Ketten bestätigt sind. | Der Spieler soll in Akt 1 nichts von Akt 2 sehen. |
| Notenmappe | Jakob nimmt um 9:40 Lenas Tasche mit, Lena bemerkt es um 11:20 im Café und findet darin seine Notenmappe | Das Konzept nennt 9:40 und 11:20. Dass Jakob es um 10:30 bemerkt, entfällt, es hätte keine Spur hinterlassen. |
| Besucherzettel | neu, bleibt um 12:00 im Rathaus liegen | Macht Lena erreichbar und führt zum fehlenden Gutachten. |
| Verbinden | Beide klären es 10 Minuten nach dem Anruf, sobald beide Zeit haben | „In der nächsten gemeinsamen freien Zeit“. Geht von beiden Seiten. |
| „Verbinden“ bei Lena | wirkt, geht aber praktisch erst ab der zweiten Schleife des Akts | Lena wird erst um 12:00 erreichbar. Jakob ist es ab 11:20. |
| Lena im Café | lässt sich nicht vor dem Café warnen, Jakob schon | Mit beiden Warnungen war das Gutachten zu leicht zu retten. |
| Bolzen | keine neue Kette, zählt über „Das quietschende Rad“ aus Akt 1. Repariert wird um 15:00, wenn Gutachten und Bolzen da sind. | Die Kette war schon simuliert. |
| Straße frei, Brücke offen | Der Umzug nimmt die Hauptstraße, Zuschauer gehen trotzdem über die Brücke, also Katastrophe | Laut Konzept beginnt jedes bessere Ende mit dem Gutachten. |
| Rote Mütze | An die Mütze zu erinnern rettet niemanden | Sonst verschwände die Mütze vom Tisch, obwohl die Brücke bricht. |
| Bild | liegt nach jedem abgesagten Fest um 16:05 auf dem Tisch | „Nach Anrufen wird daraus ein gemaltes Bild.“ |
| F7 gemessen | längster Weg vom Auslöser zum Verlust | Bei mehreren Ursachen zählte die Prüfung bisher alle Wege zusammen. |
| F10 gemessen | Zufalls-Bot spielt ab Akt 1 und kommt weiter, sobald er alle Begriffe gesehen hat. 200 Partien, keine hält die Brücke vor Schleife 4. | Das Konzept zählt Schleifen ab Spielbeginn. Bei 1.000 Partien war es einmal Schleife 3. Direkt ab Akt 2 gestartet, gelingt es in rund 4 % der Partien in den ersten drei Schleifen. |
| Enden | eigene Seite am Abend, danach darf weitergespielt werden | Ein richtiger Abspann fehlt noch. |

### Der Nachmittag

| Thema | Entscheidung | Grund |
| --- | --- | --- |
| Die Probe | Herr Brandt spielt Trompete. Ohne seine Uhr geht er 30 Minuten zu spät los, die Probe um 13:00 platzt, Jakob lässt den Taktstock liegen. | Das Konzept nennt nur, dass Jakob die Probe verpasst. So wirkt der Verlust aus Akt 1 bis in den Nachmittag. |
| Der glückliche Verlust | Petra Lang bringt Otto Reiter die Kündigung mit dem Rad. Um 13:40 reißt die Kette, der Brief bleibt um 14:00 liegen. Wer das verhindert, findet Ottos Dienstschild auf dem Tisch. | Folgt dem Konzept. „Gelöst“ heißt hier verstanden, nicht verhindert. |
| Absicht | An den Taktstock oder das Dienstschild zu erinnern ändert nichts | Beides wird nicht vergessen, sondern abgelegt. |
| Verbinden | klärt die Taschen nur zwischen den beiden, die gleiche haben | Vorher half es auch, Jakob mit Herrn Brandt zu verbinden. |
| Platz auf dem Tisch | Dinge, die nie am selben Tag verloren gehen, teilen sich einen Platz (`sharesPlaceWith`), ein Test prüft das | So reichen in Akt 2 14 Plätze für 18 Fundstücke. |


## 23.12.2026, Graubox des Fundbüros

| Thema | Entscheidung | Grund |
| --- | --- | --- |
| Reihenfolge | Graubox gebaut, bevor der Textprototyp-Test mit fünf Fremden lief | Sebastian wollte, dass weitergebaut wird. Der Test bleibt die Hürde aus dem Konzept, er geht jetzt auch mit der Graubox. |
| Uhr | steht bei Lupe, Kartei, Notizbuch, Zeitleiste und Menü, läuft beim Telefonieren | Das Konzept nennt nur Untersuchen und Telefonieren. |
| Vorspulen | immer möglich, hält bei jedem Fundstück und an der Brücke | Ein Tag dauert sonst gut 14 Minuten, und die Zeitleiste öffnet erst am dritten Sonntag. |
| Lupe | zeigt alle Spuren als Liste neben dem drehbaren Gegenstand | Spuren am Modell zu markieren lohnt sich erst mit den richtigen Modellen. |
| Telefon | zeigt nur Karten, die zu Person und Anliegen passen | „Sonst lässt die Oberfläche den Anruf nicht zu.“ |
| Ursachen einer Kette | zeigen nur den Weg zu ihren eigenen Verlusten, ohne Anrufe | Das ganze Protokoll verriet auch die anderen Ketten. Gilt auch im Textspiel. |
| Aufbau | Ansichten entstehen aus Code statt aus Szenen | Wie bei Sleeping Giant, gut prüfbar. Modelle lassen sich in `Models.cs` einzeln ersetzen. |

## 23.12.2026, Phase 1 (Kern von Akt 1)

| Thema | Entscheidung | Grund |
| --- | --- | --- |
| Personen in Akt 1 | Brandt, Yilmaz, Moser, Rosa Fink, dazu schon Greta Wolf und Otto Reiter | „Das quietschende Rad“ braucht beide als Helferin und Bahnhofsvorsteher. Das Konzept führt sie erst ab Akt 2. |
| Der verpasste Bus | Brandt nimmt den Bus um 9:20 statt um 8:20 und kommt nach dem Termin um 9:15 an | Der Fahrplan ist dafür geändert: 8:20, 9:20, 10:20. Fundstücke: Thermosbecher (8:20) und Terminkarte (9:32). |
| Arztpraxis am Bahnhof | hat sonntags offen, steht im Stadtplan | Sonst passt der Termin nicht zum Wochentag. |
| Fahrer aufhalten | verschiebt den Bus um 30 Minuten | Einziger Weg, bei Moser anzusetzen. Seine Kartei nennt die erste Abfahrt, damit die Karte vorher auffindbar ist (F4). |
| Greta aufhalten | löst die Kette nicht | Abweichung vom Konzept („Aufhalten: 10:40“). Sie kommt dann erst recht zu spät zur Lieferung. Stattdessen hilft es, sie vor der Bäckerei zu warnen. |
| Niemand hilft Rosa | sie flickt das Rad nach 20 Minuten allein und verliert den Bestellzettel | Der falsche oder halbe Anruf hinterlässt so eine neue Spur (F6). |
| Bestellzettel ohne Uhrzeit | keine Zeit-Karte für Rosa | Mit ihr lösten 3,9 % aller Einzelanrufe die Kette. Erlaubt sind 3 % (F3). |
| F3 gemessen | über alle Einzelanrufe je Person, Anliegen, Karte und Minute, mit allem Wissen, das Einzelanrufe freilegen | Das Konzept nennt nur den Anteil. |
| Fairness-Bot | ruft zufällig an und prüft „ein Tag ohne Verluste“ statt der Brücke | Brücke, F10 und F11 kommen mit Akt 2. Der gezielte Bot aus dem Konzept (verdächtigste Person zuerst) fehlt noch. |
| Speichern | nur der Spielzustand, der Tag wird beim Laden neu gerechnet | Konzept, Code-Regel 6. Ein unlesbarer Stand wird beiseitegelegt, nicht gelöscht. |
| Gemerkte Anrufe | halten an, sobald auf dem Tisch etwas anders liegt als damals | „Gilt bis zum ersten Unterschied im Tagesverlauf“, aber nur mit dem, was der Spieler sehen kann. |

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

Noch nicht drin: „Verbinden“ (kommt mit der Taschen-Kette) und Enden. Die Brücke bricht immer.

## Texte und Oberfläche (23.12.2026)

- Alle Spieltexte wurden mit den Humanizer-Regeln aus RAG-Pipeline 2.0 (`HUMANIZER_RULE.md`, Deutsch und Englisch)
  durchgesehen, auf Wunsch von Sebastian. Neue Texte werden ebenso geprüft.
- Die Oberfläche hat jetzt ein eigenes Thema (`game/src/Style.cs`): Überschriften und Anhänger in DejaVu Serif,
  Stempelrot nur für das Wichtigste, dunkle Leiste mit gezeichneten Zeichen (`BarButton.cs`).
- Das Büro ist in Blender gebaut (`tools/buero/buero_bauen.py` schreibt `game/models/buero.glb`), statt aus
  Grundkörpern im Code. Die Oberflächen errechnet `tools/buero/texturen.py`. Keine Fotos, keine KI-Bilder.
- Die Kamera steht weiter weg und hat einen engeren Blickwinkel (36 statt 53 Grad), damit der Raum nicht verzerrt.
- Der PS1-Shader aus dem Konzept ist damit offen: Der Raum ist jetzt fein gebaut und weich beleuchtet.
- Die Fundstücke entstehen weiter im Code (`Models.cs`), jetzt mit gebrochenen Kanten.

## Eigenes Aussehen (24.12.2026)

- Anlass: Sebastian fand Büro und Oberfläche zu sehr nach KI-Spiel und wollte Vorbilder. Beobachtungen und Folgen stehen in
  `docs/vorbilder-oberflaeche.md`.
- Jede Ansicht ist ein Ding aus Papier (`PaperArt`), jeder Knopf wird gezeichnet (`PaperButton`): Wortstreifen, Kästchen, Stempel,
  Reiter, Lesebändchen. Keine Karten mit runden Ecken, keine Symbolleiste.
- Notizbuch: links die Sätze, rechts alle Wörter. Ein Wort kommt in die angeklickte Lücke, sonst in die erste leere.
- Telefon, Kartei, Notizbuch und Wanduhr lassen sich auch direkt im Büro anklicken.
- Das Büro und die Fundstücke laufen durch einen Druck-Shader (`druck.gdshaderinc`): wenige Helligkeitsstufen, Rasterpunkte,
  Umrisslinien. Das ist ein Vorschlag an Stelle des PS1-Looks, Sebastian hat ihn noch nicht bestätigt. Er lässt sich in
  `Office._Ready` und `InspectPage.CloseUp` abschalten.
- Schriften: IBM Plex Mono für Getipptes, DejaVu Serif für Gedrucktes. Eine Handschrift für das Notizbuch fehlt noch.
- Die Fundstücke kommen aus Blender. Auf ihren Papieren stehen nie Namen oder Uhrzeiten, weil sich diese mit dem Tag ändern.

## Ton und abschaltbarer Plakat-Look (24.12.2026)

- Die Geräusche kommen aus Stable Audio 3 Small SFX und laufen lokal ohne Kosten. Sebastian hat am 24.12.2026 auf das Werkzeug hingewiesen,
  die zuvor berechneten Töne sind ersetzt. `tools/ton/geraeusche_schneiden.py` wählt, schneidet und gleicht die Lautheit an.
  Beschreibungen und je vier Fassungen: `assets/sonntag/generiert/geraeusche-2026-12-24`. Ausgewählt nach Wellenform und Spektrum, nicht nach Gehör.
- Was draußen geschieht, kommt aus der Richtung, in der der Ort auf dem Stadtplan liegt. Die Kapelle wird ab 15:30 Uhr lauter und
  verrät so die Route des Umzugs. Sie wartet, solange die Uhr steht, und bricht ab, wenn die Brücke oder der Stand bricht.
- Die Kirchenuhr schlägt die volle Stundenzahl, beim Vorspulen nur einmal. Bus und Ticken hört man nur bei normaler Zeit.
- Der Zug um 16:20 Uhr ist jeden Sonntag zu hören, lange bevor der Spieler weiß, dass er ihn nehmen kann.
- Der Plakat-Look lässt sich im Menü abschalten, bis Sebastian ihn beurteilt hat. Er ist vorläufig an.

## Windows-Fassung und Tempo (24.12.2026)

- `game/export_presets.cfg` baut Windows und Linux nach `build/` (nicht im Repo). Aufruf: Godot mit
  `--headless --path game --export-release Windows ../build/windows/Sonntag.exe`. Die Fassung ist rund 205 MB groß.
- Die fertige Fassung stürzte beim Beenden ab, sobald ein Fundstück zu sehen gewesen war. `Models.Free` beim Beenden behebt das.
- Weiche Schatten kommen nur noch aus `ShadowBlur`, SSIL ist aus. Der Grafikchip im Prozessor des Spiele-PCs schafft bei
  1280 x 800 damit 33 statt 14 Bilder je Sekunde, das Bild sieht gleich aus. Auf einem Steam Deck ist nichts gemessen.

## Musik (24.12.2026)

- Zehn Stücke aus ACE-Step, auf dem Spiele-PC erzeugt, kostenlos. Je zwei für Quintett, Quartett, Trio, Duo und Klavier allein.
  Alle zwei Sonntage spielt ein Instrument weniger, wie im Konzept.
- Jedes Stück läuft einmal, danach ist Ruhe. Ab 15:30 Uhr schweigt die Musik, damit Kapelle, Bruch und rote Mütze ohne sie auskommen.
- Eigener Regler im Menü. Rohlinge mit Prompt und Seed liegen in `assets/sonntag/generiert/musik-2026-12-24`, Einträge im KI-Protokoll.
- Die Stücke sind ein Entwurf: Claude kann sie nicht hören, Sebastian muss sie noch beurteilen.

## Telefonate (24.12.2026)

- Sebastian hat Fish Audio für die Telefonate vorgeschlagen. Damit ist E-05 aus dem Konzept („kurze Laute“) überholt.
- Jede erreichbare Person hat eine Begrüßung und je Anliegen eine Antwort (`telefon.<person>.<zeile>` in `texts.csv`). Die Antwort
  darf nie verraten, ob der Anruf etwas ändert. Der Untertitel erscheint mit der Stimme.
- `tools/ton/telefonstimmen.py` erzeugt die Aufnahmen nach `game/voice/<sprache>`. Das frühere Gemurmel ist weg, der Klick-Test verlangt jede Aufnahme.
  Erzeugt am 24.12.2026 mit drama-3 für 0,26 $, Sebastians Freigabe galt bis 1 $. Rohdateien: `assets/sonntag/quelle/telefon`.
- Nach einer Textänderung die WAV löschen und das Skript neu laufen lassen. Verständlichkeit hat noch niemand abgehört.
- Nur Stimmen von „Fish Official“. Vor dem Verkauf klären, ob die Bedingungen von Fish ein verkauftes Spiel abdecken.

## Fundsachen, Merkzettel und Hinweise (24.12.2026)

Sebastian wollte mehr Umfang und hat drei Punkte freigegeben.

- **Flecken:** Was die Lupe beschreibt, ist jetzt am Fundstück zu sehen (Nässe, Algen, Farbe, Mehl, Fett, Kaffeering, Konfetti,
  Sägespäne, Haare, Kolophonium). `Stains.cs` leitet sie aus den Spuren ab, `spuren.gdshader` zeichnet sie als zweite Schicht.
  Ändert ein Anruf die Spuren, ändert sich auch das Aussehen. Neue Rückstände brauchen dort einen Eintrag.
- **Harmlose Fundsachen:** Sieben Dinge in `game/data/strays.json` gehören niemandem aus der Kartei. Sie geben keine Karten und keine
  Begriffe und werden am selben Tag abgeholt. Die Simulation kennt sie nicht, deshalb ändern sie weder Fairness noch Lösungen.
  Mundharmonika und Schlüsselbund kommen nur in Akt 1, weil der Tisch später am Nachmittag voll ist. Ein Test zählt die Plätze.
  Wer ein Ding schon untersucht hat, wird beim Vorspulen nicht mehr davon aufgehalten.
- **Merkzettel:** An den ersten zwei Sonntagen hängt unter der Uhrzeit ein Zettel, der den nächsten Schritt nennt. Er folgt dem
  Spielstand und braucht keinen eigenen.
- **Hinweise:** Nach zwei Sonntagen ohne bestätigten Satz steht eine Randnotiz im Notizbuch, jeder weitere Sonntag macht sie deutlicher:
  was fehlt, wo es liegt, wie es geht (`core/Loop/Hints.cs`). Ein Test folgt nur den Hinweisen und erreicht damit das wahre Ende.
- Merkzettel und Hinweise lassen sich im Menü gemeinsam ausschalten. Die Geduld von zwei Sonntagen ist ein Startwert,
  den der Test mit Fremden prüfen soll.

## Leistung auf schwachen Rechnern (29.12.2026)

- Messung, Versuche und Vergleichsbilder stehen in `docs/grafik/leistung.md`, die Bildbewertung in `docs/grafik/bildbewertung.md`.
- Sebastian hat entschieden: Die Sonne wirft für alle keinen Schatten mehr. Vorgerechnete Verdeckung, Kantenglättung 2× und das Zimmer mit
  75 % der Auflösung stehen hinter der Einstellung „Sparsame Grafik“. Die anderen sieben Versuche sind gelöscht.
- Die Einstellung ist ohne eigene Wahl an, wenn die Grafik im Prozessor steckt. Wer sie umschaltet, behält seine Wahl.
- Hinter Ansichten mit stehender Uhr zeigt `StillRoom` ein Bild des Zimmers. Was das Zimmer verändert, muss über `Office.Redraw` laufen,
  sonst bleibt dort das alte Bild stehen.
