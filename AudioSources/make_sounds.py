"""Cuts every sound of the game out of real recordings. All of them are CC0, see CREDITS.md.
Needs numpy. Blender brings it along:
  /Applications/Blender.app/Contents/Resources/<version>/python/bin/python3.13 AudioSources/make_sounds.py
Recordings are only cut, filtered, slowed down and placed in the same small wooden room. Nothing is synthesised."""
import os, sys, wave
import numpy as np

RATE = 44100
HERE = os.path.dirname(os.path.abspath(__file__))
OUT = os.path.join(HERE, "../Assets/_Project/Audio")
used = set()


def db(value):
    return 10 ** (value / 20)


def cut(number, start=0.0, end=None, pitch=1.0, low=None, high=None, gain=0.0, rise=.002, fall=.04):
    """A piece of a recording. Low and high are the frequencies that stay in, pitch below 1 makes it slower and deeper."""
    used.add(number)
    with wave.open(os.path.join(HERE, "Recordings", f"{number}.wav")) as file:
        raw = np.frombuffer(file.readframes(file.getnframes()), "<i2").reshape(-1, file.getnchannels()).mean(1) / 32768
        rate = file.getframerate()
    a = raw[int(start * rate):None if end is None else int(end * rate)]
    step = pitch * rate / RATE
    a = np.interp(np.arange(0, len(a) - 1, step), np.arange(len(a)), a)
    a = band(a, low, high)
    a = a / (np.abs(a).max() or 1) * db(gain)
    return fade(a, rise, fall)


def band(a, low=None, high=None):
    n = len(a) + RATE // 4
    f = np.fft.rfftfreq(n, 1 / RATE)
    shape = np.ones(len(f))
    if low:
        shape *= 1 / np.sqrt(1 + (low / np.maximum(f, 1e-3)) ** 6)
    if high:
        shape *= 1 / np.sqrt(1 + (f / high) ** 4)
    return np.fft.irfft(np.fft.rfft(a, n) * shape, n)[:len(a)]


def fade(a, rise, fall):
    a = a.copy()
    up, down = min(len(a), int(rise * RATE)), min(len(a), int(fall * RATE))
    if up:
        a[:up] *= np.linspace(0, 1, up)
    if down:
        a[-down:] *= np.linspace(1, 0, down) ** 1.5
    return a


def mix(*parts):
    """Parts are (seconds, sound) or (seconds, sound, gain in dB)."""
    out = np.zeros(max(int(p[0] * RATE) + len(p[1]) for p in parts))
    for at, sound, *gain in parts:
        at = int(at * RATE)
        out[at:at + len(sound)] += sound * db(gain[0] if gain else 0)
    return out


def room(a, wet=-16, tail=.35, dull=2400, distance=.004):
    """The echo of a room. Wet is how loud it is next to the sound itself."""
    rnd = np.random.default_rng(5)
    n = int(tail * 1.6 * RATE)
    echo = band(rnd.standard_normal(n) * np.exp(-np.arange(n) / RATE / tail * 6.9 / 1.6), 120, dull)
    echo[:int(distance * RATE)] = 0
    echo /= np.sqrt((echo ** 2).sum())
    size = len(a) + n
    back = np.fft.irfft(np.fft.rfft(a, size) * np.fft.rfft(echo, size), size)
    return np.concatenate([a, np.zeros(n)]) + back * db(wet + 6)


def loop(parts, overlap=2.0):
    """Lays recordings over each other's ends, the last one into the first, so the result repeats without a seam."""
    n = int(overlap * RATE)
    up, down = np.sin(np.linspace(0, np.pi / 2, n)), np.cos(np.linspace(0, np.pi / 2, n))
    parts = [p / np.sqrt((p ** 2).mean()) for p in parts]
    out = parts[0].copy()
    for p in parts[1:]:
        out = np.concatenate([out[:-n], out[-n:] * down + p[:n] * up, p[n:]])
    return np.concatenate([out[-n:] * down + out[:n] * up, out[n:-n]])


def words(number, spans, pitch, gap, low=250, high=5200):
    """Pieces of a voice in a new order, so it is clearly somebody and nothing can be understood."""
    at, parts = 0.0, []
    for start, end in spans:
        piece = cut(number, start, end, pitch, low, high, rise=.03, fall=.07)
        parts.append((at, piece))
        at += len(piece) / RATE + gap
    return mix(*parts)


SOUNDS = {}


def sound(name, loudness, make):
    """Loudness is the level of the loudest 50 ms in dB."""
    lift = {"Voice": 8, "House": 9, "Wind": 9, "Hush": 13, "Step": 6, "Wave": 6}
    SOUNDS[name] = (loudness + next((v for k, v in lift.items() if name.startswith(k)), 4), make)


