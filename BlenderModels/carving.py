"""Wood carving tools for the opponents and the cabin.

Colours are inks: ink_wood, ink_plank, ink_shade, ink_black, ink_red, ink_gold, ink_snow and ink_glow. They need no texture.
Instead the texture coordinates hold a number for every part, so the shader can cut and outline each part on its own.
"""
import contextlib
import math

import bmesh
import bpy
from mathutils import Euler, Vector, noise

from shapes import Shape

WOOD, PLANK, SHADE, BLACK, RED, GOLD, GLOW, SNOW = ("ink_" + n for n in ("wood", "plank", "shade", "black", "red", "gold", "glow", "snow"))


def turned(rot):
    return Euler([math.radians(a) for a in rot]).to_matrix()


def smooth(points, steps=5):
    """Rounds a line of points of any dimension."""
    line = [points[0], *points, points[-1]]
    out = []
    for a, b, c, d in zip(line, line[1:], line[2:], line[3:]):
        for k in range(steps):
            t = k / steps
            out.append(tuple(.5 * (2 * q + (r - p) * t + (2 * p - 5 * q + 4 * r - s) * t * t + (3 * q - p - 3 * r + s) * t ** 3)
                             for p, q, r, s in zip(a, b, c, d)))
    return out + [tuple(points[-1])]


class Carving(Shape):
    def __init__(self, seed=.1):
        super().__init__(WOOD)
        self.part = seed
        self.is_melting = False

    def add(self, verts, faces, ink):
        if not self.is_melting:
            self.part = (self.part + .618034) % 1
        for f in faces:
            self.face([verts[i] for i in f], [(self.part, .5)] * len(f), ink or WOOD)

    def rings(self, rings, ink):
        n = len(rings[0])
        verts = [v for ring in rings for v in ring]
        faces = [(k * n + i, k * n + (i + 1) % n, (k + 1) * n + (i + 1) % n, (k + 1) * n + i) for k in range(len(rings) - 1) for i in range(n)]
        self.add(verts, faces + [tuple(range(n))[::-1], tuple(range(len(verts) - n, len(verts)))], ink)

    def ball(self, c, r, ink=None, rot=(0, 0, 0), seg=16, power=1.0):
        """A power below 1 makes it boxier."""
        r = r if hasattr(r, "__len__") else (r, r, r)
        bend = lambda v: math.copysign(abs(v) ** power, v)
        m, rows = turned(rot), max(4, seg // 2)
        out = []
        for k in range(rows + 1):
            t = math.pi * min(max(k, .22), rows - .22) / rows
            out.append([m @ Vector((r[0] * bend(math.sin(t)) * bend(math.cos(p)), r[1] * bend(math.sin(t)) * bend(math.sin(p)), r[2] * bend(math.cos(t)))) + Vector(c)
                        for p in (math.tau * j / seg for j in range(seg))])
        self.rings(out, ink)

    def lathe(self, profile, ink=None, loc=(0, 0, 0), seg=18, rot=(0, 0, 0)):
        """A turned shape from (height, radius) pairs."""
        m = turned(rot)
        self.rings([[m @ Vector((r * math.cos(p), r * math.sin(p), z)) + Vector(loc) for p in (math.tau * j / seg for j in range(seg))] for z, r in profile], ink)

    def rod(self, points, ink=None, seg=7, flat=1.0, round_it=True):
        """A bar along (x, y, z, radius) points."""
        line = smooth(points, 4) if round_it and len(points) > 2 else points
        out, side = [], None
        for i, p in enumerate(line):
            axis = (Vector(line[min(len(line) - 1, i + 1)][:3]) - Vector(line[max(0, i - 1)][:3])).normalized()
            side = axis.cross(Vector((0, 0, 1)) if abs(axis.z) < .95 else Vector((0, 1, 0))).normalized() if side is None else (side - axis * side.dot(axis)).normalized()
            up = side.cross(axis)
            out.append([Vector(p[:3]) + (side * math.cos(q) + up * math.sin(q) * flat) * max(p[3], .002) for q in (math.tau * j / seg for j in range(seg))])
        self.rings(out, ink)

    def slab(self, poly, thick, ink=None, loc=(0, 0, 0), rot=(0, 0, 0)):
        """A flat shape drawn in x and z, thick along y."""
        m, n = turned(rot), len(poly)
        verts = [m @ Vector((x, y, z)) + Vector(loc) for y in (-thick / 2, thick / 2) for x, z in poly]
        self.add(verts, [tuple(range(n)), tuple(range(n, 2 * n))[::-1]] + [((i + 1) % n, i, i + n, (i + 1) % n + n) for i in range(n)], ink)

    def block(self, c, size, ink=None, rot=(0, 0, 0), taper=1.0):
        m, (a, b, h) = turned(rot), (v / 2 for v in size)
        verts = [m @ Vector((x * a * t, y * b * t, z * h)) + Vector(c) for z, t in ((-1, 1), (1, taper)) for x, y in ((-1, -1), (1, -1), (1, 1), (-1, 1))]
        self.add(verts, [(3, 2, 1, 0), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)], ink)

    def hoop(self, c, r, t, ink=None, rot=(0, 0, 0), seg=18):
        m = turned(rot)
        out = []
        for i in range(seg):
            a = math.tau * i / seg
            axis = Vector((math.cos(a), math.sin(a), 0))
            out.append([m @ (axis * (r + t * math.cos(q)) + Vector((0, 0, t * math.sin(q)))) + Vector(c) for q in (math.tau * j / 6 for j in range(6))])
        n = 6
        verts = [v for ring in out for v in ring]
        self.add(verts, [(k * n + i, k * n + (i + 1) % n, ((k + 1) % seg) * n + (i + 1) % n, ((k + 1) % seg) * n + i) for k in range(seg) for i in range(n)], ink)

    @contextlib.contextmanager
    def melted(self, ink=None, voxel=.045, keep=.18):
        """Everything added inside becomes one piece of wood with coarse knife cuts."""
        verts, faces = len(self.verts), len(self.faces)
        self.part = (self.part + .618034) % 1
        self.is_melting = True
        yield
        self.is_melting = False
        mesh = bpy.data.meshes.new("melt")
        mesh.from_pydata(self.verts[verts:], [], [tuple(i - verts for i in f) for f in self.faces[faces:]])
        close(mesh)
        obj = bpy.data.objects.new("melt", mesh)
        bpy.context.collection.objects.link(obj)
        for kind, values in (("REMESH", dict(mode="VOXEL", voxel_size=voxel)), ("SMOOTH", dict(factor=.5, iterations=4)), ("DECIMATE", dict(ratio=keep))):
            modifier = obj.modifiers.new(kind, kind)
            for key, value in values.items():
                setattr(modifier, key, value)
        done = obj.evaluated_get(bpy.context.evaluated_depsgraph_get()).to_mesh()
        shape = [v.co.copy() for v in done.vertices], [tuple(p.vertices) for p in done.polygons]
        bpy.data.objects.remove(obj)
        del self.verts[verts:], self.faces[faces:], self.uvs[faces:], self.mats[faces:]
        self.is_melting = True
        self.add(*shape, ink)
        self.is_melting = False

    def finish(self, name, origin=(0, 0, 0), parent=None, scale=1.0, shift=(0, 0, 0), rough=.0, grain=1.9):
        """Hews the surface a little, moves it into place and builds the object."""
        place = lambda v: Vector(v) * scale + Vector(shift)
        for v in self.verts:
            v.xyz = place(v + noise.noise_vector(v * grain) * rough)
        obj = self.build(name, place(origin), parent)
        close(obj.data)
        return obj


