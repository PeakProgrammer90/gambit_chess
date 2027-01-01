"""The mountain of the menu: the cabin from outside, on top of everything, in the snow. Measures are metres.

The camera looks along +Y. The doorstep of the cabin is the origin, and everything is built where it stands.
"""
import functools
import math
import os
import random

import bmesh
import bpy
from mathutils import Vector, noise
from mathutils.bvhtree import BVHTree

from carving import BLACK, GLOW, PLANK, SHADE, SNOW, WOOD, Carving
from shapes import TEX, group
from textures import Canvas

MOUNTAIN = []
TOP = 4.0  # how far the summit is level around the middle of the cabin
MIDDLE = Vector((0, 2.3))
PATH = 1.45  # how wide the level ground on each side of the steps is
SHOULDER = 3.6  # and how far from there to the steep rock
WIDE, LONG, FRONT = 5.2, 4.2, .15  # the walls of the cabin, and how far behind the doorstep they begin
YARD = 1.0  # how far the level ground goes on around the walls


def made(build):
    def make():
        root = group("".join(word.title() for word in build.__name__.split("_")))
        build(root, random.Random(build.__name__))
        return root
    MOUNTAIN.append(make)
    return build


def wild(x, y):
    """Height of the snow without the path. It falls steeply on all sides, except towards the camera."""
    p = Vector((x, y)) - MIDDLE
    r, a = p.length, math.atan2(p.x, -p.y)  # 0 points to the camera
    ridge = .5 + .5 * math.cos(a * 5 + 1.3 + .05 * r) + .6 * noise.noise((math.cos(a) * 2.2, math.sin(a) * 2.2, r * .05))
    path = math.exp(-(p.x / 2.6) ** 2) if p.y < 0 else 0
    steep = .84 + .42 * ridge
    steep += (.20 - steep) * path * math.exp(-max(0, r - 15) / 9)
    fall = max(0, r - TOP)
    out = -steep * fall * min(1, .35 + fall / 7)
    return out + min(1, fall / 4) * (2.3 * noise.noise((x * .16, y * .16, 4)) * (1 - .7 * path) + .75 * (1 - .8 * path) * noise.noise((x * .6, y * .6, 9))) + .05 * noise.noise((x, y, 2))


def around_cabin(x, y):
    """How far a point lies outside the walls of the cabin. 0 under the cabin itself."""
    return math.hypot(max(0, abs(x) - WIDE / 2), max(0, FRONT - y, y - FRONT - LONG))


def ground(x, y):
    """Height of the snow, which lies level around the cabin, so that it stands on the ground with all its walls."""
    away = min(1, max(0, (around_cabin(x, y) - YARD) / 1.6))
    return slope(x, y) * away * away * (3 - 2 * away)


def slope(x, y):
    """Height of the snow without the cabin. The path lies on a broad back of the mountain, so there is ground next to the steps."""
    if y > MIDDLE.y:
        return wild(x, y)
    edge = PATH + 1.5 * noise.noise((y * .45, 3.3 if x > 0 else 8.3, 1.5))
    beside = min(1, max(0, (abs(x) - edge) / SHOULDER))
    beside *= beside * (3 - 2 * beside)
    level = wild(0, y) - .12 * max(0, abs(x) - .8) + .55 * noise.noise((x * .55, y * .55, 6)) * min(1, max(0, abs(x) - .8))
    return level + (wild(x, y) - level) * beside


def lie_open(mesh):
    """Turns every face of a landscape towards the sky."""
    b = bmesh.new()
    b.from_mesh(mesh)
    b.normal_update()
    for face in b.faces:
        if face.normal.z < 0:
            face.normal_flip()
    b.to_mesh(mesh)
    b.free()


@functools.cache
def landscape():
    """What the finished mountain looks like, for everything that has to stand on it."""
    mesh = bpy.data.objects["Mountain_Mesh"].data
    return BVHTree.FromPolygons([v.co for v in mesh.vertices], [p.vertices for p in mesh.polygons])


