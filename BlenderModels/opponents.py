"""The four opponents: carved chess pieces that sit at the table and play for themselves.

They should never look like monsters. Each one is a plain, calm piece with one thing that belongs to a person,
and that is what is wrong with them. They are drawn in their own measure, with the table top at height 0, and look along -Y.
"""
import math
import random

from mathutils import Vector

from carving import BLACK, GLOW, GOLD, RED, SHADE, WOOD, Carving, old_piece, smooth
from shapes import group

SCALE, TABLE = .30, .75
PARTS = ("Body", "Head", "Eyes", "LeftArm", "RightArm")


def hand(s, at, towards, ink=WOOD, size=.32, side=1, curl=.3):
    """A well-made hand, resting. Only the fingers are a little longer than they should be."""
    p = Vector(at)
    ahead = (Vector(towards) - p).normalized()
    across = ahead.cross(Vector((0, 0, 1))).normalized()
    up = across.cross(ahead)
    with s.melted(ink, size * .085, .35):
        for i in range(4):  # the back of the hand runs into the fingers
            b = p + across * (i - 1.5) * size * .25
            s.rod([(*(p - ahead * size * .42), size * .22), (*(b + ahead * size * .05), size * .19), (*(b + ahead * size * .40), size * .145)], seg=8)
    for i in range(4):
        b = p + across * (i - 1.5) * size * .27 + ahead * size * .36
        spread = across * (i - 1.5) * size * .09
        long = size * (1.02, 1.20, 1.14, .88)[i]
        knuckle = b + ahead * long * .52 + up * size * (.05 + .22 * curl) + spread * .5
        tip = b + ahead * long * 1.12 - up * size * (.07 + .22 * curl) + spread
        s.rod([(*b, size * .125), (*b.lerp(knuckle, .55), size * .105), (*knuckle, size * .112), (*knuckle.lerp(tip, .6), size * .088), (*tip, size * .070)], ink, 8)
    b = p - across * side * size * .40
    s.rod([(*(b - ahead * size * .15), size * .13), (*(b - across * side * size * .28 + ahead * size * .28), size * .12), (*(b - across * side * size * .24 + ahead * size * .74), size * .08)], ink, 8)


def arm(s, shoulder, elbow, wrist, ink=WOOD, r=.17, joint=SHADE):
    """Two turned bars between ball joints, like on a puppet."""
    for a, b in ((shoulder, elbow), (elbow, wrist)):
        a, b = Vector(a), Vector(b)
        s.rod([(*a, r * .7), (*a.lerp(b, .15), r), (*a.lerp(b, .8), r * .85), (*b, r * .55)], ink, 9, round_it=False)
    for p in (shoulder, elbow, wrist):
        s.ball(p, r * .95, joint, seg=10)


def eye(h, e, at, size, turn=0.0, tilt=0.0, ink=WOOD, glint=.20):
    """An open eye without any white, with a thin lid above and below. The light in it is very small."""
    w, t = size
    c, q = math.cos(math.radians(turn)), math.sin(math.radians(turn))
    out = Vector((q, -c, 0))
    along = Vector((c, q, 0))
    at = Vector(at)
    h.ball(at, (w, w * .42, t), BLACK, (0, tilt, turn), 18, .92)
    for sign, thick in ((1, .20), (-1, .12)):
        arc = []
        for i in range(9):
            k = -1 + i / 4
            arc.append((*(at + along * w * 1.04 * k + out * w * (.40 * math.sqrt(max(0, 1 - k * k * .92))) + Vector((0, 0, sign * t * (1.02 * math.sqrt(max(0, 1 - k * k)) + .02) - k * w * math.sin(math.radians(tilt))))), t * thick * (1 - .6 * k * k)))
        h.rod(arc, ink, 6, round_it=False)
    e.ball(at + out * w * .41 + Vector((0, 0, t * .22)) - along * w * .1, (t * glint, t * glint * .5, t * glint), GLOW, seg=8)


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


