"""Assemble the authored library as a standalone Blender neighborhood."""
import math
from pathlib import Path
import bpy
from mathutils import Vector

ROOT=Path.cwd()
ART=ROOT/'Assets/HelixCity/Art'
LIB=ART/'Production'
SHOTS=ROOT/'Screenshots/FinancialCollection'
SHOTS.mkdir(parents=True,exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
scene=bpy.context.scene
scene.unit_settings.system='METRIC'
plots=[
    (10,-78,-100,0),(9,-26,-100,0),(7,26,-100,0),(12,78,-100,0),
    (11,-78,-51,90),(14,-24,-51,0),(6,25,-51,0),(8,76,-51,0),
    (5,-81,0,90),(1,-25,0,0),(2,28,0,0),(4,80,0,0),
    (17,-78,51,0),(3,-25,51,0),(16,27,51,0),(15,78,51,0),
    (19,-79,101,90),(13,-25,101,90),(20,25,101,90),(18,79,101,0),
]
districts={}
for code,x,y,turn in plots:
    asset=f'HC_ARCH_{code:03}'
    source=LIB/asset/f'{asset}.blend'
    if code==1:
        source=LIB/'HC_ARCH_001_V3'/'HC_ARCH_001_V3.blend'
    with bpy.data.libraries.load(str(source),link=False) as (available,selected):
        selected.collections=['LOD0']
    collection=selected.collections[0]
    collection.name=asset+' · LOD0'
    # Collection instances retain the original tower origin and editable meshes.
    obj=bpy.data.objects.new(asset,None)
    scene.collection.objects.link(obj)
    obj.instance_type='COLLECTION'
    obj.instance_collection=collection
    obj.location=(x,y,.025)
    obj.rotation_euler.z=math.radians(turn)
    districts[code]=obj

def mat(name,color,scan=None):
    material=bpy.data.materials.new(name)
    material.diffuse_color=(*color,1)
    material.use_nodes=True
    tree=material.node_tree
    shader=tree.nodes.get('Principled BSDF')
    shader.inputs['Base Color'].default_value=material.diffuse_color
    shader.inputs['Roughness'].default_value=.77
    if scan:
        node=tree.nodes.new('ShaderNodeTexImage')
        node.image=bpy.data.images.load(str(ART/'ThirdParty/PolyHaven'/f'{scan}_diffuse.jpg'),check_existing=True)
        node.image.pack()
        tree.links.new(node.outputs['Color'],shader.inputs['Base Color'])
    return material

def box(name,x,y,z,w,d,h,material,tile=4):
    bpy.ops.mesh.primitive_cube_add(size=1,location=(x,y,z))
    obj=bpy.context.object
    obj.name=name
    obj.scale=(w,d,h)
    for polygon in obj.data.polygons:
        for loop in polygon.loop_indices:
            position=obj.data.vertices[obj.data.loops[loop].vertex_index].co
            obj.data.uv_layers.active.data[loop].uv=(position.x*w/tile,position.y*d/tile)
    obj.data.materials.append(material)
    return obj

asphalt=mat('Asphalt scan',(.10,.10,.10),'asphalt_track')
paving=mat('Paving scan',(.45,.43,.38),'pavement_01')
granite=mat('Granite curb',(.40,.38,.34))
paint=mat('Road paint',(.61,.57,.49))
dark=mat('Street iron',(.065,.075,.075))
leaf=mat('Tree canopy',(.075,.13,.043))
bark=mat('Tree bark',(.15,.095,.056))
red=mat('Signal red',(.42,.036,.018))
ground=mat('City surround',(.22,.22,.205))

box('Review terrain',0,0,-.28,1200,1200,.26,ground)
box('Neighborhood surfaces',0,0,-.11,214,253,.18,asphalt)
for x in (-53,53):
    for y in (-100,-51,0,51,101):
        box('Block slab',x,y,-.01,92,40,.07,paving)
        for edge in (-1,1):
            box('Continuous granite curb',x,y+edge*20,.013,92,.23,.12,granite)
for x in (0,-104,104):
    for y in range(-117,122,6):
        if min(abs(y-i) for i in (-76,-25,25,76))>5:
            box('Avenue lane paint',x,y,-.009,.10,2.3,.015,paint)
for y in (-76,-25,25,76):
    for x in range(-101,104,6):
        if abs(x)>8:box('Cross-street lane paint',x,y,-.009,2.3,.10,.015,paint)
    for sign in (-1,1):
        for j in range(7):
            box('Pedestrian crossing',(j-3)*1.13,y+sign*5.5,-.008,.68,1.5,.015,paint)
        x=sign*7.9
        box('Traffic mast',x,y-5.4,2.05,.14,.14,4.1,dark)
        box('Traffic light head',x,y-5.55,3.68,.31,.22,.80,dark)
        box('Signal lens',x,y-5.68,3.93,.17,.047,.17,red)

box('Public plaza',-18,26,.03,20,11,.10,granite)
for x,y in [(-10,-17),(11,-17),(-34,-32),(37,-32),(-12,33),(10,34),
            (-42,79),(47,81),(-65,-77),(69,-78),(-78,-29),(72,28)]:
    box('Tree planter',x,y,.21,2.25,2.1,.48,granite)
    box('Tree trunk',x,y,1.25,.23,.23,2.5,bark)
    for dx,dy,z,s in [(-.55,.17,3.1,1.4),(.50,.23,3.6,1.36),(0,-.58,3.38,1.42),(0,0,4.12,1.2)]:
        bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=2,radius=s,location=(x+dx,y+dy,z))
        obj=bpy.context.object
        obj.name='Tree canopy'
        obj.data.materials.append(leaf)
        for polygon in obj.data.polygons:polygon.use_smooth=True

