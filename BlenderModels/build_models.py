"""Builds every character and prop of the game.

/Applications/Blender.app/Contents/MacOS/Blender -b -P BlenderModels/build_models.py

Writes textures and FBX files into Assets/_Project/Art and all models into BlenderModels/models.blend.
Lengths are metres, characters look along -Y.
"""
import math
import os
import sys

import bpy
from mathutils import Euler, Matrix, Vector

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import textures as T

ART = os.path.join(HERE, "..", "Assets", "_Project", "Art")
TEX = os.path.join(ART, "Textures")
SHEET = 128


class Shape:
    """Collects faces with texture coordinates and turns them into one object."""

    def __init__(self, material=None):
        self.verts, self.faces, self.uvs, self.mats, self.slots = [], [], [], [], []
        self.material = material

    def face(self, points, uvs, material=None):
        material = material or self.material
        if material not in self.slots:
            self.slots.append(material)
        start = len(self.verts)
        self.verts += [Vector(p) for p in points]
        self.faces.append(tuple(range(start, start + len(points))))
        self.uvs.append(uvs)
        self.mats.append(self.slots.index(material))

    def tube(self, rings, area, material=None, caps=True):
        """Skin around rings of points. The seam lies at the first point."""
        n = len(rings[0])
        length = [0.0]
        for a, b in zip(rings, rings[1:]):
            length.append(length[-1] + (sum(b, Vector()) / n - sum(a, Vector()) / n).length)
        for k, (a, b) in enumerate(zip(rings, rings[1:])):
            v0, v1 = length[k] / length[-1], length[k + 1] / length[-1]
            for i in range(n):
                j = (i + 1) % n
                self.face([a[i], a[j], b[j], b[i]],
                          [area(i / n, v0), area((i + 1) / n, v0), area((i + 1) / n, v1), area(i / n, v1)], material)
        if caps:
            for ring, v in ((rings[0][::-1], 0.0), (rings[-1], 1.0)):
                self.face(ring, [area(i / n, v) for i in range(n)], material)

    def loft(self, levels, area, sides=8, boxy=.75, material=None):
        """Stacked outlines from bottom to top: (height, half width, half depth, shift y)."""
        rings = []
        for z, rx, ry, shift in levels:
            ring = []
            for i in range(sides):
                angle = math.pi / 2 + math.tau * i / sides  # the seam is at the back, u = 0.5 at the front
                x, y = math.cos(angle), math.sin(angle)
                x, y = (math.copysign(abs(v) ** boxy, v) for v in (x, y))
                ring.append(Vector((x * rx, y * ry + shift, z)))
            rings.append(ring)
        self.tube(rings, lambda u, v: area(u, 1 - v), material)

    def limb(self, path, area, sides=6, material=None, start_angle=0.0):
        """A tube along (point, radius) pairs."""
        points = [Vector(p) for p, _ in path]
        rings = []
        for k, (_, r) in enumerate(path):
            before, after = points[max(0, k - 1)], points[min(len(points) - 1, k + 1)]
            axis = (after - before).normalized()
            side = axis.cross(Vector((0, 1, 0)) if abs(axis.y) < .9 else Vector((1, 0, 0))).normalized()
            up = axis.cross(side)
            rings.append([points[k] + (side * math.cos(a) + up * math.sin(a)) * r
                          for a in (start_angle + math.tau * i / sides for i in range(sides))])
        self.tube(rings, area, material)

    def box(self, center, size, area=None, material=None, turn=(0, 0, 0), taper=1.0, density=1.0):
        """Without an area the texture repeats once per metre."""
        rotation = Euler([math.radians(a) for a in turn]).to_matrix()
        half = Vector(size) / 2
        corner = lambda x, y, z: Vector((x * half.x * (taper if z > 0 else 1), y * half.y * (taper if z > 0 else 1), z * half.z))
        sides = [((-1, -1, -1), (1, -1, -1), (1, -1, 1), (-1, -1, 1)), ((1, 1, -1), (-1, 1, -1), (-1, 1, 1), (1, 1, 1)),
                 ((1, -1, -1), (1, 1, -1), (1, 1, 1), (1, -1, 1)), ((-1, 1, -1), (-1, -1, -1), (-1, -1, 1), (-1, 1, 1)),
                 ((-1, -1, 1), (1, -1, 1), (1, 1, 1), (-1, 1, 1)), ((-1, 1, -1), (1, 1, -1), (1, -1, -1), (-1, -1, -1))]
        flat = [(0, 2), (0, 2), (1, 2), (1, 2), (0, 1), (0, 1)]
        for ids, (a, b) in zip(sides, flat):
            local = [corner(*i) for i in ids]
            if area:
                uvs = [area(0, 1), area(1, 1), area(1, 0), area(0, 0)]
            else:
                # The grain follows the longer edge.
                p, q = (b, a) if size[a] > size[b] else (a, b)
                uvs = [((c[p] + center[p]) * density, (c[q] + center[q]) * density) for c in local]
            self.face([Vector(center) + rotation @ c for c in local], uvs, material)

    def card(self, points, material):
        self.face(points, [(0, 0), (1, 0), (1, 1), (0, 1)], material)

    def build(self, name, origin=(0, 0, 0), parent=None):
        origin = Vector(origin)
        mesh = bpy.data.meshes.new(name)
        mesh.from_pydata([v - origin for v in self.verts], [], self.faces)
        layer = mesh.uv_layers.new(name="UVMap")
        for polygon, uvs, slot in zip(mesh.polygons, self.uvs, self.mats):
            polygon.material_index = slot
            for loop, uv in zip(polygon.loop_indices, uvs):
                layer.data[loop].uv = uv
        for slot in self.slots:
            mesh.materials.append(material(slot))
        obj = bpy.data.objects.new(name, mesh)
        bpy.context.collection.objects.link(obj)
        place(obj, origin, parent)
        return obj


