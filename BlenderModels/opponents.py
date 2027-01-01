"""The four opponents: carved chess pieces that sit at the table and play for themselves.

They are drawn in their own measure, with the table top at height 0, and look along -Y.
"""
import math
import random

from mathutils import Vector

from carving import BLACK, GLOW, GOLD, RED, SHADE, WOOD, Carving, old_piece, smooth
from shapes import group

SCALE, TABLE = .30, .75
PARTS = ("Body", "Head", "Eyes", "LeftArm", "RightArm")


def hand(s, at, towards, ink=WOOD, size=.32, side=1, curl=.8):
    """A small palm with four fingers that are far too long, and a thumb."""
    p = Vector(at)
    ahead = (Vector(towards) - p).normalized()
    across = ahead.cross(Vector((0, 0, 1))).normalized()
    up = across.cross(ahead)
    s.ball(p, (size * .52, size * .50, size * .34), ink, power=.85, seg=10)
    for i in range(4):
        b = p + across * (i - 1.5) * size * .27 + ahead * size * .34
        spread = across * (i - 1.5) * size * .16
        long = size * (1.0, 1.18, 1.12, .9)[i]
        knuckle = b + ahead * long * .55 + up * size * .34 + spread * .6
        tip = b + ahead * long * 1.25 - up * size * (.10 + .30 * curl) + spread
        s.rod([(*b, size * .13), (*b.lerp(knuckle, .9), size * .10)], ink, 6, round_it=False)
        s.rod([(*knuckle, size * .10), (*knuckle.lerp(tip, .7), size * .075), (*tip, size * .015)], ink, 6, round_it=False)
        s.ball(knuckle, size * .115, SHADE, seg=7)
    b = p - across * side * size * .42
    s.rod([(*b, size * .13), (*(b - across * side * size * .35 + ahead * size * .5 + up * size * .1), size * .10), (*(b - across * side * size * .2 + ahead * size * 1.0), size * .015)], ink, 6)


def teeth(s, line, tall, ink=WOOD, seed=1, depth=.07, turn=0.0):
    """A row of narrow, crooked teeth along (x, y, z) points. A negative height lets them hang down."""
    rnd = random.Random(seed)
    for a, b in zip(line, line[1:]):
        a, b = Vector(a), Vector(b)
        high = tall * rnd.uniform(.65, 1.2)
        s.block((a + b) / 2 + Vector((0, 0, high / 2)), ((b - a).length * .84, depth, abs(high)), ink,
                (rnd.uniform(-6, 6), rnd.uniform(-7, 7), turn + math.degrees(math.atan2(b.y - a.y, b.x - a.x))), .8 if high > 0 else 1)


def arm(s, shoulder, elbow, wrist, ink=WOOD, r=.17, joint=SHADE):
    """Two turned bars between ball joints, like on a puppet."""
    for a, b in ((shoulder, elbow), (elbow, wrist)):
        a, b = Vector(a), Vector(b)
        s.rod([(*a, r * .7), (*a.lerp(b, .15), r), (*a.lerp(b, .8), r * .85), (*b, r * .55)], ink, 9, round_it=False)
    for p in (shoulder, elbow, wrist):
        s.ball(p, r * .95, joint, seg=10)


