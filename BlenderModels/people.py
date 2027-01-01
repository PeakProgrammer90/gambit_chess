"""The player, the only human in the cabin: tired, thin and wrapped in a coat that has seen many winters.

All measures are metres. The character looks along -Y.
"""
import math
import random

from mathutils import Vector, noise

from carving import Carving
from shapes import group

COAT, SKIN, HAIR, DARK, SHADOW = ("person_" + n for n in ("coat", "skin", "hair", "dark", "shadow"))
HIP, SHOULDER, NECK = .86, 1.355, 1.43
GROUND = .03   # the soles stay clear of the gaps in the floor
SEAT = -.36    # how much lower the hips are on a chair
TABLE = .80    # height of a hand that rests on a table
SKIRT = .80    # below this height the coat is split and swings with the legs


def shell(s, levels, ink, start=0.0, end=math.tau, seg=28, thick=.0, ragged=.0):
    """Cloth around the body: (height, half width, half depth, shift back, depth of the folds).

    Angles run from the front over the left side to the back. An open shell needs a thickness.
    """
    closed = end - start > math.tau - .01
    count = seg if closed else seg + 1

    def ring(level, inset):
        z, rx, ry, back, fold = level
        points = []
        for i in range(count):
            a = start + (end - start) * i / seg
            r = 1 + fold * (math.cos(a * 7 + 1) + .6 * math.cos(a * 11)) - inset / max(rx, ry)
            tear = ragged * noise.noise((math.cos(a) * 4, math.sin(a) * 4, 3)) if level is levels[0] else 0
            points.append(Vector((math.sin(a) * rx * r, -math.cos(a) * ry * r + back, z + tear)))
        return points

    outside = [ring(level, 0) for level in levels]
    if closed and not thick:
        s.rings(outside, ink)
        return
    inside = [ring(level, thick) for level in levels]
    rows = outside + inside[::-1]
    verts = [v for row in rows for v in row]
    k = len(rows)
    faces = [(r * count + i, r * count + (i + 1) % count, ((r + 1) % k) * count + (i + 1) % count, ((r + 1) % k) * count + i)
             for r in range(k) for i in range(count if closed else count - 1)]
    if not closed:
        half = len(levels)
        for i in (0, count - 1):
            faces += [(r * count + i, (r + 1) * count + i, (k - 2 - r) * count + i, (k - 1 - r) * count + i) for r in range(half - 1)]
    s.add(verts, faces, ink)


def body(s, seated):
    upper = [(1.00, .158, .118, .010, .012), (1.16, .176, .124, .012, .008), (1.28, .188, .118, .018, .005), (1.345, .180, .105, .022, 0), (1.39, .125, .085, .022, 0), (1.43, .07, .065, .015, 0)]
    shell(s, [(SKIRT - (.06 if seated else .03), .182, .146, .010, .025), (.90, .166, .130, .010, .018)] + upper, COAT)
    # Where the coat is buttoned up, two edges lie over each other.
    s.rod([(.035, -.140, .80, .009), (.030, -.112, 1.00, .009), (.020, -.116, 1.16, .009), (.0, -.100, 1.30, .009)], DARK, 5, .6)
    for z, y in ((.90, -.136), (1.01, -.120), (1.12, -.124)):
        s.ball((-.015, y, z), (.013, .008, .013), DARK, seg=8)
    # The collar is turned up against the cold.
    shell(s, [(1.37, .084, .070, .018, 0), (1.43, .098, .094, .022, .01), (1.505, .112, .108, .026, .02)], COAT, .55, math.tau - .55, 22, .012, 0)
    for side in (-1, 1):
        s.slab([(side * .012, 1.20), (side * .095, 1.33), (side * .075, 1.42), (side * .040, 1.40)], .014, COAT, (0, -.108, 0), (-9, 0, side * -12))
    # A belt that is far too long for somebody this thin.
    shell(s, [(1.005, .168, .128, .010, .01), (1.045, .168, .128, .010, .01)], DARK, 0, math.tau, 28, .006)
    s.rod([(.05, -.128, 1.02, .016), (.075, -.150, .93, .015), (.07, -.152, .80, .012)], DARK, 6, .35)
    # A patch that somebody sewed on in a hurry.
    s.slab([(-.05, -.05), (.045, -.045), (.05, .04), (-.045, .05)], .008, DARK, (-.085, -.118, 1.215), (0, 8, -32))


