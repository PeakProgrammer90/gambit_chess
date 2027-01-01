"""Makes every sound of the game from scratch. Run: python3 AudioSources/make_sounds.py
Wood, breath and wind in an old house. Most sounds carry a little of the room they are in. No recordings are used.
Every sound has its own seed, so changing one leaves the others as they are."""
import math, multiprocessing, os, random, struct, wave

RATE = 44100
OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "../Assets/_Project/Audio")
rnd = random.Random(8)


def silence(seconds):
    return [0.0] * int(seconds * RATE)


def add(base, sound, at=0.0, gain=1.0):
    start = int(at * RATE)
    base.extend([0.0] * max(0, start + len(sound) - len(base)))
    for i, value in enumerate(sound):
        base[start + i] += value * gain
    return base


def low_pass(sound, cutoff):
    k = 1 - math.exp(-2 * math.pi * cutoff / RATE)
    y, out = 0.0, []
    for value in sound:
        y += k * (value - y)
        out.append(y)
    return out


def high_pass(sound, cutoff):
    return [a - b for a, b in zip(sound, low_pass(sound, cutoff))]


def noise(seconds, decay):
    return [rnd.uniform(-1, 1) * math.exp(-i / RATE / decay) for i in range(int(seconds * RATE))]


def ring(freq, seconds, decay, bend=0.0):
    """One vibrating mode. Bend lets the pitch drop while it fades."""
    phase, out = 0.0, []
    for i in range(int(seconds * RATE)):
        t = i / RATE
        phase += 2 * math.pi * freq * (1 + bend * math.exp(-t / .03)) / RATE
        out.append(math.sin(phase) * math.exp(-t / decay))
    return out


def knock(freq, seconds=.22, hardness=2600, size=1.0):
    """Wood on wood: three uneven modes and a short tick from the contact."""
    out = silence(seconds)
    for ratio, gain, decay in ((1, 1, .045), (2.31, .55, .026), (3.87, .3, .014), (5.6, .14, .008)):
        add(out, ring(freq * ratio, seconds, decay * size, .12), gain=gain)
    return add(out, low_pass(noise(.03, .004), hardness), gain=1.4)


def bell(freq, seconds, decay, modes=((1, 1, 1), (2.0, .5, .7), (2.4, .4, .5), (3.0, .25, .4), (4.5, .15, .2))):
    out = silence(seconds)
    for ratio, gain, length in modes:
        add(out, ring(freq * ratio, seconds, decay * length), gain=gain)
    return out


def pluck(freq, seconds=1.6):
    """A music box tooth. Every tooth is a little out of tune."""
    freq *= 2 ** (rnd.uniform(-.25, .25) / 12)
    out = silence(seconds)
    for ratio, gain, length in ((1, 1, .5), (1.013, .5, .45), (2.02, .25, .25), (5.4, .2, .05)):
        add(out, ring(freq * ratio, seconds, length), gain=gain)
    return add(out, low_pass(noise(.01, .002), 4000), gain=.4)


def resonate(source, tracks):
    """Filters a sound through resonances that may move. A track is (frequency at a time from 0 to 1, width, gain)."""
    out = [0.0] * len(source)
    for freq, width, gain in tracks:
        r, y1, y2 = math.exp(-math.pi * width / RATE), 0.0, 0.0
        a = 0.0
        for i, value in enumerate(source):
            if i % 64 == 0:
                a = 2 * r * math.cos(2 * math.pi * freq(i / len(source)) / RATE)
            y = value * (1 - r) + a * y1 - r * r * y2
            y1, y2 = y, y1
            out[i] += y * gain
    return out


def still(freq):
    return lambda t: freq


def in_room(sound, size=1.0, wet=.35, tail=.8, dull=2200):
    """Echoes of a wooden room. Size 1 is the cabin, bigger is a cellar."""
    dry = sound + [0.0] * int(tail * RATE)
    out = [0.0] * len(dry)
    for delay in (.0297, .0371, .0411, .0437):
        n = int(delay * size * RATE)
        back = 10 ** (-3 * delay * size / max(.15, tail * 1.3))
        k = 1 - math.exp(-2 * math.pi * dull / RATE)
        line, low = [0.0] * n, 0.0
        for i, value in enumerate(dry):
            echo = line[i % n]
            low += k * (echo - low)
            line[i % n] = value + low * back
            out[i] += echo * .25
    for delay in (.005, .0017):
        n = int(delay * size * RATE)
        line = [0.0] * n
        for i, value in enumerate(out):
            held = line[i % n]
            line[i % n] = value + held * .6
            out[i] = held - value * .6
    return [a + b * wet * 2 for a, b in zip(dry, out)]


