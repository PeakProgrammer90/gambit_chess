# To do

Ideas and open ends, most useful first. Tick things off as they get done.

## Decisions

- [x] First boss: 500 HP and a move every 4 seconds instead of DESIGN's 2,000 HP and 2 seconds. 1,000 HP was still too much when played
- [x] Bosses 2 to 4 are also weaker than in DESIGN, because simulated players lost every or nearly every game against DESIGN's values. Weakened again after playing (`Assets/_Project/Data/Enemies/Boss_*`):

  | Boss                     | DESIGN            | In the game       | Simulated matches won at this table |
  | ------------------------ | ----------------- | ----------------- | ----------------------------------- |
  | The Great Rook (Leo)     | 2,000 HP, 2 s     | 500 HP, 4 s       | 45%                                 |
  | The Twin Knights (Mira)  | 2 x 1,500 HP, 2 s | 2 x 1,500 HP, 3 s | 38%                                 |
  | The Bishop Pair (Brandt) | 2 x 2,000 HP, 2 s | 2 x 1,500 HP, 3 s | 40%                                 |
  | The Champion King        | 6,000 HP, 2 s     | 2,400 HP, 3 s     | 45%                                 |

- [x] King's strikes instead of DESIGN's three lives, to be judged by playing: when an enemy beside the king would give check, he takes it, stands on its square until the wave ends and then goes home. Three times per match (`kingStrikes` in `Data/Tables`), never against a boss. Pawns on the last row no longer cost a life, they turn and walk to the king
- [x] Your own move every 4 seconds instead of DESIGN's 8 (`ownMoveCooldown` in `Data/Tables`), so there is more to do during a wave
- [x] Difficulty: every opponent should be beaten after 2 to 3 attempts. Waves and bosses are set with simulated players who get about as far at Leo's table as the user did
- [x] One room for each opponent instead of DESIGN's hub with four tables in one room. Beating an opponent unlocks the door to the next room
- [x] The game is called "Your Move, Stranger" instead of DESIGN's working title "Gambit Defense". The code, the shaders and the menu entries in Unity use the new name too
- [x] New names for the opponents. Files and code still use the old ones, and so do the notes below:

  | In the files | In the game       |
  | ------------ | ----------------- |
  | Leo          | The Child Prodigy |
  | Mira         | The Kibitzer      |
  | Brandt       | The Arbiters      |
  | Champion     | The Grandmaster   |

- [x] The Child Prodigy behaves like one: turns his head quickly, looks around the room when you take longer than 20 seconds before a wave, follows the pieces while a wave runs, says he knew your move, and nods when you take one of his pieces. The Kibitzer comments on your moves. To adjust: `habits` and `lines` in `Data/Tables`

## Look

- [x] Enemy pieces: solid black with a light outline, so they stand apart from yours at a glance
- [x] Player seen from the front: angular grumpy eyes like in the sprite
- [x] Cabin: readable sign, camera that shows the whole back wall, flickering stove
- [x] Rounder hair and shoulders for the player, and remove the small red spot at the jaw
- [x] Your knights in front of your pawns cover each other: try a slightly higher seat or smaller knights
- [x] Hub: the lower left corner of the floor is very dark
- [x] Snow falling outside the window
- [x] Faces and gestures: let opponents blink, look at the piece that was hit, lean in when they win
- [x] A different mood for each table, using `Data/MatchTheme`

## Game

- [x] Check the new look and its speed: loads and runs in the open Unity window without errors. About 220 frames per second in the hall and 275 in a match (1920x1080, Apple M5, measured in a copy)
- [x] Sound: pieces on wood, clock ticking, wind outside, a murmur for each opponent
- [x] Waves and bosses for Mira, Brandt and the Champion (`Data/Tables`)
- [x] Rook, bishop and queen as pieces to buy
- [x] Waves easier after playing (stuck at wave 3 of Leo): 20% less enemy health in the first three waves of every table, about 13% in the rest, bosses unchanged
- [ ] Playtest the easier waves and the king's strikes
- [ ] Listen to the sounds and adjust their volume in `Assets/_Project/Data/Sounds`. They are cut by `AudioSources/make_sounds.py` and nobody has heard them yet
- [x] A volume setting in the pause menu

## From playing (2026-12-31)

- [x] Opponents more challenging: every wave now has a toughness that raises the health of its enemies but not the reward, bosses stay as they were. Simulated players win 40 to 52 of 100 matches, so they fail about once or one and a half times first, and lose lives before the boss as well. To adjust: `toughness` of each wave in `Data/Tables`

  | Table    | Won before | Won now  | Reached the boss now |
  | -------- | ---------- | -------- | -------------------- |
  | Leo      | 36 of 48   | 25 of 60 | 39 of 60             |
  | Mira     | 30 of 48   | 27 of 60 | 34 of 60             |
  | Brandt   | 30 of 48   | 31 of 60 | 48 of 60             |
  | Champion | 14 of 20   | 16 of 40 | 34 of 40             |

