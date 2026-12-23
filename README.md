# Sonntag

Deduktionsspiel in einer Zeitschleife: Ein Fundbeamter erlebt denselben Sonntag immer wieder und liest aus Fundstücken, wie die Katastrophe des Tages entsteht.

Akt 1 und 2 mit zusammen acht Fällen sind spielbar, von Akt 3 bisher der Marktplatz, in Godot als Graubox und als Textspiel. Stand 23.12.2026.

Spielen unter Windows: `powershell -ExecutionPolicy Bypass -File tools/spielen.ps1` (Textspiel: `tools/textspiel.ps1`)

```
dotnet run --project tools/Simulation      # Textspiel, mit „-- --entwickler“ ist das Protokoll offen
dotnet test tests/Sonntag.Core.Tests       # Tests, ohne Godot
```

Gebraucht wird das .NET 10 SDK, für das Godot-Projekt unter `game/` dazu Godot 4.7.2 .NET.

- [Entwicklungskonzept](docs/konzept.md): Regeln, Startwerte, Technik und Phasen
- [Entscheidungen](docs/entscheidungen.md) und Berichte zu [Phase 0](docs/berichte/phase-0.md), [Akt 1](docs/berichte/akt-1.md) und [Akt 2](docs/berichte/akt-2.md)
- [Werkzeuge](tools/README.md)
- [Konzept zur externen Prüfung](docs/vergleich/konzept-pruefung.md)
- Vergleich mit den anderen Kandidaten: [Drei Spielkonzepte](docs/vergleich/drei-spielkonzepte.md), [Zwei Kurzkonzepte](docs/vergleich/zwei-kurzkonzepte.md)
