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
    """A carved mitten with four blunt fingers and a thumb."""
    p = Vector(at)
    ahead = (Vector(towards) - p).normalized()
    across = ahead.cross(Vector((0, 0, 1))).normalized()
    up = across.cross(ahead)
    with s.melted(ink, .028, .16):
        s.ball(p, (size * .7, size * .62, size * .46), ink, power=.8, seg=12)
        for i in range(4):
            b = p + across * (i - 1.5) * size * .36 + ahead * size * .5
            s.rod([(*b, size * .2), (*(b + ahead * size * .6), size * .19), (*(b + ahead * size * .72 - up * size * .62 * curl), size * .17)], ink, 6, round_it=False)
        s.rod([(*(p - across * side * size * .5), size * .22), (*(p - across * side * size * .8 + ahead * size * .55), size * .2)], ink, 6)


def arm(s, shoulder, elbow, wrist, ink=WOOD, r=.17, joint=SHADE):
    """Two turned bars between ball joints, like on a puppet."""
    for a, b in ((shoulder, elbow), (elbow, wrist)):
        a, b = Vector(a), Vector(b)
        s.rod([(*a, r * .7), (*a.lerp(b, .15), r), (*a.lerp(b, .8), r * .85), (*b, r * .55)], ink, 9, round_it=False)
    for p in (shoulder, elbow, wrist):
        s.ball(p, r * .95, joint, seg=10)


