"""Builds every character and prop of the game.

/Applications/Blender.app/Contents/MacOS/Blender -b -P BlenderModels/build_models.py

Writes textures and FBX files into Assets/_Project/Art and all models into BlenderModels/models.blend.
people.py builds the player, opponents.py the carved opponents,
props.py the things on the tables, table_things.py everything beside the playing
board that shows how the match stands, cabin.py the rooms and mountain.py the mountain of the menu. carving.py and shapes.py are the tools.
Characters look along -Y.
"""
import math
import os
import sys

import bpy
from mathutils import Matrix

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import textures
from cabin import CABIN
from crown import CROWN
from mountain import MOUNTAIN
from opponents import OPPONENTS, opponent
from people import person
from props import PROPS
from shapes import ART, HERE, TEX
from table_things import TABLE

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
    textures.write_all(TEX)
    bpy.ops.wm.read_factory_settings(use_empty=True)
    x = 0
    cast, props = [], []
    for name in OPPONENTS:
        cast.append(opponent(name))
    for seated in (True, False):
        cast.append(person("Player", seated))
    for make in PROPS + CABIN + MOUNTAIN + CROWN + TABLE:
        props.append(make())
    for folder, roots in (("Characters", cast), ("Props", props)):
        os.makedirs(os.path.join(ART, folder), exist_ok=True)
        for root in roots:
            export(root, folder)
            print("MODEL", root.name, triangles(root))
    for i, root in enumerate(cast):
        root.location = (i * 1.2, 0, 0)
    for i, root in enumerate(props):
        root.location = ((i % 6) * 3, 5 + i // 6 * 4, 0)
    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(HERE, "models.blend"))


main()