def leo(p):
    """A pawn who wants to be a queen. Somebody nailed the crown to his head, and he has not stopped smiling since."""
    b, h, e = p["Body"], p["Head"], p["Eyes"]
    b.lathe(smooth([(-.98, 1.22), (-.75, .95), (-.3, .66), (.25, .44), (.72, .40)], 4), WOOD, seg=20)
    b.lathe([(-.98, 1.26), (-.80, 1.26), (-.76, 1.12)], SHADE, seg=20)
    for i, z in enumerate((.50, .60, .70)):  # a rope, tied much too tight
        b.hoop((0, 0, z), .45 + .03 * (i % 2), .060, SHADE, (4 - 3 * i, 3 * i - 3, 0), 20)
    b.rod([(-.20, -.44, .60, .055), (-.26, -.60, .30, .05), (-.20, -.62, -.10, .05), (-.24, -.66, -.26, .075), (-.25, -.68, -.40, .02)], SHADE, 7)

    h.ball((0, -.02, 1.76), (.98, .96, 1.06), WOOD, (0, 7, 0), 26)
    # Two holes, and something small and pale at the bottom of each.
    for x, z, w, t, lean in ((-.37, 1.96, .25, .34, 8), (.38, 2.02, .21, .28, -10)):
        h.ball((x, -.80, z), (w, .17, t), BLACK, (0, lean, 0), 16)
        h.rod([(x - w * .5, -.90, z - t * .8, .03), (x - w * .55, -.94, z - t * 1.5, .022), (x - w * .4, -.93, z - t * 2.2, .006)], BLACK, 5)
        h.rod([(x + w * .4, -.90, z - t * .8, .025), (x + w * .5, -.94, z - t * 1.3, .018), (x + w * .5, -.93, z - t * 1.8, .006)], BLACK, 5)
    for x, z, q in ((-.33, 1.90, .060), (.35, 2.08, .045)):
        e.ball((x, -.97, z), (q, .035, q), GLOW, seg=10)
    for side in (-1, 1):
        h.ball((side * .055, -.97, 1.60), (.030, .05, .060), BLACK, (0, side * 18, 0), 8)
    # The smile goes on where the face has already ended.
    face = lambda x, z: -.02 - .965 * math.sqrt(max(.02, 1 - (x / .98) ** 2 - ((z - 1.76) / 1.06) ** 2))
    span = [(-.82 + 1.64 * i / 18) for i in range(19)]
    top, low = (lambda x: 1.22 + .46 * x * x), (lambda x: 1.00 + .78 * x * x)
    for x0, x1 in zip(span, span[1:]):
        x, z = (x0 + x1) / 2, (top((x0 + x1) / 2) + low((x0 + x1) / 2)) / 2
        h.block((x, face(x, z) + .03, z), (x1 - x0 + .03, .12, top(x) - low(x) + .07), BLACK, (0, 0, math.degrees(math.atan2(face(x1, z) - face(x0, z), x1 - x0))))
    teeth(h, [(x, face(x, top(x)) - .035, top(x) + .02) for x in span[1:-1]], -.15, WOOD, 3)
    teeth(h, [(x, face(x, low(x)) - .035, low(x) - .02) for x in [v + .04 for v in span[1:-2]]], .12, WOOD, 5)
    h.rod([(.30, -.86, 2.42, .03), (.16, -.93, 2.22, .022), (.24, -.97, 2.02, .018), (.10, -.99, 1.82, .006)], BLACK, 5, round_it=False)
    crown(h, (.10, 0, 2.44), .76, .87, (.62, .46, .30, .22, .30, .46))
    for a in (-2.5, -1.9, -1.25, -.6, .5, 2.2):
        c, q = math.cos(a), math.sin(a)
        h.rod([(.10 + c * 1.02, q * 1.02, 2.66, .030), (.10 + c * .70, q * .70, 2.58, .024)], BLACK, 6)
        h.ball((.10 + c * 1.02, q * 1.02, 2.66), (.065, .065, .065), BLACK, seg=8)

    arm(p["RightArm"], (-.66, -.1, .42), (-1.36, -.5, .05), (-.98, -1.2, .22))
    hand(p["RightArm"], (-.92, -1.36, .20), (-.8, -2, .05), size=.32, side=-1, curl=.5)
    arm(p["LeftArm"], (.66, -.1, .42), (1.5, -.35, .45), (1.32, -1.0, 1.05))
    hand(p["LeftArm"], (1.28, -1.12, 1.2), (1.0, -1.5, 1.75), size=.32, side=1, curl=.9)
    return dict(Head=(0, 0, .85), Eyes=(0, -.86, 1.95), LeftArm=(.66, -.1, .42), RightArm=(-.66, -.1, .42))