def material(name):
    if name in bpy.data.materials:
        return bpy.data.materials[name]
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    image = m.node_tree.nodes.new("ShaderNodeTexImage")
    image.image = bpy.data.images.load(os.path.join(TEX, name + ".png"))
    image.interpolation = "Closest"
    shader = m.node_tree.nodes["Principled BSDF"]
    m.node_tree.links.new(image.outputs[0], shader.inputs["Base Color"])
    m.node_tree.nodes.active = image
    return m


WORLD = {}


def place(obj, origin, parent):
    origin = Vector(origin)
    WORLD[obj.name] = origin
    if parent:
        obj.parent = parent
        obj.location = origin - WORLD[parent.name]
    else:
        obj.location = origin


def area(rect):
    x0, y0, x1, y1 = (rect[0] + .5, rect[1] + .5, rect[2] - .5, rect[3] - .5)
    return lambda u, v: ((x0 + (x1 - x0) * u) / SHEET, 1 - (y0 + (y1 - y0) * v) / SHEET)


HEAD, TORSO, ARM, LEG, HAIR, SKIN = map(area, (T.HEAD, T.TORSO, T.ARM, T.LEG, T.HAIR, T.SKIN))
EXTRA = [area(r) for r in T.EXTRA]


# ---------------------------------------------------------------- people

def eye(shape, x, y, z, r, rect):
    """A bulging eye: a short tube whose front shows the painted pupil."""
    sides = 8
    ring = lambda dy, k: [Vector((x + math.cos(a) * r * k, y + dy, z + math.sin(a) * r * k))
                          for a in (math.tau * (i + .5) / sides for i in range(sides))]
    back, front = ring(0.03, 1.0), ring(-r * .55, .8)
    look = area(rect)
    shape.tube([back, front], lambda u, v: look(.05, .95), caps=False)
    shape.face(front, [look(.5 + math.cos(a) * .5, .5 - math.sin(a) * .5)
                       for a in (math.tau * (i + .5) / sides for i in range(sides))])


def spike(shape, base, tip, r, uv=HAIR, sides=4):
    shape.limb([(base, r), (tip, r * .12)], uv, sides)


def rim(shape, x, y, z, r, uv, thick=.012, sides=8):
    points = [Vector((x + math.cos(a) * r, y, z + math.sin(a) * r)) for a in (math.tau * i / sides for i in range(sides + 1))]
    for a, b in zip(points, points[1:]):
        shape.limb([(a, thick), (b, thick)], uv, 4)


def leo(h, z):
    head_levels = [(0, .10, .10, 0), (.07, .16, .15, -.01), (.20, .19, .17, -.01), (.33, .18, .17, 0), (.42, .12, .12, .01)]
    for side in (-1, 1):
        h.box((side * .215, 0, z + .19), (.03, .10, .13), SKIN, turn=(0, side * 12, side * 24))
    h.limb([((0, -.17, z + .19), .032), ((.01, -.235, z + .17), .04), ((.01, -.25, z + .165), .015)], SKIN, 6)
    h.loft([(z + .27, .188, .168, .035), (z + .37, .178, .165, .02), (z + .44, .10, .10, .01)], HAIR, 8)
    for x, y, dx, dy, l in ((-.12, -.08, -.10, -.10, .16), (0, -.10, .03, -.13, .17), (.11, -.07, .13, -.06, .15), (-.13, .05, -.15, .04, .15),
                            (.12, .07, .12, .10, .17), (0, .04, -.03, .02, .22), (-.04, .13, -.05, .13, .13), (.05, -.02, .09, .01, .19)):
        spike(h, (x, y, z + .33), (x + dx, y + dy, z + .36 + l), .085)
    h.box((-.075, -.175, z + .335), (.09, .03, .022), HAIR, turn=(0, 14, 0))
    h.box((.08, -.175, z + .35), (.09, .03, .022), HAIR, turn=(0, -4, 0))
    return head_levels, [(-.075, .066, .255), (.08, .052, .26)], -.165


