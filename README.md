# ♟️ Gambit Defense

> In einem Schachturnier verteidigst du deinen König gegen die Figuren von vier immer stärkeren Gegnern, und jede deiner Figuren greift nur die Felder an, auf die sie auch ziehen dürfte.

Tower-Defense-Spiel mit Schach-Theme · GAD-Projekt, HTL Spengergasse · *Arbeitstitel*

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
│   ├── Scenes/            Hub, Match
│   └── Settings/          URP-Einstellungen
└── MayaModels/            Maya-Arbeitsdateien (.mb), nicht in Unity importiert
```

## Loslegen

1. Projekt im **Unity Hub** mit Version **6000.3.24f1** öffnen.
2. Menü **Gambit Defense → Build Chess Prefabs** ausführen. Das erzeugt Figuren-Prefabs, Brett und Materialien.
3. Szene `Assets/Scenes/Match` öffnen und das `ChessBoard`-Prefab hineinziehen.

## Assets und Lizenzen

Alle Modelle, Texturen und Sprites sind **selbst erstellt** (Maya, Pixel-Art). Sounds und Musik entstehen mit jsfxr bzw. BeepBox. Einzige fremde Ressource: die Schrift *Press Start 2P* (SIL Open Font License).

## Team

- **Peat**: Brett, Grid, Gegnerbewegung, Wellen, Hub
- **\_\_\_\_\_\_\_\_**: Figuren, Projektile, Ökonomie, UI, 3D-Modelle

Details stehen im Game-Design-Dokument. KI (Claude) wurde für Analyse, Design-Dokument und Code-Vorlagen genutzt; was wir übernommen und geändert haben, steht im Entscheidungslog.