def surface(x, y):
    """Height of the finished mountain. Between its corners it can be far from ground()."""
    return landscape().ray_cast(Vector((x, y, 50)), Vector((0, 0, -1)))[0].z


def heap(s, x, y, wide, deep, high):
    """Snow that somebody or the wind has piled up. Its edge lies in the ground on all sides, however steep that is."""
    seg, rings = 16, ((1, 0), (.8, .30), (.5, .74), (.2, .97))
    spots = [(x + math.cos(math.tau * i / seg) * wide * r, y + math.sin(math.tau * i / seg) * deep * r, h) for r, h in rings for i in range(seg)]
    verts = [Vector((a, b, surface(a, b) + (high * h if h else -.08))) for a, b, h in spots] + [Vector((x, y, surface(x, y) + high))]
    faces = [(k * seg + i, k * seg + (i + 1) % seg, (k + 1) * seg + (i + 1) % seg, (k + 1) * seg + i) for k in range(len(rings) - 1) for i in range(seg)]
    top = (len(rings) - 1) * seg
    s.add(verts, faces + [(top + i, top + (i + 1) % seg, len(verts) - 1) for i in range(seg)], SNOW)


@made
def mountain(root, rnd):
    s = Carving(.1)
    seg = 84
    radii = [0, 2.5, 4.4]
    while radii[-1] < 78:
        radii.append(radii[-1] + .55 + radii[-1] * .065)
    points = []
    for k, r in enumerate(radii):
        for i in range(seg):
            a = math.tau * (i + .5 * (k % 2)) / seg + rnd.uniform(-.012, .012)
            x, y = MIDDLE.x + math.sin(a) * r, MIDDLE.y - math.cos(a) * r
            points.append(Vector((x, y, ground(x, y))))
    snow, rock = [], []
    for k in range(1, len(radii) - 1):
        for i in range(seg):
            a, b = k * seg + i, k * seg + (i + 1) % seg
            c, d = (k + 1) * seg + i, (k + 1) * seg + (i + 1) % seg
            for f in ((a, c, b), (b, c, d)) if k % 2 == 0 else ((a, c, d), (a, d, b)):
                p, q, t = (points[j] for j in f)
                n = (q - p).cross(t - p).normalized()
                n = n if n.z > 0 else -n
                m = (p + q + t) / 3
                (rock if n.z + .22 * noise.noise(m * .5) < .745 and radii[k] > 5 else snow).append(f)
    middle = [(0, seg + i, seg + (i + 1) % seg) for i in range(seg)]
    for faces, ink in ((middle + snow, SNOW), (rock, SHADE)):
        used = sorted({i for f in faces for i in f})
        index = {j: i for i, j in enumerate(used)}
        s.add([points[i] for i in used], [tuple(index[i] for i in f) for f in faces], ink)
    lie_open(s.finish("Mountain_Mesh", parent=root).data)
    # Steps up to the door. Each one lies in the snow with its whole length.
    s = Carving(.1)
    for i in range(13):
        y = -3.0 - i * .95
        x = .35 * math.sin(i * .55)
        long = 1.25 - .02 * i
        left, right = (surface(x + side * long / 2, y) for side in (-1, 1))
        top, deep = max(left, right, surface(x, y)) + .07, .42
        lean = math.degrees(math.atan2(right - left, long)) * .5
        s.block((x, y, top - deep / 2), (long, .34, deep), SHADE if i % 3 else PLANK, (rnd.uniform(-2, 2), -lean, rnd.uniform(-8, 8)))
    s.finish("Mountain_Steps", parent=root)