def leo(p):
    """A pawn who wants to be a queen. The crown is paper, the scarf is knitted, the teeth are his own."""
    b, h, e = p["Body"], p["Head"], p["Eyes"]
    b.lathe(smooth([(-.98, 1.22), (-.75, .95), (-.3, .72), (.25, .52), (.62, .50)], 4), WOOD, seg=20)
    b.lathe([(-.98, 1.26), (-.80, 1.26), (-.76, 1.12)], SHADE, seg=20)
    b.lathe(smooth([(.50, .50), (.60, .90), (.74, .96), (.88, .84), (.94, .5)], 3), RED, (0, 0, 0), 20, (4, -3, 0))
    b.slab([(-.16, 0), (.16, .02), (.20, -.62), (.06, -.70), (-.02, -.60), (-.14, -.68)], .10, RED, (-.44, -.80, .70), (-14, 10, -22))

    h.ball((0, -.02, 1.72), (1.04, 1.0, .98), WOOD, (0, 6, 0), 26)
    for x, z, q, dx, dz in ((-.36, 1.92, .31, -.08, .05), (.38, 1.98, .25, .07, -.05)):
        e.ball((x, -.86, z), (q, .16, q), WOOD, seg=16)
        e.ball((x + dx, -1.0, z + dz), (q * .44, .07, q * .44), BLACK, seg=12)
        h.hoop((x, -.87, z), q * 1.04, .04, BLACK, (90, 0, 0), 18)
    h.slab([(-.58, 1.44), (-.2, 1.30), (.24, 1.30), (.62, 1.50), (.52, 1.12), (.18, .93), (-.22, .94), (-.5, 1.10)], .3, BLACK, (0, -.86, .02), (-14, 0, 0))
    for x, z, w, t, lean in ((-.36, 1.27, .17, .17, 5), (-.15, 1.22, .17, .22, -4), (.30, 1.24, .19, .20, -6), (.02, 1.02, .18, .13, 3)):
        h.block((x, -1.02, z), (w, .10, t), WOOD, (-10, lean, 0))
    h.ball((.02, -1.02, 1.60), (.17, .17, .15), RED, seg=12)
    for side in (-1, 1):
        h.ball((side * .70, -.76, 1.46), (.17, .08, .14), RED, seg=10)
    h.rod([(-.66, -.76, 2.30, .05), (-.4, -.86, 2.46, .085), (-.12, -.90, 2.36, .05)], BLACK)
    h.rod([(.18, -.90, 2.34, .05), (.44, -.84, 2.43, .085), (.68, -.72, 2.28, .05)], BLACK)
    crown(h, (.10, 0, 2.40), .76, .87, (.62, .46, .30, .22, .30, .46))
    for a, ink in ((-1.57, RED), (-2.4, BLACK), (-.75, BLACK)):
        h.ball((.10 + math.cos(a) * .85, math.sin(a) * .85, 2.60), .08, ink, seg=8)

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
    """A knight. She looks down on everybody, which is easy with this neck."""
    b, h, e = p["Body"], p["Head"], p["Eyes"]
    b.lathe(smooth([(-.98, 1.18), (-.75, .9), (-.35, .75), (-.1, .80)], 4), WOOD, seg=20)
    b.lathe([(-.98, 1.22), (-.80, 1.22), (-.76, 1.08)], SHADE, seg=20)
    b.lathe(smooth([(-.14, .80), (-.02, .96), (.1, .82), (.14, .6)], 3), SHADE, seg=20)
    with h.melted(WOOD, .05, .22):
        h.rod([(0, .15, .02, .62), (.0, .28, .7, .52), (.0, .20, 1.5, .44), (0, -.05, 2.15, .44)], seg=14)
        h.ball((0, -.1, 2.35), (.42, .50, .48))
        h.rod([(0, -.25, 2.30, .40), (0, -.85, 1.86, .29), (0, -1.18, 1.60, .25)], seg=14)
        h.ball((0, -1.20, 1.58), (.29, .24, .24))
        for side in (-1, 1):
            h.ball((side * .3, -.25, 2.5), (.17, .24, .12))
    for side, lean in ((-1, -10), (1, 24)):
        h.lathe([(0, .14), (.25, .16), (.60, .02)], WOOD, (side * .26, .08, 2.70), 4, (-6, lean, 0))
        h.lathe([(0, .07), (.22, .09), (.44, .01)], BLACK, (side * .26, .0, 2.74), 4, (-6, lean, 0))
        e.ball((side * .33, -.60, 2.36), (.20, .16, .19), WOOD, seg=14)
        e.ball((side * .33, -.76, 2.31), (.08, .05, .095), BLACK, seg=10)
        # Heavy lids. One is always a little higher, because she does not believe you.
        h.slab([(-.27, -.02), (.27, -.02), (.22, .15), (-.22, .15)], .24, BLACK, (side * .34, -.70, 2.42 + (.08 if side > 0 else 0)), (0, side * 10, side * 14))
        h.ball((side * .13, -1.41, 1.66), (.055, .05, .075), BLACK, (0, side * 25, 0), 8)
    h.rod([(-.15, -1.38, 1.42, .03), (0, -1.45, 1.40, .055), (.16, -1.39, 1.45, .03)], RED)
    for i in range(10):  # the mane is swept to one side
        t = i / 9
        q = Vector((.04, .10 + .42 * math.sin(t * 2.2), 2.88 - 2.2 * t))
        h.rod([(*q, .20), (*(q + Vector((.34, .16, -.10))), .17), (*(q + Vector((.60, .0, -.50))), .11), (*(q + Vector((.58, -.12, -.78))), .02)], BLACK if i % 3 else SHADE, 7, .55)
    for x, z in ((-.12, 2.92), (.05, 3.0), (.0, 2.86)):
        h.rod([(x, .0, z, .15), (x - .05, -.42, z - .10, .12), (x - .16, -.66, z - .42, .02)], BLACK, 7, .6)
    h.hoop((0, -.62, 1.98), .385, .035, GOLD, (48, 0, 0))
    h.rod([(-.36, -.55, 2.06, .026), (-.54, -.2, 1.5, .026), (-.40, -.35, .7, .026)], GOLD, 5)
    arm(p["RightArm"], (-.72, 0, 0), (-1.36, -.45, .06), (-.78, -1.15, .52), r=.15)
    hand(p["RightArm"], (-.70, -1.28, .62), (-.2, -1.5, 1.1), size=.28, side=-1, curl=.3)
    arm(p["LeftArm"], (.72, 0, 0), (1.42, -.55, .08), (.75, -1.35, .18), r=.15)
    hand(p["LeftArm"], (.62, -1.45, .16), (.1, -1.9, .04), size=.28, side=1, curl=.7)
    return dict(Head=(0, .15, .1), Eyes=(0, -.62, 2.34), LeftArm=(.72, 0, 0), RightArm=(-.72, 0, 0))