def mira(h, z):
    levels = [(0, .06, .07, 0), (.06, .10, .11, -.015), (.18, .145, .14, -.01), (.32, .15, .145, 0), (.42, .10, .10, 0)]
    h.loft([(z + .06, .17, .13, .055), (z + .22, .20, .15, .05), (z + .37, .17, .16, .03), (z + .46, .09, .10, .02)], HAIR, 8)
    h.box((0, -.135, z + .345), (.26, .05, .085), HAIR, turn=(8, 0, 0))
    h.limb([((0, -.145, z + .24), .014), ((0, -.23, z + .155), .024), ((0, -.16, z + .14), .02)], SKIN, 5)
    for x in (-.075, .075):
        rim(h, x, -.185, z + .225, .062, EXTRA[1])
    h.limb([((-.018, -.19, z + .235), .008), ((.018, -.19, z + .235), .008)], EXTRA[1], 4)
    for x in (-.155, .155):
        h.limb([((x, -.03, z + .12), .012), ((x, -.03, z + .05), .028)], EXTRA[1], 5)
    h.limb([((0, .10, z + .45), .05), ((.0, .13, z + .53), .075), ((0, .14, z + .60), .03)], HAIR, 6)
    return levels, [(-.075, .05, .225), (.075, .05, .225)], -.145


def brandt(h, z):
    levels = [(0, .13, .12, 0), (.06, .19, .17, -.01), (.17, .20, .18, -.01), (.32, .20, .20, .01), (.45, .17, .18, .02), (.52, .08, .09, .02)]
    for side in (-1, 1):
        h.limb([((side * .19, .06, z + .19), .07), ((side * .27, .07, z + .25), .075), ((side * .31, .08, z + .33), .03)], HAIR, 5)
        h.box((side * .212, -.01, z + .19), (.03, .09, .12), SKIN, turn=(0, 0, side * 18))
        h.limb([((0, -.205, z + .125), .04), ((side * .10, -.215, z + .10), .045), ((side * .20, -.19, z + .125), .03), ((side * .25, -.17, z + .19), .006)], HAIR, 5)
        h.box((side * .09, -.185, z + .335), (.11, .05, .04), HAIR, turn=(0, side * -14, 0))
    h.limb([((0, -.18, z + .20), .045), ((0, -.27, z + .175), .058), ((0, -.29, z + .165), .025)], EXTRA[3], 6)
    rim(h, .09, -.215, z + .25, .068, EXTRA[0], .011)
    h.limb([((.155, -.20, z + .24), .006), ((.20, -.14, z + .02), .006), ((.12, -.14, z - .16), .006)], EXTRA[0], 4)
    return levels, [(-.085, .045, .25), (.09, .055, .25)], -.18


def champion(h, z):
    levels = [(0, .15, .13, 0), (.06, .18, .16, -.03), (.13, .17, .155, -.02), (.26, .14, .14, 0), (.38, .13, .13, .01), (.42, .09, .09, .01)]
    h.loft([(z + .33, .145, .145, .015), (z + .41, .135, .135, .02), (z + .45, .07, .07, .02)], HAIR, 8)
    h.box((0, -.155, z + .285), (.27, .055, .045), HAIR)
    h.limb([((0, -.14, z + .25), .025), ((0, -.20, z + .165), .038), ((0, -.16, z + .15), .02)], SKIN, 5)
    for side in (-1, 1):
        h.box((side * .16, .01, z + .20), (.03, .07, .10), SKIN)
        h.box((side * .13, -.09, z + .14), (.05, .10, .16), HAIR)
    h.loft([(z + .44, .085, .085, .01), (z + .475, .092, .092, .01)], EXTRA[0], 8)
    for i in range(6):
        a = math.tau * i / 6
        p = Vector((math.cos(a) * .08, math.sin(a) * .08 + .01, z + .47))
        spike(h, p, p + Vector((math.cos(a) * .02, math.sin(a) * .02, .075)), .028, EXTRA[0])
    return levels, [(-.062, .034, .225), (.062, .034, .225)], -.142


