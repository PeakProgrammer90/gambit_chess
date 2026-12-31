# Game-Design-Dokument: Gambit Defense (Arbeitstitel)
\---

## 1\. Pitch

> In einem Pixel-Schachturnier verteidigst du deinen König gegen die Figuren von vier immer stärkeren Gegnern, und jede deiner Figuren greift nur die Felder an, auf die sie auch ziehen dürfte.

**Skizze (Turnier-Hub):**

```
 ┌─────────────────────────────────────────────────────────┐
 │  SCHACHTURNIER 2026                     \[ Pokal ]       │
 │                                                         │
 │   ┌───────┐    ┌───────┐    ┌───────┐    ┌───────┐      │
 │   │ ▓░▓░  │    │ ▓░▓░  │    │ ▓░▓░  │    │ ▓░▓░  │      │
 │   │ ░▓░▓  │    │ ░▓░▓  │    │ ░▓░▓  │    │ ░▓░▓  │      │
 │   └───────┘    └───────┘    └───────┘    └───────┘      │
 │     Leo          Mira        Prof. Brandt  Weltmeister  │
 │   Tisch 1       Tisch 2       Tisch 3       Tisch 4     │
 │   (offen)      (gesperrt)    (gesperrt)    (gesperrt)   │
 │                                                         │
 │                    ☺  ← Spieler (WASD, E = spielen)     │
 └─────────────────────────────────────────────────────────┘
```

\---

## 2\. Zielerlebnis (MDA)

|Aesthetic (Ziel)|Mechanics, die dorthin führen|
|-|-|
|**Challenge** (primär): Gegner durchschauen und kontern|Reichweite = Zugmuster, Gegner mit eigenen Zugregeln, Bosse mit Sonderfähigkeiten|
|**Fantasy**: „Ich spiele ein Turnier gegen den Weltmeister“|Hub mit 4 Tischen, Gegner-Persönlichkeiten, Turnier-Fortschritt, Schach-Begriffe (Schach, Matt, Umwandlung)|
|**Discovery**: neue Figuren und Gegnertypen entdecken|Freischaltung einer Figur pro besiegtem Tisch, neue Gegnertypen pro Tisch|
|**Expression**: eigene Aufstellung bauen|freie Platzierung in der Bau-Zone, Figuren blockieren Wege, eigener Zug während der Welle|

\---

## 3\. Core Loop

```
 \[Hub: zu einem Tisch laufen]
            │
            ▼
 \[Gegner-Vorschau: welche Figuren kommen?]
            │
            ▼
 ┌──► \[Figuren mit Material kaufen + platzieren] ◄──────────────┐
 │                │                                             │
 │                ▼                                             │
 │      \[Schachuhr drücken → Welle startet]                     │
 │                │                                             │
 │                ▼                                             │
 │      \[Gegner ziehen im Takt Richtung König]                  │
 │      \[eigene Figuren schießen in Echtzeit]                   │
 │      \[eigener Zug alle 8 s: Figur versetzen / schlagen]      │
 │                │                                             │
 │                ▼                                             │
 │      \[geschlagene Gegner → Material] ────────────────────────┘
 │                │
 │                ▼
 └──── \[nächste Welle]       \[letzte Welle: Boss]
                                      │
                       ┌──────────────┴──────────────┐
                       ▼                             ▼
              \[Sieg: neue Figur,              \[Matt: Tisch neu
               nächster Tisch offen]            starten]
                       │
                       ▼
                 \[zurück in den Hub]
```

\---

## 4\. Signature Features

### 4.1 Reichweite = Zugmuster

* **Was:** Jede eigene Figur greift genau die Felder an, auf die sie im Schach ziehen könnte (Bauer diagonal vorne, Turm gerade Linien, Läufer Diagonalen, Springer L-Felder).
* **Warum interessant:** Schachwissen wird zu TD-Wissen. Man versteht die Figuren sofort, die Reichweite ist aber nie ein simpler Kreis.
* **Entscheidungen:** Position ist wichtiger als Kosten. Ein Turm auf einer offenen Linie ist stark, hinter einer eigenen Figur ist er wertlos. Läufer müssen auf die richtige Feldfarbe.

### 4.2 Gegner ziehen nach Schachregeln (Takt-Bewegung)