def brandt(p):
    """A rook. The shutters are his eyelids, the roots are his moustache, and somebody nests on his roof."""
    rnd = random.Random(4)
    b, h, e = p["Body"], p["Head"], p["Eyes"]
    b.lathe([(-.98, 1.46), (-.75, 1.42), (-.7, 1.28), (-.3, 1.20), (.34, 1.15)], WOOD, seg=16)
    h.lathe([(.36, 1.15), (1.8, 1.06), (1.95, 1.30), (2.15, 1.34)], WOOD, seg=16)
    h.lathe([(2.10, 1.0), (2.18, 1.0)], BLACK, seg=16)
    for i in range(8):
        a = math.tau * (i + .5) / 8
        h.block((math.cos(a) * 1.14, math.sin(a) * 1.14, 2.36), (.42, .62, .50), WOOD, (rnd.uniform(-4, 4), rnd.uniform(-4, 4), math.degrees(a)))
    for row in range(8):  # loose masonry
        for i in range(14):
            a, z = math.tau * (i + .5 * (row % 2)) / 14, -.2 + row * .27
            q = 1.17 - .05 * (z + .3)
            face = abs(math.cos(a)) < .72 and math.sin(a) < 0 and z > .4
            if rnd.random() < .42 and not face:
                (b if z < .3 else h).block((math.cos(a) * q, math.sin(a) * q, z), (.12, .46, .22), SHADE if rnd.random() < .3 else WOOD, (0, 0, math.degrees(a)))
    for side, openness in ((-1, .62), (1, .40)):
        h.slab([(-.29, -.28), (.29, -.28), (.29, .16), (.17, .35), (0, .42), (-.17, .35), (-.29, .16)], .2, BLACK, (side * .43, -1.03, 1.36), (0, 0, side * 20))
        e.slab([(-.20, -.20), (.20, -.20), (.20, .13), (.1, .26), (0, .31), (-.1, .26), (-.20, .13)], .2, GLOW, (side * .435, -1.07, 1.36), (0, 0, side * 20))
        e.ball((side * .42, -1.19, 1.27), (.09, .04, .10), BLACK, seg=10)
        for k in range(3):
            h.block((side * .44, -1.24, 1.66 - k * openness * .24), (.52, .05, .12), RED, (24, side * 3, side * 20))
        h.block((side * .45, -1.2, 1.87), (.68, .16, .11), BLACK, (0, side * -9, side * 20))
    h.lathe([(0, .17), (.2, .21), (.42, .14), (.5, .10)], RED, (0, -1.02, 1.02), 10, (68, 0, 0))
    for side in (-1, 1):
        for i in range(7):
            f = i / 6
            h.rod([(side * .05, -1.16, .92 - .05 * f, .08), (side * (.36 + .2 * f), -1.36, .86 - .18 * f, .10), (side * (.98 - .45 * f), -1.24, .96 - .80 * f, .06), (side * (1.18 - .55 * f), -1.12, 1.10 - 1.0 * f, .012)], WOOD, 6)
    for i in range(30):  # the nest
        a = rnd.uniform(0, math.tau)
        h.rod([(.45 + math.cos(a) * .36, -.35 + math.sin(a) * .34, 2.52 + rnd.uniform(-.05, .14), .022), (.45 + math.cos(a + 1.1) * .38, -.35 + math.sin(a + 1.1) * .36, 2.56 + rnd.uniform(-.05, .16), .016)], SHADE, 4)
    h.ball((.45, -.38, 2.84), (.21, .26, .21), WOOD, seg=10)
    h.ball((.45, -.54, 3.08), .16, BLACK, seg=10)
    h.lathe([(0, .055), (.16, .006)], GOLD, (.45, -.67, 3.06), 5, (95, 0, 0))
    for side in (-1, 1):
        h.ball((.45 + side * .075, -.67, 3.13), .03, WOOD, seg=6)
    h.rod([(-.5, .2, 2.1, .04), (-.5, .2, 3.6, .035)], BLACK, 6)
    h.slab([(0, 0), (.75, -.10), (.52, -.28), (.78, -.46), (0, -.5)], .04, RED, (-.48, .2, 3.56), (0, 4, 8))
    for side, name in ((-1, "RightArm"), (1, "LeftArm")):
        arm(p[name], (side * 1.12, -.1, .55), (side * 1.72, -.6, .20), (side * .85, -1.45, .24), r=.24)
        hand(p[name], (side * .70, -1.58, .24), (side * .1, -1.85, .2), size=.40, side=side, curl=.9)
    return dict(Head=(0, 0, .35), Eyes=(0, -1.07, 1.36), LeftArm=(1.12, -.1, .55), RightArm=(-1.12, -.1, .55))