def player(h, z):
    levels = [(0, .09, .10, 0), (.07, .15, .15, -.01), (.20, .18, .17, 0), (.33, .17, .17, .01), (.42, .11, .11, .01)]
    h.loft([(z + .25, .19, .185, .02), (z + .36, .185, .185, .02), (z + .45, .12, .12, .02), (z + .49, .05, .05, .02)], EXTRA[0], 8)
    h.loft([(z + .24, .20, .195, .02), (z + .30, .20, .195, .02)], EXTRA[1], 8)
    h.limb([((0, .02, z + .48), .04), ((0, .02, z + .53), .06), ((0, .02, z + .58), .03)], EXTRA[1], 6)
    h.limb([((0, -.16, z + .17), .03), ((0, -.215, z + .15), .038), ((0, -.18, z + .14), .02)], SKIN, 5)
    for side in (-1, 1):
        h.box((side * .195, .0, z + .17), (.03, .08, .10), SKIN, turn=(0, 0, side * 20))
    return levels, [(-.072, .046, .205), (.072, .046, .205)], -.16


#            face      hips to neck: height, half width, half depth, shift        shoulder (x, height)  arm and leg thickness
BODIES = {
    "Leo": (leo, [(0, .15, .12, 0), (.16, .16, .13, 0), (.36, .19, .13, 0), (.46, .13, .10, 0), (.50, .11, .10, .03)], (.20, .38), .048, .07),
    "Mira": (mira, [(0, .13, .10, 0), (.16, .11, .09, 0), (.42, .16, .10, 0), (.52, .07, .06, 0), (.66, .055, .055, 0)], (.165, .43), .036, .055),
    "Brandt": (brandt, [(0, .22, .19, -.01), (.16, .27, .25, -.04), (.34, .23, .19, -.01), (.46, .15, .12, 0), (.48, .12, .10, 0)], (.245, .37), .06, .075),
    "Champion": (champion, [(0, .19, .15, 0), (.20, .27, .18, 0), (.46, .42, .20, 0), (.56, .30, .16, 0), (.62, .15, .12, 0)], (.40, .48), .085, .085),
    "Player": (player, [(0, .15, .12, 0), (.18, .16, .13, 0), (.38, .19, .13, 0), (.47, .11, .09, 0), (.49, .09, .08, 0)], (.20, .38), .05, .07),
}
SEAT, STAND = .50, .56


def person(name, seated):
    face, torso, (sx, sz), arm, leg = BODIES[name]
    mat = "person_" + name.lower()
    hip = SEAT if seated else STAND
    prefix = name + ("_Sitting" if seated else "_Standing")
    root = bpy.data.objects.new(prefix, None)
    bpy.context.collection.objects.link(root)
    place(root, (0, 0, 0), None)

    body = Shape(mat)
    body.loft([(hip + z, rx, ry, s) for z, rx, ry, s in torso], TORSO, 8, .8)
    if name == "Leo":  # hood
        body.loft([(hip + .36, .15, .07, .10), (hip + .47, .17, .10, .09), (hip + .53, .13, .06, .11)], TORSO, 6)
    if name == "Brandt":  # bow tie
        for side in (-1, 1):
            body.limb([((side * .01, -.13, hip + .44), .018), ((side * .11, -.14, hip + .45), .055)], EXTRA[1], 4)
    if name == "Champion":  # bow tie and medal
        for side in (-1, 1):
            body.limb([((side * .01, -.16, hip + .57), .016), ((side * .08, -.17, hip + .575), .042)], EXTRA[1], 4)
        body.limb([((.15, -.205, hip + .34), .05), ((.15, -.23, hip + .34), .05)], EXTRA[0], 8)
        body.box((.15, -.205, hip + .43), (.05, .02, .10), EXTRA[1])
    if name == "Mira":  # chain with a small knight's gem
        body.limb([((0, -.10, hip + .37), .02), ((0, -.115, hip + .32), .035), ((0, -.10, hip + .28), .01)], EXTRA[1], 4)
    body_object = body.build(prefix + "_Body", (0, 0, hip), root)

    z = hip + torso[-1][0] - .02
    head = Shape(mat)
    levels, eyes, front = face(head, z)
    head.loft([(z + dz, rx, ry, s) for dz, rx, ry, s in levels], HEAD, 10, .8)
    head_object = head.build(prefix + "_Head", (0, 0, z), body_object)
    eye_shape = Shape(mat)
    eye_z = sum(e[2] for e in eyes) / 2
    for (x, r, dz), rect in zip(eyes, (T.EYE_R, T.EYE_L)):
        eye(eye_shape, x, front, z + dz, r, rect)
    eye_shape.build(prefix + "_Eyes", (0, front, z + eye_z), head_object)

    for side, label in ((1, "LeftArm"), (-1, "RightArm")):
        shoulder = Vector((side * sx, 0, hip + sz))
        if seated:  # forearms rest on the table, 0.75 above the floor
            elbow, hand = Vector((side * (sx + .10), -.17, .80)), Vector((side * (.13 if side > 0 else .2), -.46, .80))
        else:
            elbow, hand = shoulder + Vector((side * .07, .02, -.20)), shoulder + Vector((side * .09, -.05, -.40))
        a = Shape(mat)
        a.limb([(shoulder + Vector((0, 0, .02)), arm * .8), (shoulder.lerp(elbow, .3), arm * 1.15), (elbow, arm), (elbow.lerp(hand, .72), arm * .95),
                (elbow.lerp(hand, .74), arm * .72), (hand, arm * 1.05), (hand + (hand - elbow).normalized() * .07, arm * .55)], ARM, 6)
        thumb = hand + Vector((-side * arm * 1.2, 0, .015))
        a.limb([(hand, arm * .4), (thumb + (hand - elbow).normalized() * .03, arm * .3)], SKIN, 4)
        a.build(prefix + "_" + label, shoulder, body_object)

    for side, label in ((1, "LeftLeg"), (-1, "RightLeg")):
        x = side * torso[0][1] * .55
        hip_point = Vector((x, 0, hip))
        l = Shape(mat)
        if seated:
            path = [((x, .02, hip), leg), ((x * 1.2, -.28, hip + .01), leg), ((x * 1.25, -.33, hip - .05), leg * .95), ((x * 1.25, -.32, .10), leg * .7)]
        else:
            path = [((x, 0, hip + .02), leg), ((x * 1.05, -.01, hip * .5), leg * .85), ((x * 1.05, 0, .10), leg * .75)]
        foot = Vector(path[-1][0])
        l.limb(path, lambda u, v: LEG(u, v * .8), 6)
        l.box((foot.x, foot.y - .05, .05), (leg * 1.9, .24, .10), lambda u, v: LEG(u, .86 + v * .12), taper=.8)
        l.build(prefix + "_" + label, hip_point, root)
    return root


