"""Makes every sound of the game from scratch. Run: python3 AudioSources/make_sounds.py
Everything is short, dry and wooden, to match the carved look. No recordings are used."""
import math, os, random, struct, wave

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


def pluck(freq, seconds=.9):
    """A music box tooth."""
    out = silence(seconds)
    for ratio, gain, length in ((1, 1, .35), (2.01, .3, .2), (5.4, .25, .05)):
        add(out, ring(freq * ratio, seconds, length), gain=gain)
    return add(out, low_pass(noise(.01, .002), 5000), gain=.4)


def tune(notes, step):
    out = silence(.1)
    for i, note in enumerate(notes):
        for semitone in note if isinstance(note, tuple) else (note,):
            if semitone is not None:
                add(out, pluck(440 * 2 ** (semitone / 12)), i * step + rnd.uniform(0, .012))
    return out


def syllable(vowel, length, glide):
    """A carved mouth: a rough buzz through two resonances. The game changes the pitch per opponent."""
    first, second = vowel
    phase, buzz = 0.0, []
    count = int(length * RATE)
    for i in range(count):
        t = i / count
        phase = (phase + 150 * (1 + glide * (t - .4) + .03 * math.sin(i / RATE * 40)) / RATE) % 1
        buzz.append((1 - 2 * phase + rnd.uniform(-.15, .15)) * min(1, t * 9) * min(1, (1 - t) * 3.2))
    out = [0.0] * count
    for freq, gain, width in ((first, 1, 90), (second, .6, 130), (2500, .18, 220)):
        r = math.exp(-math.pi * width / RATE)
        a, b, y1, y2 = 2 * r * math.cos(2 * math.pi * freq / RATE), -r * r, 0.0, 0.0
        for i, value in enumerate(buzz):
            y = value * (1 - r) + a * y1 + b * y2
            y1, y2 = y, y1
            out[i] += y * gain
    return add(out, knock(620, .05, size=.4), gain=.05)


def loop(sound, overlap):
    """Fades the end into the beginning, so the sound can repeat without a click."""
    n = int(overlap * RATE)
    body = sound[n:]
    for i in range(n):
        mix = i / n
        body[len(body) - n + i] = body[len(body) - n + i] * math.cos(mix * math.pi / 2) + sound[i] * math.sin(mix * math.pi / 2)
    return body


def wind(seconds):
    source, y1, y2, out = noise(seconds, 1e9), 0.0, 0.0, []
    for i, value in enumerate(source):
        t = i / RATE
        gust = .5 + .3 * math.sin(t * .9) + .2 * math.sin(t * 2.17 + 1)
        freq = 240 + 330 * gust
        r = .992
        y = value * .02 + 2 * r * math.cos(2 * math.pi * freq / RATE) * y1 - r * r * y2
        y1, y2 = y, y1
        out.append(y * (.25 + gust))
    return add(out, low_pass(source, 160), gain=1.2)


def fire(seconds):
    out = [value * .25 for value in low_pass(noise(seconds, 1e9), 260)]
    for _ in range(int(seconds * 9)):
        crack = high_pass(noise(.03, rnd.uniform(.001, .006)), 900)
        add(out, crack, rnd.uniform(0, seconds - .05), rnd.uniform(.08, .5) ** 1.5)
    return out


def save(name, sound, peak):
    top = max(abs(v) for v in sound) or 1
    fade = min(200, len(sound))
    if name not in ("Wind", "Fire"):
        for i in range(fade):
            sound[-1 - i] *= i / fade
    with wave.open(os.path.join(OUT, name + ".wav"), "wb") as file:
        file.setnchannels(1); file.setsampwidth(2); file.setframerate(RATE)
        file.writeframes(b"".join(struct.pack("<h", int(v / top * peak * 32767)) for v in sound))


os.makedirs(OUT, exist_ok=True)
for i, freq in enumerate((410, 455, 372)):
    save("Move%d" % (i + 1), knock(freq), .5)
for i, freq in enumerate((260, 292)):
    save("Place%d" % (i + 1), add(knock(freq, .3, 1800, 1.5), knock(freq * 1.6, .1), .055, .25), .7)
for i in range(3):
    # A captured piece is hit, topples over and rolls.
    fall = knock(330 - 30 * i, .3, size=1.3)
    at = .07
    for bounce in range(6):
        add(fall, knock(rnd.uniform(480, 720), .12), at, .5 * .72 ** bounce)
        at += .085 * .8 ** bounce + rnd.uniform(0, .02)
    save("Topple%d" % (i + 1), fall, .75)
for i in range(3):
    save("Shot%d" % (i + 1), add(high_pass(noise(.07, .012), 1200), knock(880 + 90 * i, .08, size=.5), gain=.7), .4)
save("Bomb", add(ring(74, .5, .14, 1.4), low_pass(noise(.4, .07), 900), gain=1.6), .85)
save("Stomp", add(ring(92, .35, .08, .9), knock(210, .25, 1200, 1.2), gain=.8), .8)
save("Line", add(add(low_pass(noise(.25, .05), 2400), knock(190, .3, size=1.8)), ring(120, .3, .08, .8), gain=.7), .7)
save("Freeze", add(bell(196, 1.8, .7), bell(207.6, 1.8, .7), .015, .9), .7)
save("Promote", tune((3, 7, 10, 15), .07), .5)
save("Tick", knock(1500, .05, 6000, .35), .3)
save("Press", add(knock(700, .08, size=.5), knock(520, .1, size=.6), .045, .8), .6)
save("Wave", bell(587, 1.6, .55), .55)
save("Check", add(bell(147, 2.0, .8), ring(73.5, 1.2, .4), gain=.8), .85)
save("Boss", add(bell(98, 3.0, 1.2), bell(103.8, 3.0, 1.1), .35, .8), .85)
save("Buy", add(bell(2100, .3, .06), bell(2640, .3, .07), .05, .8), .3)
save("Refuse", add(knock(170, .15, 900), knock(150, .15, 900), .09, .9), .55)
save("Won", tune(((-9, 3), 7, (-2, 10), 7, (-9, 15), None, (3, 7, 15, 19)), .17), .6)
save("Lost", tune(((-9, 3), 2, (-10, 0), -2, (-14, -5, -2), None, (-21, -9)), .27), .6)
for i, freq in enumerate((140, 158)):
    save("Step%d" % (i + 1), add(knock(freq, .14, 800, .8), low_pass(noise(.06, .014), 1500), gain=.4), .4)
for i, (vowel, length, glide) in enumerate((((700, 1150), .14, -.2), ((420, 1900), .12, .15), ((480, 850), .15, -.1), ((330, 700), .13, .2), ((600, 1650), .11, -.3))):
    save("Murmur%d" % (i + 1), syllable(vowel, length, glide), .5)
save("Wind", loop(wind(15), 3), .5)
save("Fire", loop(fire(10), 1.5), .5)
