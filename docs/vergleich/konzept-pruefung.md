# Sonntag – Spielkonzept (Zeitschleife)

Stand: 18.12.2026. Ausgearbeitet mit Claude, geprüft von Fable 5.2 und einem OpenAI-Modell (Prüfung 1). Die gepflegte Fassung liegt als Claude-Doc: https://claude.ai/artifact/ViKg8ZA3kZQB4woWWmnHh4. Alle Noten sind Schätzungen ohne Prototyp.

## Sonntag als Zeitschleife (Arbeitstitel, Name muss neu)

Sonntag ist ein Deduktionsspiel für einen Spieler: Ein Fundbeamter erlebt denselben Sonntag immer wieder und liest aus Fundstücken, wie die Katastrophe des Tages entsteht. Geschätzter Gesamtwert 8,0 von 10, die höchste Decke der drei Konzepte, aber das meiste Schreiben.

### Pitch und Hook

- **Ein Satz:** „Auf deinem Tisch liegt, was die Stadt heute verliert. Um 16 Uhr bricht die Brücke. Morgen ist wieder heute.“
- **Kernmoment:** Ein Fundstück verschwindet nach deinem Anruf, und an seiner Stelle liegt ein neues, das du nicht erwartet hast.
- **Abgrenzung:** Vergleichbare Spiele lassen den Spieler selbst durch den Tag laufen. Hier sitzt du fest im Fundbüro, und die Stadt ist nur in Dingen sichtbar. Das spart Animation und macht die Deduktion zum ganzen Spiel.
- **Zielgruppe:** Spieler von Golden Idol, The Roottrees are Dead, Outer Wilds und The Forgotten City.

### Ablauf einer Schleife (15 bis 20 Minuten)

1. **Morgen, 7 Uhr:** Der Tisch ist leer. Was die Stadt heute verliert, taucht im Laufe des Tages auf, jeweils zur Uhrzeit des Verlusts.
2. **Lesen:** Jedes Fundstück trägt Spuren wie Uhrzeit, Haare, Algen, Gravur oder Fahrschein. Die Kartei der Bewohner ordnet sie zu.
3. **Anrufen:** Du erreichst nur Menschen, die heute etwas verloren haben, und kannst nur über das sprechen, was ihr Gegenstand verrät. Fünf Anrufe pro Schleife. Jeder Anruf braucht ein Indiz als Grund, etwa „Ihre Leine ist geflickt“, und hat Nebenfolgen.
4. **Sehen:** Der Tag wird ab dem Anruf neu berechnet. Fundstücke verschwinden, neue erscheinen.
5. **16 Uhr:** Die Brücke bricht oder hält, und der Tag endet mit einem von mehreren Enden. Danach setzt die Schleife zurück. Eine Zeitleiste erlaubt, bekannte Abschnitte zu überspringen und gespeicherte Anrufketten zu wiederholen.
6. **Notizbuch:** Das Wissen bleibt, die Anrufe nicht. Wer eine Kette verstanden hat, trägt sie im Notizbuch ein, in Lückensätzen wie bei Golden Idol. Ist der Eintrag richtig, wird er bestätigt.

### Warum die Zeitschleife das alte Problem löst

- Im alten Wochenkonzept war „Besitzer erinnern“ ein Generalschlüssel: Mit genug Anrufen löste man Fälle ohne Verstehen. Jetzt braucht jeder Anruf ein Indiz, und das Ziel verlangt eine Kombination.
- **Durchprobieren lohnt sich nicht (Rechnung):** Bei 180 möglichen Einzelanrufen gibt es 16.110 Paare und 955.860 Dreierkombinationen. Das zeigt nur, dass blindes Durchprobieren nicht trägt. Echte Spieler engen den Suchraum stark ein, ob die Rätsel verständlich sind, zeigt deshalb erst der Test mit Menschen.
- Das Notizbuch belohnt Verstehen statt Glück. Fortschritt ist, was man erklären kann.

### Inhalt

