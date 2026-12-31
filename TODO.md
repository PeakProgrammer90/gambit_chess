# To do

Ideas and open ends, most useful first. Tick things off as they get done.

## Decisions
- [x] First boss: 1,000 HP and a move every 4 seconds instead of DESIGN's 2,000 HP and 2 seconds, which could hardly be beaten
- [ ] Bosses 2 to 4 are also weaker than in DESIGN, because simulated players lost every or nearly every game against DESIGN's values. Keep or change them after playing (`Assets/_Project/Data/Enemies/Boss_*`):

  | Boss | DESIGN | In the game | Simulated games won |
  |---|---|---|---|
  | The Great Rook (Leo) | 2,000 HP, 2 s | 1,000 HP, 4 s | 6 of 10 |
  | The Twin Knights (Mira) | 2 x 1,500 HP, 2 s | 2 x 1,500 HP, 3 s | 4 of 10 |
  | The Bishop Pair (Brandt) | 2 x 2,000 HP, 2 s | 2 x 2,000 HP, 3 s | 5 of 10 |
  | The Champion King | 6,000 HP, 2 s | 3,000 HP, 3 s | 6 of 10 |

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
- [ ] Check the look and speed in the open Unity window, so far it was only tested in a copy
- [x] Sound: pieces on wood, clock ticking, wind outside, a murmur for each opponent
- [x] Waves and bosses for Mira, Brandt and the Champion (`Data/Tables`)
- [x] Rook, bishop and queen as pieces to buy
- [ ] Playtest prices, damage and wave sizes on 16 rows: so far only simulated players tried them
- [ ] Listen to the sounds and adjust their volume in `Assets/_Project/Data/Sounds`. They are made by `AudioSources/make_sounds.py` and nobody has heard them yet
- [ ] A volume setting in the pause menu

- Make the opponents more challanging, player should fail at least 1 - 2 times on average. The bosses are about right difficulty wise, but the waves before that are too easy. But by adjusting the waves before more pieces die and the boss becomes harder. There needs to be a balance.
- Add back more color, keep the shader though, but tone the shader a bit down, it may be a tad bit much, it gets exhausting on the eyes after a while.
- Add a bit more UI and general contrast along with color, so it is easier to differentiate elements more clearly.
- Make it a bit darker and moodier. The lights should supply a warm orange hue, that should be the primary source of moody atmosphere.
- Pieces on the board are hard to tell apart. That makes it hard to actually build a strategy instead of just spamming pieces everywhere.
- Player can walk through some objects such as the barrels.
- The player character still looks a bit too blocky.
- The player does not need a light that strong, just enought to see them.
