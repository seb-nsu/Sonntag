# Prüfpaket „{{SPIEL}}“

Stand {{DATUM}}, Commit {{STAND}}.

1. Je Modell einen neuen Chat ohne Gedächtnis und außerhalb von Projekten öffnen. Sonst kennt das Modell das Spiel schon und urteilt nicht unabhängig. Das stärkste Modell nehmen, Websuche an.
2. Alle Dateien aus `stufe_1` in einer Nachricht anhängen, dazu den Text aus `1_bewertung.md` ab der Linie. Einzelne Dateien hochladen, nicht das ZIP.
3. Warten, bis der CSV-Block am Ende da ist. Bricht die Antwort ab: „Weiter ab Abschnitt …“.
4. Erst dann im selben Chat `stufe_2` mit `2_plan_und_preis.md` schicken.
5. Jede Antwort als Datei sichern (`gemini.md`, `chatgpt.md`, `claude.md`) und Claude im Projekt geben. Claude legt die CSV-Blöcke nebeneinander und prüft jeden Fund am Spiel: stimmt, stimmt teilweise, stimmt nicht.

Stufe 1 ist blind: Das Modell kennt weder den geplanten Preis noch frühere Bewertungen. So kommt ein unabhängiges Urteil heraus statt einer Bestätigung.

Einzelne Prüfaufträge (Rätsel, Sprache, Grafik, Animation) gehen genauso: Rolle, Dateien, nummerierte Prüfpunkte, was Absicht ist, Fundtabelle. `1_bewertung.md` ist das Muster dafür.