* **Was:** Gegner bewegen sich nicht fließend, sondern machen im Takt echte Schachzüge Richtung König. Eigene Figuren blockieren Felder. Steht eine eigene Figur auf dem Zielfeld, wird sie **geschlagen**.
* **Warum interessant:** Jeder Gegnertyp hat einen anderen „Pfad“. Springer springen über Blocker, Läufer bleiben auf ihrer Farbe, Bauern laufen stur geradeaus.
* **Entscheidungen:** Blocken oder freilassen? Eine Bauernkette hält Gegner-Bauern auf, gegen Springer nützt sie nichts. Teure Figuren gehören nicht in die Zuglinie eines Gegner-Turms.

### 4.3 Eigener Zug während der Welle

* **Was:** Alle 8 Sekunden darf man eine eigene Figur regelkonform ziehen und damit auch einen Gegner direkt schlagen (Bosse ausgenommen).
* **Warum interessant:** Man ist während der Welle nicht nur Zuschauer (Kritikpunkt aus der Analyse von Tower Heroes).
* **Entscheidungen:** Den Zug für einen Notfall aufheben oder offensiv nutzen? Einen Gegner schlagen heißt oft, die eigene Figur aus ihrer guten Position zu holen.

\---

## 5\. Spielfeld

**Brett:** 8 Spalten × 14 Reihen (statt 8 × 8), Ansicht von oben, König fix auf **e1**.

```
        a   b   c   d   e   f   g   h
  14  \[ S ]\[ S ]\[ S ]\[ S ]\[ S ]\[ S ]\[ S ]\[ S ]   Spawn-Zone (Gegner)
  13  \[ S ]\[ S ]\[ S ]\[ S ]\[ S ]\[ S ]\[ S ]\[ S ]
  12    .   .   .   .   .   .   .   .
  11    .   .   .   .   .   .   .   .           Anmarsch-Zone
  10    .   .   .   .   .   .   .   .           (nur Gegner)
   9    .   .   .   .   .   .   .   .
   8    .   .   .   .   .   .   .   .
  ════════════════ Mittellinie ═══════════════
   7    +   +   +   +   +   +   +   +
   6    +   +   +   +   +   +   +   +
   5    +   +   +   +   +   +   +   +           Bau-Zone
   4    +   +   +   +   +   +   +   +   ← Umwandlungsreihe (Gegner-Bauer → Dame)
   3    +   +   +   +   +   +   +   +
   2    +   +   +   +   +   +   +   +
   1    +   +   +   +  \[K]  +   +   +           K = König (Basis)
```

**Pfad-/Maze-Konzept:** kein fixer Pfad, sondern **„Maze light“**.

* Gegner suchen pro Takt den kürzesten Weg zum König, und zwar mit ihren eigenen Zugregeln.
* Eigene Figuren blockieren Felder → der Spieler formt die Wege selbst.
* Ist kein Weg frei, schlägt der Gegner die nächste blockierende Figur. Komplett zumauern geht also nicht.

**Engstellen:**

* Entstehen durch den Spieler, z. B. eine Bauernkette auf d3–e3–f3 zwingt Gegner-Bauern nach außen auf die a- und h-Linie.
* Die Felder rund um den König (d1–f2) sind die natürliche letzte Engstelle.
* Pro Tisch ein Hindernis auf dem Brett, das Felder sperrt: Tisch 2 umgekippte Kaffeetasse (c6–d7), Tisch 3 Schachuhr (f9–g10), Tisch 4 Pokal (d10–e11).

\---

## 6\. Tower-Tabelle (eigene Figuren)

Kosten = Materialwert aus dem Schach × 10.

|Name|Rolle|Kosten|Schaden|Feuerrate|Reichweite|DPS|DPS/Kosten|Besonderheit|
|-|-|-|-|-|-|-|-|-|
|Bauer|DPS|10|10|1,0/s|diagonal vorne, 3 Felder|10|1,00|billigster Schaden, wird leicht geschlagen|
|Springer|AoE (Stomp)|30|40 auf alle Ziele|0,5/s|die 8 L-Felder|20 pro Ziel|0,67 pro Ziel|trifft auch hinter Blockern, Konter gegen Springer|
|Läufer|AoE (Bombe)|30|30 + 15 Splash (3×3)|0,6/s|Diagonalen, 5 Felder|18 (+9 Splash)|0,60 (+0,30)|Bomben fliegen über Figuren, nur eine Feldfarbe|
|Turm|Sniper|50|60, durchschlagend|0,5/s|ganze Linie + Reihe|30 pro Ziel|0,60 pro Ziel|trifft alle Gegner in der Linie|
|Dame|Spawner / Blocker|90|Soldat: 8/s|1 Soldat alle 4 s, max. 4|Soldaten laufen nach vorne|bis 32|0,36|Soldaten (40 HP) blocken und halten Gegner auf|
|König|Basis|–|20|1,0/s|8 Nachbarfelder|20|–|3 Schach-Leben, nicht kaufbar|