- **Schauplätze:** Bahnhof mit Fundbüro, Stadtpark mit Teich, Bäckerei, Café, Schule, Rathaus, Werkstatt, Wohnviertel. Im Release kommen ein Festplatz und die Brücke dazu.
- **Bewohner:** 8 bis 10 in der ersten Fassung, jeweils mit festen Gewohnheiten, etwa Heinrich Brandt (Uhrmacher, 8 Uhr durch den Park), Aylin Yilmaz mit Setter Bello, Greta Wolf (hilft immer, kommt deshalb zu spät) und Lena Hofer (Statikerin, gleiche Tasche wie der Musiker Jakob Stern).
- **Ketten:** 12 bis 18 handgebaute Kausalketten in der ersten Fassung, 30 bis 40 erst bei einem Ausbau. Einen Generator gibt es nicht. Die Simulation prüft sie nur, sie erzeugt sie nicht.
- **Die Katastrophe:** Die Fußgängerbrücke bricht beim Stadtfest. Sie hängt an drei Bedingungen: Das Gutachten kommt nicht an, weil die Taschen vertauscht werden. Der Festumzug führt über die Brücke, weil die Hauptstraße nach einer Panne gesperrt ist. Die Ersatzbolzen fehlen, weil Greta bei der Panne hilft. Statt einer einzigen Lösung gibt es mehrere gültige Ergebnisse (siehe Überarbeitung).
- **Einstieg:** Der Referenzfall „Die nasse Uhr“ (Bello springt in den Teich, Herr Brandt rettet ihn und verliert seine Uhr) dient als erste Lektion.
- **Struktur:** Drei Akte mit wachsender Stadt. Das Finale ist ein Tag, an dem alle Ketten zusammenlaufen.
- **Spielzeit:** 3 bis 4 Stunden in der ersten Fassung.

### Technik

- Deterministische Tagessimulation in Minutenschritten (7 bis 23 Uhr, 960 Schritte) als reines C#. Ein Ereignisprotokoll zeigt jede Ursache.
- Die Prüfregeln aus dem bisherigen Entwicklungskonzept bleiben: jede Kette fair, erschließbar, ohne versteckten Zufall.
- Ein automatischer Fairness-Test: Ein Bot ohne Vorwissen darf die Brücke nicht vor Schleife 4 retten.
- Kein Sprachmodell im Spiel und keine Server.

### Grafik und Ton

- Ein einziger Raum, das Fundbüro, und Gegenstände in Nahaufnahme. Das ist günstig und passt zu Blockbench und dem PS1-Look.
- Die Stadt bleibt hörbar statt sichtbar: Glocken, der Bus, die Blaskapelle des Umzugs, um 16 Uhr das Krachen.

### Umfang und Zeitplan (Schätzung)

| Phase | Inhalt | Dauer |
| --- | --- | --- |
| Textprototyp | 6 Bewohner, 3 Ketten, Anrufe, Notizbuch, ohne Grafik | 1 Woche |
| Prolog als Steam-Demo | Akt 1, kostenlos, Englisch | 6 bis 8 Wochen |
| Release | 3 Akte, 12 bis 18 Ketten, 3 bis 5 Enden, Deutsch und Englisch | 5 bis 8 Monate (Prüfer) |

### Markt

