"""Mesh building blocks shared by characters and props."""
import math
import os

import bpy
from mathutils import Euler, Matrix, Vector

HERE = os.path.dirname(os.path.abspath(__file__))
ART = os.path.join(HERE, "..", "Assets", "_Project", "Art")
TEX = os.path.join(ART, "Textures")
WORLD = {}
# Plain colours without a texture, only a preview of the inks in the game.
INKS = {"ink_wood": (.73, .60, .39), "ink_plank": (.42, .34, .22), "ink_shade": (.20, .16, .11), "ink_black": (.008, .006, .005), "ink_red": (.45, .016, .007),
        "ink_gold": (.71, .32, .03), "ink_snow": (.72, .74, .76), "ink_glow": (.9, .5, .1),
        "ink_iron": (.57, .45, .24), "ink_slate": (.02, .018, .02), "written_slate": (.02, .018, .02), "written_paper": (.67, .57, .39),
        "person_coat": (.085, .125, .17), "person_skin": (.62, .55, .46), "person_hair": (.15, .04, .025), "person_dark": (.015, .013, .013), "person_shadow": (.004, .003, .003)}
UPRIGHT = ("plaster", "carpet")  # patterns with an up and a down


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

    def box(self, center, size, area=None, material=None, turn=(0, 0, 0), taper=1.0, density=.625):
        """Without an area the texture lies on it at 5 cm per pixel, for textures of 32 pixels."""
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
                p, q = (b, a) if size[a] > size[b] and material not in UPRIGHT else (a, b)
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
    if name in INKS:
        m.node_tree.nodes["Principled BSDF"].inputs["Base Color"].default_value = m.diffuse_color = (*INKS[name], 1)
        return m
    image = m.node_tree.nodes.new("ShaderNodeTexImage")
    image.image = bpy.data.images.load(os.path.join(TEX, name + ".png"))
    image.interpolation = "Closest"
    shader = m.node_tree.nodes["Principled BSDF"]
    m.node_tree.links.new(image.outputs[0], shader.inputs["Base Color"])
    m.node_tree.nodes.active = image
    return m


def place(obj, origin, parent):
    origin = Vector(origin)
    WORLD[obj.name] = origin
    if parent:
        obj.parent = parent
        obj.location = origin - WORLD[parent.name]
    else:
        obj.location = origin


def group(name):
    root = bpy.data.objects.new(name, None)
    bpy.context.collection.objects.link(root)
    place(root, (0, 0, 0), None)
    return root