**Freischaltung:** Start mit Bauer + Springer → Läufer (nach Tisch 1) → Turm (nach Tisch 2) → Dame (nach Tisch 3).

**Balancing-Absicht:** Der Bauer hat das beste DPS/Kosten-Verhältnis, aber die kürzeste Reichweite und wird am leichtesten geschlagen. Teure Figuren lohnen sich durch Mehrfachtreffer (Springer, Turm, Läufer-Splash).

\---

## 7\. Gegner-Tabelle

Geschwindigkeit = 1 Zug pro x Sekunden.

|Name|HP|Geschwindigkeit|Belohnung|Besonderheit|Konter|
|-|-|-|-|-|-|
|Bauer|60|1 Feld gerade / 1,5 s|5|wird auf Reihe 4 zur Dame (ab Tisch 2)|Bauern, Turm; blocken|
|Springer|120|L-Sprung / 2 s|15|springt über eure Figuren|Springer-Stomp, Turm|
|Läufer|150|diagonal bis 3 Felder / 2,5 s|15|bleibt immer auf seiner Feldfarbe|Läufer-Bomben, Bauern auf seiner Farbe|
|Turm|300|gerade bis 4 Felder / 3 s|25|Rüstung: −5 Schaden pro Treffer|Turm, Springer (hoher Einzelschaden)|
|Dame|400|beliebig bis 3 Felder / 2 s|45|schnell, schlägt aus allen Richtungen|Bauern früh stoppen, Turm + Läufer|

**Bosse:**

|Tisch|Boss|HP|Geschwindigkeit|Belohnung|Besonderheit|Konter|
|-|-|-|-|-|-|-|
|1|Großer Turm|2.000|1 Feld / 2 s|Läufer frei|Rüstung −5, ruft alle 10 s 2 Bauern|mehrere Springer|
|2|Doppelspringer|2× 1.500|L-Sprung / 2 s|Turm frei|zwei Bosse springen gleichzeitig, schlagen beim Landen|Springer + Turm-Linien|
|3|Läuferpaar|2× 2.000|diagonal / 2 s|Dame frei|je einer auf Hell und Dunkel, decken zusammen alle Felder ab|Läufer auf beiden Farben|
|4|Weltmeister-König|6.000|1 Feld / 2 s|Pokal|ruft alle 15 s „Schach!“ und lähmt eine Reihe eurer Figuren 3 s; beschwört Figuren|Figuren auf mehrere Reihen verteilen|

\---

## 8\. Ökonomie

**Währung:** Material

|Einnahmen (Faucets)|Ausgaben (Sinks)|
|-|-|
|Startkapital pro Tisch (Tisch 1: 60)|Figuren kaufen (10–90)|
|Belohnung pro geschlagenem Gegner (5–45)|(Should) Upgrade auf Stufe 2: 100 % der Grundkosten → +50 % Schaden|
|Wellenbonus: 10 + 2 × Wellennummer|Verkaufen: nur 50 % zurück (Verlust)|
|Schachuhr-Bonus: Welle früh starten → 1 Material pro restlicher Sekunde (max. 15)|eigene Figuren, die geschlagen werden (Material weg)|

**Feedback Loops:**

* **Positiv (verstärkend):** Kills → Material → mehr Figuren → mehr Kills. Der Schachuhr-Bonus belohnt starke Spieler zusätzlich.
* **Positiv gegen den Spieler:** Ein durchgelassener Bauer wird zur Dame → noch gefährlicher. Das zwingt zum Reagieren, bevor es eskaliert.
* **Negativ (ausgleichend):**

  * fixer Wellenbonus, auch wenn man wenig getötet hat
  * begrenzter Platz (56 Felder in der Bau-Zone)
  * Gegner schlagen eigene Figuren → große Aufbauten verlieren Material
  * Verkaufen bringt nur 50 %, Umbauen kostet also

**Zentrale Entscheidung:** Billige Bauern als Masse und Blocker oder sparen für einen Turm auf der richtigen Linie? Welle früh starten für den Bonus oder Zeit zum Bauen nehmen?

\---

## 9\. Wellenplan

**Turnier-Übersicht (alle Gegner fiktiv):**