streetlights=[]
for y in range(-105,118,19):
    for x in (-7.15,7.15):
        box('Avenue light pole',x,y,2.65,.12,.12,5.3,dark)
        sign=1 if x<0 else -1
        box('Avenue light arm',x+sign*.5,y,5.23,1.06,.13,.11,dark)
        streetlights.append((x+sign,y,5.12))
        box('Luminaire',*streetlights[-1],.37,.22,.13,granite)

def prop(path,placements,low_names):
    old=set(bpy.data.objects)
    bpy.ops.import_scene.fbx(filepath=str(path))
    source=bpy.data.collections.new(path.stem+' source')
    items=set(bpy.data.objects)-old
    for obj in items:
        for collection in list(obj.users_collection):collection.objects.unlink(obj)
        if obj.type=='MESH' and any(token in obj.name for token in low_names):continue
        source.objects.link(obj)
    placed=[]
    for index,(x,y,z,angle) in enumerate(placements):
        obj=bpy.data.objects.new(path.stem+f' {index+1}',None)
        scene.collection.objects.link(obj)
        obj.instance_type='COLLECTION'
        obj.instance_collection=source
        obj.location=(x,y,z)
        obj.rotation_euler.z=angle
        placed.append(obj)
    return placed

prop(LIB/'Vehicles/Meridian.fbx',[(-2.9,-13,.02,0),(5,19,.03,math.pi),(-35,-22,.02,math.pi/2),
       (19,-74,.03,math.pi/2),(4,57,.03,math.pi)],('LOD1','LOD2','LOD3'))
moving, _=prop(LIB/'Vehicles/Quay.fbx',[(2.5,-44,.02,0),(34,26,.02,math.pi/2)],('LOD1','LOD2','LOD3'))
moving.keyframe_insert(data_path='location',frame=1)
moving.location.y=67
moving.keyframe_insert(data_path='location',frame=300)
if moving.animation_data and moving.animation_data.action:
    for curve in moving.animation_data.action.fcurves:
        for point in curve.keyframe_points:
            point.interpolation='LINEAR'
scene.frame_end=300
scene.frame_set(1)
prop(LIB/'Characters/HelixCharacter.fbx',[(-1.25,-18.3,.04,.2),(-9.9,20,.04,-.2),(9,-84,.04,.7),
     (-17,30,.04,.3),(43,-73,.04,1.0)],('LOD1','LOD2','LOD3'))