def crown(s, at, low, high, points, repeat=6, thick=.05):
    """Cut from one strip of paper and glued at the back."""
    x, y, z = at
    n = len(points) * repeat
    rows = []
    for i in range(n):
        a = math.tau * i / n
        top = z + points[i % len(points)] + .06 * math.cos(a)
        c, q = math.cos(a), math.sin(a)
        rows.append([Vector((x + c * r, y + q * r, h)) for r, h in ((low, z), (high, top), (high - thick, top), (low - thick, z))])
    verts = [v for r in rows for v in r]
    s.add(verts, [(i * 4 + k, ((i + 1) % n) * 4 + k, ((i + 1) % n) * 4 + (k + 1) % 4, i * 4 + (k + 1) % 4) for i in range(n) for k in range(4)], GOLD)


def mira(p):
    """A knight. Most of the horse is gone, but she still counts your moves."""
    b, h, e = p["Body"], p["Head"], p["Eyes"]
    b.lathe(smooth([(-.98, 1.18), (-.75, .9), (-.35, .68), (-.1, .70)], 4), WOOD, seg=20)
    b.lathe([(-.98, 1.22), (-.80, 1.22), (-.76, 1.08)], SHADE, seg=20)
    b.lathe(smooth([(-.14, .70), (-.02, .86), (.1, .74), (.14, .5)], 3), SHADE, seg=20)
    with h.melted(WOOD, .045, .24):
        h.rod([(0, .15, .02, .50), (.0, .30, .7, .34), (.0, .24, 1.5, .28), (0, .02, 2.15, .32)], seg=14)
        h.ball((0, -.1, 2.42), (.38, .46, .42))
        h.rod([(0, -.25, 2.36, .34), (0, -.80, 1.98, .22), (0, -1.26, 1.66, .20)], seg=14)
        h.ball((0, -1.30, 1.62), (.23, .18, .17))
        for side in (-1, 1):
            h.rod([(side * .30, -.10, 2.60, .11), (side * .36, -.46, 2.56, .10), (side * .28, -.74, 2.30, .07)], seg=8)
    for i in range(9):  # bones show through the neck
        t = i / 8
        h.block((0, .62 - .22 * abs(t - .45), .35 + 1.75 * t), (.20, .18, .11), WOOD, (-20 + 30 * t, 0, 0), .7)
    for side in (-1, 1):
        for i in range(6):
            z = .5 + i * .26
            h.rod([(side * .10, -.06 - .02 * i, z, .012), (side * .24, .08, z + .05, .020), (side * .30, .26, z + .02, .010)], BLACK, 5)
        h.lathe([(0, .11), (.28, .12), (.74, .01)], WOOD, (side * .24, .08, 2.72), 4, (-10, side * 16, 0))
        # Hollow sockets with one cold point of light each.
        h.ball((side * .295, -.50, 2.40), (.15, .20, .17), BLACK, (0, 0, side * -14), 14)
        e.ball((side * .36, -.685, 2.385), (.040, .035, .040), GLOW, seg=8)
        h.ball((side * .10, -1.46, 1.70), (.045, .05, .10), BLACK, (20, side * 22, 0), 8)
        h.rod([(side * .24, -.72, 2.12, .01), (side * .22, -.95, 1.97, .035), (side * .19, -1.18, 1.82, .01)], BLACK, 5, .6)
    # The lips are missing. The lower jaw hangs a little to one side.
    with h.melted(WOOD, .04, .3):
        h.rod([(.05, -.22, 1.98, .15), (.07, -.72, 1.60, .11), (.08, -1.18, 1.34, .11)], seg=10)
    h.rod([(.03, -.45, 1.93, .10), (.04, -.85, 1.68, .09), (.04, -1.28, 1.47, .12)], BLACK, 8)
    for side in (-1, 1):
        up = [(side * (.17 - .02 * i / 7), -.80 - .075 * i, 1.79 - .048 * i) for i in range(8)]
        down = [(.07 + side * .11, -.76 - .07 * i, 1.63 - .045 * i) for i in range(7)]
        teeth(h, up, -.13, WOOD, 11 + side)
        teeth(h, down, .11, WOOD, 21 + side)
    teeth(h, [(-.17 + .068 * i, -1.42 + .25 * abs(i / 5 - .5) ** 2, 1.52) for i in range(6)], -.17, WOOD, 31)
    teeth(h, [(-.06 + .055 * i, -1.30, 1.36) for i in range(6)], .15, WOOD, 32)
    rnd = random.Random(9)
    for i in range(26):  # long, wet hair
        t = i / 25
        q = Vector((.02 + rnd.uniform(-.10, .14), .02 + .44 * math.sin(t * 2.2), 2.86 - 1.5 * t))
        side = 1 if rnd.random() < .72 else -1
        fall = rnd.uniform(.9, 1.7)
        h.rod([(*q, .07), (*(q + Vector((side * .26, .10, -.06))), .06), (*(q + Vector((side * .42, .02, -.45 * fall))), .04), (*(q + Vector((side * rnd.uniform(.34, .50), -.08, -fall))), .008)], BLACK if i % 4 else SHADE, 6, .6)
    for x, end in ((-.14, -.30), (.02, -.06), (.13, .26)):
        h.rod([(x, -.02, 2.84, .06), (x * 1.2, -.48, 2.74, .05), (end, -.78, 2.30, .03), (end * 1.1, -.86, 1.90, .006)], BLACK, 6, .6)
    arm(p["RightArm"], (-.72, 0, 0), (-1.36, -.45, .06), (-.78, -1.15, .52), r=.15)
    hand(p["RightArm"], (-.70, -1.28, .62), (-.2, -1.5, 1.1), size=.28, side=-1, curl=.3)
    arm(p["LeftArm"], (.72, 0, 0), (1.42, -.55, .08), (.75, -1.35, .18), r=.15)
    hand(p["LeftArm"], (.62, -1.45, .16), (.1, -1.9, .04), size=.28, side=1, curl=.7)
    return dict(Head=(0, .15, .1), Eyes=(0, -.62, 2.34), LeftArm=(.72, 0, 0), RightArm=(-.72, 0, 0))