- **Hohe Decke:** Golden Idol liegt bei rund 10.000 Rezensionen, The Roottrees are Dead laut SteamDB bei 10.858. The Incident at Galley House erreichte über 600 Rezensionen in zwei Tagen bei 97 % positiv. Strange Antiquities verkaufte über 100.000 Stück.
- **Zeitschleifen:** The Forgotten City hat 13.737 Rezensionen bei 96 % positiv. Twelve Minutes hat 8.116 bei nur 73 % und zeigt, wie Zeitschleifen frustrieren können.
- **Niedrige Quote:** Puzzlespiele erreichten 2025 nur in 0,34 % der Fälle 1.000 Rezensionen. Für narrative Deduktion ist diese breite Kategorie aber nur begrenzt aussagekräftig.
- **Nächster Nachbar:** [Lost & Found](https://store.steampowered.com/app/4466940) ist angekündigt, ein Fundbüro-Spiel, in dem man Besitzer ermittelt. Titel und Kapsel müssen sich klar unterscheiden.
- **Preis:** 12 bis 15 €. **Vermarktung:** kostenloser Prolog als Steam-Demo. Ein Prolog im Browser wie bei Roottrees und Galley House geht mit Godot 4.7 und C# nicht direkt, nur über eine eigene Weboberfläche oder GDScript. Dazu englische Texte in erstklassiger Qualität.

### Bewertung

| Kriterium | Note | Begründung |
| --- | --- | --- |
| Spaß | 8,5 | Erkenntnis-Momente und sichtbare Folgen. 9 nur bei Rätselhandwerk auf Golden-Idol-Niveau. |
| Potenzial | 9 | Stärkste Prämisse, ein Genre mit Kritikerlob und Mundpropaganda |
| Markt | 7 | Treues Publikum, aber niedrige Quote und ein angekündigter Nachbar |
| Machbarkeit | 5 | Wenig Grafik, aber viel Text und viele Fairness-Tests |
| **Gesamt** | **8,0** |  |

### Risiken und Gegenmaßnahmen

| Risiko | Gegenmaßnahme |
| --- | --- |
| Frust wie bei Twelve Minutes: man weiß nicht, was man tun soll | Notizbuch mit Lückensätzen, Indizien als Pflicht für jeden Anruf, kleine Erfolge pro Schleife, Zeitleiste zum Überspringen |
| Textmenge in zwei Sprachen | Englisch zuerst, kurze Kartei-Texte statt Dialoge |
| Unfaire Ketten | Fairness-Bot, Prüfregeln, Testspieler pro Kette |
| Kein Publikum vor dem Release | Steam-Demo früh veröffentlichen und Wunschlisten sammeln |

### Erster Test und Abbruchkriterien

- **Test:** Textprototyp mit 6 Bewohnern und 3 Ketten, 5 Fremde.
- **Bestanden, wenn:** 3 von 5 freiwillig Schleife 4 starten, die Tester eigene Hypothesen aufstellen und begründen und niemand die Aufgabe vor Schleife 4 durch Raten löst.
- **Abbruch, wenn:** die Tester nach zwei Schleifen nicht wissen, was sie als Nächstes versuchen sollen, oder durch Durchprobieren gewinnen.

### Überarbeitung nach Prüfung 1

Der Prüfer nennt Sonntag das kreativ stärkste Konzept und den Satz „Um 16 Uhr bricht die Brücke. Morgen ist wieder heute.“ den stärksten Pitch beider Dokumente. Seine Einwände sind übernommen:

- **Warum nicht die Polizei rufen?** Das Fundbüro hat eine übernatürliche Eigenschaft: Die Verbindung läuft nur über verlorene Gegenstände. Diese Grenze wird selbst Teil des Rätsels. Eine direkte Warnung kann zusätzlich unerwartete Nebenfolgen haben.
- **Mehrere Enden statt eines konstruierten Rätsels:**

| Ergebnis | Bedeutung |
| --- | --- |
| Brücke stürzt ein, Menschen sterben | Katastrophe |
| Brücke stürzt ein, niemand ist darauf | Menschen gerettet |
| Brücke hält, das Fest fällt aus | technischer Erfolg |
| Brücke hält, das Fest findet statt | sehr gutes Ende |
| Dazu sind alle persönlichen Schicksale gelöst | vollständiges Ende |

- **Zeitleiste gegen Ermüdung:** Bekanntes überspringen, erfolgreiche Anrufketten speichern, zu bekannten Uhrzeiten springen, Veränderungen hervorheben, Tagesverläufe vergleichen. Das Notizbuch merkt sich widerlegte Hypothesen.
- **Gegenstände tragen Gefühl:** Beispiel: In Schleife 1 kommt eine rote Kindermütze. Nach einem Anruf kommt stattdessen ein gemaltes Bild. Später wird klar, dass das Kind mit der Mutter über die Brücke geht. In der letzten Schleife bleibt die Mütze aus, und aus der Ferne ist Kinderlachen zu hören.
- **Zweite Erzählebene:** Irgendwann taucht ein Gegenstand des Fundbeamten selbst auf, etwa sein Schlüssel, ein Foto von ihm auf der Brücke oder ein Fundzettel in seiner Handschrift. Das führt zur Ursache der Schleife.
- **Kleinere erste Fassung:** 8 bis 10 Bewohner, 12 bis 18 Ketten, 3 bis 4 Stunden, 3 bis 5 Enden.
- **Kein Browser-Prolog mit C#:** stattdessen eine Steam-Demo.

**Noten:** Der Prüfer gab 8,0 (Spaß 8, Potenzial 9,5, Markt 7, Machbarkeit 5,5) und rechnet mit 5 bis 8 Monaten bis zum Release. Bei einem überzeugenden Test würde er den Riesen zugunsten von Sonntag zurückstellen. **Meisterschaft:** Zusammenhänge erkennen, widersprüchliche Informationen auflösen.

### Offene Fragen

- Reichen fünf Anrufe pro Schleife, oder braucht es eine Leiter (drei am Anfang, mehr später)?
- Schaltet das Notizbuch neue Anrufe frei, oder nur Gewissheit?
- Welcher Titel? „Sonntag“ funktioniert auf Englisch nicht, und „Lost & Found“ ist belegt.

## Zweck und Bewertungsmaßstab

Drei Kandidaten für Sebastians viertes Spiel, so beschrieben, dass Externe sie unabhängig bewerten können. Alle Noten sind Schätzungen vor jedem Prototyp. Spaß lässt sich nur im Playtest beweisen, nicht auf dem Papier.

| Kriterium | Gewicht | Was gemessen wird |
| --- | --- | --- |
| Spaß | 40 % | Tragen die ersten 30 Minuten? Wie oft tritt der Kernmoment ein? Starten Spieler freiwillig neu? |
| Potenzial | 30 % | Decke bei gutem Handwerk: Tiefe, Wiederspielwert, Clips, Mundpropaganda |
| Markt | 20 % | Nachfrage im Genre, Dichte der Konkurrenz, Auffindbarkeit auf Steam, Preis |
| Machbarkeit | 10 % | Aufwand bis Demo und Release für einen Solo-Entwickler mit KI-Werkzeugen |

Skala jeweils 1 bis 10. Der Gesamtwert ist das gewichtete Mittel.

### Annahmen über den Entwickler

- Solo, Godot 4.7.2 .NET (C#), Claude Code und Codex. Bilder mit Gemini, Musik mit ACE-Step, 3D mit Blockbench und Blender, 2D mit Aseprite.
- Drei Spiele in je etwa fünf Wochen gebaut: ein Point-and-Click, ein Koop-Survivors-like und ein Online-Partyspiel. Keines ist bisher mit Fremden getestet.
- Günstig: Code, Systeme, Simulationen, Lobbys, PS1-Shader, Blockbench-Modelle.
- Teuer: Figurenanimation, viel geschriebener Text, Balancing, Playtests mit Fremden.
- Ziel ist ein Bezahlspiel auf Steam.

### Was geprüft ist und was nicht

- Geprüft: Marktrecherche vom 18.12.2026 über Seitenabrufe, ohne Steam-Schnittstelle. Ein Rechenmodell für Don’t Wake the Giant. Eine Kombinatorik-Rechnung für Sonntag.
- Nicht geprüft: kein Prototyp, kein Playtest, keine Wunschlistenzahlen der Konkurrenz.
- Gesamtmarkt: 2025 erschienen auf Steam rund 20.300 Spiele, 2,99 % davon erreichten 1.000 Rezensionen. Für 2026 werden fast 30.000 Neuerscheinungen gemeldet. Das Steam Next Fest im Februar 2027 fällt aus, Valve hat das auf seiner Partnerseite bestätigt. Das nächste Next Fest findet im Juni 2027 statt.

## Erkenntnisse aus Prüfung 1 für alle Konzepte

- **Die übrigen 90 % der Spielzeit:** Alle Konzepte haben starke Trailer-Momente. Jeder Test muss zusätzlich prüfen, ob die normale Tätigkeit dazwischen trägt: Rampen ausrichten, auf Wagen warten, Bekanntes erneut lesen, Bilder absuchen, Strecken zurücklaufen.
- **Validierung ist der Engpass:** Keines der drei bisherigen Spiele ist mit Fremden getestet. Ein Test eines bestehenden Spiels mit Fremden kommt deshalb vor jedem neuen Prototyp.
- **Meisterschaft:** Jedes Konzept muss beantworten, was ein Spieler nach fünf Stunden besser kann als nach fünf Minuten. Mehr Teile, Maschinen oder Orte allein schaffen keine Tiefe.
- **Mindestzahl der Spieler statt voller Lobbys:** Je mehr Menschen gleichzeitig nötig sind, desto höher ist die Hürde. Ein Koop für Freunde braucht keine öffentliche Spielersuche. Ein Spiel für 2 hat es also deutlich leichter als eines für 4 bis 6.
- **Freiwilliges Weiterspielen messen:** Nach dem ersten Durchlauf wird der Tester verabschiedet, darf aber weiterspielen. Was er dann tut, zählt mehr als ein höfliches Lob.
- **Kleine Testzahlen:** Quoten wie „Saboteur gewinnt 35–65 %“ sind bei fünf Partien Zufall. Bei echter 50-%-Chance fällt das Ergebnis in 37,5 % der Fälle aus dem Korridor. Frühe Tests prüfen das Spielgefühl, Quoten kommen später.
- **Gewichtung:** Der Prüfer schlägt Spaß 30 %, Potenzial 20 %, Markt 20 %, Machbarkeit 20 % und Testbarkeit 10 % vor, dazu technische Ausschlusskriterien. Dieses Dokument bleibt bei der vom Entwickler gewählten Gewichtung und nennt die Ausschlusskriterien je Konzept beim Abbruch.

### Korrigierte Annahmen

| Annahme | Ergebnis der Prüfung |
| --- | --- |
| 2025 rund 20.300 Steam-Spiele, 2,99 % mit 1.000 Rezensionen | bestätigt (20.282) |
| Incrementals erreichen 2,8 % | bestätigt (2,79 %), aber das ist nicht mehr als im Gesamtmarkt. Die Genrezahlen sind gefiltert und nur eingeschränkt vergleichbar. |
| Puzzlespiele erreichen 0,35 % | bestätigt (0,34 %), für narrative Deduktion aber nur begrenzt aussagekräftig |
| The Roottrees are Dead hat rund 10.000 Rezensionen | bestätigt, SteamDB zeigte 10.858 |
| Next Fest Februar 2027 entfällt | von Valve bestätigt |
| Pakete für vier Freunde | falsch: Steam erstellt keine neuen Pakete mit mehreren Kopien desselben Spiels |
| Kostenloser Browser-Prolog | falsch für C#: Godot 4.7 kann C#-Projekte nicht direkt für das Web exportieren |
| Freundes-Spiele verblassen nach 3 bis 9 Monaten | nur für den Spieleranteil einer Vergleichsgruppe belegt, keine allgemeine Lebensdauer |

## Quellen

Recherche am 18.12.2026 durch Seitenabrufe, ohne Steam-Schnittstelle. Zahlen aus Rezensionen sind Momentaufnahmen.

- [How To Market A Game: Was 2025 passiert ist](https://howtomarketagame.com/2026/01/27/what-the-hell-happened-in-2025/): Anzahl der Spiele 2025, Quote für 1.000 Rezensionen, Genre-Quoten
- [GamesRadar: Steam 2026](https://gamesradar.com/games/steam-in-2026-the-top-new-games-on-valves-store-are-a-shotgun-blast-of-dominant-trends-and-tropes-from-incrementals-to-roguelikes): Neuerscheinungen 2026
- [Shacknews: Next Fest Februar 2027 abgesagt](https://shacknews.com/article/151510/steam-next-fest-feb-2027-canceled)
- [PC Gamer: 54 Idle-Spiele in einer Woche](https://pcgamer.com/gaming-industry/steam-week-in-review-54-idle-games-released-on-steam-last-week-and-many-look-eerily-similar)
- [How To Market A Game: Bills Must Be Paid](https://howtomarketagame.com/2026/08/20/part-2-the-week-of-the-golden-age/)
- [Dwarf Eats Mountain auf Steam](https://store.steampowered.com/app/4078200) und [Vaporlens-Auswertung der Rezensionen](https://vaporlens.app/app/4078200/dwarf_eats_mountain.md)
- [Incredig auf Steam](https://store.steampowered.com/app/5504040)
- [SCRAP THE GIANT auf Steam](https://store.steampowered.com/app/5231510)
- [No Asteroids (Steam Page Analyzer)](https://www.steampageanalyzer.com/games/5527800) und [Keep on Mining! auf Steam](https://store.steampowered.com/app/3769130/Keep_on_Mining/)
- [Saboteur-Fabrikspiel auf Steam](https://store.steampowered.com/app/4553030) und [SaboTour auf Steam](https://store.steampowered.com/app/5071180/)
- [PC Gamer: The Incident at Galley House](https://www.pcgamer.com/games/puzzle/the-follow-up-to-one-of-last-years-best-detective-games-is-off-to-an-overwhelmingly-positive-start-on-steam-after-just-2-days/)
- [GameDiscoverCo: Strange Antiquities](https://newsletter.gamediscover.co/p/when-sequels-work-how-strange-antiquities)
- [Gamegeeker: Detektivspiele 2026](https://gamegeeker.com/editors-picks/best-detective-mystery-games-on-steam-2026?market=US) und [Wasdland: The Roottrees are Dead](https://www.wasdland.com/game/the-roottrees-are-dead-2754380/)
- [Nodal: The Forgotten City](https://nodal.gg/game/the-forgotten-city-874260) und [Nodal: Twelve Minutes](https://nodal.gg/game/twelve-minutes-1097200)
- [Lost & Found auf Steam](https://store.steampowered.com/app/4466940)
- [Steamworks: Pakete und Mehrfachkopien](https://partner.steamgames.com/doc/store/application/packages)
- [Steamworks: Next Fest Februar 2027](https://partner.steamgames.com/doc/marketing/upcoming_events/nextfest/feb_2027) und [Juni 2027](https://partner.steamgames.com/doc/marketing/upcoming_events/nextfest/june_2027)
- [Godot 4.7: Webexport](https://docs.godotengine.org/en/4.7/tutorials/export/exporting_for_web.html)
- [SteamDB: The Roottrees are Dead](https://steamdb.info/app/2754380/charts/)
- [The Wandering Village auf Steam](https://store.steampowered.com/app/1121640/The_Wandering_Village/)