@made
def cabin_outside(root, rnd):
    """Small from outside. It has four rooms and a cellar."""
    s = Carving(.1)
    w, d, h = WIDE, LONG, 2.55
    front = FRONT
    s.block((0, front + d / 2, h / 2), (w - .1, d - .1, h), BLACK)
    s.slab([(-w / 2 + .1, h - .1), (w / 2 - .1, h - .1), (0, h + 1.52)], d - .2, BLACK, (0, front + d / 2, 0))
    x = -w / 2
    while x < w / 2 - .01:
        wide = min(rnd.uniform(.26, .42), w / 2 - x)
        middle = x + wide / 2
        top = h + (1 - abs(middle) / (w / 2)) * 1.65 - .05
        for low, high in (((2.16, top),) if abs(middle) < .62 else ((0, top),)):
            s.block((middle, front - .02 + rnd.uniform(-.02, .02), (low + high) / 2), (wide - .025, .09, high - low), PLANK if rnd.random() < .6 else SHADE, (0, rnd.uniform(-.5, .5), 0))
        x += wide
    for side in (-1, 1):
        y = front
        while y < front + d:
            wide = rnd.uniform(.3, .46)
            s.block((side * w / 2, y + wide / 2, h / 2), (.09, wide - .025, h), PLANK if rnd.random() < .5 else SHADE)
            y += wide
        s.block((side * (w / 2 - .03), front - .05, h / 2), (.2, .2, h + .1), SHADE)
        # Roof boards with a thick layer of snow.
        slope = math.degrees(math.atan2(1.65, w / 2))
        long = math.hypot(1.65, w / 2) + .55
        m = Vector((side * (w / 4 + .14), front + d / 2 - .1, h + .825 + .02))
        s.block(m, (long, d + .9, .10), SHADE, (0, side * slope, 0))
        out = Vector((side * math.sin(math.radians(slope)), 0, math.cos(math.radians(slope))))
        s.block(m + out * .16 - Vector((side * .05, 0, 0)), (long - .10, d + .78, .24), SNOW, (0, side * slope, 0), .97)
        for i in range(9):  # icicles
            q = m + Vector((side * math.cos(math.radians(slope)), 0, -math.sin(math.radians(slope)))) * (long / 2 - .05) + Vector((0, (i / 8 - .5) * (d + .7), 0))
            s.lathe([(0, .035), (-rnd.uniform(.14, .42), .004)], SNOW, q, 5)
    s.block((0, front - .05, 2.24), (1.5, .16, .16), SHADE, (0, .8, 0))
    for side in (-1, 1):
        s.block((side * .60, front - .05, 1.08), (.15, .16, 2.2), SHADE)
    # Two windows with light behind them.
    for side in (-1, 1):
        x = side * 1.58
        s.block((x, front - .075, 1.42), (.74, .03, .80), GLOW)
        for dx in (-.39, 0, .39):
            s.block((x + dx, front - .11, 1.42), (.05 if not dx else .09, .07, .92), SHADE, (0, rnd.uniform(-1, 1), 0))
        for z in (.98, 1.45, 1.86):
            s.block((x, front - .11, z), (.88, .07, .05 if z == 1.45 else .09), SHADE, (0, rnd.uniform(-1, 1), 0))
        s.block((x, front - .18, 1.06), (.86, .16, .07), SNOW)
    # Chimney, doorstep and firewood.
    s.block((1.35, front + 2.7, 3.9), (.62, .62, 1.9), SHADE, taper=.94)
    s.block((1.35, front + 2.7, 4.88), (.74, .74, .13), SNOW)
    s.block((0, -.25, .05), (1.7, .75, .16), PLANK)
    for i in range(3):
        for k in range(5 - i):
            s.rod([(-2.35 + k * .17 + i * .085, -.28, .10 + i * .15, .08), (-2.35 + k * .17 + i * .085, .08, .10 + i * .15, .08)], WOOD if (i + k) % 3 else SHADE, 7)
    # The walls stand on beams that lie half in the ground, and the wind has blown snow against them.
    for side in (-1, 1):
        s.block((side * w / 2, front + d / 2, -.08), (.2, d + .3, .36), SHADE)
        s.block((0, front + (d if side > 0 else 0), -.09), (w + .3, .2, .34), SHADE)
    for x, y, wide, deep, high in ((-2.75, 1.5, .45, 1.3, .30), (-2.7, 3.4, .5, 1.1, .36), (2.75, 1.2, .42, 1.2, .26), (2.75, 3.2, .5, 1.3, .38), (1.75, .0, .8, .34, .22), (-1.3, .0, .5, .28, .14), (-1.2, 4.45, 1.4, .4, .3), (1.3, 4.45, 1.3, .45, .34)):
        heap(s, x, y, wide, deep, high)
    s.finish("CabinOutside_Mesh", parent=root, rough=.01, grain=2)

    # Three parts of their own for the game: the door, what one sees behind it, and somebody at the window.
    leaf = Carving(.4)
    x = -.525
    for wide in (.22, .20, .24, .18, .21):
        leaf.block((x + wide / 2, front - .03, 1.07), (wide - .012, .06, 2.12), WOOD if rnd.random() < .5 else PLANK, (0, rnd.uniform(-.3, .3), 0))
        x += wide
    for z in (.42, 1.70):
        leaf.block((0, front - .075, z), (1.0, .03, .13), BLACK, (0, rnd.uniform(-1, 1), 0))
    leaf.hoop((.38, front - .12, 1.03), .07, .015, BLACK, (80, 0, 0), 12)
    leaf.finish("CabinOutside_Door", (-.525, front - .03, 0), root, rough=.005)
    glow = Carving(.3)
    glow.block((0, front + .06, 1.07), (1.06, .03, 2.12), GLOW)
    glow.finish("CabinOutside_Inside", (0, front + .06, 0), root)
    watcher = Carving(.2)
    watcher.ball((1.50, front - .097, 1.34), (.15, .006, .17), BLACK, seg=16)
    watcher.slab([(-.13, 0), (.13, 0), (.15, .11), (.07, .05), (0, .13), (-.07, .05), (-.15, .11)], .012, BLACK, (1.50, front - .097, 1.49))
    watcher.slab([(-.20, 0), (.20, 0), (.07, .17), (-.07, .17)], .012, BLACK, (1.50, front - .097, 1.03))
    watcher.finish("CabinOutside_Watcher", (1.50, front - .097, 1.0), root)