|Tisch|Gegner|Stil|Wellen|Neu eingeführt|
|-|-|-|-|-|
|1|Leo, der Anfänger|viele Bauern|9 + Boss|Bauer (W1), Springer (W4)|
|2|Mira, die Taktikerin|Springer-Rushes|11 + Boss|Läufer (W5), Umwandlung (W8)|
|3|Professor Brandt|lange Linien|13 + Boss|Turm (W1), Dame als Gegner (W9)|
|4|Der Weltmeister|alles gemischt|14 + Boss|keine neuen Typen, nur Mischungen|

**Tisch 1 im Detail (MVP):**

|Welle|Gegner|Zweck|
|-|-|-|
|1|4 Bauern|Steuerung lernen|
|2|6 Bauern||
|3|8 Bauern (2 Reihen)|Masse|
|4|1 Springer + 4 Bauern|Springer einzeln einführen|
|5|10 Bauern||
|6|2 Springer + 6 Bauern||
|7|6 Bauern|Ruhewelle zum Ausbauen|
|8|3 Springer + 8 Bauern||
|9|4 Springer + 10 Bauern|Höhepunkt vor dem Boss|
|10|Boss „Großer Turm“ + Bauern|Boss Fight|

**Regel für neue Gegnertypen:** Ein neuer Typ kommt zuerst **einzeln** in einer sonst leichten Welle, mit Infokarte („Neu: Springer – springt über Figuren!“).

**Schwierigkeitskurve (Tisch 1):**

```
Intensität
  ▲                                         ███ Boss
  │                                         ███
  │                                    ███  ███
  │                               ███  ███  ███
  │                     ███       ███  ███  ███
  │                ███  ███       ███  ███  ███
  │           ███  ███  ███  ███  ███  ███  ███
  │      ███  ███  ███  ███  ███  ███  ███  ███
  │ ███  ███  ███  ███  ███  ███  ███  ███  ███
  └──────────────────────────────────────────────► Welle
     1    2    3    4    5    6    7    8    9   10
                    ↑              ↑
             neuer Gegner      Ruhewelle
```

**Über das ganze Turnier:** Jeder Tisch beginnt etwas über dem Anfang des vorigen und endet deutlich höher (Sägezahn mit steigender Grundlinie).

\---

## 10\. Technische Planung

### Gegnerbewegung

* **Grid-basiert mit Takt:** Das Brett ist ein Array `Piece\[8,14]`. Ein `TickManager` lässt jeden Gegner nach seinem eigenen Intervall einen Zug machen.
* **Pfadsuche:** Breitensuche (BFS) pro Gegnertyp über seine erlaubten Züge (Bauer: (0,−1); Springer: 8 L-Vektoren; Läufer/Turm/Dame: gleitend bis zum ersten Hindernis). Neuberechnung bei jedem Zug, weil sich das Brett durch Platzieren ständig ändert.
* **Kein Weg frei:** Ziel wird die nächste blockierende eigene Figur → schlagen. Ein Bauer wartet max. 3 Takte, dann schlägt er die Figur vor sich.
* **Darstellung:** Logisch springt die Figur von Feld zu Feld, optisch gleitet sie in 0,2 s hin (Lerp). Der Springer bekommt einen kleinen Sprungbogen.
* **Begründung:** Schachzüge sind diskret (Felder, Diagonalen, L-Sprünge). NavMesh oder Waypoints würden genau das nicht abbilden. BFS auf 112 Feldern ist billig genug, um jeden Takt neu zu rechnen.

### Daten

* `PieceData` (ScriptableObject): Kosten, Schaden, Feuerrate, Angriffsmuster (`Vector2Int\[]`), Zugmuster, gleitend ja/nein, Sprite
* `WaveData` (ScriptableObject): Liste aus (Gegnertyp, Anzahl, Spawn-Abstand)
* `TableData`: Gegnername, Wellenliste, Boss, Hindernisse, Freischaltung

### Kamera

* **Match:** orthografisch, fix, ganzes Brett sichtbar, Pixel Perfect Camera. Brett mittig, Shop-Leiste rechts, oben Material / Schach-Leben / Welle / Schachuhr.
* **Hub:** orthografisch, folgt der Spielfigur sanft, Raum passt fast auf einen Bildschirm.

### Steuerung

|Aktion|Eingabe|
|-|-|
|Figur kaufen + platzieren|Figur in der Leiste anklicken → freies Feld in der Bau-Zone anklicken|
|Angriffsfelder ansehen|Maus über Figur (Felder werden markiert)|
|Eigenen Zug machen|Figur anklicken → legale Felder leuchten → Zielfeld anklicken|
|Verkaufen|Rechtsklick auf Figur|
|Welle starten (Schachuhr)|Leertaste oder Klick auf die Uhr|
|Pause|Esc|
|Hub: laufen / Tisch betreten|WASD / E|