def backwards(sound):
    return sound[::-1]


def shaped(sound, rise, fall):
    n = len(sound)
    up, down = max(1, int(rise * RATE)), max(1, int(fall * RATE))
    return [v * min(1, i / up) * min(1, (n - i) / down) for i, v in enumerate(sound)]


def creak(seconds, start, end, tone=1.0, rough=.35):
    """Old wood under load: it sticks and slips, faster or slower as it goes."""
    slip = silence(.09)
    for freq, gain, decay in ((172, .8, .018), (388, 1, .013), (731, .7, .009), (1290, .35, .005)):
        add(slip, ring(freq * tone, .09, decay), gain=gain)
    out, at = silence(seconds + .1), 0.0
    while at < seconds:
        p = at / seconds
        add(out, slip, at, rnd.uniform(.35, 1) * math.sin(math.pi * min(1, p * .94 + .05)) ** .6)
        at += 1 / (start + (end - start) * p) * rnd.uniform(1 - rough, 1 + rough)
    return out


VOWELS = ((700, 1150), (420, 1950), (480, 850), (330, 720), (600, 1650), (360, 2150))


def whisper(size, voiced=0.0, pitch=0.0, parts=3, slow=1.0):
    """Words that cannot be made out: breath through a mouth that keeps moving. Size is how small the speaker is."""
    out = silence(.02)
    at = 0.0
    now = rnd.choice(VOWELS)
    for k in range(parts):
        then = rnd.choice([v for v in VOWELS if v != now])
        length = rnd.uniform(.15, .27) * slow
        n = int(length * RATE)
        phase, source = 0.0, []
        for i in range(n):
            p = i / n
            phase = (phase + pitch * (1 - .12 * p) * (1 + rnd.uniform(-.02, .02)) / RATE) % 1
            throat = (1 - 2 * phase) * voiced if pitch else 0
            source.append((rnd.uniform(-1, 1) * (1 - voiced) + throat) * math.sin(math.pi * p) ** .7)
        glide = lambda a, b: (lambda p: (a + (b - a) * p) * size)
        said = resonate(source, ((glide(now[0], then[0]), 110, 1), (glide(now[1], then[1]), 170, 1.5), (glide(2700, 2900), 260, .9)))
        add(out, said, at, rnd.uniform(.7, 1))
        at += length * .82
        if rnd.random() < .6:  # a hiss or a click of the tongue between two syllables
            if rnd.random() < .6:
                add(out, shaped(resonate(noise(.11, 1e9), ((still(5200 * size ** .5), 1700, 1),)), .03, .06), at - .03, .55)
            else:
                add(out, high_pass(noise(.02, .004), 1800), at, .10)
            at += .05
        now = then
    return out


def breath(seconds, size, inward):
    """In through the nose, or out through an open mouth."""
    track = (lambda p: (900 + 700 * p) * size) if inward else (lambda p: (900 - 420 * p) * size)
    source = [v * math.sin(math.pi * (i / RATE / seconds)) ** 1.6 for i, v in enumerate(noise(seconds, 1e9))]
    return resonate(source, ((track, 420, 1), (still(2500 * size), 900, .35)))


def croak(seconds, rate, size):
    """A throat that opens one pulse at a time."""
    source, until = [], 0
    for i in range(int(seconds * RATE)):
        until -= 1
        source.append(0.0)
        if until <= 0:
            source[-1] = rnd.uniform(14, 26)
            until = int(RATE / (rate * rnd.uniform(.72, 1.3)))
    now, then = rnd.sample(VOWELS[:4], 2)
    glide = lambda a, b: (lambda p: (a + (b - a) * p) * size)
    return shaped(resonate(source, ((glide(now[0], then[0]), 90, 1), (glide(now[1], then[1]), 150, .5), (still(95), 40, 1.2))), .12, .3)


def loop(sound, overlap):
    """Fades the end into the beginning, so the sound can repeat without a click."""
    n = int(overlap * RATE)
    body = sound[n:]
    for i in range(n):
        mix = i / n
        body[len(body) - n + i] = body[len(body) - n + i] * math.cos(mix * math.pi / 2) + sound[i] * math.sin(mix * math.pi / 2)
    return body