def leo(p):
    """A pawn who wants to be a queen. He sits up straight, like a child that has been told to. His ears are real."""
    b, h, e = p["Body"], p["Head"], p["Eyes"]
    b.lathe(smooth([(-.98, 1.16), (-.75, .88), (-.3, .60), (.25, .42), (.66, .38)], 4), WOOD, seg=22)
    b.lathe([(-.98, 1.20), (-.80, 1.20), (-.76, 1.06)], SHADE, seg=22)
    b.lathe(smooth([(.56, .44), (.63, .66), (.70, .68), (.77, .44)], 3), SHADE, seg=22)  # the collar of a pawn, buttoned up to the top
    b.ball((0, -.47, .40), (.045, .03, .045), BLACK, seg=8)
    b.ball((0, -.53, .16), (.045, .03, .045), BLACK, seg=8)

    # A child's face, carved by somebody who was very good at faces. It is a little too small for the head.
    with h.melted(WOOD, .036, .42):
        h.ball((0, 0, 1.74), (.90, .88, .98), seg=26)
        h.ball((0, -.36, 1.34), (.44, .48, .36), seg=18)
        h.rod([(0, -.84, 1.72, .04), (0, -.90, 1.54, .050), (0, -.93, 1.47, .058)], seg=8)
        for side in (-1, 1):
            h.rod([(side * .09, -.84, 1.80, .04), (side * .27, -.83, 1.85, .05), (side * .44, -.74, 1.79, .04)], seg=8)
            h.ball((side * .31, -.70, 1.42), (.17, .14, .15))
            h.rod([(side * .00, -.875, 1.305, .030), (side * .09, -.845, 1.305, .020), (side * .16, -.80, 1.300, .006)], seg=6)
        h.rod([(-.10, -.80, 1.245, .01), (0, -.845, 1.235, .038), (.10, -.80, 1.245, .01)], seg=6)
        h.ball((0, -.76, 1.13), (.11, .09, .09))
    for side in (-1, 1):
        eye(h, e, (side * .255, -.825, 1.665), (.125, .088), side * 15, side * 4, glint=.17)
        # Small ears with a proper rim, much too careful for a pawn.
        with h.melted(WOOD, .03, .4):
            h.rod([(side * .86, -.04, 1.52, .05), (side * 1.00, .03, 1.60, .05), (side * 1.06, .08, 1.80, .055), (side * .98, .02, 1.94, .05), (side * .88, -.05, 1.86, .04)], seg=8)
            h.ball((side * .92, .03, 1.73), (.06, .10, .17))
        h.ball((side * .985, -.045, 1.74), (.035, .05, .08), SHADE, seg=8)
    # The mouth is closed, and the corners are not quite level.
    h.rod([(-.165, -.800, 1.274, .005), (-.09, -.866, 1.272, .012), (0, -.893, 1.275, .013), (.09, -.866, 1.277, .012), (.185, -.790, 1.288, .005)], BLACK, 6)
    crown(h, (.05, .03, 2.38), .60, .70, (.50, .36, .22, .16, .22, .36))

    arm(p["RightArm"], (-.60, -.1, .36), (-1.16, -.42, .10), (-.56, -1.12, .18), r=.15)
    hand(p["RightArm"], (-.46, -1.30, .11), (-.34, -2, .08), size=.31, side=-1, curl=.25)
    arm(p["LeftArm"], (.60, -.1, .36), (1.16, -.42, .10), (.56, -1.12, .18), r=.15)
    hand(p["LeftArm"], (.46, -1.30, .11), (.34, -2, .08), size=.31, side=1, curl=.25)
    return dict(Head=(0, 0, .85), Eyes=(0, -.86, 1.665), LeftArm=(.60, -.1, .36), RightArm=(-.60, -.1, .36))