# ---------------------------------------------------------------- props

def tiled(u, v):
    return u * 2, v * 2


def group(name):
    root = bpy.data.objects.new(name, None)
    bpy.context.collection.objects.link(root)
    place(root, (0, 0, 0), None)
    return root


def simple(name):
    def wrap(build):
        def make():
            root = group(name)
            shape = Shape()
            build(shape, root)
            shape.build(name + "_Mesh", (0, 0, 0), root)
            return root
        PROPS.append(make)
        return make
    return wrap


PROPS = []


@simple("Table")
def table(s, _):
    s.box((0, 0, .725), (1.15, 1.5, .05), material="wood_table")
    s.box((0, 0, .69), (1.19, 1.54, .03), material="wood_dark")
    s.box((0, 0, .63), (.95, 1.3, .10), material="wood_dark")
    for x in (-.42, .42):
        for y in (-.6, .6):
            s.loft([(0, .035, .035, 0), (.05, .05, .05, 0), (.10, .03, .03, 0), (.35, .05, .05, 0), (.52, .035, .035, 0), (.62, .055, .055, 0)], tiled, 6, material="wood_dark")
            for v in s.verts[-6 * 4 * 5 - 12:]:
                v.x += x
                v.y += y


@simple("Chair")
def chair(s, _):
    s.box((0, 0, .44), (.46, .44, .05), material="carpet")
    s.box((0, 0, .40), (.48, .46, .04), material="wood_dark")
    for x in (-.2, .2):
        s.box((x, -.19, .19), (.05, .05, .38), material="wood_dark")
        s.box((x, .20, .52), (.05, .05, 1.04), material="wood_dark", turn=(-4, 0, 0))
    s.box((0, .235, .98), (.50, .05, .12), material="wood_warm", turn=(-4, 0, 0))
    for x in (-.1, 0, .1):
        s.box((x, .215, .70), (.04, .03, .46), material="wood_warm", turn=(-4, 0, 0))


@simple("Lamp")
def lamp(s, _):
    """The origin is at the bulb, the cord goes up."""
    s.limb([((0, 0, .15), .012), ((0, 0, 2.6), .012)], tiled, 4, "black")
    s.loft([(-.02, .36, .36, 0), (.05, .33, .33, 0), (.20, .10, .10, 0), (.26, .05, .05, 0)], tiled, 10, 1, "shade_green")
    s.loft([(-.025, .37, .37, 0), (0, .37, .37, 0)], tiled, 10, 1, "gold")
    s.loft([(-.035, .31, .31, 0), (-.024, .31, .31, 0)], tiled, 10, 1, "glow")
    s.loft([(-.10, .03, .03, 0), (-.07, .06, .06, 0), (-.03, .05, .05, 0)], tiled, 6, 1, "glow")