@made
def pines(root, rnd):
    """Black trees with snow on them. They keep away from the path."""
    s = Carving(.1)
    for x, y, size in ((-5.3, .6, .95), (-6.6, 3.6, 1.25), (4.9, 4.8, 1.15), (6.1, .3, .80), (-7.6, -2.4, 1.0), (7.4, -3.6, 1.1), (-10.5, 1.2, 1.3), (10.2, 1.8, 1.2), (-6.4, -8.4, 1.15),
                       (8.3, -8.8, 1.25), (-12.5, -5.5, 1.2), (12.8, -4.2, 1.3), (-1.6, 7.8, 1.1)):
        at = Vector((x, y, surface(x, y)))
        place = lambda v: at + Vector(v) * size
        s.rod([(*place((0, 0, -.9)), .16 * size), (*place((.03, 0, 1.2)), .12 * size)], SHADE, 7, round_it=False)
        for i in range(6):
            z, r = .7 + i * .72, 1.35 - i * .21
            ring = [(z - rnd.uniform(.05, .30) * (k % 2), r * (rnd.uniform(.86, 1.08) if k % 2 else .74)) for k in range(18)]
            tip = Vector((rnd.uniform(-.06, .06), rnd.uniform(-.06, .06), z + 1.15))
            for ink, lift, wide in ((BLACK, 0, 1), (SNOW, .06, .80)):
                verts = [place((math.cos(math.tau * k / 18) * b * wide, math.sin(math.tau * k / 18) * b * wide, a + lift + (1 - wide) * 1.05)) for k, (a, b) in enumerate(ring)] + [place(tip + Vector((0, 0, lift))), place((0, 0, z + lift + .15))]
                s.add(verts, [(k, (k + 1) % 18, 18) for k in range(18)] + [((k + 1) % 18, k, 19) for k in range(18)], ink)
    s.finish("Pines_Mesh", parent=root, rough=.04, grain=1.5)


