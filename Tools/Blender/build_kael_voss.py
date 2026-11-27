"""Create Kael Voss as a separate skinned character candidate on the Helix rig."""
from math import cos, sin, tau
from pathlib import Path

import bpy
from mathutils import Vector
from mathutils.bvhtree import BVHTree
from mathutils.kdtree import KDTree

root = Path.cwd()
out = root / 'Assets/HelixCity/Art/Production/Characters/KaelVoss'
review = root / 'Screenshots/KaelVoss'
out.mkdir(parents=True, exist_ok=True)
review.mkdir(parents=True, exist_ok=True)
bpy.ops.wm.open_mainfile(filepath=str(root / 'Tools/Blender/HelixCharacter.blend'))
scene = bpy.context.scene
rig = bpy.data.objects['CharacterRig']
body = bpy.data.objects['Helix weighted humanoid']
rig.data.pose_position = 'REST'
if rig.animation_data:
    rig.animation_data.action = None

def material(name, rgb, roughness, metal=0, emission=0):
    mat=bpy.data.materials.new(name)
    mat.diffuse_color=(*rgb,1)
    mat.use_nodes=True
    shader=mat.node_tree.nodes.get('Principled BSDF')
    shader.inputs['Base Color'].default_value=(*rgb,1)
    shader.inputs['Roughness'].default_value=roughness
    shader.inputs['Metallic'].default_value=metal
    shader.inputs['Emission Color'].default_value=(*rgb,1)
    shader.inputs['Emission Strength'].default_value=emission
    return mat

charcoal=material('Kael charcoal jacket',(.060,.061,.065),.67)
burgundy=material('Kael burgundy collar lining',(.19,.031,.043),.65)
shirt=material('Kael grey henley',(.125,.123,.118),.9)
cargo=material('Kael black ripstop',(.037,.041,.041),.84)
rubber=material('Kael worn sneaker rubber',(.083,.075,.065),.74)
boot=material('Kael black sneaker upper',(.038,.036,.035),.64)
glove=material('Kael fingerless gloves',(.026,.026,.028),.66)
metal=material('Kael oxidised zipper metal',(.30,.25,.21),.39,.62)
emblem=material('Kael fractured emblem',(.62,.60,.55),.56,.12)
hair=material('Kael dark textured hair',(.019,.014,.012),.66)
scar=material('Kael eyebrow scar',(.37,.214,.156),.67)
dormant=material('Dormant copper traces',(.30,.094,.049),.66)
copper=material('Awakened copper',(.95,.19,.038),.4,.3,2.3)
cyan=material('Ion cyan',(.038,.69,1),.32,.1,3.6)
violet=material('Mass violet',(.46,.11,.94),.33,.15,3.5)
armor=material('Adaptive graphite plates',(.042,.044,.052),.37,.64)

tree=BVHTree.FromPolygons([v.co.copy() for v in body.data.vertices],
                       [tuple(p.vertices) for p in body.data.polygons])
nearest=KDTree(len(body.data.vertices))
for v in body.data.vertices:
    nearest.insert(v.co,v.index)
nearest.balance()

def bind(name, vertices, faces, mat, group=None):
    mesh=bpy.data.meshes.new(name)
    mesh.from_pydata(vertices,[],faces)
    mesh.update()
    uv=mesh.uv_layers.new(name='Surface UV')
    for loop in mesh.loops:
        co=mesh.vertices[loop.vertex_index].co
        uv.data[loop.index].uv=(co.x,co.z)
    mesh.materials.append(mat)
    obj=bpy.data.objects.new(name,mesh)
    scene.collection.objects.link(obj)
    for v in mesh.vertices:
        if group:
            weights=[(group,1)]
        else:
            _,i,_=nearest.find(v.co)
            weights=[(body.vertex_groups[g.group].name,g.weight) for g in body.data.vertices[i].groups if g.weight>0]
            if not weights:weights=[('mixamorig:Spine2',1)]
        for key,w in weights:
            bucket=obj.vertex_groups.get(key)
            if bucket is None:bucket=obj.vertex_groups.new(name=key)
            bucket.add([v.index],w,'REPLACE')
    obj.parent=rig
    mod=obj.modifiers.new('Helix skin','ARMATURE')
    mod.object=rig
    return obj

def front(x,z,offset=.003,origin=-.52):
    hit,normal,_,_=tree.ray_cast(Vector((x,origin,z)),Vector((0,1,0)),1.0)
    if hit is None:return (x,origin+.37,z)
    return hit+normal*offset

def patch(name,coordinates,mat,offset=.003):
    points=[front(x,z,offset) for x,z in coordinates]
    return bind(name,points,[tuple(range(len(points)))],mat)