@simple("Board")
def small_board(s, _):
    """The 8 x 16 board on the hall's tables. Its surface is at height 0."""
    q = .0625
    s.box((0, 0, -.012), (8 * q + .07, 16 * q + .07, .022), material="wood_dark")
    for x in range(8):
        for y in range(16):
            px, py = (x - 4) * q, (y - 8) * q
            s.face([(px, py, 0), (px + q, py, 0), (px + q, py + q, 0), (px, py + q, 0)], [(0, 0), (1, 0), (1, 1), (0, 1)],
                   "tile_light" if (x + y) % 2 else "tile_dark")


def clock():
    root = group("Clock")
    s = Shape()
    s.box((0, 0, .07), (.27, .09, .13), material="wood_warm", density=3)
    s.box((0, 0, .008), (.30, .11, .016), material="wood_dark", density=3)
    for x in (-.065, .065):
        s.limb([((x, -.044, .072), .050), ((x, -.050, .072), .050)], tiled, 10, "gold")
        s.limb([((x, -.050, .072), .043), ((x, -.053, .072), .043)], tiled, 10, "paper")
    s.build("Clock_Mesh", (0, 0, 0), root)
    for x, name in ((-.065, "Player"), (.065, "Opponent")):
        b = Shape()
        b.limb([((x, 0, .13), .012), ((x, 0, .158), .012), ((x, 0, .160), .024), ((x, 0, .172), .022)], tiled, 6, "gold")
        b.build("Clock_Button" + name, (x, 0, .13), root)
        h = Shape()
        h.box((x, -.056, .072 + .015), (.006, .003, .036), material="black")
        h.build("Clock_Hand" + name, (x, -.056, .072), root)
    return root


PROPS.append(clock)


@simple("Trophy")
def trophy(s, _):
    s.box((0, 0, .06), (.74, .74, .12), material="wood_dark")
    s.box((0, 0, .50), (.56, .56, .78), material="wood_warm")
    s.box((0, 0, .92), (.68, .68, .07), material="wood_dark")
    s.box((0, -.285, .56), (.30, .02, .16), material="gold")
    s.box((0, 0, .99), (.26, .26, .08), material="black")
    s.loft([(1.03, .10, .10, 0), (1.07, .04, .04, 0), (1.17, .035, .035, 0), (1.24, .13, .13, 0), (1.48, .20, .20, 0), (1.52, .215, .215, 0)], tiled, 8, 1, "gold")
    for side in (-1, 1):
        s.limb([((side * .18, 0, 1.45), .02), ((side * .31, 0, 1.44), .022), ((side * .30, 0, 1.31), .022), ((side * .14, 0, 1.25), .018)], tiled, 5, "gold")
    # A golden pawn stands in the cup.
    s.loft([(1.50, .10, .10, 0), (1.55, .09, .09, 0), (1.60, .05, .05, 0), (1.70, .035, .035, 0), (1.72, .065, .065, 0), (1.74, .04, .04, 0),
            (1.78, .07, .07, 0), (1.83, .07, .07, 0), (1.87, .03, .03, 0)], tiled, 7, 1, "gold")


@simple("Window")
def window(s, _):
    s.card([(-.55, 0, 1.1), (.55, 0, 1.1), (.55, 0, 2.7), (-.55, 0, 2.7)], "night")
    for x in (-.6, 0, .6):
        s.box((x, -.03, 1.9), (.10 if x else .05, .08, 1.7), material="wood_warm")
    for z, h in ((1.06, .10), (1.9, .05), (2.74, .10)):
        s.box((0, -.03, z), (1.3, .08, h), material="wood_warm")
    s.box((0, -.09, 1.0), (1.45, .2, .06), material="wood_warm")
    for side in (-1, 1):
        for k in range(3):
            s.box((side * (.66 + k * .10), -.10 - (k % 2) * .03, 1.85), (.10, .06, 2.1), material="carpet", taper=.9)
    s.limb([((-1.05, -.12, 2.92), .025), ((1.05, -.12, 2.92), .025)], tiled, 5, "gold")


@simple("Door")
def door(s, _):
    for side in (-1, 1):
        s.box((side * .46, -.03, 1.1), (.90, .07, 2.2), material="wood_warm")
        s.box((side * .46, -.07, 1.65), (.62, .03, .75), material="wood_dark")
        s.box((side * .46, -.07, .60), (.62, .03, .75), material="wood_dark")
        s.limb([((side * .08, -.06, 1.08), .02), ((side * .08, -.13, 1.08), .035)], tiled, 6, "gold")
        s.box((side * .98, -.04, 1.15), (.14, .12, 2.3), material="wood_dark")
    s.box((0, -.05, 2.36), (2.2, .14, .18), material="wood_dark")


