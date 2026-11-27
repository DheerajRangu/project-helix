"""Render Kael in the existing Helix street review scene without saving over it."""
import math
from pathlib import Path
import bpy
from mathutils import Vector

ROOT=Path.cwd()
ART=ROOT/'Assets/HelixCity/Art/Production'
out=ROOT/'Screenshots/KaelVossV2'
bpy.ops.wm.open_mainfile(filepath=str(ART/'StreetV2/Helix_Street_V2.blend'))
scene=bpy.context.scene
source=ART/'Characters/HC_CHAR_001_V2/HC_CHAR_001_V2_KaelVoss.blend'
with bpy.data.libraries.load(str(source),link=False) as (available,loaded):
    loaded.collections=['LOD0']
    loaded.objects=['CharacterRig']
    loaded.actions=['Idle']
model=loaded.collections[0]
rig=loaded.objects[0]
assert model and rig
scene.collection.children.link(model)
if not rig.users_collection:
    scene.collection.objects.link(rig)
for obj in scene.objects:
    if obj.name.startswith('HelixCharacter '):
        obj.hide_render=True
rig.location=(9.35,-27.5,.112)
rig.rotation_euler.z=math.pi
rig.scale*=1.11
rig.data.pose_position='POSE'
idle=loaded.actions[0]
rig.animation_data_create().action=idle
rig.animation_data.action_slot=idle.slots[0]
for obj in model.objects:
    obj.hide_set(False)
    obj.hide_render=False
street_car=bpy.data.objects['Meridian 1']
street_car.location=(6.25,-34.0,.12)
street_car.location.z=-.004-min(
    (obj.matrix_world @ Vector(corner)).z
    for obj in street_car.instance_collection.all_objects if obj.type=='MESH'
    for corner in obj.bound_box
)
fill_data=bpy.data.lights.new('Sidewalk portrait fill',type='AREA')
fill_data.energy=95
fill_data.shape='DISK'
fill_data.size=2.5
fill=bpy.data.objects.new(fill_data.name,fill_data)
scene.collection.objects.link(fill)
fill.location=(8.6,-24.8,3.1)
fill.rotation_euler=(Vector((9.35,-27.5,1.1))-fill.location).to_track_quat('-Z','Y').to_euler()
scene.frame_set(13)
depsgraph=bpy.context.evaluated_depsgraph_get()
lowest=min((evaluated.matrix_world @ vertex.co).z
           for obj in model.objects
           for evaluated in (obj.evaluated_get(depsgraph),)
           for vertex in evaluated.data.vertices)
rig.location.z+=.11-lowest
cam_data=bpy.data.cameras.new('Kael street portrait')
camera=bpy.data.objects.new(cam_data.name,cam_data)
scene.collection.objects.link(camera)
camera.location=(10.52,-24.05,1.34)
camera.rotation_euler=(Vector((9.41,-27.5,1.035))-camera.location).to_track_quat('-Z','Y').to_euler()
camera.data.lens=35
scene.camera=camera
scene.render.resolution_x=1600
scene.render.resolution_y=960
scene.render.image_settings.file_format='PNG'
scene.render.filepath=str(out/'Street.png')
bpy.ops.render.render(write_still=True)