RIDGES = (78, -46, 32, 9, SHADE), (112, -52, 52, 13, BLACK), (150, -60, 74, 17, SHADE)


EYE = 20  # about how far in front of the door the camera stands


def ridge_height(rnd, x, base, high, is_peak):
    return base + high * (rnd.uniform(.72, 1.0) if is_peak else rnd.uniform(.40, .62)) * (1 - .22 * math.exp(-(x / 46) ** 2))


def ridge_lines(rnd):
    """The line of each ridge from left to right. It begins with a valley, and every second point is a peak."""
    for y, base, high, step, ink in RIDGES:
        x, line = -190.0, []
        while x < 190:
            line.append((x, ridge_height(rnd, x, base, high, len(line) % 2)))
            x += rnd.uniform(.7, 1.3) * step
        yield y, base, high, step, ink, line


def cut_ridge(s, y, base, ink, line):
    s.slab([(line[0][0], base - 60)] + line + [(line[-1][0], base - 60)], .5, ink, (0, y, 0))
    cut_snow(s, y, line)


def cut_snow(s, y, line):
    for a, b in zip(line, line[1:]):
        if b[1] > a[1]:  # the lit side of a peak
            q = lambda t, drop: (b[0] + (a[0] - b[0]) * t, b[1] + (a[1] - b[1]) * t - drop)
            tall = b[1] - a[1]
            s.slab([q(0, 0), q(.80, 0), q(.62, tall * .10), q(.66, tall * .30), q(.40, tall * .22), q(.36, tall * .46), q(.14, tall * .30)], .3, SNOW, (0, y - .5, 0))


@made
def far_ridges(root, rnd):
    """Mountains that nobody has ever reached, drawn on three sheets. Snow lies on their left sides."""
    s = Carving(.1)
    for y, base, _, _, ink, line in ridge_lines(rnd):
        cut_ridge(s, y, base, ink, line)
    s.finish("FarRidges_Mesh", parent=root)


@made
def far_sides(root, rnd):
    """What only very wide screens show: more ridges and stars to the left and right.

    They stand a little in front of the old ridges, and the first slope covers the place where those end.
    """
    s = Carving(.1)
    for y, base, high, step, ink, line in ridge_lines(random.Random("far_ridges")):
        for side, start in ((-1, line[:1]), (1, line[-1 - (len(line) + 1) % 2:])):
            more = list(start)
            while abs(more[-1][0]) < 330:
                x = more[-1][0] + side * rnd.uniform(.7, 1.3) * step
                more.append((x, ridge_height(rnd, x, base, high, len(more) % 2)))
            near = y - .9
            more = [(x * (near + EYE) / (y + EYE), z * (near + EYE) / (y + EYE)) for x, z in more]
            low = base - 60
            (x, z), (peak_x, peak_z) = more[:2]
            foot = (x - (peak_x - x) * (z - low) / (peak_z - z), low)
            s.slab(([foot] + more + [(more[-1][0], low)])[::side], .5, ink, (0, near, 0))
            cut_snow(s, near, more[::side])
    for _ in range(100):
        s.ball((rnd.choice((-1, 1)) * rnd.uniform(130, 260), 169, rnd.uniform(4, 88)), rnd.choice((.16, .20, .28)), GLOW, seg=6)
    s.finish("FarSides_Mesh", parent=root)


@made
def night_sky(root, rnd):
    s = Carving(.1)
    s.lathe([(0, 9.5), (.3, 9.5)], GLOW, (43, 168, 39), 40, (90, 0, 0))
    for _ in range(130):
        x, z = rnd.uniform(-130, 130), rnd.uniform(4, 88)
        if math.hypot(x - 43, z - 39) > 13:
            s.ball((x, 169, z), rnd.choice((.16, .20, .28)), GLOW, seg=6)
    s.finish("NightSky_Mesh", parent=root)