def head(s):
    """The light never reaches the face, so there is nothing to see of it."""
    with s.melted(SHADOW, .009, .22):
        s.rod([(0, .025, 1.36, .046), (0, .010, 1.50, .043)], seg=12)
        s.ball((0, .010, 1.592), (.075, .088, .098))
        s.ball((0, -.018, 1.505), (.053, .060, .060))

    # Unwashed hair that hangs down to the collar and half over the face.
    rnd = random.Random(7)
    with s.melted(HAIR, .012, .30):
        s.ball((0, .022, 1.622), (.088, .100, .086))
        s.ball((0, .060, 1.560), (.080, .062, .080))
    for i in range(34):
        a = math.radians(62 + 236 * i / 33 + rnd.uniform(-4, 4))  # 0 is the face
        out, deep = math.sin(a), -math.cos(a)
        front = max(0, math.cos(a))
        low = 1.435 + .07 * front + rnd.uniform(-.075, .045)
        wide = rnd.uniform(.018, .027)
        s.rod([(out * .030, .020 + deep * .035, 1.708 + rnd.uniform(-.006, .008), wide * .7), (out * .083, .022 + deep * .094, 1.655, wide),
               (out * .103, .026 + deep * .112, 1.56, wide * .9), (out * (.092 + rnd.uniform(0, .050)), .026 + deep * (.108 + rnd.uniform(0, .035)), low, .003)], HAIR, 6, .55)
    for x, end, low, wide in ((-.030, -.056, 1.490, .020), (-.014, -.030, 1.530, .019), (.006, .004, 1.555, .018), (.024, .034, 1.520, .019), (.040, .062, 1.500, .020), (.052, .078, 1.465, .018), (-.052, -.078, 1.455, .019)):
        s.rod([(x * .6, -.030, 1.706, wide * .8), (x, -.088, 1.662, wide), (end, -.100 + abs(end) * .45, (1.64 + low) / 2, wide * .8), (end * 1.02, -.098 + abs(end) * .45, low, .002)], HAIR, 6, .5)


def hand(s, wrist, towards, inwards):
    """Thin fingers, blue from the cold. The thumb points inwards."""
    p = Vector(wrist)
    ahead = (Vector(towards) - p).normalized()
    thumb = Vector(inwards)
    thumb = (thumb - ahead * thumb.dot(ahead)).normalized()
    flat = ahead.cross(thumb)
    middle = p + ahead * .045
    s.rod([(*(p - ahead * .03), .021), (*(p + ahead * .01), .020)], SKIN, 8, round_it=False)
    with s.melted(SKIN, .007, .35):
        s.rod([(*(p + thumb * .006), .020), (*(middle + thumb * .012), .020), (*(middle + ahead * .03 + thumb * .016), .014)], seg=8, flat=.75)
        s.rod([(*(p - thumb * .006), .020), (*(middle - thumb * .012), .020), (*(middle + ahead * .03 - thumb * .018), .014)], seg=8, flat=.75)
    for i in range(4):
        q = middle + ahead * .032 + thumb * (.021 - i * .014)
        long = (.066, .074, .070, .054)[i]
        s.rod([(*q, .0080), (*(q + ahead * long * .5 + flat * .004), .0078), (*(q + ahead * long + flat * .020), .0055)], SKIN, 6)
    s.rod([(*(p + ahead * .025 + thumb * .018), .010), (*(p + ahead * .062 + thumb * .038), .0085), (*(p + ahead * .090 + thumb * .036), .006)], SKIN, 6)