@simple("Shelf")
def shelf(s, _):
    for x in (-.78, .78):
        s.box((x, 0, 1.05), (.06, .34, 2.1), material="wood_dark")
    s.box((0, .15, 1.05), (1.5, .03, 2.1), material="wood_dark")
    for k in range(5):
        z = .06 + k * .50
        s.box((0, 0, z), (1.52, .34, .05), material="wood_dark")
        if k < 4:
            lean = .74 if k != 2 else .30
            s.face([(-.74, -.09, z + .025), (lean, -.09, z + .025), (lean, -.09, z + .41), (-.74, -.09, z + .41)],
                   [(k * .23, 0), (k * .23 + (lean + .74), 0), (k * .23 + (lean + .74), 1), (k * .23, 1)], "books")
    s.loft([(1.09, .10, .08, -.02), (1.13, .05, .05, -.02), (1.28, .12, .10, -.02), (1.36, .07, .06, -.02)], tiled, 7, 1, "clay")
    for v in s.verts[-7 * 4 * 3 - 14:]:
        v.x += .53


@simple("Banner")
def banner(s, _):
    n, width, height = 8, 5.4, .95
    point = lambda i, top: Vector(((i / n - .5) * width, -.02 - .03 * (i % 2), (height if top else 0) - .16 * math.sin(math.pi * i / n)))
    for i in range(n):
        s.face([point(i, 0), point(i + 1, 0), point(i + 1, 1), point(i, 1)], [(i / n, 0), ((i + 1) / n, 0), ((i + 1) / n, 1), (i / n, 1)], "banner")
    for side in (-1, 1):
        s.limb([((side * width / 2, 0, .95), .012), ((side * (width / 2 + .35), 0, 1.25), .012)], tiled, 4, "rope")


@simple("Barrier")
def barrier(s, _):
    for x in (-.8, .8):
        s.loft([(0, .15, .15, 0), (.04, .14, .14, 0), (.07, .035, .035, 0), (.80, .03, .03, 0), (.84, .06, .06, 0), (.91, .06, .06, 0), (.95, .02, .02, 0)], tiled, 7, 1, "gold")
        for v in s.verts[-7 * 4 * 6 - 14:]:
            v.x += x
    s.limb([((x, 0, .78 - .28 * math.sin(math.pi * (x + .8) / 1.6)), .035) for x in (-.8, -.5, -.2, .2, .5, .8)], tiled, 5, "rope")


@simple("Plant")
def plant(s, _):
    s.loft([(0, .15, .15, 0), (.30, .21, .21, 0), (.31, .24, .24, 0), (.37, .24, .24, 0)], tiled, 7, 1, "clay")
    for i in range(9):
        a, l = i * 2.4, .38 + .05 * (i % 4)
        d, side = Vector((math.cos(a), math.sin(a), 0)), Vector((-math.sin(a), math.cos(a), 0)) * .09
        base, mid, tip = Vector((0, 0, .34)), d * l * .55 + Vector((0, 0, .75 + .07 * (i % 3))), d * l * 1.15 + Vector((0, 0, .55 + .1 * (i % 3)))
        for p in ([base - side * .3, base + side * .3, mid + side, mid - side], [mid - side, mid + side, tip + side * .1, tip - side * .1]):
            s.card(p, "leaf")
            s.card(p[::-1], "leaf")


@simple("Mug")
def mug(s, _):
    s.loft([(0, .035, .035, 0), (.09, .04, .04, 0)], tiled, 7, 1, "paper")
    s.loft([(.088, .034, .034, 0), (.0915, .034, .034, 0)], tiled, 7, 1, "wood_dark")
    s.limb([((.035, 0, .075), .008), ((.07, 0, .07), .008), ((.068, 0, .03), .008), ((.035, 0, .02), .008)], tiled, 4, "paper")


def poster(name, texture):
    @simple(name)
    def build(s, _):
        s.card([(-.32, -.03, -.4), (.32, -.03, -.4), (.32, -.03, .4), (-.32, -.03, .4)], texture)
        for x in (-.35, .35):
            s.box((x, -.02, 0), (.06, .05, .92), material="wood_dark")
        for z in (-.43, .43):
            s.box((0, -.02, z), (.76, .05, .06), material="wood_dark")


poster("Poster_Pawn", "poster_pawn")
poster("Poster_Face", "poster_face")