def wind(seconds):
    """Hollow, with two gaps in the wall that whistle when a gust comes."""
    source = noise(seconds, 1e9)
    gust = lambda t: .42 + .34 * math.sin(t * .63) + .24 * math.sin(t * 1.37 + 1)
    blown = [v * (.12 + max(0, gust(i / RATE))) for i, v in enumerate(source)]
    out = resonate(blown, ((lambda p: 190 + 190 * gust(p * seconds), 70, 1), (lambda p: 610 + 150 * gust(p * seconds + .4), 16, .32), (lambda p: 934 + 210 * gust(p * seconds + 1.1), 14, .16)))
    return add(out, low_pass(low_pass(source, 110), 110), gain=.9)


def hush(seconds):
    """The house itself: nearly nothing, low, and never quite steady."""
    source = noise(seconds, 1e9)
    out = resonate(source, ((lambda p: 49 + 1.2 * math.sin(p * 17), 2.5, 1), (lambda p: 73.5 + 1.5 * math.sin(p * 11 + 2), 3, .6), (still(139), 5, .16)))
    return add(out, low_pass(low_pass(source, 70), 70), gain=.3)


def fire(seconds):
    out = [value * .5 for value in low_pass(low_pass(noise(seconds, 1e9), 190), 400)]
    for _ in range(int(seconds * 3.2)):
        crack = low_pass(high_pass(noise(.03, rnd.uniform(.001, .006)), 700), 3800)
        add(out, crack, rnd.uniform(0, seconds - .05), rnd.uniform(.06, .5) ** 1.6)
    return out


LOOPS = ("Wind", "Fire", "Hush")