def arm(s, side, seated):
    """The sleeves are too long and too wide."""
    drop = SEAT if seated else 0
    shoulder = Vector((side * .168, .018, SHOULDER))
    if seated:
        elbow, wrist = Vector((side * .285, -.16, TABLE + .05 - drop)), Vector((side * (.13 if side > 0 else .19), -.41, TABLE + .015 - drop))
        towards, inwards = wrist + Vector((-side * .05, -.1, -.005)), (-side, -.2, 0)
    else:
        elbow, wrist = Vector((side * .228, .030, 1.095)), Vector((side * .232, -.030, .850))
        towards, inwards = wrist + Vector((0, -.02, -.1)), (-side * .3, -1, 0)
    with s.melted(COAT, .016, .30):
        s.ball(shoulder, (.058, .060, .052))
        s.rod([(*shoulder, .055), (*shoulder.lerp(elbow, .5), .057), (*elbow, .050), (*elbow.lerp(wrist, .5), .051), (*wrist, .057)], seg=12)
    along = (wrist - elbow).normalized()
    s.rod([(*(wrist - along * .035), .061), (*(wrist + along * .010), .063)], DARK, 12, round_it=False)
    for t, bend in ((.25, .6), (.6, -.5)):  # creases
        q = elbow.lerp(wrist, t)
        across = along.cross(Vector((0, 1, 0) if not seated else (0, 0, 1))).normalized()
        face = across.cross(along) * (1 if (across.cross(along)).y < 0 or seated else -1)
        s.rod([(*(q + across * .038 + face * .036), .002), (*(q + face * .053 + along * .012 * bend), .005), (*(q - across * .038 + face * .036), .002)], DARK, 5, .5)
    hand(s, wrist + along * .015, towards, inwards)
    return shoulder


def leg(s, side, seated):
    hip = Vector((side * .082, .005, HIP))
    if seated:
        drop = -SEAT
        knee, ankle = Vector((side * .115, -.40, .525 + drop)), Vector((side * .120, -.42, .11 + drop))
        # The coat lies over the thighs.
        with s.melted(COAT, .018, .30):
            s.rod([(hip.x, .03, .505 + drop, .098), (*(hip.lerp(knee, .5) + Vector((0, 0, -.01))), .092), (*knee, .078)], seg=12)
            s.rod([(knee.x, knee.y + .02, knee.z, .074), (knee.x, knee.y - .012, knee.z - .13, .078)], seg=12)
    else:
        knee, ankle = Vector((side * .088, -.010, .47)), Vector((side * .092, .020, .11))
        s.rod([(*hip, .078), (*hip.lerp(knee, .5), .070), (*knee, .056)], DARK, 12)
        # Half of the split skirt of the coat.
        levels = [(.415, .232, .196, .014, .050), (.55, .214, .178, .012, .042), (.70, .192, .156, .010, .030), (.845, .168, .132, .010, .015)]
        first, last = (.06, math.pi - .05) if side > 0 else (math.pi + .05, math.tau - .06)
        shell(s, levels, COAT, first, last, 18, .010, .07)
    s.rod([(*knee, .056), (*knee.lerp(ankle, .5), .052), (*ankle, .046)], DARK, 12)
    foot = ankle.z - .11
    with s.melted(DARK, .014, .30):  # heavy boots
        s.rod([(ankle.x, ankle.y, foot + .27, .060), (ankle.x, ankle.y, foot + .12, .055), (ankle.x, ankle.y, foot + .05, .052)], seg=12)
        s.rod([(ankle.x, ankle.y + .030, foot + .042, .046), (ankle.x + side * .006, ankle.y - .070, foot + .046, .046), (ankle.x + side * .012, ankle.y - .150, foot + .036, .040)], seg=12, flat=.9)
    s.slab([(ankle.x - .046, foot), (ankle.x + .050, foot), (ankle.x + .050, foot + .018), (ankle.x - .046, foot + .018)], .255, DARK, (0, ankle.y - .055, 0))
    return hip


def person(name, seated):
    prefix = name + ("_Sitting" if seated else "_Standing")
    shift = (0, 0, SEAT if seated else GROUND)
    parts = {k: Carving(.11 * (i + 1)) for i, k in enumerate(("Body", "Head", "LeftArm", "RightArm", "LeftLeg", "RightLeg"))}
    body(parts["Body"], seated)
    head(parts["Head"])
    root = group(prefix)
    done = parts["Body"].finish(prefix + "_Body", (0, 0, HIP), root, 1, shift, .004, 9)
    parts["Head"].finish(prefix + "_Head", (0, .012, NECK), done, 1, shift, .0015, 20)
    for side, label in ((1, "Left"), (-1, "Right")):
        joint = arm(parts[label + "Arm"], side, seated)
        parts[label + "Arm"].finish(prefix + "_" + label + "Arm", joint, done, 1, shift, .003, 12)
        joint = leg(parts[label + "Leg"], side, seated)
        parts[label + "Leg"].finish(prefix + "_" + label + "Leg", joint, root, 1, shift, .003, 10)
    return root