KNOCK = 103998        # knuckles on a plank
SCRAPE = 104006       # a plank pushed over another
CLATTER = ((349263, .40), (349264, .41), (349265, .35), (349266, .37), (349272, .34))
BOOT = (.10, 1.10, 3.12, 4.34, 6.46, 7.29)
SNOW = ((.80, 1.22), (1.96, 2.40), (2.58, 3.02), (4.28, 4.72), (5.40, 5.90))

# A piece is lifted and set down: a short scrape of the foot, then wood on wood.
for n, (number, start, end, pitch) in enumerate(((13978, 0, .22, .92), (13981, 0, .2, .84), (KNOCK, .76, .98, .94), (KNOCK, .41, .62, .86))):
    sound(f"Move{n + 1}", -19, lambda number=number, start=start, end=end, pitch=pitch, n=n: room(mix(
        (0, cut(SCRAPE, .30 + .1 * n, .42 + .1 * n, 1.25, 260, 3800, rise=.03, fall=.03), -17), (.085, cut(number, start, end, pitch, 90, 3600))), -22, .22))
for n, (number, start, end, pitch) in enumerate(((427393, .17, .5, .74), (KNOCK, 1.09, 1.36, .66), (13981, 0, .3, .64))):
    sound(f"Place{n + 1}", -15, lambda number=number, start=start, end=end, pitch=pitch, n=n: room(mix(
        (0, cut(number, start, end, pitch, 60, 3000)), (.05, cut(SCRAPE, .86 + .1 * n, 1.16 + .1 * n, 1.1, 220, 3200, rise=.02, fall=.12), -15)), -19, .3))
for n, (number, start) in enumerate(CLATTER[:4]):
    sound(f"Topple{n + 1}", -15, lambda number=number, start=start: room(cut(number, start, None, .92, 110, 5200, fall=.2), -20, .3))
for n, (number, start) in enumerate(((319231, .68), (82802, .91), (322415, .23))):
    sound(f"Shot{n + 1}", -23, lambda number=number, start=start: room(cut(number, start, start + .2, .8, 180, 5200, fall=.1), -20, .2))
sound("Bomb", -12, lambda: room(mix((0, cut(346694, .44, 1.3, .8, 35, 2600, fall=.3)), (.03, cut(CLATTER[4][0], .33, 1.3, .8, 120, 3400, fall=.3), -9)), -13, .6, 1500))
sound("Stomp", -13, lambda: room(mix((0, cut(346692, .45, 1.2, .9, 40, 2200, fall=.25)), (0, cut(79391, 2.96, 3.3, .9, 60, 2400), -5)), -17, .35, 1700))
sound("Line", -16, lambda: room(mix((0, cut(412549, .2, .62, 1, 120, 4200)), (.34, cut(KNOCK, .76, .98, .7, 70, 3000), -2)), -18, .35))
sound("Freeze", -17, lambda: room(mix((0, cut(262635, .12, 1.0, .7, 200, 7000, fall=.3)), (.12, cut(263925, .9, 2.3, .8, 120, 6000, fall=.5), -6)), -14, .9))
sound("Promote", -19, lambda: room(mix((0, cut(SCRAPE, .55, 1.4, .8, 130, 3000, rise=.15, fall=.2), -5), (.9, cut(42137, 0, 3.2, .6, 90, 2400, fall=2.0), -6)), -14, .8))
sound("Tick", -27, lambda: room(cut(96718, .385, .5, .8, 500, 4200, fall=.05), -24, .2))
sound("Press", -18, lambda: room(mix((0, cut(382665, 1.2, 1.5, .95, 110, 3600)), (.0, cut(235661, .47, .62, .9, 300, 4200), -8)), -20, .25))
sound("Wave", -20, lambda: room(cut(394657, 3.66, 5.8, .62, 120, 1700, fall=1.4), -6, 1.9, 1100, .03))
sound("Check", -13, lambda: room(mix((0, cut(250875, .25, .6, .7, 50, 2600, fall=.2)), (.0, cut(216872, .05, .5, .7, 45, 1500, fall=.2), -4)), -12, .8, 1400))
sound("Boss", -13, lambda: room(mix(*[(at, cut(412858, 1.72, 2.4, .62, 45, 1300, fall=.3), g) for at, g in ((0, -3), (1.15, -1), (2.3, 0))], (3.1, cut(248258, .7, 1.25, .6, 120, 2600, fall=.2), -9)), -9, 1.3, 1000, .012))
sound("Buy", -25, lambda: room(cut(181760, 1.07, 1.75, .8, 250, 5200, fall=.3), -21, .25))
sound("Refuse", -19, lambda: room(mix((0, cut(104002, .27, .5, .8, 60, 1500)), (.19, cut(104002, .74, 1.0, .74, 60, 1500))), -16, .35, 1200))
sound("Won", -17, lambda: room(mix((0, cut(235661, .42, 2.2, .85, 120, 4200)), (2.3, cut(42137, 0, 6.5, .74, 90, 2800, fall=3.5), -2)), -13, 1.2))
sound("Lost", -13, lambda: room(mix((0, cut(216872, .03, .5, .66, 40, 1700, fall=.2)), (1.5, cut(65619, .1, 1.2, .74, 120, 2400, rise=.12, fall=.4), -13)), -8, 1.6, 1000, .015))
for n, at in enumerate(BOOT[:5]):
    sound(f"Step{n + 1}", -25, lambda at=at: room(cut(405112, at, at + .36, .9, 50, 2600, fall=.12), -18, .35, 1500))