def brandt(p):
    """A rook. Nobody has lived in this tower for a long time, and still there is somebody at every window."""
    rnd = random.Random(4)
    b, h, e = p["Body"], p["Head"], p["Eyes"]
    b.lathe([(-.98, 1.46), (-.75, 1.42), (-.7, 1.28), (-.3, 1.20), (.34, 1.15)], WOOD, seg=16)
    h.lathe([(.36, 1.15), (1.8, 1.06), (1.95, 1.30), (2.15, 1.34)], WOOD, seg=16)
    h.lathe([(2.10, 1.0), (2.18, 1.0)], BLACK, seg=16)
    for i in range(8):  # half of the battlements have broken off
        a = math.tau * (i + .5) / 8
        tall = (.50, .22, .66, .12, .58, .34, .16, .62)[i]
        h.block((math.cos(a) * 1.14, math.sin(a) * 1.14, 2.11 + tall / 2), (.42, .62, tall), WOOD, (rnd.uniform(-7, 7), rnd.uniform(-7, 7), math.degrees(a)), rnd.uniform(.65, 1))
    for row in range(8):  # loose masonry
        for i in range(14):
            a, z = math.tau * (i + .5 * (row % 2)) / 14, -.2 + row * .27
            q = 1.17 - .05 * (z + .3)
            face = abs(math.cos(a)) < .86 and math.sin(a) < 0 and z > .3
            if rnd.random() < .42 and not face:
                (b if z < .3 else h).block((math.cos(a) * q, math.sin(a) * q, z), (.12, .46, .22), SHADE if rnd.random() < .3 else WOOD, (0, 0, math.degrees(a)))
    wall = lambda x: -math.sqrt(1.085 ** 2 - x * x)
    # Narrow windows at different heights. Something looks out of each one.
    for x, z, w, t, q in ((-.42, 1.40, .15, .30, .062), (.40, 1.47, .13, .27, .050), (.02, 1.72, .07, .16, .030), (-.78, 1.68, .07, .15, .030), (.76, 1.10, .07, .16, .032)):
        turn = math.degrees(math.asin(x / 1.085))
        h.slab([(-w, -t), (w, -t), (w, t * .5), (w * .6, t * .86), (0, t), (-w * .6, t * .86), (-w, t * .5)], .16, BLACK, (x, wall(x) + .03, z), (0, 0, turn))
        h.block((x, wall(x) - .05, z - t - .04), (w * 2.6, .16, .07), SHADE, (0, rnd.uniform(-7, 7), turn))
        e.ball((x + q * .3, wall(x) - .065, z - t * .12), (q, .03, q), GLOW, seg=10)
    # The gate is a mouth, and the grating has grown teeth.
    for i in range(10):
        x = -.475 + .105 * i
        top = 1.02 - 1.25 * x * x
        h.block((x, wall(x) + .01, (top + .42) / 2), (.125, .15, top - .42), BLACK, (0, 0, math.degrees(math.asin(x / 1.085))))
        for z, long in ((top, -rnd.uniform(.20, .34)), (.42, rnd.uniform(.10, .22))):
            h.lathe([(0, .052), (long * .5, .040), (long, .004)][::1 if long > 0 else -1], WOOD, (x, wall(x) - .085, z), 5)
    h.hoop((0, -1.00, .70), .56, .065, SHADE, (90, 0, 0), 16)
    for i in range(17):  # dead roots hang out of the cracks
        a = -math.pi / 2 + rnd.uniform(-1.25, 1.25)
        z, c, q = rnd.choice((2.02, 1.95, .44, .40)), math.cos(a), math.sin(a)
        long = rnd.uniform(.5, 1.1) if z < 1 else rnd.uniform(.3, .75)
        h.rod([(c * 1.10, q * 1.10, z, .045), (c * 1.24, q * 1.26, z - long * .3, .035), (c * 1.19 + rnd.uniform(-.08, .08), q * 1.21, z - long * .7, .022), (c * 1.22, q * 1.24, z - long, .004)], SHADE, 5)
    h.rod([(.62, -.88, 2.10, .03), (.50, -1.00, 1.86, .026), (.60, -.94, 1.66, .022), (.52, -.97, 1.30, .006)], BLACK, 5, round_it=False)
    for side, name in ((-1, "RightArm"), (1, "LeftArm")):
        arm(p[name], (side * 1.12, -.1, .55), (side * 1.72, -.6, .20), (side * .85, -1.45, .24), r=.24)
        hand(p[name], (side * .70, -1.58, .24), (side * .1, -1.85, .2), size=.40, side=side, curl=.9)
    return dict(Head=(0, 0, .35), Eyes=(0, -1.07, 1.36), LeftArm=(1.12, -.1, .55), RightArm=(-1.12, -.1, .55))