def mira(p):
    """A knight. The horse is carved very well. The eyes look straight ahead, as they do on people, and so does the hair."""
    b, h, e = p["Body"], p["Head"], p["Eyes"]
    b.lathe(smooth([(-.98, 1.14), (-.75, .86), (-.35, .64), (-.1, .66)], 4), WOOD, seg=22)
    b.lathe([(-.98, 1.18), (-.80, 1.18), (-.76, 1.04)], SHADE, seg=22)
    b.lathe(smooth([(-.14, .66), (-.02, .80), (.1, .70), (.14, .48)], 3), SHADE, seg=22)
    with h.melted(WOOD, .042, .34):
        h.rod([(0, .10, .02, .46), (.0, .24, .7, .33), (.0, .22, 1.5, .28), (0, .04, 2.25, .30)], seg=14)
        h.ball((0, -.08, 2.56), (.37, .42, .40))
        h.rod([(0, -.22, 2.50, .33), (0, -.62, 2.10, .235), (0, -.96, 1.72, .185), (0, -1.06, 1.58, .175)], seg=14)
        h.ball((0, -1.07, 1.60), (.205, .17, .165))
        for side in (-1, 1):
            h.ball((side * .20, -.18, 2.16), (.15, .26, .24))
            h.rod([(side * .08, -.46, 2.60, .05), (side * .22, -.46, 2.59, .05), (side * .33, -.32, 2.52, .04)], seg=8)
            h.ball((side * .10, -1.18, 1.66), (.075, .06, .075))
    for side in (-1, 1):
        h.lathe([(0, .10), (.24, .11), (.62, .015)], WOOD, (side * .23, .06, 2.84), 6, (-8, side * 12, 0))
        h.slab([(-.05, .02), (.05, .02), (.01, .42), (-.01, .42)], .03, BLACK, (side * .25, -.035, 2.94), (-8, side * 12, 0))
        eye(h, e, (side * .215, -.565, 2.440), (.100, .068), side * 34, side * 8, glint=.20)
        h.ball((side * .095, -1.235, 1.665), (.030, .03, .050), BLACK, (20, side * 24, 0), 8)
        # A long closed mouth.
        h.rod([(side * .035, -1.235, 1.525, .010), (side * .135, -1.165, 1.525, .014), (side * .195, -1.02, 1.585, .014), (side * .205, -.84, 1.72, .006)], BLACK, 6)
    # Long straight hair, parted in the middle and combed.
    rnd = random.Random(9)
    for side in (-1, 1):
        for i in range(17):
            t = i / 16
            y = -.20 + .66 * t
            out = .36 + .10 * math.sin(t * 3)
            end = -.10 + rnd.uniform(-.16, .12) + .25 * t
            wide = rnd.uniform(.060, .085)
            h.rod([(side * .015, y * .55 + .02, 2.97 - .22 * t * t, wide * .7), (side * out * .62, y * .9, 2.84 - .22 * t, wide), (side * (out + .04), y, 2.36 - .1 * t, wide),
                   (side * (out + .08), y + .02, 1.35, wide * .95), (side * (out + .10 + rnd.uniform(-.03, .05)), y - .03, end, .012)], SHADE if i % 6 == 4 else BLACK, 6, .55)
    for x, end, low in ((-.05, -.15, 2.05), (-.11, -.24, 1.45), (-.16, -.36, 1.20), (.14, .40, 1.25)):
        h.rod([(x * .4, -.05, 2.96, .05), (x, -.44, 2.80, .045), (end, -.66 + abs(end) * .5, 2.42, .036), (end * 1.06, -.70 + abs(end) * .8, low, .004)], BLACK, 6, .55)
    arm(p["RightArm"], (-.68, 0, -.02), (-1.24, -.40, .05), (-.62, -1.10, .16), r=.14)
    hand(p["RightArm"], (-.46, -1.24, .14), (.30, -1.52, .12), size=.28, side=-1, curl=.2)
    arm(p["LeftArm"], (.68, 0, -.02), (1.24, -.40, .05), (.60, -1.06, .30), r=.14)
    hand(p["LeftArm"], (.42, -1.20, .30), (-.40, -1.50, .24), size=.28, side=1, curl=.3)
    return dict(Head=(0, .12, .1), Eyes=(0, -.55, 2.47), LeftArm=(.68, 0, -.02), RightArm=(-.68, 0, -.02))


