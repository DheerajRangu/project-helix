"""Export V3 with baked materials and render a separate street review set."""
from pathlib import Path
import math
import bpy
from mathutils import Vector

ROOT=Path.cwd()
ART=ROOT/'Assets/HelixCity/Art'
PRODUCTION=ART/'Production'
SCAN=ART/'ThirdParty/PolyHaven'
SOURCE=PRODUCTION/'HC_ARCH_001_V2'/'HC_ARCH_001_V2.blend'
OUT=PRODUCTION/'HC_ARCH_001_V3'
SHOTS=ROOT/'Screenshots/HC_ARCH_001_V3'
OUT.mkdir(exist_ok=True)
SHOTS.mkdir(parents=True,exist_ok=True)
bpy.ops.wm.open_mainfile(filepath=str(SOURCE))
scene=bpy.context.scene
families={'Limestone':'Limestone','Stone trim':'Trim','Granite':'Granite','Bronze':'Bronze',
          'Glazing':'WindowAtlas','Warm glazing':'WindowAtlas'}

def image_node(mat,path,linear=False):
    tree=mat.node_tree
    node=tree.nodes.new('ShaderNodeTexImage')
    node.image=bpy.data.images.load(str(path),check_existing=True)
    if linear:
        node.image.colorspace_settings.name='Non-Color'
    node.image.pack()
    return node

def baked(mat,family):
    tree=mat.node_tree
    tree.nodes.clear()
    shader=tree.nodes.new('ShaderNodeBsdfPrincipled')
    output=tree.nodes.new('ShaderNodeOutputMaterial')
    tree.links.new(shader.outputs[0],output.inputs[0])

    def map_node(channel,linear=False):
        return image_node(mat,PRODUCTION/'ArchitecturalMaterials'/f'{family}_{channel}.png',linear)
    tree.links.new(map_node('BaseColor').outputs['Color'],shader.inputs['Base Color'])
    tree.links.new(map_node('Metallic',True).outputs['Color'],shader.inputs['Metallic'])
    tree.links.new(map_node('Roughness',True).outputs['Color'],shader.inputs['Roughness'])
    normal=tree.nodes.new('ShaderNodeNormalMap')
    tree.links.new(map_node('Normal',True).outputs['Color'], normal.inputs['Color'])
    tree.links.new(normal.outputs['Normal'],shader.inputs['Normal'])
    if mat.name=='Warm glazing':
        tree.links.new(map_node('Emission',True).outputs['Color'],shader.inputs['Emission Color'])
        shader.inputs['Emission Strength'].default_value=0
    if family=='WindowAtlas':
        shader.inputs['Coat Weight'].default_value=.32
        shader.inputs['IOR'].default_value=1.46

for name,family in families.items():
    baked(bpy.data.materials[name],family)

for name in ('LOD0','LOD1','LOD2','LOD3'):
    collection=bpy.data.collections[name]
    collection.hide_viewport=False
    bpy.ops.object.select_all(action='DESELECT')
    for obj in collection.objects:
        obj.select_set(True)
    bpy.context.view_layer.objects.active=next(iter(collection.objects))
    bpy.ops.export_scene.fbx(filepath=str(OUT/f'HC_ARCH_001_V3_{name}.fbx'),
                             use_selection=True,axis_forward='-Z',axis_up='Y',add_leaf_bones=False)
    collection.hide_viewport=name!='LOD0'

# Street review objects remain separate from the reusable tower collections.
def material(name,color,metal=0,rough=.65):
    mat=bpy.data.materials.new(name)
    mat.diffuse_color=(*color,1)
    mat.use_nodes=True
    shader=mat.node_tree.nodes.get('Principled BSDF')
    shader.inputs['Base Color'].default_value=(*color,1)
    shader.inputs['Metallic'].default_value=metal
    shader.inputs['Roughness'].default_value=rough
    return mat

def scan_material(name,key,color):
    mat=material(name,color)
    shader=mat.node_tree.nodes.get('Principled BSDF')
    mat.node_tree.links.new(image_node(mat,SCAN/f'{key}_diffuse.jpg').outputs['Color'],shader.inputs['Base Color'])
    return mat

