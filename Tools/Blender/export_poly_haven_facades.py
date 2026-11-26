"""Extract selected pre-authored Poly Haven bays from the official 1K glTF kits.

Run with Blender --background --python this-file -- SOURCE_DIRECTORY DESTINATION.
SOURCE_DIRECTORY contains the two unpacked 1K glTF directories including textures.
"""
import pathlib
import shutil
import sys

import bpy
from mathutils import Vector

KITS = {
    "modular_urban_apartments_facade": ("Apartment", {
        "Double": ("wall_window_centered_double_01", "window_centered_double_01"),
        "Single": ("wall_window_centered_small_01", "window_centered_small_01"),
        "Entry": ("wall_door_centered_small_01", "door_centered_small_01"),
        "Cornice": ("crown_standard_standard_01",),
    }),
    "modular_factory_facade": ("Factory", {
        "Tall": ("wall_window_tall_large_01", "window_tall_large_01"),
        "Wide": ("wall_window_centered_large_01", "window_centered_large_01"),
        "Entry": ("wall_door_centered_small_01", "door_centered_small_01"),
        "Cornice": ("cornice01_standard_standard_01",),
    }),
}


def simplify(piece, label):
    bpy.context.view_layer.objects.active = piece
    modifier = piece.modifiers.new("Dissolve coplanar triangles", "DECIMATE")
    modifier.decimate_type = "DISSOLVE"
    modifier.angle_limit = 0.0087
    modifier.delimit = {"NORMAL", "MATERIAL", "UV", "SHARP"}
    bpy.ops.object.modifier_apply(modifier=modifier.name)
    piece.data.calc_loop_triangles()
    initial = len(piece.data.loop_triangles)
    target = 140 if piece.name.startswith("wall_") or label == "Cornice" else 400
    if initial > target:
        modifier = piece.modifiers.new("Reduce small details", "DECIMATE")
        modifier.ratio = target / initial
        modifier.use_collapse_triangulate = True
        bpy.ops.object.modifier_apply(modifier=modifier.name)
    piece.data.calc_loop_triangles()
    print(f"{piece.name}: {initial} triangles after dissolve, {len(piece.data.loop_triangles)} exported")


def export(source, destination):
    destination.mkdir(parents=True, exist_ok=True)
    for kit, (prefix, bays) in KITS.items():
        bpy.ops.wm.read_factory_settings(use_empty=True)
        package = source / kit
        bpy.ops.import_scene.gltf(filepath=str(package / f"{kit}_1k.gltf"), merge_vertices=True)
        for label, names in bays.items():
            bpy.ops.object.select_all(action="DESELECT")
            copies = []
            for name in names:
                original = bpy.data.objects[name]
                piece = original.copy()
                piece.data = original.data.copy()
                bpy.context.collection.objects.link(piece)
                transform = original.matrix_world.copy()
                # The artist's kit uses the right edge as the snap origin and 3 m bays.
                transform.translation = Vector((1.5, 0, 0))
                piece.data.transform(transform)
                piece.matrix_world.identity()
                piece.select_set(True)
                simplify(piece, label)
                copies.append(piece)
            bpy.context.view_layer.objects.active = copies[0]
            bpy.ops.object.join()
            bay = bpy.context.object
            bay.name = prefix + label
            bay.data.name = bay.name
            bpy.ops.export_scene.fbx(
                filepath=str(destination / f"{bay.name}.fbx"),
                use_selection=True, object_types={"MESH"}, axis_forward="-Z", axis_up="Y",
                add_leaf_bones=False, bake_anim=False,
            )
            bpy.data.objects.remove(bay, do_unlink=True)
        for texture in (package / "textures").glob("*.jpg"):
            if "_garage_" not in texture.name and "_arm_" not in texture.name:
                shutil.copyfile(texture, destination / texture.name)


if __name__ == "__main__":
    source_dir, output_dir = map(lambda value: pathlib.Path(value).resolve(), sys.argv[sys.argv.index("--") + 1:])
    export(source_dir, output_dir)