def brandt(p):
    """A rook, old and well kept. The door is open a hand's width, because somebody inside is holding it."""
    rnd = random.Random(4)
    b, h, e = p["Body"], p["Head"], p["Eyes"]
    b.lathe([(-.98, 1.42), (-.78, 1.40), (-.72, 1.26), (-.3, 1.16), (.34, 1.10)], WOOD, seg=18)
    h.lathe([(.36, 1.10), (1.1, 1.03), (1.92, 1.00), (2.04, 1.22), (2.24, 1.26)], WOOD, seg=18)
    h.lathe([(2.20, .96), (2.27, .96)], BLACK, seg=18)
    h.lathe([(1.86, 1.06), (1.92, 1.06)], SHADE, seg=18)
    for i in range(8):
        a = math.tau * (i + .5) / 8
        tall = .30 if i == 6 else .46
        h.block((math.cos(a) * 1.08, math.sin(a) * 1.08, 2.20 + tall / 2), (.36, .54, tall), WOOD, (0, 0, math.degrees(a)))
    wall = lambda x, r=1.02: -math.sqrt(r * r - x * x)
    for x, z in ((-.92, 1.52), (-.80, .74), (.86, .98), (.93, 1.62), (-.66, 1.70), (.70, .60), (-.95, 1.05), (.60, 1.74)):  # a few stones stand out
        h.block((x, wall(min(.98, max(-.98, x)), 1.045) + .02, z), (.34, .10, .17), SHADE if rnd.random() < .3 else WOOD, (0, 0, math.degrees(math.asin(max(-.98, min(.98, x / 1.045))))))
    # Two windows at the height where a face has its eyes. It is dark behind them, apart from two small lights that turn with him.
    for x in (-.36, .36):
        turn = math.degrees(math.asin(x / 1.02))
        w, t = .125, .215
        arch = lambda k: [(-w * k, -t * k), (w * k, -t * k), (w * k, t * .45 * k), (w * .72 * k, t * .82 * k), (0, t * 1.05 * k), (-w * .72 * k, t * .82 * k), (-w * k, t * .45 * k)]
        h.slab(arch(1.38), .10, SHADE, (x, wall(x) + .015, 1.50), (0, 0, turn))
        h.slab(arch(1), .12, BLACK, (x, wall(x) - .012, 1.50), (0, 0, turn))
        h.block((x, wall(x) - .05, 1.50 - t - .05), (w * 3.0, .16, .06), WOOD, (0, 0, turn))
        e.ball((x - .02, wall(x) - .074, 1.42), (.019, .012, .019), GLOW, seg=8)
    # The door.
    frame = lambda k: [(-.27 * k, .36), (.27 * k, .36), (.27 * k, .84), (.19 * k, .99 + .05 * (k - 1)), (0, 1.06 + .09 * (k - 1)), (-.19 * k, .99 + .05 * (k - 1)), (-.27 * k, .84)]
    h.slab(frame(1.24), .12, SHADE, (0, -1.03, 0))
    h.slab(frame(1), .14, BLACK, (0, -1.045, 0))
    with_turn = (0, 0, -24)  # the leaf hangs on the left and stands a little open
    hinge = Vector((-.26, -1.115, 0))
    c, q = math.cos(math.radians(-24)), math.sin(math.radians(-24))
    leaf = lambda x, y=0: hinge + Vector((x * c - y * q, x * q + y * c, 0))
    for i in range(4):
        x, top = .055 + i * .115, (.88, 1.00, 1.01, .90)[i]
        m = leaf(x)
        h.block((m.x, m.y, (.38 + top) / 2), (.108, .05, top - .38), WOOD, with_turn)
    for z in (.50, .84):
        m = leaf(.23, -.03)
        h.block((m.x, m.y, z), (.44, .03, .045), BLACK, with_turn)
    for i in range(4):  # four small fingers around the edge
        z = .735 - i * .042
        a, m, t = leaf(.475, .04), leaf(.485, -.035), leaf(.405, -.048)
        h.rod([(a.x, a.y, z + .006, .019), (m.x, m.y, z, .021), (t.x, t.y, z - .006, .016)], WOOD, 7)
    for side, name in ((-1, "RightArm"), (1, "LeftArm")):
        arm(p[name], (side * 1.06, -.1, .50), (side * 1.62, -.55, .18), (side * .66, -1.50, .24), r=.21)
        hand(p[name], (side * .46, -1.66, .20 if side < 0 else .34), (side * -.45, -1.95, .16 if side < 0 else .28), size=.37, side=side, curl=.25)
    return dict(Head=(0, 0, .35), Eyes=(0, -1.0, 1.45), LeftArm=(1.06, -.1, .50), RightArm=(-1.06, -.1, .50))