def box(name,position,size,mat,tile=2):
    bpy.ops.mesh.primitive_cube_add(size=1,location=position)
    obj=bpy.context.object
    obj.name=name
    obj.dimensions=size
    bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
    obj.data.materials.append(mat)
    for polygon in obj.data.polygons:
        axis=max(range(3),key=lambda i:abs(polygon.normal[i]))
        a,b=[i for i in range(3) if i!=axis]
        for i in polygon.loop_indices:
            co=obj.data.vertices[obj.data.loops[i].vertex_index].co
            obj.data.uv_layers.active.data[i].uv=(co[a]/tile,co[b]/tile)
    return obj

asphalt=scan_material('Scanned asphalt','asphalt_track',(.1,.1,.1))
concrete=scan_material('Scanned pavement','pavement_01',(.4,.4,.4))
granite=bpy.data.materials['Granite']
white=material('Road marking paint',(.68,.66,.59))
iron=material('Painted street iron',(.05,.065,.071),.45)
brass=bpy.data.materials['Bronze']
box('Avenue', (0,-26,-.17),(136,15,.22),asphalt)
box('Tower pavement',(0,11,-.12),(136,59,.22),concrete)
box('Far sidewalk',(0,-36,-.14),(136,5,.20),concrete)
box('Granite curb',(0,-18.65,-.018),(136,.24,.17),granite)
for x in range(-60,61,6):
    box('Lane dash',(x,-26,.001),(2.6,.115,.008),white)
for x in (-23,-8,17,32):
    box('Streetlight pole',(x,-18.2,2.6),(.115,.115,5.2),iron)
    box('Streetlight arm',(x,-18.68,5.18),(.095,1.04,.10),iron)
    box('Streetlight head',(x,-19.13,5.11),(.40,.20,.12),brass)
for x in (-7,7):
    box('Entrance grate',(x,-16.84,.015),(.48,.47,.035),iron)
box('Entrance runner',(0,-17.2,.198),(2.65,.58,.021),iron)
for x in (-15,13,22):
    box('Street bollard',(x,-18.14,.54),(.16,.16,1.1),iron)
for x in (-5.20,5.20):
    box('Bronze entrance fixture',(x,-16.9,3.93),(.23,.22,.48),brass)

def place_fbx(path,position,rotation,keep=None):
    before=set(bpy.data.objects)
    bpy.ops.import_scene.fbx(filepath=str(path))
    items=set(bpy.data.objects)-before
    root=bpy.data.objects.new(path.stem+' review instance',None)
    scene.collection.objects.link(root)
    for obj in items:
        if obj.parent not in items:
            obj.parent=root
        if keep and obj.type=='MESH' and not keep(obj.name):
            obj.hide_render=True
    root.location=position
    root.rotation_euler.z=rotation
    return items

car=place_fbx(PRODUCTION/'Vehicles/Meridian.fbx',(9,-21.5,.03),math.pi/2)
for obj in car:
    if obj.type=='MESH' and 'LOD' in obj.name and 'LOD0' not in obj.name:
        obj.hide_render=True
person=place_fbx(PRODUCTION/'Characters/HelixCharacter.fbx',(3.6,-18.1,.02),.3,
                 lambda name:'LOD1' not in name and 'LOD2' not in name and 'LOD3' not in name)
for side,x in enumerate((-46,46)):
    context=box('Context masonry',(x,1,7),(23,25,14),bpy.data.materials['Limestone'])
    box('Context stone coping',(x,1,14),(23.5,25.5,.42),bpy.data.materials['Stone trim'])
    for row in range(3):
        for bay in range(6):
            box('Context window',(x-9+bay*3.6,-11.6,2.2+row*4.1),(2.2,.25,2.6),bpy.data.materials['Glazing'])