for n, (start, end) in enumerate(SNOW):
    sound(f"SnowStep{n + 1}", -21, lambda start=start, end=end: cut(382275, start, end, .9, 90, 6500, rise=.03, fall=.12))
sound("SnowStair1", -20, lambda: mix((0, cut(405112, 1.10, 1.46, .8, 50, 1700)), (.02, cut(382275, .80, 1.22, 1, 300, 6500, rise=.03, fall=.12), -5)))
sound("SnowStair2", -20, lambda: mix((0, cut(405112, 6.46, 6.8, .78, 50, 1700)), (.03, cut(382275, 2.58, 3.02, .95, 300, 6500, rise=.03, fall=.12), -5)))
sound("DoorOpen", -17, lambda: room(mix((0, cut(376477, .66, 1.1, .92, 80, 4200, fall=.15)), (.22, cut(398746, .28, 2.9, .78, 160, 4200, rise=.15, fall=.7), -7)), -15, .7, 1800))
sound("DoorAjar1", -25, lambda: room(cut(398746, 3.5, 4.5, .7, 160, 3600, rise=.15, fall=.35), -17, .5, 1600))
sound("DoorAjar2", -25, lambda: room(cut(398746, 5.2, 6.1, .66, 160, 3600, rise=.15, fall=.35), -17, .5, 1600))
sound("DoorClose", -15, lambda: room(mix((0, cut(216879, .55, .84, .8, 200, 3200, rise=.05, fall=.05), -14), (.34, cut(216879, .84, 1.24, .74, 50, 2600, fall=.15))), -11, .8, 1400))
sound("DoorLocked", -18, lambda: room(cut(345312, 1.0, 2.0, .9, 110, 4600, fall=.15), -17, .4))
sound("DoorUnlocked", -20, lambda: room(cut(235661, .42, 2.3, .88, 120, 4600, fall=.2), -15, .5))

# The house: always behind a wall or a ceiling.
far = lambda a, dull=520, wet=-4, tail=1.1: room(band(a, 45, dull), wet, tail, 900, .01)
sound("House1", -25, lambda: far(cut(248258, .05, 1.5, .7, 90, 2200, fall=.3), 1400))
sound("House2", -26, lambda: far(cut(159645, .6, 2.0, .55, 90, 2000, fall=.3), 1200))
sound("House3", -23, lambda: far(mix(*[(at, cut(412858, 1.36 + .18 * k, 1.53 + .18 * k, .8)) for k, at in enumerate((0, .7))], (1.4, cut(412858, 1.72, 2.3, .8))), 600))
sound("House4", -24, lambda: far(mix((0, cut(104002, .27, .5, .7)), (.24, cut(104002, .74, 1.0, .7))), 480))
sound("House5", -22, lambda: far(mix(*[(at, cut(405112, BOOT[k], BOOT[k] + .36, .7)) for k, at in ((0, 0), (1, .84), (2, 1.66), (4, 2.55))]), 340))
sound("House6", -22, lambda: far(mix(*[(at, cut(405112, BOOT[k], BOOT[k] + .36, .66)) for k, at in ((1, 0), (4, .9), (5, 1.84), (0, 4.3))]), 300))
sound("House7", -23, lambda: far(cut(221650, 2.8, 6.4, .72, 40, 2000, fall=.5), 620))
sound("House8", -26, lambda: far(cut(164494, .8, 1.9, .62, 80, 2400, fall=.3), 1300))