def strip(name,points,radius,mat,group=None,sides=6):
    path=[Vector(p) for p in points]
    vertices=[]
    for i,p in enumerate(path):
        axis=(path[min(i+1,len(path)-1)]-path[max(0,i-1)]).normalized()
        u=axis.cross(Vector((0,0,1)))
        if u.length<.001:u=axis.cross(Vector((1,0,0)))
        u.normalize()
        v=axis.cross(u)
        vertices.extend(p+radius*(cos(j*tau/sides)*u+sin(j*tau/sides)*v) for j in range(sides))
    return bind(name,vertices,[(i*sides+j,i*sides+(j+1)%sides,(i+1)*sides+(j+1)%sides,(i+1)*sides+j)
           for i in range(len(path)-1) for j in range(sides)],mat,group)

def projected_line(name, points, width, mat):
    return strip(name,[front(x,z,.005) for x,z in points],width,mat)

for obj in [o for o in scene.objects if o.type=='MESH' and 'weighted humanoid' in o.name]:
    slots={}
    for mat in (charcoal,burgundy,shirt,cargo,rubber,boot,glove,hair):
        slots[mat.name]=len(obj.data.materials)
        obj.data.materials.append(mat)
    for face in obj.data.polygons:
        x,y,z=face.center
        ax=abs(x)
        old=face.material_index
        mat=None
        if old==4:
            mat=hair
        elif old==3:
            mat=rubber if z<.061 else boot
        elif old==2:
            mat=cargo
        elif ax<.155 and 1.298<z<1.416 and y<.015:
            mat=burgundy if ax>.054 else shirt
        elif old in (1,5,6) and ax<.345:
            mat=shirt if y<-.058 and ax<(.049+(z-.89)*.079) else charcoal
        elif ax>.417 and y<-.13 and .921<z<1.015 and ax<.49:
            mat=glove
        elif old in (1,5,6) and ax>.345:
            face.material_index=0
        if mat:
            face.material_index=slots[mat.name]

# Face accessories retain their original eye-bone attachment.
for obj in scene.objects:
    if ' eye ' in obj.name:
        obj.location.y+=.009
        obj.scale*=.78
for i in range(14):
    x=-.056+i*.0083
    lift=.026+.016*sin(i*.74)
    strip('Swept hair lock',[(x,-.106,1.555),(x-.014,-.105,1.586+lift*.20),
        (x-.022,-.078,1.612+lift*.35),(x-.015,-.040,1.623+lift*.65),
        (x+.007,-.011,1.621+lift*.25)],.0067,hair,'mixamorig:Head',7)
for side in (-1,1):
    # Raised collar edges and a visible lining return.
    path=[front(side*x,z,.008) for x,z in [(.063,1.294),(.081,1.325),(.079,1.362),(.069,1.389)]]
    strip('Raised collar binding',path,.006,charcoal,'mixamorig:Spine2')
    strip('Burgundy collar edge',[Vector(p)+Vector((side*.007,-.003,.004)) for p in path],.004,burgundy,'mixamorig:Spine2')

# Details follow the same armature and keep Kael's chest emblem independent of cloth shading.
for side in (-1,1):
    projected_line('Open technical jacket zip',[(side*x,z) for x,z in
        [(.050,.865),(.051,.95),(.056,1.025),(.066,1.105),(.072,1.18),(.086,1.292)]],.0028,metal)
    projected_line('Diagonal zipped chest pocket',[(side*.103,1.165),(side*.123,1.182),(side*.146,1.193)],.0027,metal)
    projected_line('Pocket flap seam',[(side*.131,.595),(side*.158,.607),(side*.184,.601)],.0024,metal)

for i,triangle in enumerate([
    [(-.144,1.246),(-.111,1.244),(-.127,1.229)],
    [(-.143,1.242),(-.129,1.226),(-.133,1.208)],
    [(-.124,1.225),(-.109,1.24),(-.125,1.204)]
]):
    patch(f'Fractured emblem shard {i+1}',triangle,emblem,.0048)
projected_line('Right brow scar',[(-.032,1.529),(-.037,1.520),(-.041,1.512)],.00125,scar)

start=rig.data.bones['mixamorig:RightForeArm'].head_local
end=rig.data.bones['mixamorig:RightForeArm'].tail_local
def forearm(t,shift=0):
    p=start.lerp(end,t)
    return p+Vector((shift,-.032,.017))

strip('Dormant right forearm trace',[forearm(.22),forearm(.45,.010),forearm(.60,.004),forearm(.84,.013)],.0012,dormant,
      'mixamorig:RightForeArm')
states={}
states['Awakened']=[strip('Flux awakening branch', [forearm(.13),forearm(.38,.018),forearm(.55,.01),
    forearm(.71,.027),forearm(.91,.015)],.0026,copper,'mixamorig:RightForeArm')]
states['Ion']=[strip('Ion arc', [forearm(t, .025*cos(t*18)) + Vector((0,-.012*cos(t*20),.017*sin(t*24))) for t in
    [.12,.2,.31,.43,.55,.66,.76,.9]],.0028,cyan,'mixamorig:RightForeArm')]