def save(name, sound, peak):
    top = max(abs(v) for v in sound) or 1
    if name not in LOOPS:
        while len(sound) > 400 and abs(sound[-1]) < top * .0012:
            sound.pop()
        fade = min(1600, len(sound) // 4)
        for i in range(fade):
            sound[-1 - i] *= i / fade
        for i in range(24):
            sound[i] *= i / 24
    with wave.open(os.path.join(OUT, name + ".wav"), "wb") as file:
        file.setnchannels(1); file.setsampwidth(2); file.setframerate(RATE)
        file.writeframes(b"".join(struct.pack("<h", int(v / top * peak * 32767)) for v in sound))


SOUNDS = {}


def sound(name, peak, make):
    SOUNDS[name] = (peak, make)


def topple(i):
    """A captured piece is hit, falls over and rolls until something stops it."""
    fall = knock(250 - 24 * i, .3, 1700, 1.5)
    at = .09
    for bounce in range(6):
        add(fall, knock(rnd.uniform(330, 520), .12, 1900), at, .5 * .72 ** bounce)
        at += .105 * .83 ** bounce + rnd.uniform(0, .025)
    return in_room(fall, 1.1, .3, .5)


def knocks(times, freq, dull):
    """Somebody at a door that is not yours."""
    out = silence(.1)
    for at in times:
        add(out, knock(freq * rnd.uniform(.97, 1.03), .3, 900, 1.7), at, rnd.uniform(.8, 1))
    return in_room(low_pass(low_pass(out, dull), dull), 1.9, .9, 1.6, 900)


def footsteps(times):
    """Above the ceiling, where there is no room."""
    out = silence(.1)
    for at in times:
        add(out, add(knock(92 * rnd.uniform(.94, 1.06), .3, 500, 2.0), creak(.16, 34, 22, .6), .07, .10), at, rnd.uniform(.7, 1))
    return in_room(low_pass(low_pass(out, 420), 600), 1.6, .7, 1.1, 700)


def dragged():
    """Something heavy, a short way."""
    rub = [v * (.45 + .55 * abs(math.sin(i / RATE * 23 + math.sin(i / RATE * 7)))) for i, v in enumerate(noise(1.9, 1e9))]
    out = shaped(resonate(rub, ((still(128), 60, 1), (still(310), 120, .5), (still(620), 200, .2))), .25, .5)
    return in_room(add(out, knock(84, .4, 500, 2.2), 1.82, .05), 1.8, .7, 1.3, 800)


def rattle():
    out = silence(.1)
    for at in (0, .09, .155, .27, .33):
        add(out, add(knock(205, .2, 1500, 1.1), low_pass(ring(1830, .06, .012), 4200), gain=.3), at + rnd.uniform(0, .012), rnd.uniform(.55, 1))
    return in_room(out, 1.2, .35, .6)


def latch():
    out = add(knock(640, .1, 3200, .5), knock(310, .2, 1800, 1.1), .075, 1.1)
    return in_room(add(out, ring(1420, .1, .016), .078, .22), 1.5, .5, 1.0)


def open_door():
    out = add(knock(560, .1, 2600, .5), creak(1.25, 26, 92, .9, .2), .16, .42)
    return in_room(add(out, creak(.5, 60, 24, .74, .3), 1.35, .26), 1.3, .45, .9)


def snow_step():
    out = silence(.3)
    for k in range(26):
        p = k / 26
        add(out, high_pass(low_pass(noise(.02, .005), 2100 - 900 * p), 260), p * .2 + rnd.uniform(0, .01), rnd.uniform(.3, 1) * math.sin(math.pi * (p * .8 + .15)))
    return add(out, low_pass(noise(.1, .035), 210), gain=1.1)


def sink(semitones, seconds):
    """A held note that loses its strength."""
    out = silence(seconds)
    for semitone in semitones:
        base, phase = 110 * 2 ** (semitone / 12), 0.0
        for i in range(int(seconds * RATE)):
            p = i / RATE / seconds
            phase += math.tau * base * (1 - .17 * p * p) * (1 + .004 * math.sin(i / RATE * 9 + semitone)) / RATE
            out[i] += (math.sin(phase) + .35 * math.sin(phase * 2.01) + .12 * math.sin(phase * 3.02)) * min(1, p * 14) * (1 - p) ** 1.3
    return out


def music_box(notes, step):
    """Runs down and stops before the last note."""
    out, at = silence(.1), 0.0
    for note in notes:
        if note is not None:
            add(out, pluck(440 * 2 ** (note / 12)), at + rnd.uniform(0, .02), rnd.uniform(.75, 1))
        at += step
        step *= 1.085
    return out


def many(count, make):
    """Several people who nearly say the same thing at the same time."""
    out = silence(.1)
    for k in range(count):
        add(out, make(), k * rnd.uniform(.05, .11), 1 - .18 * k)
    return out


for n, freq in enumerate((262, 291, 236)):
    sound("Move%d" % (n + 1), .5, lambda freq=freq: in_room(knock(freq, .24, 1900, 1.2), 1, .25, .35))
for n, freq in enumerate((168, 187)):
    sound("Place%d" % (n + 1), .7, lambda freq=freq: in_room(add(knock(freq, .34, 1300, 1.8), knock(freq * 1.6, .1, 1500), .06, .22), 1.1, .3, .5))
for n in range(3):
    sound("Topple%d" % (n + 1), .75, lambda n=n: topple(n))
    sound("Shot%d" % (n + 1), .4, lambda n=n: in_room(add(low_pass(high_pass(noise(.09, .016), 700), 4200), knock(520 + 60 * n, .1, 2000, .7), gain=.7), .8, .2, .3))
sound("Bomb", .85, lambda: in_room(add(ring(52, .8, .22, 1.5), low_pass(noise(.5, .09), 620), gain=1.6), 1.7, .45, 1.0, 900))
sound("Stomp", .8, lambda: in_room(add(ring(63, .5, .13, 1.0), knock(134, .3, 900, 1.6), gain=.8), 1.3, .35, .7, 1200))
sound("Line", .7, lambda: in_room(add(add(low_pass(noise(.3, .06), 1700), creak(.3, 120, 50, .8), gain=.5), ring(84, .4, .11, .8), gain=.7), 1.3, .35, .6))
sound("Freeze", .7, lambda: add(in_room(add(high_pass(noise(.05, .004), 2000), creak(.5, 95, 18, 2.3, .5), .02, .4), 1.5, .5, 1.2), shaped(add(ring(1244, 1.6, .8), ring(1262, 1.6, .8)), .3, .5), .1, .05))
sound("Promote", .55, lambda: add(backwards(bell(155.6, 1.2, .45)), in_room(add(bell(164.8, 1.0, .3), knock(120, .3, 900, 1.8)), 1.5, .5, 1.1), 1.18, .8))
sound("Tick", .35, lambda: in_room(add(knock(610, .08, 2600, .7), knock(183, .1, 900, .8), .004, .5), 1.2, .22, .3))
sound("Press", .6, lambda: in_room(add(knock(390, .1, 1900, .8), knock(262, .14, 1500, .9), .06, .8), 1, .25, .4))
sound("Wave", .55, lambda: in_room(low_pass(bell(233, 2.6, .9), 1500), 2.1, .8, 2.0, 1100))
sound("Check", .85, lambda: in_room(add(add(bell(98, 2.2, .8), ring(49, 1.6, .6), gain=.9), creak(1.1, 20, 44, .55), .15, .22), 1.8, .5, 1.6, 1000))
sound("Boss", .85, lambda: in_room(add(add(bell(65.4, 3.2, 1.3), bell(69.3, 3.2, 1.2), .5, .8), creak(2.0, 12, 34, .45), .7, .30), 2.0, .6, 2.2, 900))
sound("Buy", .35, lambda: in_room(add(knock(820, .09, 2600, .5), bell(1180, .25, .04), .03, .35), 1, .25, .35))
sound("Refuse", .55, lambda: in_room(add(knock(112, .2, 700, 1.3), knock(98, .2, 700, 1.3), .13, .9), 1.2, .3, .4))
sound("Won", .6, lambda: in_room(music_box((3, 7, 10, 7, 3, 7, 12, 10, 7, None, 3, 7, 10), .26), 1.4, .4, 1.4, 1800))
sound("Lost", .65, lambda: in_room(add(sink((-9, -8.7, -2), 3.6), sink((-21,), 3.6), .5, 1.1), 2.0, .5, 1.6, 800))
for n, freq in enumerate((104, 117)):
    sound("Step%d" % (n + 1), .4, lambda freq=freq: in_room(add(add(knock(freq, .18, 620, 1.1), low_pass(noise(.06, .014), 1100), gain=.35), creak(.14, 40, 26, .8), .05, .05), 1.2, .3, .4, 1200))
    sound("SnowStep%d" % (n + 1), .5, snow_step)
sound("DoorOpen", .7, open_door)
sound("DoorLocked", .6, rattle)
sound("DoorUnlocked", .6, latch)
sound("House1", .6, lambda: in_room(creak(1.5, 9, 31, .62), 1.8, .7, 1.4, 1000))
sound("House2", .6, lambda: in_room(creak(1.1, 38, 11, .8), 1.8, .7, 1.4, 1100))
sound("House3", .7, lambda: knocks((0, .62, 1.24), 131, 520))
sound("House4", .7, lambda: knocks((0, .21, 1.5), 118, 380))
sound("House5", .8, lambda: footsteps((0, .68, 1.33, 2.04)))
sound("House6", .8, lambda: footsteps((0, .74, 1.45, 2.2, 3.9)))
sound("House7", .6, dragged)
sound("House8", .5, lambda: in_room(low_pass(breath(1.9, .8, False), 1300), 2.0, .8, 1.5, 900))
for n in range(5):
    k = n + 1
    sound("VoiceLeo%d" % k, .5, lambda: in_room(whisper(1.28, .22, 262, rnd.choice((2, 3)), 1.05), .9, .3, .4))
    sound("VoiceMira%d" % k, .5, lambda n=n: in_room(breath(.55, 1.05, True) if n == 4 else whisper(1.06, 0, 0, 3, .92), .7, .22, .3))
    sound("VoiceBrandt%d" % k, .5, lambda: in_room(many(3, lambda: whisper(rnd.uniform(.82, .98), .14, rnd.uniform(84, 104), 3, 1.15)), 1.5, .5, .8))
    sound("VoiceChampion%d" % k, .5, lambda n=n: in_room(add(breath(1.1, .72, n % 2 == 1), croak(.95, 31, .74), .08, .9), 2.1, .6, 1.3, 1300))
sound("Wind", .5, lambda: loop(wind(19), 3))
sound("Fire", .4, lambda: loop(fire(12), 1.5))
sound("Hush", .5, lambda: loop(hush(19), 4))


def work(name):
    peak, make = SOUNDS[name]
    rnd.seed(name)
    save(name, make(), peak)


if __name__ == "__main__":
    os.makedirs(OUT, exist_ok=True)
    with multiprocessing.get_context("fork").Pool(6) as pool:
        pool.map(work, SOUNDS, 1)