# Voices. Leo is small and close, Mira is heard through a wall, without the hiss of a whisper, because this voice talks the most, there is more than one Brandt, and the Champion hardly has a voice.
LEO = (((.70, 1.02), (1.95, 2.22)), ((3.22, 3.52), (.98, 1.25)), ((4.0, 4.32),), ((2.55, 2.84), (1.33, 1.60)), ((1.66, 1.92), (3.76, 4.05), (.70, .92)))
MIRA = (((1.25, 1.62), (4.19, 4.42)), ((2.11, 2.34), (3.10, 3.36)), ((1.40, 1.62), (1.93, 2.1)), ((2.84, 3.1), (1.25, 1.5), (2.35, 2.6)))
BRANDT = ((193809, 2.35, 3.5), (193809, 3.9, 5.1), (193810, 3.3, 4.4), (193811, 2.1, 3.2), (193812, 2.5, 3.6))
for n, spans in enumerate(LEO):
    sound(f"VoiceLeo{n + 1}", -25, lambda spans=spans: room(words(264051, spans, 1.3, .03, 300, 4600), -20, .3))
for n, spans in enumerate(MIRA):
    sound(f"VoiceMira{n + 1}", -30, lambda spans=spans: room(words(271633, spans, .86, .05, 180, 1700), -17, .35, 1500))
sound("VoiceMira5", -33, lambda: room(cut(394732, .3, 1.35, .9, 200, 2200, rise=.2, fall=.4), -17, .35, 1500))
for n, (number, start, end) in enumerate(BRANDT):
    sound(f"VoiceBrandt{n + 1}", -25, lambda number=number, start=start, end=end: room(cut(number, start, end, .8, 180, 4200, rise=.1, fall=.25), -12, .7, 1800))
for n, (number, start, end, pitch) in enumerate(((396048, .35, 1.45, .62), (396048, 1.5, 2.1, .5), (429331, 1.0, 1.9, .6), (398944, .25, 1.5, .6), (429331, 1.7, 2.7, .56))):
    sound(f"VoiceChampion{n + 1}", -24, lambda number=number, start=start, end=end, pitch=pitch: room(cut(number, start, end, pitch, 110, 2600, rise=.12, fall=.35), -11, .9, 1300))

# What is always there. These repeat.
sound("Wind", -27, lambda: loop([cut(45642, .3, 10.9, .8, 60, 1800, rise=0, fall=0), cut(113175, .2, 7.7, .85, 50, 1500, rise=0, fall=0), cut(113173, .2, 11.0, .75, 50, 1500, rise=0, fall=0)], 3))
sound("WindOutside", -23, lambda: loop([cut(29530, .9, 11.6, .9, 60, 5000, rise=0, fall=0), cut(45642, .3, 10.9, 1, 70, 3000, rise=0, fall=0), cut(29530, 1.5, 11.4, .72, 60, 4000, rise=0, fall=0)], 3.5))
sound("Hush", -32, lambda: loop([cut(113176, .2, 7.4, .42, 28, 190, rise=0, fall=0), cut(113173, .2, 11, .46, 28, 170, rise=0, fall=0)], 4))
sound("Fire", -27, lambda: loop([cut(418274, .1, 17.8, .9, 60, 6500, rise=0, fall=0)], 1.5))


def level(a):
    n = int(.05 * RATE)
    a = np.pad(a, (0, max(0, n - len(a))))
    return np.sqrt(np.convolve(a ** 2, np.ones(n) / n, "valid")[::64].max())


def save(name):
    loudness, make = SOUNDS[name]
    a = make()
    top = np.abs(a).max()
    if name not in ("Wind", "WindOutside", "Hush", "Fire"):
        last = np.nonzero(np.abs(a) > top * .002)[0][-1]
        a = fade(a[:last + 1], .001, .03)
    a = a * db(loudness) / level(a)
    peak = np.abs(a).max()
    if peak > .9:  # soft ceiling, so hard hits keep their weight without clipping
        a = np.where(np.abs(a) > .6, np.sign(a) * (.6 + .32 * np.tanh((np.abs(a) - .6) / .32)), a)
    with wave.open(os.path.join(OUT, name + ".wav"), "wb") as file:
        file.setnchannels(1); file.setsampwidth(2); file.setframerate(RATE)
        file.writeframes((a * 32767).astype("<i2").tobytes())
    return len(a) / RATE, 20 * np.log10(level(a)), np.abs(a).max()


if __name__ == "__main__":
    os.makedirs(OUT, exist_ok=True)
    for name in sys.argv[1:] or SOUNDS:
        print(name, "%.2f s  %.0f dB  peak %.2f" % save(name))
    if len(sys.argv) == 1:
        print("recordings:", *sorted(used))