\---

## 11\. Scope (MoSCoW)

|Priorität|Inhalt|
|-|-|
|**Must**|Brett 8 × 14, König mit 3 Schach-Leben, Takt-Bewegung + BFS, eigene Figuren Bauer + Springer, Gegner Bauer + Springer, Material, Tisch 1 mit 9 Wellen + Boss, Sieg-/Matt-Screen mit Neustart|
|**Should**|Hub mit 4 Tischen, Läufer, Turm, Dame (eigen + Gegner), Tische 2–4 mit Bossen, eigener Zug, Verkaufen, Schachuhr-Bonus, Umwandlung, Gegner-Vorschau|
|**Could**|Upgrades Stufe 2, Rochade als Notfall-Fähigkeit (1× pro Tisch), Hindernisse auf dem Brett, Publikum/Kommentator-Sprechblasen, Sound + Musik, Geschwindigkeit ×2|
|**Won't**|Multiplayer, echte Schach-KI, Online-Rangliste, Story-Cutscenes, Mobile-Version|

\---

## 12\. Risiken

|Risiko|Gegenmaßnahme|
|-|-|
|Pfadsuche/Blocking bugt, Gegner stecken fest|Fallback „schlagen statt warten“, früh mit vielen Blockern testen|
|Takt-Bewegung wirkt ruckelig oder zu langsam|Gleit-Animation, Taktzeiten pro Typ in ScriptableObjects tunen|
|Spieler verstehen nicht, welche Felder eine Figur angreift|Hover zeigt Angriffsfelder, Infokarte bei neuen Figuren|
|Balancing für 4 Tische zu aufwendig|Werte zentral in ScriptableObjects, zuerst nur Tisch 1 fertig balancen|
|Zu wenig Zeit (2 Personen, andere Fächer, Job)|strikt nach MoSCoW arbeiten, Must zuerst komplett spielbar|
|Eigene Pixel-Art dauert länger als geplant|erst mit Platzhaltern (farbige Quadrate) programmieren, Must-Assets zuerst, notfalls CC0-Packs|

**Was wir zuerst streichen (Reihenfolge):**

1. alle Could-Features
2. Tisch 4 (Weltmeister wird Boss von Tisch 3)
3. Tisch 3
4. Hub → wird durch ein einfaches Level-Auswahl-Menü ersetzt
5. eigener Zug während der Welle

\---

## 13\. Assets und Lizenzen

**Grundsatz:** Wir erstellen alle Assets selbst. Damit liegen alle Rechte bei uns, und das Spiel bekommt einen einheitlichen Stil.

|Bereich|Wie / Tool|Lizenz|
|-|-|-|
|Schachfiguren (eigen + Gegner)|selbst gezeichnet (Aseprite / LibreSprite / Piskel)|eigen|
|Bosse|selbst gezeichnet, größere Sprites|eigen|
|Brett, Hindernisse|selbst gezeichnet als Tileset|eigen|
|Hub (Boden, Wände, Tische, NPCs, Spieler)|selbst gezeichnet|eigen|
|Projektile, Effekte, UI|selbst gezeichnet|eigen|
|Soundeffekte|selbst generiert mit jsfxr / ChipTone|eigen|
|Musik|selbst komponiert mit BeepBox|eigen|
|Schrift|„Press Start 2P“ (Google Fonts)|SIL Open Font License|

**Stil-Vorgaben, damit alles zusammenpasst:**

* Figuren und Tiles 16 × 16 Pixel, Bosse 32 × 32 Pixel
* eine feste Farbpalette für alle Assets (max. ca. 16 Farben)
* eigene Figuren hell/weiß, Gegner dunkel/schwarz, Bosse mit Akzentfarbe

**Asset-Liste (Must zuerst):**

|Priorität|Assets|
|-|-|
|Must|Bauer, Springer, König (je hell + dunkel), Großer Turm (Boss), Brett-Tiles, Projektil, Treffer-Effekt, UI-Leiste|
|Should|Läufer, Turm, Dame (je hell + dunkel), restliche Bosse, Hub-Tileset, 4 Gegner-NPCs, Spieler-Sprite, Sounds|
|Could|Hindernisse, Publikum, Animationen (Idle, Sprung), Musik|

**Fallback:** Wird die Zeit knapp, ersetzen wir fehlende Grafiken durch freie CC0-Packs (z. B. Pixel-Schachfiguren von itch.io) und führen sie in den Credits an.

Alle Quellen und Lizenzen werden im Spiel unter **Credits** und in einer `CREDITS.md` im Repo gelistet.