def champion(p):
    """The king. Nobody knows what is behind the mask. Around his neck hang those who sat here before you."""
    b, h, e = p["Body"], p["Head"], p["Eyes"]
    b.lathe(smooth([(-.98, 1.36), (-.75, 1.05), (-.2, .78), (.9, .55), (1.55, .50)], 5), BLACK, seg=20)
    b.lathe(smooth([(1.47, .64), (1.55, .94), (1.63, .64)], 3), WOOD, seg=20)
    h.lathe(smooth([(1.60, .50), (1.72, .76), (1.80, .52), (2.2, .60), (3.0, .80), (3.45, .92), (3.5, .80)], 3), SHADE, seg=20)
    h.slab([(-.56, 1.95), (-.30, 1.60), (0, 1.42), (.30, 1.60), (.56, 1.95), (.70, 2.9), (.56, 3.26), (-.56, 3.26), (-.70, 2.9)], .24, WOOD, (0, -.74, 0), (-6, 0, 0))
    for side in (-1, 1):
        h.slab([(side * .04, 2.52), (side * .56, 2.82), (side * .60, 2.60), (side * .30, 2.40)], .10, BLACK, (0, -.85, 0), (-6, 0, 0))
        e.slab([(side * .12, 2.56), (side * .50, 2.76), (side * .52, 2.63), (side * .30, 2.48)], .10, GLOW, (0, -.90, 0), (-6, 0, 0))
        h.rod([(side * .07, -1.0, 2.66, .05), (side * .32, -.99, 2.92, .09), (side * .62, -.86, 3.05, .03)], BLACK)
    h.rod([(0, -.98, 2.72, .07), (0, -1.18, 2.22, .13), (0, -1.02, 2.12, .09)], WOOD, 8)
    h.slab([(-.34, 2.00), (-.1, 1.90), (.12, 1.90), (.36, 2.05), (.12, 1.84), (-.1, 1.83)], .1, BLACK, (0, -.90, 0), (-6, 0, 0))
    crack = [(.42, 3.24), (.30, 2.98), (.40, 2.84), (.60, 2.52), (.44, 2.3), (.52, 2.0)]
    h.rod([(x, -.90 - .015 * (3.0 - z), z, .022) for x, z in crack], BLACK, 5, round_it=False)
    h.lathe([(3.46, .93), (3.66, .99), (3.66, .86)], GOLD, seg=20)
    for i in range(10):
        a = math.tau * i / 10 - math.pi / 2
        tall = .14 * (i % 2)
        h.lathe([(0, .13), (.30 + tall, .04), (.36 + tall, .07), (.46 + tall, .01)], GOLD, (math.cos(a) * .9, math.sin(a) * .9, 3.62), 6)
    h.lathe(smooth([(3.6, .84), (3.95, .6), (4.10, .2), (4.14, .1)], 3), RED, seg=18)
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
