"""Materialize the authored meshes in Blender and render the documented review shots."""
from pathlib import Path
import math
import struct
import numpy as np
from mathutils import Vector

textures=ART/'Textures'
scan=ROOT/'Assets/HelixCity/Art/ThirdParty/PolyHaven'

def import_map(name, linear):
    file=bpy.data.images.load(str(textures/f'Showcase_{name}.png'),check_existing=True)
    file.colorspace_settings.name='Non-Color' if linear else 'sRGB'
    file.pack()
    return file

def appearance(name, sign=False):
    mat=bpy.data.materials.new(name)
    mat.use_nodes=True
    nodes,links=mat.node_tree.nodes,mat.node_tree.links
    surface=nodes.get('Principled BSDF')
    tex=nodes.new('ShaderNodeTexImage')
    tex.image=import_map('Signs' if sign else 'BaseColor',False)
    links.new(tex.outputs['Color'],surface.inputs['Base Color'])
    if sign:
        surface.inputs['Roughness'].default_value=.62
        return mat
    bump=nodes.new('ShaderNodeTexImage')
    bump.image=import_map('Normal',True)
    tangent=nodes.new('ShaderNodeNormalMap')
    tangent.inputs['Strength'].default_value=.56
    links.new(bump.outputs['Color'],tangent.inputs['Color'])
    links.new(tangent.outputs['Normal'],surface.inputs['Normal'])
    packed=nodes.new('ShaderNodeTexImage')
    packed.image=import_map('MetalAOGloss',True)
    channels=nodes.new('ShaderNodeSeparateColor')
    links.new(packed.outputs['Color'],channels.inputs[0])
    links.new(channels.outputs['Red'],surface.inputs['Metallic'])
    rough=nodes.new('ShaderNodeMath')
    rough.operation='SUBTRACT'
    rough.inputs[0].default_value=1
    links.new(packed.outputs['Alpha'],rough.inputs[1])
    links.new(rough.outputs[0],surface.inputs['Roughness'])
    coords=nodes.new('ShaderNodeTexCoord')
    separate=nodes.new('ShaderNodeSeparateXYZ')
    links.new(coords.outputs['UV'],separate.inputs[0])
    mask=[]
    for channel,center,width in [('X',.9375,.0625),('Y',.625,.125)]:
        compare=nodes.new('ShaderNodeMath')
        compare.operation='COMPARE'
        compare.inputs[1].default_value=center
        compare.inputs[2].default_value=width
        links.new(separate.outputs[channel],compare.inputs[0])
        mask.append(compare)
    both=nodes.new('ShaderNodeMath')
    both.operation='MULTIPLY'
    links.new(mask[0].outputs[0],both.inputs[0])
    links.new(mask[1].outputs[0],both.inputs[1])
    brightness=nodes.new('ShaderNodeMath')
    brightness.name='Lamp power'
    brightness.operation='MULTIPLY'
    brightness.inputs[1].default_value=.15
    links.new(both.outputs[0],brightness.inputs[0])
    links.new(brightness.outputs[0],surface.inputs['Emission Strength'])
    links.new(tex.outputs['Color'],surface.inputs['Emission Color'])
    return mat

def collection(name, linked=True):
    group=bpy.data.collections.new(name)
    if linked:scene.collection.children.link(group)
    return group

atlas_material=appearance('Rudrapur shared PBR')
sign_material=appearance('Original multilingual signs',True)
visual=collection('Mapped Phase 2 geometry')
objects={}
def mesh_object(id,batch,material,target):
    mesh=bpy.data.meshes.new(id)
    mesh.from_pydata(batch.points,[],batch.faces)
    mesh.update()
    if material: mesh.materials.append(material)
    uv=mesh.uv_layers.new(name='UVMap')
    for vertex,loop in zip(batch.uv,uv.data): loop.uv=vertex
    obj=bpy.data.objects.new(id,mesh)
    target.objects.link(obj)
    return obj

for key,(batch,kind) in runtime:
    obj=mesh_object(key,batch,sign_material if kind=='sign' else atlas_material,visual)
    if key.endswith(('_far','_farSign')) or kind=='collision':
        obj.hide_render=True
        obj.hide_set(True)
    objects[key]=obj

