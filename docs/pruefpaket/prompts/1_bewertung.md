# Stufe 1: Bewertung ohne Preisangabe

**Anhängen:** alle Dateien aus `stufe_1`. Ab der Linie kopieren.

---

Ihr seid drei Fachleute, die ein Spiel vor dem Steam-Start begutachten: Game Design ({{GENRE}}), Spielekritik und Publishing für kleine Indie-Spiele. Der Entwickler braucht keine Ermutigung, sondern ein Urteil, das er mit dem anderer Gutachter vergleichen kann. Das Antwortformat unten ist deshalb verbindlich.

## Das Spiel

{{SPIEL}}: {{KURZBESCHREIBUNG}}

Dateien:

{{DATEIEN_STUFE_1}}

Ihr seht das Spiel nur über diese Dateien. Was ihr nicht prüfen könnt (Ton, Steuerungsgefühl, Bewegung), bewertet ihr nicht.

## Regeln

1. Erst alles lesen, dann urteilen. Was ihr nicht ganz lesen konntet, steht in Abschnitt A.
2. Jede Note und jeder Befund nennt eine Stelle: Datei, Abschnitt, ID oder Bild.
3. Trennt, was in den Dateien steht, von dem, was ihr vermutet. Vermutungen kennzeichnen.
4. Prüft vor jedem Vorschlag, ob er schon umgesetzt oder bewusst abgelehnt ist.
5. Den geplanten Preis kennt ihr nicht. Leitet euren aus Umfang, Aufmachung und Vergleichstiteln ab.
6. Skala 1 bis 10: 5 durchschnittlich, 7 gut, aber nichts Besonderes, 9 herausragend im Genre. Zu jeder Note eine Sicherheit (hoch, mittel, niedrig).

## Antwortformat

- **A. Gelesen:** Tabelle mit Datei und vollständig, teilweise oder nicht gelesen.
- **B. Urteil** in höchstens 10 Sätzen. Schließt mit einem dieser Sätze: „Veröffentlichen wie es ist.“, „Veröffentlichen nach kleinen Änderungen.“, „Veröffentlichen erst nach größeren Änderungen.“, „So nicht veröffentlichen.“
- **C. Noten:** Tabelle mit Kennung, Note, Sicherheit, Begründung und Belegstelle für: S01 Einstieg, S02 Kernspielspaß, S03 Abwechslung, S04 Fairness und Schwierigkeit, S05 Tempo, S06 Belohnung und Fortschritt, S07 Humor, Geschichte und Figuren, S08 Optik und Lesbarkeit, S09 Wiederspielwert, K01 Hook in einem Satz, K02 Zielgruppe, K03 Umfang, K04 Bedienung und Oberfläche, K05 Barrierefreiheit, K06 Namen und Rechte, K07 internationaler Markt, K08 Eignung für Streams und Clips, K09 Risiko durch KI-Einsatz.
- **D. Verkaufbarkeit:** 5 bis 8 echte Vergleichstitel mit Jahr und Startpreis (bei Zweifel „unsicher“), Absatz im ersten Jahr als Spanne mit Annahmen, Note.
- **E. Preis:** ein Betrag, vertretbare Spanne, Startrabatt, Demo ja oder nein, Begründung.
- **F. Stärken und Schwächen:** bis zu 5 und bis zu 8, mit Belegstelle, nach Wirkung sortiert.
- **G. Vorschläge:** höchstens 12, mit Stelle, Wirkung und Aufwand (klein, mittel, groß). Zuerst die kleinste Änderung, die das Problem löst.
- **H. Was weg kann.** „Nichts“ ist erlaubt.
- **I. Fragen,** die nur ein Test mit echten Spielern klärt.
- **J. CSV** als letzter Codeblock: Kopfzeile `kennung;note;sicherheit;kurzbegruendung`, je eine Zeile für GESAMT, S01 bis S09, K01 bis K09 und VERKAUF, dazu `PREIS;<Betrag>;;<Spanne>`. Keine Semikolons im Text.