- [x] More colour, and a softer shader: every surface has its own colour, fine cuts only darken the shadows
- [x] More UI and contrast: a card about the piece under the mouse, colours on the shop cards and in the wave list
- [x] Darker and moodier, with warm orange lamps as the main light
- [x] Pieces easy to tell apart: each kind has its own colour, yours stand on blue felt, enemies are black with a light outline, and the camera looks a little more from above
- [x] The player can no longer walk through barrels, barriers, chairs, the stove and the shelves
- [x] Rounder player character
- [x] Weaker light on the player

## From playing (2027-01-01)

These replace the colour, piece and player points above.

- [x] Bleaker and more drawn: shapes are drawn with ink cuts again, lines waver like a hand, colours are washed out. To adjust: `WASH`, `CUT_STRENGTH` and `CUT_WIDTH` in `WoodcutInk.hlsl`, line width, slip and dark corners in `Materials/WoodcutOutline`
- [x] Plain chess pieces: white on dark felt, black on light felt, no colours per kind
- [x] Possible moves are small muted dots, a thin frame marks a piece that can be captured
- [x] The player is a tired human in a long blue coat instead of the sprite's figure, and walks without waddling
- [x] Opponents are disturbing instead of comical, and so is what they say
- [x] Opponents again, without teeth and nails: calm faces that are slightly wrong. They sit still, never blink, and only their heads follow you
- [x] The player's face is always in shadow
- [x] Quieter lines for the opponents (`Data/Tables`). All texts avoid the [signs of AI writing](https://en.wikipedia.org/wiki/Wikipedia:Signs_of_AI_writing)
- [x] Darker sounds: whispering voices, a low hum in the house, and a creak, a knock or steps overhead after long breaks
- [x] Menu: the cabin on a snowy mountain. Its door starts the game, the signpost leads to the settings (volume, fullscreen, start over)
- [x] Real recordings instead of synthetic sounds, all CC0, listed in `AudioSources/CREDITS.md`
- [x] Title screen: the camera climbs the steps to the door, and the hint about the door is gone
- [x] Doors: the camera follows through the wall into the next room without a cut
- [x] Closer view of the board. You look at the opponent first, then bend over the board. From then on a live picture in the corner shows them, with their lines below it. The mouse wheel looks up again
- [x] New fonts (Pirata One and IM Fell DW Pica), torn damp paper and scratched boards for the UI
- [ ] Credits in the game: FSD50K has to be named, the two fonts should be
- [ ] Music: the sounds leave room for it, nothing is built in yet

## New UI (2027-01-01)

- [x] No more paper panels. In a match everything lies on the table: pieces for sale in a box with price plates, the next wave chalked on a slate, coins and a small slate for the material, three iron crowns for the strikes, and a paper tag that describes the piece under the mouse
- [x] The opponent looks out of a mirror in the corner, with their lines below it
- [x] The chess clock starts the wave. During a wave its left face fills up until your own move is ready
- [x] End of a match, pause, title and settings in bare ink: bone-coloured words on black without boxes. At the end of a match the opponent's face looks at you out of the dark
- [x] Narrow screens like a MacBook's show the same from left to right as 16:9, and more of the room above and below
- [x] Spoken lines in the cabin stand in cut darkness, and the key stands next to the chair or door it is for

## Doors, lines and the Child Prodigy (2027-01-01)

- [x] Between two rooms there is only black. The player steps aside, the door swings open, and they fade into the dark and come out of it on the other side
- [x] Into the cabin: the door on the mountain is dark inside, the screen goes black, then the room with its door open and night light on the floor, and half a second later the player walks in. To adjust: the times at the top of `HubController`
- [x] The Child Prodigy gets bored only before a wave (`boredAfter`), and then looks at the walls, the ceiling, his hands and now and then at you
- [x] More than twice as many lines. A line comes back only after the others have been heard, and there are new ones for coming back after a loss (`again`)
- [x] The Kibitzer talks less often, more quietly, for a shorter time and without the hiss. To adjust: `quietTime`, `commentChance`, `voiceLoudness` and `longestWhisper` in `Data/Tables/Table2_Mira`

## Ways in, out and to the table (2027-01-01)

- [x] No more flickers: the walk into the cabin stops inside the dark doorway, the ink strokes stay where they are on people who move (`SteadyInk`), the light line around the player grows with the light, and `ScreenFade` waits until a new scene runs smoothly
- [x] Sitting down is one movement: the player walks to the chair and sits, the camera moves towards the board, and the match goes on with the same movement. Times at the top of `HubController`, the arrival at the top of `BoardCamera`
- [x] Leaving the cabin: the view backs away from the open door, the door falls shut, and the title comes back. Times at the top of `MenuController` and `MenuCamera`
- [x] Any key skips the climb, the door and the way back
- [x] The steps lie on a broad back of the mountain (`PATH` and `SHOULDER` in `BlenderModels/mountain.py`), and the small pawn is gone
- [x] Pieces that slide over the board keep their ink strokes while they move (`SteadyInk.Hold`)

## Feedback on the match (2027-01-01)

- [x] After a checkmate no button could be clicked, at every table, and neither could the ones in the pause. The writing on the table lay over the whole screen and took the clicks. Fixed in `TableTexts`
- [x] Pointing goes by the square under the mouse, no matter which piece stands in front of it. A thin frame shows the square (`pointed` in `Data/MatchTheme`)
- [x] The string ties the paper tag to the piece in the box that it describes, and is gone together with the tag. Pieces on the board have no string, because it ran across half the board
- [x] Larger and clearer writing on the slates and the paper tag. Sizes in `UI/TableTexts.uss`
- [x] Rest the mouse on the slates, crowns, clock, mirror, marked squares or taken pieces, and the tag explains them (`HintTexts`). In the first match the words next to the clock lead through the first steps
- [x] Checked from 4:3 to 32:9: the match fills every screen
- [x] On screens wider than 16:9 the rooms of the cabin go on towards the camera (`RoomFront`), and the ridges and stars on the title screen go on to both sides (`far_sides` in `BlenderModels/mountain.py`). At 16:9 nothing changed
- [x] Spoken lines in the cabin are as large on narrow screens as on 16:9, measured by the height of the screen

## Performance (2027-01-01)

- [x] A frame takes about half as long as before in the cabin and in matches, and the picture looks the same. Measured on an M5 in a build: a wave at 1920x1080 went from 3.5 to 1.8 ms
- [x] The renderer no longer works out ambient occlusion and a copy of the picture that nothing used
- [x] The outlines have their own pass (`WoodcutOutlineFeature`). The unsteady hand and the grain of the paper are drawn only once for each picture size
- [x] `Woodcut.shader` only looks up shadows where a lamp shines, and only works out cuts where it is dark enough for them. Hidden surfaces are skipped before the expensive part (depth priming)
- [x] The writing on the table is drawn only after it changes, so every new text in `TableTexts` has to call `Redraw`
- [x] The frame rate follows the screen (`vSyncCount` in the quality settings). Before, the game drew as many frames as it could
- [ ] Try the game on a real low-end Windows laptop. Everything outside this Mac is an estimate
- [x] "Sharpness" in the settings: the 3D picture is drawn with fewer pixels and stretched to the window, in steps of 5%, never with fewer than 720 lines. Writing over the picture stays sharp. 50% at 1920x1080 takes about 43% less time per frame. To adjust: `Step` and `FewestLines` in `PictureDetail`
- [x] "Frame rate" in the settings: 30, 60, the screen's own rate or unlimited (`FrameRate`)
- [x] On the first start the game times the title screen, lowers the sharpness to 60% at the least if matches would stay under 45 frames per second, and tells the player what it did. The editor skips this, and so does a window with 720 lines or fewer. A wave is taken to be twice as heavy as the title. To adjust: the numbers at the top of `SharpnessTrial`
- [x] The game compiles its shaders at the start instead of in the middle of a room (`ShaderWarmUp`). Without this, the first start on an M5 took 1.2 s longer, and the end of a match froze for 65 ms. While it compiles and measures, only a notice on black is shown
- [ ] Record the shaders on a Windows PC as well, once there is a Windows build. Until then Windows compiles them while playing, as before. `play.sh shaders` only does it for macOS

- [x] Fix the pole on the title screen not standing on mountain
  The pole was placed by the formula of the mountain, not by its finished surface. Everything outside now stands on `surface` in `BlenderModels/mountain.py`
- [x] Change the game name in all its files everywhere
  "Gambit Defense" is gone from the code, assemblies, shaders, menus, saved values, README and DESIGN. What was saved under the old name still counts. The folder and the repository are still called `gambit_chess`
- [x] The house on the mountain seems to have a gap between the mountain and its floor. Check the project for other model inconsitencies and possible clipping scenarios too. Those are the kind of things, that make it look polished Those are the kind of things, that make it look polished.
  The ground is level around the house now, and the walls stand on beams with snow against them. Every model in all scenes was checked for gaps and clipping: the Grandmaster's masks and antlers hung 11 to 14 cm in front of the wall, and the wood basket at the Arbiters' stove stuck in it
- [x] The unlitmited fps mode seems to feel laggier than the screen option. I have like 30 fps.
  Measured on the M5: without a limit the game draws 200 frames in a second, but macOS shows only about 50 of them, unevenly. With "screen" it shows all 120. So "unlimited" is not offered on Macs any more (`CanBeUnlimited` in `FrameRate`). Windows keeps it, not tested there
- [x] The background of the grandmaster in a match does not match the room of the cabin when walking around. Make sure it matches for every opponent.
  All four matches used the same large room. Now the cabin and the match share one prefab for each room (`Prefabs/Rooms`), so a change to a room shows up in both. The stove only crackles in the Arbiters' room

## Later

- [ ] Upgrade from Unity 6.3 to 6.7 LTS, after the demo on 21.1. and not before, because the assignment names Unity 6000.3.23f1. Try it in a separate copy first: `Woodcut.shader`, `WoodcutOutline.shader` and `WoodcutOutlineFeature` are written by hand and may need fixing