def close(mesh):
    """Joins the faces of each part and turns them outwards."""
    b = bmesh.new()
    b.from_mesh(mesh)
    bmesh.ops.remove_doubles(b, verts=b.verts, dist=1e-5)
    # Single cards, such as a sign, already face the right way.
    bmesh.ops.recalc_face_normals(b, faces=[f for f in b.faces if not all(e.is_boundary for e in f.edges)])
    b.to_mesh(mesh)
    b.free()
    # Round shapes stay round, knife edges stay sharp.
    mesh.polygons.foreach_set("use_smooth", [True] * len(mesh.polygons))
    mesh.set_sharp_from_angle(angle=math.radians(36))


# ------------------------------------------------------------------ chess pieces as decoration

PAWN = smooth([(0, .17), (.05, .18), (.09, .15), (.13, .13), (.2, .085), (.34, .06), (.38, .10), (.41, .10), (.43, .06)], 2)
ROOK = smooth([(0, .23), (.07, .24), (.12, .19), (.2, .15), (.5, .12), (.56, .17), (.6, .18)], 2)
KING = smooth([(0, .23), (.07, .24), (.12, .19), (.2, .14), (.55, .085), (.62, .15), (.66, .15), (.69, .10), (.88, .16), (.91, .14)], 2)
KNIGHT = [(-.13, .16), (.15, .16), (.17, .3), (.12, .45), (.13, .6), (.05, .72), (.03, .8), (-.03, .72), (-.12, .68), (-.25, .55), (-.27, .47), (-.2, .43), (-.08, .48), (-.12, .36)]


def old_piece(s, kind, at, size, ink, turn=0.0):
    x, y, z = at
    grown = lambda profile: [(h * size, r * size) for h, r in profile]
    s.lathe(grown({"P": PAWN, "R": ROOK, "K": KING, "N": PAWN[:12]}[kind]), ink, at, 10)
    if kind == "P":
        s.ball((x, y, z + .51 * size), .115 * size, ink, seg=10)
    elif kind == "R":
        for i in range(5):
            a = math.tau * i / 5
            s.block((x + math.cos(a) * .13 * size, y + math.sin(a) * .13 * size, z + .64 * size), (.09 * size, .11 * size, .11 * size), ink, (0, 0, math.degrees(a)))
    elif kind == "K":
        s.block((x, y, z + 1.02 * size), (.05 * size, .05 * size, .24 * size), ink)
        s.block((x, y, z + 1.05 * size), (.17 * size, .05 * size, .05 * size), ink)
    else:
        s.slab([(a * size, b * size) for a, b in KNIGHT], .15 * size, ink, at, (0, 0, turn))