@simple("Hall")
def hall(s, _):
    """Floor and three walls. The side towards the camera (-Y) stays open."""
    w, d, h = 17.0, 9.0, 3.8
    s.box((0, 0, -.1), (w, d, .2), material="wood_floor")
    s.box((0, -.5, .006), (w - 2.4, 5.6, .012), material="carpet")
    for z, k in ((-3.25, 1), (2.25, 1)):
        s.box((0, z, .009), (w - 2.4, .08, .014), material="gold")
    walls = [((0, d / 2 + .1, 0), (w + .4, .2)), ((-w / 2 - .1, 0, 0), (.2, d)), ((w / 2 + .1, 0, 0), (.2, d))]
    for (x, y, _z), (sx, sy) in walls:
        s.box((x, y, h / 2), (sx, sy, h), material="plaster")
        grow = lambda t: (sx + t if sx < 1 else sx, sy + t if sy < 1 else sy)
        for z, tall, thick, mat in ((.55, 1.1, .08, "wood_dark"), (.09, .18, .14, "wood_warm"), (1.12, .07, .16, "wood_warm"), (h - .08, .16, .2, "wood_dark")):
            gx, gy = grow(thick)
            s.box((x, y, z), (gx, gy, tall), material=mat)
    for i in range(18):
        s.box((-8.5 + i, d / 2 - .05, .6), (.07, .06, .9), material="wood_warm")
    for side in (-1, 1):
        for i in range(9):
            s.box((side * (w / 2 - .05), -4 + i, .6), (.06, .07, .9), material="wood_warm")


@simple("MatchTable")
def match_table(s, _):
    """The table top around the playing board. One unit is one square, the surface is at height 0."""
    for i in range(6):
        x = -10 + i * 4
        s.box((x, 0, -.35), (3.96, 23, .7), material="wood_table", density=.18)
    for y in (-11.7, 11.7):
        s.box((0, y, -.38), (24.6, .7, .86), material="wood_dark", density=.18)
    for x in (-12.2, 12.2):
        s.box((x, 0, -.38), (.6, 23.4, .86), material="wood_dark", density=.18)


# A bevelled tile for the playing board, 1 x 1 with its surface at +0.06.
@simple("Tile")
def tile(s, _):
    e, b, t, z = .5, .455, .06, .03
    ring = lambda r, h: [Vector((-r, -r, h)), Vector((r, -r, h)), Vector((r, r, h)), Vector((-r, r, h))]
    low, mid, top = ring(e, -t), ring(e, z), ring(b, t)
    uv = lambda p: (p.x + .5, p.y + .5)
    s.face(top, [uv(p) for p in top], "tile_light")
    for i in range(4):
        j = (i + 1) % 4
        for a, c in ((low, mid), (mid, top)):
            s.face([a[i], a[j], c[j], c[i]], [uv(a[i]), uv(a[j]), uv(c[j]), uv(c[i])], "tile_light")


# ---------------------------------------------------------------- output

# Unity's up is Y. The parts are turned before the export, so that joints have no rotation of their own in Unity.
TO_UNITY = Matrix.Rotation(math.radians(-90), 4, "X")


def turn(root, matrix):
    for obj in [root, *root.children_recursive]:
        obj.location = matrix @ obj.location
        if obj.type == "MESH":
            obj.data.transform(matrix)
    bpy.context.view_layer.update()


def export(root, folder):
    turn(root, TO_UNITY)
    bpy.ops.object.select_all(action="DESELECT")
    for obj in [root, *root.children_recursive]:
        obj.select_set(True)
    bpy.ops.export_scene.fbx(filepath=os.path.join(ART, folder, root.name + ".fbx"), use_selection=True, object_types={"EMPTY", "MESH"},
                             apply_scale_options="FBX_SCALE_UNITS", use_space_transform=False, mesh_smooth_type="FACE", add_leaf_bones=False, bake_anim=False, path_mode="STRIP")
    turn(root, TO_UNITY.inverted())


def triangles(root):
    return sum(len(p.vertices) - 2 for o in root.children_recursive if o.type == "MESH" for p in o.data.polygons)


def main():
    T.write_all(TEX)
    bpy.ops.wm.read_factory_settings(use_empty=True)
    x = 0
    people, props = [], []
    for name in BODIES:
        for seated in ([True, False] if name == "Player" else [True]):
            people.append(person(name, seated))
    for make in PROPS:
        props.append(make())
    for folder, roots in (("Characters", people), ("Props", props)):
        os.makedirs(os.path.join(ART, folder), exist_ok=True)
        for root in roots:
            for obj in root.children_recursive:
                if obj.type == "MESH":
                    # Loose parts are closed shapes, so their outside can be found.
                    obj.data.validate()
            export(root, folder)
            print("MODEL", root.name, triangles(root))
    for i, root in enumerate(people):
        root.location = (i * 1.2, 0, 0)
    for i, root in enumerate(props):
        root.location = ((i % 6) * 3, 5 + i // 6 * 4, 0)
    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(HERE, "models.blend"))


main()