states['Armor']=[bind('Graphite forearm shell',
    [forearm(.14,-.030),forearm(.09,.026),forearm(.42,.054),forearm(.88,.026),forearm(.82,-.029),forearm(.46,-.048),
     forearm(.45,-.007)+Vector((0,-.026,0))],
    [(i,(i+1)%6,6) for i in range(6)],armor,'mixamorig:RightForeArm')]
states['Mass']=[strip('Mass field orbit',[forearm(.83)+Vector((.068*cos(i*tau/20),.015*sin(i*tau/20),
    .05*sin(i*tau/20))) for i in range(21)],.0019,violet,'mixamorig:RightForeArm')]
for name,objects in states.items():
    col=bpy.data.collections.new('Flux visual '+name)
    scene.collection.children.link(col)
    for obj in objects:
        for current in list(obj.users_collection):current.objects.unlink(obj)
        col.objects.link(obj)
        obj.hide_render=True
        obj.hide_set(True)

rig.data.pose_position='POSE'
bpy.context.preferences.filepaths.save_version=0
bpy.ops.wm.save_as_mainfile(filepath=str(out/'KaelVoss.blend'),compress=True)
def export(path,objects,animate):
    bpy.ops.object.select_all(action='DESELECT')
    for obj in objects:
        obj.hide_set(False)
        obj.select_set(True)
    bpy.context.view_layer.objects.active=rig
    bpy.ops.export_scene.fbx(filepath=str(path),use_selection=True,object_types={'MESH','ARMATURE'},
        axis_forward='-Z',axis_up='Y',apply_unit_scale=True,add_leaf_bones=False,bake_anim=animate,
        bake_anim_use_nla_strips=False,bake_anim_use_all_actions=animate,bake_anim_simplify_factor=.3)

power={o for items in states.values() for o in items}
base=[o for o in scene.objects if o.type in {'ARMATURE','MESH'} and o not in power]
export(out/'KaelVoss.fbx',base,True)
export(out/'KaelVoss_FluxVisuals.fbx',[rig,*power],False)
for o in power:o.hide_set(True)

scene.render.engine='BLENDER_EEVEE_NEXT'
scene.render.resolution_x=900
scene.render.resolution_y=1050
scene.view_settings.view_transform='AgX'
scene.world=bpy.data.worlds.new('Neutral daylight review')
scene.world.use_nodes=True
scene.world.node_tree.nodes.get('Background').inputs['Color'].default_value=(.27,.31,.38,1)
rig.data.pose_position='REST'
for obj in scene.objects:
    if 'LOD1' in obj.name or 'LOD2' in obj.name:obj.hide_render=True
bpy.ops.mesh.primitive_plane_add(size=200,location=(0,0,0))
bpy.context.object.data.materials.append(material('Review floor',(.12,.14,.17),.8))
def aim(obj,target):
    obj.rotation_euler=(Vector(target)-obj.location).to_track_quat('-Z','Y').to_euler()
for loc,energy,size,tint in [((-2,-4,5),700,4.0,(1,.84,.72)),((3,-.8,3),430,3,(.70,.83,1)),((0,3,3),680,2,(.78,.87,1))]:
    bpy.ops.object.light_add(type='AREA',location=loc)
    light=bpy.context.object
    light.data.energy=energy
    light.data.size=size
    light.data.color=tint
    aim(light,(0,0,1))
bpy.ops.object.camera_add()
camera=bpy.context.object
scene.camera=camera
camera.data.type='ORTHO'

for name,position,target,width,active in [
    ('Front',(.07,-4,.91),(0,0,.83),1.89,()),
    ('Rear',(-.1,4,.94),(0,0,.83),1.89,()),
    ('ThreeQuarter',(-2.4,-3.9,1.16),(0,0,.87),1.86,()),
    ('Awakened',(-2.5,-3.4,1.22),(-.31,-.07,1.10),.83,('Awakened',)),
    ('Ion',(-2.5,-3.4,1.22),(-.31,-.07,1.10),.83,('Ion',)),
    ('AdaptiveArmor',(-2.5,-3.4,1.22),(-.31,-.07,1.10),.83,('Armor','Awakened')),
    ('Overdrive',(-2.5,-3.4,1.22),(-.31,-.07,1.10),.83,('Armor','Awakened','Ion','Mass'))
]:
    for mode,objects in states.items():
        for obj in objects:
            obj.hide_render=mode not in active
            obj.hide_set(mode not in active)
    if name=='ThreeQuarter':
        rig.data.pose_position='POSE'
        rig.animation_data.action=bpy.data.actions['Idle']
        scene.frame_set(8)
    else:
        rig.data.pose_position='REST'
    camera.location=position
    aim(camera,target)
    camera.data.ortho_scale=width
    scene.render.filepath=str(review/f'Kael_{name}.png')
    bpy.ops.render.render(write_still=True)
