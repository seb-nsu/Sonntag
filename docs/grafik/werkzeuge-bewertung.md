# Werkzeuge der Spiele-Basis: was Sonntag übernimmt

Stand: 30.12.2026, geprüft am Code von Sonntag. Aufwand: klein = unter einer Stunde, mittel = ein halber Tag, groß = mehr.
Zahlen und Bilder zu den Grafikversuchen stehen in [leistung.md](leistung.md).

## Messen und prüfen

| Werkzeug | Urteil | Grund | Aufwand |
| --- | --- | --- | --- |
| `Leistungsmessung.cs` und `leistung.py` | **übernommen** | `--tempo` maß nur Bilder je Sekunde. Jetzt gibt es die Zeit der Grafikkarte, je Effekt und mit sparsamer Grafik. Seit 30.12. in der neuen Fassung: Jeder Effekt wird mit den Durchgängen davor und danach verglichen. `--tempo` bleibt für den schnellen Blick | klein |
| `Spieltest.cs` und `spieltests.py` | **übernommen** | Grundlage der Messung. Der Klick-Test bleibt, wie er ist, er kann mehr als der Baustein | klein |
| `TextFit.cs` | **übernommen** | 1970 Texte auf allen Seiten, deutsch und englisch, nichts abgeschnitten. Knöpfe mit eigenem Zeichencode prüft er nur nach ihrer Größe, nicht nach dem gemalten Bild | klein |
| Startwerte für 3D (Art-Bible, Abschnitt 8) | **übernommen** | als Empfehlung in [leistung.md](leistung.md) | klein |
| Bildbewertung (Art-Bible, Abschnitt 10) | **übernommen** | [bildbewertung.md](bildbewertung.md) mit drei Szenen | klein |
| `bildschirm_vergleich.gd` | **neu geschrieben** | als `tools/pruefen/bildvergleich.py`. Das Original erwartet eine Szene je Bild, Sonntag stellt alles im Code her. Referenzen bleiben auf dem eigenen Rechner, weil Grafiktreiber verschieden runden | klein |
| `referenzen.yml` | passt nicht | im Repo liegen keine Referenzbilder, siehe oben | |
| `pruefpaket.py` | **übernommen** | Plan in `docs/pruefpaket/paket.yaml`. Das Paket verrät alle Lösungen, es ist nur für KI-Modelle | klein |
| `mutanten.py` | **übernommen** | 16 absichtliche Fehler im Kern. Am Anfang blieben zwei in allen Tests unbemerkt, einer im dafür gedachten. Drei neue Tests schließen das. Zeitgrenze je Test von 60 auf 600 Sekunden angehoben | klein |
| `telemetrie_auswertung.py`, `telemetrie.gd` | passt nicht | Sonntag hat mit `--mitschrift` ein eigenes Protokoll mit anderem Aufbau (`Diary.cs`) | |

## Bausteine

| Werkzeug | Urteil | Grund | Aufwand |
| --- | --- | --- | --- |
| GDScript: Einstellungen, Barrierefreiheit, Spielstand, Errungenschaften, Klang | passt nicht | alles in C# vorhanden (`Settings.cs`, `SaveGame.cs`, `Achievements.cs`, `Sounds.cs`) | |
| `gamepad_zeiger.gd` | später | als Vorbild für das Steam Deck, sobald ein echtes Gerät zum Prüfen da ist. GDScript, müsste neu geschrieben werden | mittel |
| `core/Clips`, `godot/src/Clips` (Replay, Fotomodus) | passt nicht | ein ruhiges Ermittlungsspiel hat keine Momente für die Replay-Taste, und Clips verraten Lösungen | |
| `Net`, `Voice`, `Streaming`, `Safety`, `Diagnostics` | passt nicht | Einzelspieler ohne Netz | |
| PS1-Look (`World`, Shader) | passt nicht | beißt sich mit dem Druck-Look | |
| Shader beschlagene Scheibe | später | eine Idee für das Fenster an Regentagen, heute gibt es kein Wetter | mittel |
| Shader Kaustik, Shader Regenringe | passt nicht | kein Wasser im Bild | |

## Grafik: die Vorbewertung am Code geprüft

| Technik | Urteil | Was der Code sagt |
| --- | --- | --- |
| Gebackene AO statt SSAO | ausprobiert, Schalter `ao` | Das Büro ist fest und kommt als eine Datei aus Blender. Haken: Die Fundstücke bewegen sich und verlieren ihre Verdeckung am Tisch |
| Roughness Map für Messing und Lack | ausprobiert, Schalter `rauheit` | Beide Stoffe haben eine feste Rauheit. Sie liegen auch auf Fundstücken und ändern sich dort mit |
| Ein Licht mit Schatten weniger | ausprobiert, Schalter `ohne-schatten-…` | Es sind drei: Sonne, Fensterlicht, Tischlampe |
| Durchlicht | ausprobiert, Schalter `durchlicht` | Vorhang, Pflanze und Papier. Der Mantel lässt nichts durch |
| ReflectionProbe | ausprobiert, Schalter `spiegelung` | Heute spiegelt sich nur ein Farbverlauf. Eine Aufnahme beim Start reicht, das Büro bewegt sich nicht |
| Sonne mit einer Schattenstufe | dazu genommen, Schalter `sonne-einfach` | Godot zeichnet den Schatten der Sonne ab Werk in vier Entfernungen. Das Zimmer ist dafür zu klein |
| MSAA 2× und kleinere Auflösung des Zimmers | dazu genommen, Schalter `msaa2`, `aufloesung-75` | MSAA ist der größte Posten auf der schwachen Karte |
| Lichtgröße für weiche Schatten | passt nicht | Am 24.12. aus dem Spiel genommen, weil sie auf der Grafik im Prozessor den größten Teil der Bildrate kostete. `ShadowBlur` macht dasselbe Bild |
| Volumetrischer Nebel | passt nicht | hohe Kosten in Forward+, und das Raster würde feinen Dunst in Punkte zerlegen. Der Lichtfleck vom Fenster ist schon da |
| SSR | passt nicht | keine glatte Fläche im Bild, die groß genug wäre. Für Messing und Lack reicht die ReflectionProbe |
| Kaustik, Regenringe | passt nicht | kein Wasser im Bild |

Die Vorbewertung stimmt in der Richtung, aber nicht jeder Vorschlag lohnt sich: Roughness Map und Durchlicht sieht man unter dem
Raster nicht. MSAA ist teurer als SSAO oder Schatten und stand nicht auf der Liste. Die eine Schattenstufe bringt nichts Messbares.