# Editable local-origin models are retained outside the review scene.
archive=collection('Thirty authored building models')
for key,(batch,kind) in library:
    if '_far' in key: continue
    obj=mesh_object(key,batch,sign_material if kind=='sign' else atlas_material,archive)
    idx=int(key.split('_')[1])-1
    obj.location=(idx%6*18,idx//6*25,0)
bpy.ops.object.select_all(action='DESELECT')
for ob in archive.objects: ob.select_set(True)
bpy.ops.export_scene.fbx(filepath=str(BUILD/'BazaarArchetypes.fbx'),use_selection=True,
    object_types={'MESH'},bake_anim=False,path_mode='STRIP',axis_forward='-Z',axis_up='Y')
archive.use_fake_user=True
scene.collection.children.unlink(archive)

vehicle_context=collection('Preview vehicle placement')
for index,(x,z,id,yaw) in enumerate(((958,-522,'auto',180),(961.5,-490,'bus',0),(958.5,-430,'sedan',180),
    (961.6,-404.7,'auto',0),(958.15,-394,'scooter',179),(961.8,-537,'hatchback',0),(964,-414,'van',0),
    (955.4,-478,'motorcycle',176))):
    ob=mesh_object(f'Traffic {index} {id}',meshes['veh_'+id][0],atlas_material,vehicle_context)
    ob.location=local(x,z,.084); ob.rotation_euler.z=math.radians(yaw)

people=collection('Blender review crowd poses')
character=ART.parent.parent/'HelixCity/Art/Production/Characters/HC_CHAR_001_V2/HC_CHAR_001_V2_KaelVoss.blend'
if character.is_file():
    with bpy.data.libraries.load(str(character),link=False) as (available,loaded):
        loaded.collections=['LOD1']
        loaded.objects=['CharacterRig']
        loaded.actions=['Walk','Idle']
    staged,actor=loaded.collections[0],loaded.objects[0]
    scene.collection.children.link(staged)
    if actor.name not in scene.objects: scene.collection.objects.link(actor)
    staged.hide_render=staged.hide_viewport=False
    actor.data.pose_position='POSE'
    for ob in staged.objects:
        ob.hide_set(False);ob.hide_render=False;ob.hide_viewport=False
    poses=[]
    for label,frame,action in zip(('walk','idle'),(13,23),loaded.actions):
        pose=collection('Review pose '+label,linked=False)
        actor.animation_data_create().action=action
        actor.animation_data.action_slot=action.slots[0]
        scene.frame_set(frame)
        depsgraph=bpy.context.evaluated_depsgraph_get()
        for ob in staged.objects:
            if ob.type!='MESH': continue
            evaluated=ob.evaluated_get(depsgraph)
            mesh=bpy.data.meshes.new_from_object(evaluated, depsgraph=depsgraph)
            copy=bpy.data.objects.new(ob.name+' '+label,mesh)
            pose.objects.link(copy)
            copy.matrix_world=evaluated.matrix_world
        poses.append(pose)
    scene.collection.children.unlink(staged)
    if actor.name in scene.collection.objects: scene.collection.objects.unlink(actor)
    scene.frame_set(1)
    for i,(x,z,yaw) in enumerate(((951.95,-542,0),(968.0,-514,155),(951.65,-498,181),
        (967.94,-524,47),(951.8,-404,20),(968.1,-427,169),(952.1,-439,6),(968.2,-393,139),
        (884.4,-405.8,90),(888.6,-405.5,-45),(890.8,-412.3,35),(894.3,-407.5,80),
        (899.3,-403.5,-55),(901.8,-405.6,85),(905.1,-400.1,-21),(910.4,-404.5,181),
        (916.1,-397.9,-135),(910.4,-410.6,180),(920,-411.0,-15))):
        ob=bpy.data.objects.new(f'Review visitor {i:02d}',None)
        people.objects.link(ob);ob.instance_type='COLLECTION';ob.instance_collection=poses[i%2]
        ob.location=local(x,z,.20 if x>950 else .06)
        ob.rotation_euler.z=math.radians(yaw)
        ob.scale=(1.11+.025*(i%3),)*3

def road_material(name,color,source,smooth):
    mat=bpy.data.materials.new(name);mat.use_nodes=True
    nodes,links=mat.node_tree.nodes,mat.node_tree.links
    p=nodes.get('Principled BSDF')
    p.inputs['Roughness'].default_value=1-smooth
    p.inputs['Base Color'].default_value=(*color,1)
    if source:
        tex=nodes.new('ShaderNodeTexImage')
        tex.image=bpy.data.images.load(str(scan/f'{source}_diffuse.jpg'),check_existing=True)
        tex.image.pack()
        coords=nodes.new('ShaderNodeTexCoord')
        scale=nodes.new('ShaderNodeVectorMath');scale.operation='SCALE';scale.inputs['Scale'].default_value=.41
        links.new(coords.outputs['Object'],scale.inputs[0])
        links.new(scale.outputs[0],tex.inputs['Vector'])
        mix=nodes.new('ShaderNodeMixRGB');mix.blend_type='MULTIPLY'
        mix.inputs[0].default_value=.89;mix.inputs[1].default_value=(*color,1)
        links.new(tex.outputs['Color'],mix.inputs[2]);links.new(mix.outputs['Color'],p.inputs['Base Color'])
        bump=nodes.new('ShaderNodeBump');bump.inputs['Strength'].default_value=.3;bump.inputs['Distance'].default_value=.035
        links.new(tex.outputs['Color'],bump.inputs['Height']);links.new(bump.outputs['Normal'],p.inputs['Normal'])
    return mat

context=collection('Shared streets and review context')
road=road_material('Sampled asphalt',(.29,.265,.225),'asphalt_track',.20)
paving=road_material('Concrete footpaths',(.47,.42,.34),'pavement_01',.23)
ground=road_material('Ward ground',(.44,.38,.30),'concrete_wall_008',.15)
mark=road_material('Worn lane paint',(.63,.53,.32),None,.22)
asphalt=Batch()
terrain_rect(asphalt,0,0,.084,12.8,465,0)
for z in (-582,-466,-234,-118):
    _,y,_=local(960,z)
    terrain_rect(asphalt,-59.9,y,.084,107,6.4,0)
    terrain_rect(asphalt,59.9,y,.084,107,6.4,0)
terrain_rect(asphalt,-60,0,.084,107.2,12.8,0)
terrain_rect(asphalt,60,0,.084,107.2,12.8,0)
mesh_object('Avenue',asphalt,road,context)
walk=Batch()
for side in (-1,1):
    for begin,end in [(-575,-470),(-461,-358),(-342,-240),(-225,-122)]:
        y=local(960,(begin+end)/2)[1]
        walk.box(side*7.25,y,0,1.74,end-begin,.199,0)
mesh_object('Raised footpaths',walk,paving,context)
under=Batch();terrain_rect(under,0,0,-.006,930,906,0)
mesh_object('Ward foundation',under,ground,context)
markings=Batch()
for z in range(-575,-120,9):
    if min(abs(z-j) for j in (-582,-466,-350,-234,-118))<9:continue
    y=local(960,z)[1]
    for side in (-3.20,0,3.20):terrain_rect(markings,side,y,.105,.102,3.20,0)
for cross in (-466,-350):
    for offset in (-7.2,7.2):
        y=local(960,cross+offset)[1]
        for stripe in range(-5,6):terrain_rect(markings,stripe,y,.108,.53,1.68,0)
mesh_object('Marked crossings',markings,mark,context)

# Existing Phase 1 geometry is optional review context. It never enters the Phase 2 payload.
before=collection('Matched baseline')
surround=collection('Retained Phase 1 backdrop')
legacy=Path(sys.argv[sys.argv.index('--baseline')+1]) if '--baseline' in sys.argv else None
if legacy is not None and legacy.is_dir() and (legacy/'facades.bin').is_file():
    paints=road_material('Phase 1 vertex palette',(.6,.6,.6),None,.31)
    paint_node=paints.node_tree.nodes.new('ShaderNodeVertexColor')
    paint_node.layer_name='BeforePaint'
    paints.node_tree.links.new(paint_node.outputs['Color'],paints.node_tree.nodes.get('Principled BSDF').inputs['Base Color'])
    datatype=np.dtype([('pos','<f4',(3,)),('color','u1',(4,)),('uv','<f4',(2,))])
    for key in ('facades','props'):
        data=(legacy/f'{key}.bin').read_bytes()
        count,length=struct.unpack_from('<ii',data)
        records=np.frombuffer(data,datatype,count,8)
        points=records['pos'][:,[0,2,1]].copy()
        points[:,0]-=960;points[:,1]*=-1;points[:,1]-=350;points[:,2]-=4
        faces=np.frombuffer(data,'<i4',length,8+count*24).reshape(-1,3)
        def model(id,fs,layer):
            used,indices=np.unique(fs.ravel(),return_inverse=True)
            mesh=bpy.data.meshes.new(id)
            mesh.from_pydata(points[used],[],indices.reshape(-1,3))
            mesh.update()
            mesh.materials.append(paints)
            color=mesh.color_attributes.new(name='BeforePaint',type='BYTE_COLOR',domain='POINT')
            color.data.foreach_set('color_srgb',records['color'][used].astype(np.float32).ravel()/255)
            obj=bpy.data.objects.new(id,mesh);layer.objects.link(obj)
        model('Phase 1 '+key,faces,before)
        centers=points[faces].mean(axis=1)
        worldX=centers[:,0]+960
        worldZ=-350-centers[:,1]
        keep=np.ones(len(faces),dtype=bool)
        if key=='facades':
            for i in manifest['removedPlots']:
                p=plan['plots'][i]
                w,d=p['width'],p['depth']
                if p['yaw']%180:w,d=d,w
                keep&=~((np.abs(worldX-p['x'])<w*.5+2.4)&(np.abs(worldZ-p['z'])<d*.5+2.4))
        else:
            # Remove the Phase 1 market fixtures and poles replaced in the 180 m corridor.
            keep&=~((worldX>872)&(worldX<934)&(worldZ>-423)&(worldZ<-378))
            keep&=~((np.abs(worldX-960)<10)&(worldZ>-560)&(worldZ<-384))
        model('Retained '+key,faces[keep],surround)
before.hide_render=True
before.hide_viewport=True

def light(name,kind,energy,tint,position,direction=None,size=.5):
    data=bpy.data.lights.new(name,kind);data.energy=energy;data.color=tint
    if kind=='SUN':data.angle=size
    elif kind=='AREA':data.shape='DISK';data.size=size
    elif kind=='POINT':data.shadow_soft_size=size
    obj=bpy.data.objects.new(name,data);scene.collection.objects.link(obj);obj.location=position
    if direction is not None:obj.rotation_euler=(Vector(direction)-obj.location).to_track_quat('-Z','Y').to_euler()
    return obj

world_scene=bpy.data.worlds.new('Tropical daylight');world_scene.use_nodes=True
scene.world=world_scene
nodes,links=world_scene.node_tree.nodes,world_scene.node_tree.links
bg=nodes.get('Background')
env=nodes.new('ShaderNodeTexEnvironment')
env.image=bpy.data.images.load(str(scan/'kloofendal_48d_partly_cloudy_1k.hdr'));env.image.pack()
links.new(env.outputs['Color'],bg.inputs['Color'])
bg.inputs['Strength'].default_value=.47
sun=light('Warm humid sun','SUN',2.30,(1,.89,.73),(-55,98,56),(0,85,0),.16)
fill=light('Market bounce','AREA',1420,(1,.86,.69),(-62,63,10),(-54,58,1),11)
avenue_fill=light('Night ambient bounce','AREA',0,(.65,.75,1),(2,69,16),(0,58,1),30)
night_lamps=[]
for x,z in [(-7.74,35), (7.67,55),(-7.74,86),(7.75,106),(-7.75,126),
            (-32,48),(-52,60),(-76,58),(-59,42)]:
    lamp=light(f'Warm local lamp {x} {z}','POINT',0,(1,.63,.34),(x,z,4.9 if abs(x)<10 else 3.3),size=.32)
    night_lamps.append(lamp)

rain_group=collection('Staged Blender rain')
rain_geo=Batch()
rain_random=Random(155)
for _ in range(300):
    x=rain_random.uniform(-14,8);y=rain_random.uniform(41,64);z=rain_random.uniform(.6,8)
    length=rain_random.uniform(.08,.25)
    rain_geo.face(((x,y,z),(x+.012,y,z),(x+.052,y,z+length),(x+.04,y,z+length)),0)
rain_mat=bpy.data.materials.new('Preview rain streaks');rain_mat.use_nodes=True
rn=rain_mat.node_tree.nodes;rl=rain_mat.node_tree.links
transparent=rn.new('ShaderNodeBsdfTransparent')
emission=rn.new('ShaderNodeEmission');emission.inputs['Color'].default_value=(.48,.59,.61,1);emission.inputs['Strength'].default_value=.72
mix=rn.new('ShaderNodeMixShader');mix.inputs[0].default_value=.20
rl.new(transparent.outputs[0],mix.inputs[1]);rl.new(emission.outputs[0],mix.inputs[2]);rl.new(mix.outputs[0],rn.get('Material Output').inputs[0])
mesh_object('Staged streaks',rain_geo,rain_mat,rain_group)
rain_group.hide_render=True

scene.render.engine='BLENDER_EEVEE_NEXT'
scene.eevee.taa_render_samples=60
scene.view_settings.view_transform='AgX'
scene.view_settings.look='AgX - Medium High Contrast'
scene.view_settings.exposure=.53
scene.render.resolution_x=1616;scene.render.resolution_y=960
scene.render.image_settings.file_format='JPEG';scene.render.image_settings.quality=93
world_scene.mist_settings.start=24
world_scene.mist_settings.depth=194
scene.view_layers[0].use_pass_mist=True
scene.use_nodes=True
nodes,links=scene.node_tree.nodes,scene.node_tree.links
nodes.clear()
render=nodes.new('CompositorNodeRLayers')
range_node=nodes.new('CompositorNodeMath');range_node.operation='MULTIPLY'
blend=nodes.new('CompositorNodeMixRGB')
output=nodes.new('CompositorNodeComposite')
links.new(render.outputs['Mist'],range_node.inputs[0]);links.new(range_node.outputs[0],blend.inputs[0])
links.new(render.outputs['Image'],blend.inputs[1]);links.new(blend.outputs[0],output.inputs[0])

def mood(mode):
    night=mode=='night';rain=mode=='monsoon'
    sun.data.energy=.36 if night else .52 if rain else 2.30
    fill.data.energy=285 if night else 950 if rain else 1420
    avenue_fill.data.energy=7500 if night else 0
    bg.inputs['Strength'].default_value=.117 if night else .29 if rain else .47
    for l in night_lamps:l.data.energy=305 if night else 25 if rain else 0
    rain_group.hide_render=not rain
    atlas_material.node_tree.nodes['Lamp power'].inputs[1].default_value=1.9 if night else .27 if rain else .14
    road.node_tree.nodes.get('Principled BSDF').inputs['Roughness'].default_value=.28 if rain else .79
    scene.view_settings.exposure=.26 if night else .54
    range_node.inputs[1].default_value=.66 if rain else .21 if night else .31
    blend.inputs[2].default_value=(.29,.30,.29,1) if rain else (.036,.056,.074,1) if night else (.43,.38,.27,1)

def camera(name,x,z,h,tx,tz,th,lens):
    data=bpy.data.cameras.new(name)
    obj=bpy.data.objects.new(name,data)
    scene.collection.objects.link(obj)
    obj.location=local(x,z,h)
    obj.rotation_euler=(Vector(local(tx,tz,th))-obj.location).to_track_quat('-Z','Y').to_euler()
    data.lens=lens;data.clip_end=1100
    return obj

shots=[
 ('01_Bazaar_Avenue',camera('Bazaar Avenue',955.7,-413,1.82,950,-298,3.90,44),'day'),
 ('02_Gulmohar_Market',camera('Gulmohar Market',886,-415.3,1.76,915,-397,2.45,30),'day'),
 ('03_Bazaar_Ward',camera('Bazaar Ward',1086,-536,185,943,-338,7,33),'day'),
 ('04_Facade',camera('Facade',956.7,-436.55,1.79,950.3,-426.11,5.1,29),'day'),
 ('05_Rooftop',camera('Roof route',926.5,-417.2,18.1,939,-427.1,14.85,35),'day'),
 ('06_Night',camera('Avenue night',955.7,-413,1.82,950,-298,3.90,44),'night'),
 ('07_Monsoon',camera('Avenue monsoon',955.7,-413,1.82,950,-298,3.90,44),'monsoon'),
 ('08_Vehicle',camera('Auto detail',965.22,-408.75,1.17,961.6,-404.7,.97,44),'day'),
 ('09_Showcase_Entrance',camera('Showcase approach',963.7,-550.6,1.85,958.8,-479.2,4.04,35),'day'),
]
mood('day')
scene.camera=shots[0][1]
bpy.context.preferences.filepaths.save_version=0
bpy.ops.file.pack_all()
bpy.ops.wm.save_as_mainfile(filepath=str(SOURCE),compress=True)
if '--mesh-only' not in sys.argv:
    for name,cam,mode in shots:
        mood(mode)
        if name=='03_Bazaar_Ward':range_node.inputs[1].default_value=.115
        scene.camera=cam;scene.render.filepath=str(SCREEN/f'{name}.jpg')
        bpy.ops.render.render(write_still=True)
    if before.objects:
        visual.hide_render=vehicle_context.hide_render=surround.hide_render=True
        people.hide_render=True
        before.hide_render=False
        mood('day')
        for name,cam,_ in shots[:3]:
            scene.camera=cam;scene.render.filepath=str(SCREEN/f'_Before_{name}.jpg')
            bpy.ops.render.render(write_still=True)