scene.world=bpy.data.worlds.new('Poly Haven daylight')
scene.world.use_nodes=True
tree=scene.world.node_tree
env=tree.nodes.new('ShaderNodeTexEnvironment')
env.image=bpy.data.images.load(str(ART/'ThirdParty/PolyHaven/kloofendal_48d_partly_cloudy_1k.hdr'),check_existing=True)
env.image.pack()
background=tree.nodes.get('Background')
tree.links.new(env.outputs['Color'],background.inputs['Color'])
bpy.ops.object.light_add(type='SUN')
sun=bpy.context.object
sun.rotation_euler=(.57,-.63,-.42)
sun.data.energy=2.2
sun.data.angle=.17
bpy.ops.object.camera_add()
camera=bpy.context.object
scene.camera=camera
scene.render.engine='BLENDER_EEVEE_NEXT'
scene.render.image_settings.file_format='JPEG'
scene.render.image_settings.quality=91
scene.render.resolution_x=1600
scene.render.resolution_y=900
scene.view_settings.view_transform='AgX'

def shot(name,pos,target,lens):
    camera.location=pos
    camera.rotation_euler=(Vector(target)-camera.location).to_track_quat('-Z','Y').to_euler()
    camera.data.lens=lens
    scene.render.filepath=str(SHOTS/(name+'.jpg'))
    bpy.ops.render.render(write_still=True)

for name,pos,target,lens in [
        ('City_Daylight',(3,-51,2.8),(0,0,20),28),
        ('City_ThirdPerson',(-1.45,-24.5,2.35),(-.9,13,2.65),32),
        ('City_Intersection',(4,-34,3.0),(0,-2,9),29),
        ('City_Residential',(1,-112,2.6),(-20,-73,10),30),
        ('City_Rooftop',(52,-49,75),(0,5,89),34),
        ('City_Aerial',(291,-304,253),(0,0,46),31),
        ('City_Collection',(5,-380,225),(0,0,50),33),
        ('Batch_A_Street',(2,-32,2.6),(0,0,23),28),
        ('Batch_B_Street',(1,-105,2.6),(-6,-56,11),29),
        ('Batch_C_Street',(7,71,2.6),(16,102,13),31)]:
    shot(name,pos,target,lens)

for x,y,z in streetlights[::2]:
    bpy.ops.object.light_add(type='AREA',location=(x,y,z))
    light=bpy.context.object
    light.name='Avenue night lighting'
    light.data.energy=185
    light.data.color=(1,.73,.48)
    light.data.size=.45
background.inputs['Strength'].default_value=.055
sun.data.energy=.13
sun.data.color=(.61,.72,1)
for m in bpy.data.materials:
    if m.use_nodes and m.name.startswith('Warm glazing'):
        shader=next((node for node in m.node_tree.nodes if node.type=='BSDF_PRINCIPLED'),None)
        if shader:
            shader.inputs['Emission Color'].default_value=(1,.62,.29,1)
            shader.inputs['Emission Strength'].default_value=1.4
shot('City_Night',(3,-51,2.8),(0,0,20),28)
background.inputs['Strength'].default_value=1
sun.data.energy=2.2
sun.data.color=(1,1,1)
for o in scene.objects:
    if o.type=='LIGHT' and o!=sun:o.hide_render=True
for m in bpy.data.materials:
    if m.use_nodes and m.name.startswith('Warm glazing'):
        shader=next((node for node in m.node_tree.nodes if node.type=='BSDF_PRINCIPLED'),None)
        if shader:shader.inputs['Emission Strength'].default_value=0
camera.location=(291,-304,253)
camera.rotation_euler=(Vector((0,0,46))-camera.location).to_track_quat('-Z','Y').to_euler()
camera.data.lens=31
bpy.context.preferences.filepaths.save_version=0
bpy.ops.wm.save_as_mainfile(filepath=str(LIB/'Helix_Architecture_Collection.blend'),compress=True)