def champion(p):
    """The king. His face is a mask, and it is a good likeness. There is no mouth in it. Around his neck hang those who sat here before you."""
    b, h, e = p["Body"], p["Head"], p["Eyes"]
    b.lathe(smooth([(-.98, 1.30), (-.75, 1.00), (-.2, .74), (.9, .52), (1.55, .46)], 5), BLACK, seg=22)
    b.lathe(smooth([(1.47, .58), (1.55, .84), (1.63, .58)], 3), SHADE, seg=22)
    h.lathe(smooth([(1.60, .44), (1.72, .62), (1.80, .46), (2.2, .54), (3.0, .74), (3.45, .86), (3.5, .76)], 3), BLACK, seg=22)
    # The mask is a little smaller than the head behind it, and does not quite touch it.
    with h.melted(WOOD, .034, .42):
        h.ball((0, -.72, 2.52), (.47, .24, .70), seg=24)
        h.ball((0, -.80, 2.06), (.27, .17, .25), seg=16)
        h.rod([(0, -.95, 2.72, .05), (0, -1.03, 2.42, .070), (0, -1.00, 2.34, .060)], seg=8)
        for side in (-1, 1):
            h.rod([(side * .07, -.94, 2.77, .045), (side * .22, -.935, 2.80, .05), (side * .36, -.84, 2.74, .04)], seg=8)
            h.ball((side * .24, -.87, 2.36), (.15, .10, .13))
    for side in (-1, 1):
        # The eyes are almost closed.
        h.rod([(side * .095, -.955, 2.625, .008), (side * .165, -.968, 2.612, .024), (side * .245, -.945, 2.612, .026), (side * .335, -.875, 2.632, .008)], BLACK, 6, .8)
        e.ball((side * .195, -.985, 2.610), (.018, .012, .018), GLOW, seg=8)
        h.ball((side * .035, -1.045, 2.335), (.016, .016, .012), BLACK, seg=6)
    h.rod([(.25, -.86, 3.10, .012), (.20, -.93, 2.96, .014), (.24, -.945, 2.86, .006)], BLACK, 5, round_it=False)  # one hairline crack
    h.lathe([(3.46, .87), (3.62, .92), (3.62, .80)], GOLD, seg=22)
    for i in range(12):
        a = math.tau * i / 12 - math.pi / 2
        tall = .62 if i % 2 == 0 else .34
        h.lathe([(0, .085), (.22 + tall * .5, .040), (.34 + tall, .010)], GOLD, (math.cos(a) * .84, math.sin(a) * .84, 3.58), 6, (math.sin(a) * -4, math.cos(a) * 4, 0))
    h.lathe(smooth([(3.56, .78), (3.90, .56), (4.06, .2), (4.10, .1)], 3), BLACK, seg=18)
    h.block((0, 0, 4.48), (.13, .11, .84), GOLD)
    h.block((0, 0, 4.60), (.48, .11, .13), GOLD)
    for i in range(9):
        t = i / 8
        sag = math.sin(math.pi * t)
        at = ((t - .5) * 1.5, -.58 - .42 * sag, 1.30 - .85 * sag - .42)
        old_piece(b, "P", at, .66, RED if i == 5 else WOOD)
    b.rod([((t - .5) * 1.7, -.56 - .42 * math.sin(math.pi * t), 1.34 - .85 * math.sin(math.pi * t), .020) for t in (i / 12 for i in range(13))], SHADE, 5, round_it=False)
    for side, name in ((-1, "RightArm"), (1, "LeftArm")):
        arm(p[name], (side * .70, 0, 1.30), (side * 1.66, -.35, .42), (side * .74, -1.46, .22), BLACK, r=.145, joint=BLACK)
        hand(p[name], (side * .60, -1.66, .17), (side * .34, -2.5, .12), size=.33, side=side, curl=.2)
    return dict(Head=(0, 0, 1.60), Eyes=(0, -.95, 2.61), LeftArm=(.70, 0, 1.30), RightArm=(-.70, 0, 1.30))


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
        done[part] = parts[part].finish(prefix + "_" + part, joints.get(part, (0, 0, -.98)), done.get(parent, root), scale, (0, 0, TABLE), 0 if part == "Eyes" else .012)
    return root