scene.world=bpy.data.worlds.new('Daylight panorama')
scene.world.use_nodes=True
tree=scene.world.node_tree
panorama=tree.nodes.new('ShaderNodeTexEnvironment')
panorama.image=bpy.data.images.load(str(SCAN/'kloofendal_48d_partly_cloudy_1k.hdr'),check_existing=True)
panorama.image.pack()
background=tree.nodes.get('Background')
tree.links.new(panorama.outputs['Color'],background.inputs['Color'])
bpy.ops.object.light_add(type='SUN')
sun=bpy.context.object
sun.rotation_euler=(.46,-.54,-.44)
sun.data.angle=.16
sun.data.energy=2.1
bpy.ops.object.camera_add()
camera=bpy.context.object
scene.camera=camera
scene.render.engine='BLENDER_EEVEE_NEXT'
scene.render.resolution_x=1920
scene.render.resolution_y=1080
scene.view_settings.view_transform='AgX'

def compose(position,target,lens=49,ortho=0):
    camera.location=position
    camera.rotation_euler=(Vector(target)-camera.location).to_track_quat('-Z','Y').to_euler()
    camera.data.type='ORTHO' if ortho else 'PERSP'
    camera.data.ortho_scale=ortho or 100
    camera.data.lens=lens

def render(name):
    scene.render.filepath=str(SHOTS/f'HC_ARCH_001_V3_{name}.png')
    bpy.ops.render.render(write_still=True)

street=((27,-43,2.0),(1,-13,10.2),28)
compose(*street)
bpy.context.preferences.filepaths.save_version=0
bpy.ops.wm.save_as_mainfile(filepath=str(OUT/'HC_ARCH_001_V3.blend'),compress=True)
render('Daylight')
for name,position,target,lens,ortho in [
    ('Entrance',(8.2,-29,2.2),(0,-16.5,4),36,0),
    ('Window',(13,-22,28),(7,-13,28),53,0),
    ('Limestone',(8.4,-16.5,24),(8.15,-13.3,24),42,0),
    ('Full',(123,-175,115),(0,0,63),48,0)]:
    compose(position,target,lens,ortho)
    if name=='Full':
        scene.render.resolution_x=1080
        scene.render.resolution_y=1680
        compose(position,(0,0,60),49)
    render(name)
scene.render.resolution_x=1920
scene.render.resolution_y=1080
compose(*street)
sun.data.energy=.3
sun.data.angle=.5
background.inputs['Strength'].default_value=.85
render('Soft_Daylight')
sun.data.angle=.16
background.inputs['Strength'].default_value=.045
sun.data.energy=.09
sun.data.color=(.54,.66,1)
bpy.data.materials['Warm glazing'].node_tree.nodes.get('Principled BSDF').inputs['Emission Strength'].default_value=2.6

def lamp(name,position,target,power,color,size):
    bpy.ops.object.light_add(type='AREA',location=position)
    light=bpy.context.object
    light.name=name
    light.rotation_euler=(Vector(target)-light.location).to_track_quat('-Z','Y').to_euler()
    light.data.energy=power
    light.data.color=color
    light.data.size=size

lamp('Canopy downlight',(0,-16.9,4.55),(0,-17.6,0),490,(1,.68,.38),2.6)
lamp('Crown uplight',(0,-7.8,108.4),(0,0,113),450,(1,.78,.55),2.4)
for x in (-8,17):
    lamp('Avenue light',(x,-19,5.08),(x,-23,0),360,(1,.77,.50),.3)
lamp('Aviation lamp',(0,-.2,123.79),(0,0,122),10,(1,.065,.035),.19)
render('Night')
# Restore matched daylight for the V2 comparison with the same context and camera.
for obj in scene.objects:
    if obj.type=='LIGHT' and obj!=sun:
        obj.hide_render=True
background.inputs['Strength'].default_value=1
sun.data.energy=2.1
sun.data.color=(1,1,1)
bpy.data.collections['LOD0'].hide_render=True
with bpy.data.libraries.load(str(SOURCE),link=True) as (source,target):
    target.collections=['LOD0']
scene.collection.children.link(target.collections[0])
render('V2_Matched')
