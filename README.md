# ♟️ Your Move, Stranger

> In einem Schachturnier verteidigst du deinen König gegen die Figuren von vier immer stärkeren Gegnern, und jede deiner Figuren greift nur die Felder an, auf die sie auch ziehen dürfte.

Tower-Defense-Spiel mit Schach-Theme - *Arbeitstitel*

---

## Spielidee

Du läufst als Pixel-Figur durch einen kleinen **Turniersaal** mit vier Schachtischen. An jedem Tisch sitzt ein Gegner, vom Anfänger bis zum Weltmeister. Jeder Tisch ist ein Level.

Im Match stehst du an einem **3D-Schachbrett (8 × 16)**. Dein **König ist der Tower**, den du verteidigst. Gegnerische Figuren kommen in Wellen, ziehen **nach echten Schachregeln** auf deinen König zu, und zum Schluss wartet ein **Boss**.

| | |
|---|---|
| **Ziel** | König überlebt alle Wellen (3 „Schach“-Leben, dann Matt) |
| **Ressource** | Material (Schach-Materialwert × 10) |
| **Level** | 4 Tische, jeweils Wellen + Bossfight |

## Signature Features

1. **Reichweite = Zugmuster:** Jede Figur greift genau die Felder an, auf die sie im Schach ziehen dürfte. Der Turm schießt gerade Linien, der Läufer diagonal, der Springer stampft auf seine L-Felder.
2. **Gegner ziehen nach Schachregeln:** Gegner bewegen sich im Takt Feld für Feld. Springer springen über Blocker, Läufer bleiben auf ihrer Farbe, und wer auf deinem Feld landet, schlägt deine Figur.
3. **Eigener Zug** *(geplant)*: Alle paar Sekunden darfst du eine Figur selbst ziehen und Gegner direkt schlagen.

## Figuren

| Figur | Rolle | Kosten |
|---|---|---|
| ♙ Bauer | Basis-Schaden, diagonal nach vorne | 10 |
| ♘ Springer | Stampft alle L-Felder (Fläche) | 30 |
| ♗ Läufer | Bomben entlang der Diagonalen | 30 |
| ♖ Turm | Sniper über die ganze Linie | 50 |
| ♕ Dame | Spawnt Bauern-Soldaten | 90 |
| ♔ König | Die Basis, die du verteidigst | – |

## Technik

| | |
|---|---|
| Engine | Unity **6000.3.24f1** (Unity 6.3 LTS) |
| Rendering | URP 17.3 · Match in 3D, Hub mit URP 2D Renderer |
| Input | Input System 1.20 |
| Gegnerbewegung | Grid + Takt, Pfadsuche per Breitensuche (BFS) pro Figurtyp |
| Architektur | ScriptableObjects für Daten, Events zur Entkopplung, `IDamageable`, Object Pooling |

## Projektstruktur

```
My project/
├── Assets/
│   ├── _Project/
│   │   ├── Editor/        ChessPrefabBuilder (erzeugt Prefabs per Menü)
│   │   ├── Materials/     Figuren- und Brettmaterialien
│   │   └── Prefabs/       Pieces (White_/Black_), Board (ChessBoard)
│   ├── Models/            Schachfiguren als .fbx
│   ├── Scenes/            Menu, Hub, Match
│   └── Settings/          URP-Einstellungen
└── MayaModels/            Maya-Arbeitsdateien (.mb), nicht in Unity importiert
```

## Loslegen

1. Projekt im **Unity Hub** mit Version **6000.3.24f1** öffnen.
2. Menü **Your Move, Stranger → Build Chess Prefabs** ausführen. Das erzeugt Figuren-Prefabs, Brett und Materialien.
3. Szene `Assets/Scenes/Match` öffnen und das `ChessBoard`-Prefab hineinziehen.

## Fertiges Spiel testen (macOS)

`./play.sh` baut das Spiel und startet es. Unity darf dabei offen sein, im Build landet nur, was gespeichert ist. Spielstand und Einstellungen liegen in `Builds/Progress`. Löschen von `Builds` entfernt alles.

`./play.sh demo` baut eine Version zum Vorführen und Testen: Alle Türen sind offen, gespeichert wird nichts. Die Taste H zeigt im Spiel diese Kürzel an:

| Taste | Wirkung |
|---|---|
| 1 bis 4 | Zum Raum dieses Gegners |
| N | Nächste Welle |
| M | 100 Material |
| V | Match gewinnen |
| L | Match verlieren |

Beide starten mit `--hud` zusätzlich Apples Leistungsanzeige, zum Beispiel `./play.sh demo --hud full`:

| Stufe | Zeigt |
|---|---|
| `fps` | Nur die Bilder pro Sekunde |
| `normal` | Dazu Auflösung, Speicher und Zeit pro Bild. Gilt auch ohne Angabe |
| `full` | Alles, was Apple messen kann. Das kostet selbst etwas Leistung |

`./play.sh shaders` lässt das Spiel etwa fünf Minuten lang von allein durch alle Räume und Matches laufen und schreibt in `Assets/_Project/Resources/Shaders` auf, welche Shader es braucht. Das fertige Spiel bereitet sie dann beim Start vor, statt mitten im Spiel zu stocken. Nötig ist das nach neuen Shadern, Materialien oder Effekten. Die Aufnahme gilt nur für macOS, Windows braucht eine eigene.

## Assets und Lizenzen

Alle Modelle, Texturen und Bilder sind **selbst erstellt**. Die Musik fehlt noch.

Fremde Ressourcen, alle auch in einem verkauften Spiel erlaubt:

| Was | Von | Lizenz | Nachweis |
| --- | --- | --- | --- |
| Schrift *Pirata One* (Überschriften, Zahlen) | Rodrigo Fuenzalida, Nicolas Massi | SIL Open Font License 1.1 | `Assets/_Project/UI/Fonts/OFL-PirataOne.txt` |
| Schrift *IM Fell DW Pica* (Texte) | Igino Marini | SIL Open Font License 1.1 | `Assets/_Project/UI/Fonts/OFL-IMFell.txt` |
| 56 Aufnahmen, aus denen alle Geräusche geschnitten sind | Autoren auf Freesound, über den Datensatz FSD50K | Aufnahmen CC0 1.0, Datensatz CC BY 4.0 | `AudioSources/CREDITS.md` |

Im Abspann des Spiels müssen FSD50K und sollten die beiden Schriften genannt werden. Einen Abspann gibt es noch nicht.

Details stehen im Game-Design-Dokument. KI (Claude) wurde für Analyse, Design-Dokument und Code-Vorlagen genutzt; was wir übernommen und geändert haben, steht im Entscheidungslog.