def champion(p):
    """The king. Nobody knows what is behind the mask, and nobody has heard the mouth speak. Around his neck hang those who sat here before you."""
    b, h, e = p["Body"], p["Head"], p["Eyes"]
    b.lathe(smooth([(-.98, 1.36), (-.75, 1.05), (-.2, .78), (.9, .55), (1.55, .50)], 5), BLACK, seg=20)
    b.lathe(smooth([(1.47, .64), (1.55, .94), (1.63, .64)], 3), WOOD, seg=20)
    h.lathe(smooth([(1.60, .50), (1.72, .76), (1.80, .52), (2.2, .60), (3.0, .80), (3.45, .92), (3.5, .80)], 3), SHADE, seg=20)
    h.slab([(-.50, 1.85), (-.28, 1.42), (0, 1.22), (.28, 1.42), (.50, 1.85), (.66, 2.9), (.54, 3.26), (-.54, 3.26), (-.66, 2.9)], .24, WOOD, (0, -.74, 0), (-6, 0, 0))
    for side in (-1, 1):
        # Long holes where a face should have eyes, and dark trails below them.
        h.slab([(side * .10, 2.50), (side * .20, 2.34), (side * .36, 2.36), (side * .46, 2.60), (side * .36, 2.86), (side * .18, 2.80)], .10, BLACK, (0, -.85, 0), (-6, 0, 0))
        e.ball((side * .285, -.945, 2.60), (.040, .03, .040), GLOW, seg=10)
        for x, long in ((.24, .62), (.33, .40)):
            h.rod([(side * x, -.935, 2.36, .030), (side * (x + .01), -.915, 2.36 - long * .5, .020), (side * (x - .01), -.885, 2.36 - long, .005)], BLACK, 5)
    h.rod([(0, -.95, 2.70, .05), (0, -1.06, 2.28, .075), (0, -.96, 2.20, .05)], WOOD, 8)
    # Somebody has sewn the mouth shut.
    h.rod([(-.34, -.86, 1.86, .012), (0, -.90, 1.80, .024), (.34, -.86, 1.86, .012)], BLACK, 6)
    for i in range(8):
        x = -.29 + .083 * i
        h.rod([(x - .015, -.90, 1.93 + .5 * x * x, .012), (x + .02, -.925, 1.83 + .5 * x * x, .016), (x - .005, -.88, 1.73 + .5 * x * x, .012)], BLACK, 5)
    for crack in ([(.42, 3.24), (.30, 2.98), (.40, 2.84), (.60, 2.52), (.44, 2.3), (.52, 2.0)], [(-.12, 3.24), (-.05, 3.06), (-.16, 2.94), (-.08, 2.74)], [(-.58, 2.42), (-.44, 2.20), (-.48, 2.02), (-.30, 1.62)]):
        h.rod([(x, -.90 - .015 * (3.0 - z), z, .020) for x, z in crack], BLACK, 5, round_it=False)
    h.lathe([(3.46, .93), (3.66, .99), (3.66, .86)], GOLD, seg=20)
    for i in range(10):
        a = math.tau * i / 10 - math.pi / 2
        tall = (.55, .18, .34, .10, .42, .26, .50, .08, .38, .22)[i]
        h.lathe([(0, .11), (.30 + tall * .5, .05), (.46 + tall, .006)], GOLD, (math.cos(a) * .9, math.sin(a) * .9, 3.62), 6, (math.sin(a) * -9, math.cos(a) * 9, 0))
    h.lathe(smooth([(3.6, .84), (3.95, .6), (4.10, .2), (4.14, .1)], 3), BLACK, seg=18)
    h.block((0, 0, 4.48), (.16, .13, .80), GOLD)
    h.block((0, 0, 4.58), (.58, .13, .16), GOLD)
    for i in range(9):
        t = i / 8
        sag = math.sin(math.pi * t)
        at = ((t - .5) * 1.7, -.62 - .42 * sag, 1.30 - .85 * sag - .42)
        old_piece(b, "P", at, .72, RED if i % 4 == 2 else WOOD)
    b.rod([((t - .5) * 1.9, -.60 - .42 * math.sin(math.pi * t), 1.36 - .85 * math.sin(math.pi * t), .025) for t in (i / 12 for i in range(13))], WOOD, 5, round_it=False)
    for side, name in ((-1, "RightArm"), (1, "LeftArm")):
        s = p[name]
        arm(s, (side * .74, 0, 1.35), (side * 1.55, -.4, .45), (side * .90, -1.3, .30), BLACK, joint=WOOD)
        palm = Vector((side * .78, -1.45, .28))
        with s.melted(BLACK, .028, .2):
            s.ball(palm, (.22, .26, .13), seg=10)
            for i in range(4):
                q = palm + Vector(((i - 1.5) * .13, -.15, 0))
                s.rod([(*q, .075), (*(q + Vector(((i - 1.5) * .07, -.42, .20))), .07), (*(q + Vector(((i - 1.5) * .10, -.80, -.20))), .02)], seg=6)
    return dict(Head=(0, 0, 1.60), Eyes=(0, -.90, 2.62), LeftArm=(.74, 0, 1.35), RightArm=(-.74, 0, 1.35))


OPPONENTS = dict(Leo=leo, Mira=mira, Brandt=brandt, Champion=champion)


def opponent(name):
    prefix = name + "_Sitting"
    parts = {k: Carving(.13 * (i + 1)) for i, k in enumerate(PARTS)}
    joints = OPPONENTS[name](parts)
    # The king is taller than the lamp allows.
    scale = SCALE * (.84 if name == "Champion" else .92 if name == "Mira" else 1)
    root = group(prefix)
    done = {}
    for part, parent in (("Body", None), ("Head", "Body"), ("Eyes", "Head"), ("LeftArm", "Body"), ("RightArm", "Body")):
        done[part] = parts[part].finish(prefix + "_" + part, joints.get(part, (0, 0, -.98)), done.get(parent, root), scale, (0, 0, TABLE), 0 if part == "Eyes" else .035)
    return root