def paint_word(texture, text, width, height):
    """Paints a word in the font of the headings as a texture, 160 pixels per metre, and saves it with the others."""
    path = os.path.join(os.path.dirname(os.path.abspath(__file__)), "../Assets/_Project/UI/Fonts/PirataOne-Regular.ttf")
    curve = bpy.data.curves.new(text, "FONT")
    curve.body, curve.font, curve.resolution_u = text, bpy.data.fonts.load(path, check_existing=True), 4
    word = bpy.data.objects.new(text, curve)
    bpy.context.collection.objects.link(word)
    mesh = word.evaluated_get(bpy.context.evaluated_depsgraph_get()).to_mesh()
    mesh.calc_loop_triangles()
    low, high = [Vector([pick(v.co[i] for v in mesh.vertices) for i in range(2)]) for pick in (min, max)]
    canvas = Canvas(round(width * 160), round(height * 160), "#CDBD9C", 12)
    scale = min(canvas.w * .92 / (high.x - low.x), canvas.h * .94 / (high.y - low.y))
    middle = (low + high) / 2
    spot = lambda v: (canvas.w / 2 + (v.co.x - middle.x) * scale, canvas.h / 2 - (v.co.y - middle.y) * scale)
    for triangle in mesh.loop_triangles:
        p = [spot(mesh.vertices[i]) for i in triangle.vertices]
        for y in range(int(min(q[1] for q in p)), int(max(q[1] for q in p)) + 1):
            for x in range(int(min(q[0] for q in p)), int(max(q[0] for q in p)) + 1):
                sides = [(p[i - 2][0] - p[i][0]) * (y + .5 - p[i][1]) - (p[i - 2][1] - p[i][1]) * (x + .5 - p[i][0]) for i in range(3)]
                if min(sides) >= 0 or max(sides) <= 0:
                    canvas.dot(x, y, "#1B1817")
    bpy.data.objects.remove(word)
    bpy.data.curves.remove(curve)
    canvas.save(os.path.join(TEX, texture + ".png"))


@made
def signpost(root, rnd):
    """Two boards on a crooked post next to the path. Each board is a part of its own."""
    x, y = -3.7, -2.7
    size, at = 1.35, (x, y, surface(x, y))
    s = Carving(.1)
    s.rod([(0, 0, -.8, .075), (.02, 0, 1.0, .065), (-.03, 0, 2.02, .055)], SHADE, 8)
    s.ball((-.03, 0, 2.08), (.14, .13, .07), SNOW, seg=10)
    s.finish("Signpost_Post", parent=root, scale=size, shift=at, rough=.01)
    s = Carving(.1)
    heap(s, x, y - .05, .62, .55, .20)
    s.finish("Signpost_Snow", parent=root, rough=.01)
    for name, z, long, lean in (("Settings", 1.62, 1.50, -2.5), ("Quit", 1.16, 1.02, 2.0)):
        b = Carving(.6)
        x = .22
        half = long / 2
        b.slab([(x - half, -.17), (x + half, -.17), (x + half + .17, 0), (x + half, .17), (x - half, .17)], .07, WOOD, (0, -.10, z), (0, lean, 0))
        b.slab([(x - half + .02, .165), (x + half - .02, .165), (x + half - .12, .215), (x, .20), (x - half + .1, .22)], .10, SNOW, (0, -.10, z), (0, lean, 0))
        turn = math.radians(lean)
        wide, tall = long - .06, .29
        texture = "sign_" + name.lower()
        paint_word(texture, name, wide, tall)
        place = lambda a, c: (a * math.cos(turn) + c * math.sin(turn), -.139, z + c * math.cos(turn) - a * math.sin(turn))
        b.card([place(x - wide / 2, -tall / 2 - .01), place(x + wide / 2, -tall / 2 - .01), place(x + wide / 2, tall / 2 - .01), place(x - wide / 2, tall / 2 - .01)], texture)
        b.finish("Signpost_" + name, (0, -.10, z), root, size, at, .003)
