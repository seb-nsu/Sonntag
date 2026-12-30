# Texte für die Steam-Seite

Entwurf vom 24.12.2026. Titel und Preis entscheidet Sebastian, „Sonntag“ ist noch der Arbeitstitel (E-01 im Konzept).

## Kurzbeschreibung (höchstens 300 Zeichen)

**Deutsch**

> Du arbeitest im Fundbüro am Bahnhof. Auf deinem Tisch landet, was die Stadt heute verliert. Um vier Uhr bricht die Brücke, und derselbe Sonntag beginnt von vorn. Lies die Spuren an den Dingen, finde heraus, wie der Tag zusammenhängt, und greif zum Telefon.

**Englisch**

> You work at the lost property office by the station. Whatever the town loses today lands on your table. At four o’clock the bridge breaks and the same Sunday starts over. Read the traces on each object, work out how the day fits together, and pick up the phone.

## Beschreibung

**Deutsch**

Kurz nach acht liegt eine nasse Armbanduhr auf deinem Tisch. Sie ist um 08:14 Uhr stehen geblieben. Algen kleben daran und ein paar Hundehaare. Der Besitzer hat gleich einen Arzttermin, und du weißt schon, dass er ihn verpassen wird. Du hast diesen Sonntag schließlich schon einmal erlebt.

*Sonntag* ist ein Detektivspiel an einem einzigen Schreibtisch. Du gehst nie hinaus. Alles, was du über die Stadt erfährst, verraten dir die Dinge, die ihre Bewohner verlieren.

**So läuft ein Sonntag ab**

- Sieh dir die Fundstücke unter der Lupe an. Stempel, Flecken und Namen zeigen dir, wem etwas gehört und was passiert ist.
- Ruf Menschen an. Du kannst warnen, erinnern, aufhalten oder zwei Leute zusammenbringen. Du erreichst nur, wer schon einmal etwas verloren hat, und du hast nur wenige Anrufe am Tag.
- Sieh zu, was sich ändert. Wer rechtzeitig am Bus ist, fehlt vielleicht woanders. Manche Anrufe machen es schlimmer.
- Setz die Begriffe im Notizbuch in die Sätze ein. Stimmt alles, kommt der Stempel darauf.
- Um vier Uhr bricht die Brücke. Danach ist es wieder sieben Uhr früh.

**Was drinsteckt**

- achtzehn Fälle, die alle am selben Tag spielen und ineinandergreifen
- Sonderschichten nach dem Ende, etwa mit nur einem Anruf für den ganzen Tag
- eine Stadt mit zehn Menschen, einem Hund und einem Fahrplan
- mehrere Enden, auch für halbe Rettungen
- Hinweise, die du abschalten kannst, drei Schriftgrößen, frei belegbare Tasten und Gamepad
- Deutsch und Englisch, mit gesprochenen Telefonaten in beiden Sprachen, dazu Spanisch mit englischen Stimmen und spanischem Text

**Englisch**

Shortly after eight, a wet wristwatch turns up on your table. It stopped at 8:14. There are algae on it, and a few dog hairs. Its owner has a doctor’s appointment soon, and you already know he will miss it. You have been through this Sunday before.

*Sonntag* is a detective game set at a single desk. You never go outside. All you learn about the town comes from the things its people lose.

**How a Sunday goes**

- Look at each find under the magnifier. Stamps, stains and names show you whose it is and what happened.
- Call people. You can warn them, remind them, hold them up or put two of them in touch. You can only reach someone who has lost something before, and you only get a few calls a day.
- Watch what changes. Someone who catches the bus may be missing somewhere else. Some calls make things worse.
- Fill the gaps in your notebook. If everything fits, the page gets its stamp.
- At four o’clock the bridge breaks. After that it is seven in the morning again.

**What is in it**

- eighteen cases that all take place on the same day and affect each other
- extra shifts after the ending, such as a whole day with a single call
- a town with ten people, one dog and a timetable
- several endings, including ones where you only save part of it
- hints you can turn off, three text sizes, remappable keys and controller support
- English and German, with voiced phone calls in both languages, plus Spanish text with English voices

## Schlagwörter

Mystery, Detective, Time Loop, Puzzle, Narrative, dazu Singleplayer und Story Rich.

## Angaben zu KI

Steam fragt danach, welche Inhalte im Spiel mit KI entstanden sind. Der Entwurf nennt alles, was im Projekt steht. Was genau dort stehen soll, entscheidet Sebastian.

> **Deutsch:** Telefonstimmen, Geräusche und Musik wurden mit KI-Werkzeugen erzeugt (Fish Audio, Stable Audio, ACE-Step). Programm, Texte, 3D-Modelle und das Titelbild entstanden mit Hilfe eines KI-Assistenten (Claude). Während des Spielens erzeugt das Spiel nichts mit KI.

> **Englisch:** Phone voices, sound effects and music were generated with AI tools (Fish Audio, Stable Audio, ACE-Step). The code, texts, 3D models and key art were made with the help of an AI assistant (Claude). The game does not generate anything with AI while you play.

## Bilder und Video

Die Grafiken liegen in [`grafiken/`](grafiken/) in den Maßen, die Steam verlangt. Neu bauen:

1. Kulisse: `blender -b --factory-startup -P tools/steam/titelbild.py`
2. Motive: `Godot --path game -- --titelbild "--bilder=<ordner>"`
3. Schriftzug und Maße: `py -3 tools/steam/kapseln.py <ordner> docs/steam/grafiken`
4. Bildschirmfotos: Klick-Test mit `--resolution 1920x1080` und `-- --klick-test --englisch "--bilder=<ordner>"`
5. Video: `tools/steam/film.sh <Godot-Programm> <ordner>/schlussbild.png <ziel.mp4>`, für Englisch `--englisch` anhängen

Fotos und Video sind groß und liegen deshalb in `E:\Claude\Spiele-Basis\assets\sonntag\steam\`.
