"""Assemble the 132 m Helix street review and reusable modules without editing the source buildings."""
import math
import sys
from pathlib import Path

import bpy
from mathutils import Vector

sys.path.insert(0,str(Path(__file__).resolve().parent))
from build_architecture_collection import ART, solid, loft, ellipse, mesh_objects, export

ROOT=Path.cwd()
OUT=ART/'StreetV2'
SHOTS=ROOT/'Screenshots/HelixStreetV2'
SCAN=ART.parent/'ThirdParty/PolyHaven'
OUT.mkdir(exist_ok=True)
SHOTS.mkdir(parents=True,exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
scene=bpy.context.scene
scene.unit_settings.system='METRIC'

def mesh_collection(name,linked=False):
    collection=bpy.data.collections.new(name)
    if linked:scene.collection.children.link(collection)
    return collection

def instance(name,source,location=(0,0,0),angle=0,destination=None):
    obj=bpy.data.objects.new(name,None)
    (destination or scene.collection).objects.link(obj)
    obj.instance_type='COLLECTION'
    obj.instance_collection=source
    obj.location=location
    obj.rotation_euler.z=angle
    return obj

def module(name,design):
    collection=mesh_collection(name,True)
    design()
    pieces=mesh_objects(collection)
    export(OUT/f'{name}.fbx',pieces)
    scene.collection.children.unlink(collection)
    collection.use_fake_user=True
    return collection

def window(width,height,style):
    post='Bronze' if style=='Retail' else 'Steel'
    body='Trim' if style in {'Residential','Double residential','Bay','Historic'} else 'Concrete'
    projection=.28 if style=='Bay' else .06
    solid(0,.07-projection,0,width+.26,.16,height+.14,body)
    solid(0,-.035-projection,.10,width-.06,.10,height-.18,'Glass' if style!='Residential' else 'Glass pale')
    for x in (-width*.49,width*.49,0):
        solid(x,-.11-projection,.04,.060,.15,height-.07,post)
    for z in (.05,height*.67,height-.05):
        solid(0,-.111-projection,z,width,.15,.056,post)
    solid(0,-.14-projection,-.073,width+.32,.34,.13,body)
    if style=='Industrial':
        for x in (-width*.26,width*.26):
            solid(x,-.11,.04,.045,.12,height-.08,post)
    if style=='Corner':
        solid(width*.49,.25,.06,.085,.48,height-.12,post)
        solid(width*.49,.25,.09,.057,.40,height-.18,'Glass pale')

specs={
 'Office':(2.45,2.65),'Tall office':(2.7,3.85),'Residential':(1.34,2.10),
 'Double residential':(2.5,2.2),'Corner':(2.4,2.65),'Bay':(2.03,2.22),
 'Retail':(3.25,3.4),'Industrial':(3.1,2.4),
}
kits={name:module('Window_'+name.replace(' ','_'),lambda w=w,h=h,name=name:window(w,h,name))
      for name,(w,h) in specs.items()}

def storefront():
    window(3.25,3.4,'Retail')
    solid(0,-.40,3.46,3.62,.93,.20,'Bronze')
    solid(0,-.16,3.72,3.42,.21,.44,'Steel')
    solid(0,-.17,.05,3.31,.23,.35,'Concrete')
    for x in (-.91,.65):
        solid(x,-.14,.39,.77,.22,.31,'Trim')

def balcony():
    solid(0,-.56,.02,2.72,1.24,.18,'Trim')
    for x in (-1.24,0,1.24):
        solid(x,-1.13,.20,.045,.05,.93,'Steel')
    solid(0,-1.13,1.10,2.62,.08,.08,'Bronze')
    solid(0,-1.07,.32,2.51,.055,.66,'Glass pale')

def escape():
    solid(0,-.46,0,2.89,.91,.08,'Steel')
    for i in range(9):
        solid(-1.26+i*.315,-.86,.09,.03,.046,.90,'Steel')
    solid(0,-.86,1.01,2.88,.06,.06,'Steel')
    for x in (1.0,1.32):
        solid(x,-.65,-3.4,.045,.05,3.55,'Steel')
    for i in range(11):
        solid(1.16,-.65,-3.30+i*.30,.35,.075,.045,'Steel')

kits['Storefront']=module('Storefront',storefront)
kits['Balcony']=module('Balcony',balcony)
kits['Escape']=module('Fire_escape',escape)
kits['Cornice']=module('Cornice',lambda:solid(0,-.07,0,3.4,.29,.24,'Trim'))

def text(name,body,pos,angle,size,collection):
    curve=bpy.data.curves.new(name,'FONT')
    curve.body=body
    curve.align_x='CENTER'
    curve.size=size
    curve.extrude=.008
    obj=bpy.data.objects.new(name,curve)
    collection.objects.link(obj)
    obj.location=pos
    obj.rotation_euler=(math.pi/2,0,angle)
    from build_architecture_collection import material
    obj.data.materials.append(material('Trim'))
    return obj

def source(id):
    version=id+'_V3' if id=='HC_ARCH_001' else id
    path=ART/version/f'{version}.blend'
    with bpy.data.libraries.load(str(path),link=False) as (available,chosen):
        chosen.collections=['LOD0']
    collection=chosen.collections[0]
    collection.name=id+' preserved exterior'
    return collection

def dress(id,label,position,angle,style):
    shell=source(id)
    compound=mesh_collection(label)
    instance(id+' source',shell,destination=compound)
    depth={'Financial':17,'Residential':10.55,'Commercial':13.55}[style]
    span={'Financial':38,'Residential':29,'Commercial':19}[style]
    floors={'Financial':[(i*5+.62,'Tall office') for i in (1,2)]+[(15.38+i*4.1,'Office') for i in range(6)],
            'Residential':[(4.35+i*3.45,'Double residential') for i in range(5)],
            'Commercial':[(5.42+i*3.7,'Bay') for i in range(4)]}[style]
    spacing={'Financial':3.4,'Residential':3.15,'Commercial':3.25}[style]
    bay_count=int(span/spacing)
    for bay in range(bay_count):
        x=(bay-(bay_count-1)/2)*spacing
        if abs(x)>2.2:
            instance('Glazed retail frontage',kits['Storefront'],(x,-depth-.35,.2),destination=compound)
        for i,(height,kind) in enumerate(floors):
            # The financial shaft steps behind the glass podium.
            y=-depth-.19
            if style=='Financial' and height>=15:
                y=-15+.021*(height-15)-.13
            if style=='Residential' and (bay+i)%4==1:
                kind='Residential'
            instance(kind,kits[kind],(x,y,height),destination=compound)
            if style=='Commercial' and bay%2==0 and i%2==1:
                instance('Apartment balcony',kits['Balcony'],(x,y,height-.18),destination=compound)
            if style=='Residential' and bay==bay_count-2:
                instance('Avenue fire escape',kits['Escape'],(x,y-.11,height-.38),destination=compound)
        instance('Shop cornice',kits['Cornice'],(x,-depth-.28,4.86 if style!='Residential' else 3.99),destination=compound)
    signs={'Financial':('AURORA',6.1),'Residential':('BRICKLINE BOOKS',3.98),'Commercial':('CORNER MARKET',4.4)}
    sign,z=signs[style]
    solid(0,-depth-.55,z-.13,5.45,.25,.84,'Steel','Sign band')
    for x in (-2.16,2.16):
        solid(x,-depth-.45,.10,.34,.57,4.04,'Trim','Entry stone piers')
        solid(x,-depth-.77,3.45,.15,.17,.30,'Bronze','Entry lighting')
    for x in (-1.1,1.1):
        solid(x,-depth-.52,.20,1.94,.13,3.37,'Steel','Entry frame')
        solid(x,-depth-.61,.36,1.74,.09,2.99,'Glass pale','Entry glazing')
        solid(x+.31,-depth-.69,1.35,.19,.17,.052,'Bronze','Door handle')
    if style!='Financial':
        roof=22.7 if style=='Residential' else 21.12
        solid(0,0,roof-.18,span-.7,depth*1.8,.22,'Roof','Bitumen maintenance surface')
        for x in (-4.2,4.2):
            solid(x,1,roof,2.55,1.89,1.23,'Steel','Condensers')
            for slat in range(7):
                solid(x,0.04,roof+.33+slat*.106,2.29,.09,.043,'Bronze','Condenser louvers')
        solid(0,3.9,roof,3.45,2.85,2.61,'Brick','Roof service room')
    scene.collection.children.link(compound)
    meshes=mesh_objects(compound)
    export(OUT/f'{id}_Facade_Kit.fbx',meshes)
    text(label+' sign',sign,(0,-depth-.70,z),0,.33,compound)
    scene.collection.children.unlink(compound)
    compound.use_fake_user=True
    return instance(label,compound,position,angle),shell

# Street-facing models are set back from the clear avenue corridor.
financial,old_a=dress('HC_ARCH_002','Aurora Financial Tower',(-27,21,0),math.pi/2,'Financial')
brick,old_b=dress('HC_ARCH_007','Brickline Apartments',(23,-32,0),-math.pi/2,'Residential')
corner,old_c=dress('HC_ARCH_012','Corner Market',(26,27,0),-math.pi/2,'Commercial')
instance('Metropolitan Exchange',source('HC_ARCH_001'),(-35,-34,0),math.pi/2)
instance('Meridian Corporate Centre',source('HC_ARCH_003'),(-37,67,0),math.pi/2)
instance('Grand Meridian Hotel',source('HC_ARCH_006'),(42,74,0),-math.pi/2)
instance('Townhouses',source('HC_ARCH_009'),(25,-68,0),-math.pi/2)
instance('Crescent',source('HC_ARCH_004'),(78,52,0),-.45)
instance('Central Station',source('HC_ARCH_020'),(-64,91,0),0)

def pbr(name,source_name=None,color=(.3,.3,.3),metal=0,rough=.72):
    mat=bpy.data.materials.new(name)
    mat.use_nodes=True
    shader=mat.node_tree.nodes.get('Principled BSDF')
    shader.inputs['Base Color'].default_value=(*color,1)
    shader.inputs['Metallic'].default_value=metal
    shader.inputs['Roughness'].default_value=rough
    if source_name:
        root=mat.node_tree
        for suffix,socket in [('diffuse','Base Color'),('nor_gl','Normal')]:
            image=root.nodes.new('ShaderNodeTexImage')
            image.image=bpy.data.images.load(str(SCAN/f'{source_name}_{suffix}.jpg'),check_existing=True)
            image.image.pack()
            output=image.outputs['Color']
            if suffix=='nor_gl':
                image.image.colorspace_settings.name='Non-Color'
                normal=root.nodes.new('ShaderNodeNormalMap')
                normal.inputs['Strength'].default_value=.64
                root.links.new(output,normal.inputs['Color'])
                output=normal.outputs['Normal']
            root.links.new(output,shader.inputs[socket])
    return mat

asphalt=pbr('Scanned avenue asphalt','asphalt_track')
sidewalk=pbr('Paving with joints','pavement_01')
stone=pbr('Granite curbs','concrete_wall_008')
soil=pbr('Planter earth',color=(.09,.064,.04))
iron=pbr('Powder coated street steel',color=(.042,.053,.056),metal=.3)
lightpaint=pbr('Road marking paint',color=(.72,.68,.52))
yellow=pbr('Ochre lane marking',color=(.85,.55,.072))
red=pbr('Signal stop lens',color=(.65,.025,.011))
green=pbr('Signal go lens',color=(.023,.35,.09))
amber=pbr('Signal amber lens',color=(.78,.34,.017))
wood=pbr('Street furniture wood',color=(.19,.082,.031))
leaves=[pbr('Foliage '+str(i),color=c) for i,c in enumerate([(.08,.18,.075),(.13,.25,.087),(.16,.27,.10)])]

def box(name,loc,size,mat,tile=3):
    bpy.ops.mesh.primitive_cube_add(size=1,location=loc)
    obj=bpy.context.object
    obj.name=name
    obj.dimensions=size
    bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
    obj.data.materials.append(mat)
    for poly in obj.data.polygons:
        axis=max(range(3),key=lambda n:abs(poly.normal[n]))
        u,v=[i for i in range(3) if i!=axis]
        for i in poly.loop_indices:
            p=obj.data.vertices[obj.data.loops[i].vertex_index].co
            obj.data.uv_layers.active.data[i].uv=(p[u]/tile,p[v]/tile)
    return obj

def tube(name,a,b,r,mat,segments=10):
    direction=Vector(b)-Vector(a)
    bpy.ops.mesh.primitive_cylinder_add(vertices=segments,radius=r,depth=direction.length,
        location=(Vector(a)+Vector(b))*.5)
    obj=bpy.context.object
    obj.name=name
    obj.rotation_euler=direction.to_track_quat('Z','Y').to_euler()
    obj.data.materials.append(mat)
    return obj

box('Continuous developed ground',(0,0,-.20),(550,550,.24),sidewalk,5)
box('132 m street and avenue continuation',(0,3,-.069),(15.6,210,.13),asphalt,3)
for y in (-8,55,-58):
    box('Cross street',(0,y,-.061),(204,11,.12),asphalt,3)
for x in (-11.0,11.0):
    for y,length in [(-91,34),(-35.75,39.5),(23.5,52),(86,50)]:
        box('Sidewalk',(x,y,.04),(6.4,length,.14),sidewalk,3)
        box('Curb',(math.copysign(7.85,x),y,.02),(.23,length,.15),stone)
for y in range(-69,79,4):
    if min(abs(y-j) for j in (-58,-8,55))<6:continue
    for x in (-3.4,3.4):
        box('Lane separator',(x,y,.005),(.10,2.35,.008),lightpaint)
    for x in (-.15,.15):
        box('Double centre stripe',(x,y,.005),(.087,4,.008),yellow)
for y in (-58,-8,55):
    for dy in (-6.35,6.35):
        for x in range(-7,8):
            box('Zebra crossing',(x*.94,y+dy,.005),(.56,2.14,.009),lightpaint)
        box('Stop bar',(3.8,y+dy*1.24,.003),(6.6,.20,.009),lightpaint)
    for x,sign in [(-8.75,-1),(8.75,1)]:
        yy=y+sign*6.11
        tube('Signal post',(x,yy,.08),(x,yy,4.64),.085,iron)
        tube('Signal arm',(x,yy,4.52),(x-sign*2.65,yy,4.52),.052,iron)
        xx=x-sign*2.61
        box('Signal housing',(xx,yy,4.19),(.31,.23,.80),iron)
        for z,mat in [(4.44,red),(4.19,amber),(3.94,green)]:
            tube('Signal lens',(xx,yy-.16,z),(xx,yy-.105,z),.094,mat)
        box('Crossing request',(x,yy-.12,1.22),(.135,.13,.18),yellow)
        box('Pedestrian signal',(x,yy-.15,2.38),(.25,.17,.30),iron)

for side in (-1,1):
    for y in (-51,-26,3,44,67):
        x=side*9.1
        tube('Streetlight pole',(x,y,.14),(x,y,5.75),.075,iron)
        tube('Streetlight arm',(x,y,5.52),(x-side*1.03,y,5.71),.046,iron)
        box('Luminaire',(x-side*1.03,y,5.67),(.53,.24,.14),iron)
    for y in (-49,7,36):
        x=side*10.6
        box('Planter', (x,y,.12),(1.65,2.2,.20),stone)
        box('Topsoil',(x,y,.235),(1.51,2.06,.07),soil)
        tube('Tree trunk',(x,y,.24),(x+.12,y-.08,3.0),.12,wood)
        for j in range(12):
            theta=j*2.39996
            radial=.45+(j%4)*.28
            a,b=math.cos(theta)*radial,math.sin(theta)*radial
            z=3.29+j*.103
            tube('Tree branch',(x,y,2.45),(x+a,y+b,z-.15),.024,wood,7)
            for k in range(4):
                angle=theta+k*1.57
                radius=.37+((j+k)%4)*.10
                bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=1,radius=radius,
                    location=(x+a+math.cos(angle)*.29,y+b+math.sin(angle)*.31,z+(k%2)*.22))
                obj=bpy.context.object
                obj.name='Leaf cluster'
                obj.scale=(1,.91,.78)
                obj.data.materials.append(leaves[(j+k)%len(leaves)])
                for poly in obj.data.polygons:poly.use_smooth=True
    for y in (-32,18,43):
        x=side*11.2
        for offset in (-.18,0,.18):
            box('Bench seat slat',(x+offset,y,.54),(.15,1.82,.07),wood)
        for offset in (-.65,.65):
            box('Bench pedestal',(x,y+offset,.32),(.42,.065,.45),iron)
        tube('Waste bin',(x+side*.61,y+1.27,.13),(x+side*.61,y+1.27,.89),.21,iron,14)

for y in (-53,-30,2,24,48):
    box('Drain casting',(7.55,y,.011),(.36,.53,.028),iron)
    for i in range(5):
        box('Drain slot',(7.55,y-.18+i*.086,.027),(.28,.023,.008),stone)
for y in (-46,-40,12,18,32,38):
    box('Parking bay line',(6.36,y,.008),(2.28,.075,.010),lightpaint)
for y in (-39,-21,5,22,38):
    box('Street bollard',(-8.19,y,.55),(.115,.115,1.0),iron)

# Reuse the project's existing FBX people and vehicles in the review file.
def prop(path,poses):
    before=set(bpy.data.objects)
    bpy.ops.import_scene.fbx(filepath=str(path))
    imported=set(bpy.data.objects)-before
    collection=mesh_collection(path.stem+' asset')
    for obj in imported:
        for entry in list(obj.users_collection):entry.objects.unlink(obj)
        if obj.type=='MESH' and any(tag in obj.name for tag in ('LOD1','LOD2','LOD3')):continue
        collection.objects.link(obj)
    for index,(x,y,rot) in enumerate(poses):
        instance(f'{path.stem} {index+1}',collection,(x,y,.12),rot)

prop(ART/'Vehicles/Meridian.fbx',[(6.0,-22,0),(-6.1,18,math.pi),(6.1,34,0),(-4.8,61,math.pi)])
prop(ART/'Vehicles/Quay.fbx',[(-6,-34,math.pi),(4.7,43,0)])
prop(ART/'Characters/HelixCharacter.fbx',[(9.45,-38,math.pi),(-9.6,-17,1.2),(10.0,21,2),(-10.6,38,-.6),
                                          (9.7,39,.7),(-10.6,-45,.8)])
# Avenue-side shop display accents occupy only the first metre behind the street wall.
for y in (-39,-29,18,25,35):
    box('Display plinth',(11.65,y,.76),(.55,1.35,.38),wood)
    box('Display panel',(11.55,y+.34,1.12),(.27,.31,.38),yellow)

for x,y,id in [(65,-43,'HC_ARCH_008'),(-67,-44,'HC_ARCH_016'),(-64,40,'HC_ARCH_009'),
               (63,18,'HC_ARCH_014'),(70,-2,'HC_ARCH_015'),(-58,-67,'HC_ARCH_017'),
               (-88,73,'HC_ARCH_004'),(68,118,'HC_ARCH_011')]:
    instance('Metropolitan context '+id,source(id),(x,y,0),math.pi/2)
# Low-detail city blocks extend the visible street walls beyond the production strip.
backdrops={}
for id in ('HC_ARCH_003','HC_ARCH_011','HC_ARCH_014','HC_ARCH_016','HC_ARCH_019'):
    with bpy.data.libraries.load(str(ART/id/f'{id}.blend'),link=False) as (available,chosen):
        chosen.collections=['LOD2']
    backdrops[id]=chosen.collections[0]
    backdrops[id].name=id+' distant context'
for x,y,key in [
        (-29,122,'003'),(28,123,'011'),(-28,158,'011'),(31,163,'014'),
        (-78,129,'014'),(-119,99,'016'),(-105,43,'003'),(112,82,'011'),
        (105,-30,'019'),(109,18,'014'),(-29,-112,'016'),(30,-117,'014'),
        (-42,-157,'011'),(37,-159,'019')]:
    instance('Distant block '+key,backdrops['HC_ARCH_'+key],(x,y,0),math.pi/2)
for y in (-104,112,147):
    box('Background cross street',(0,y,-.054),(200,11,.108),asphalt)
for x in (-68,66):
    box('Background service road',(x,3,-.055),(7,210,.108),asphalt)

roof_library=ART/'RooftopComponents/HC_RooftopComponents.blend'
with bpy.data.libraries.load(str(roof_library),link=False) as (available,chosen):
    names=['Duct','WaterTank','AccessBulkhead','Antenna','SolarPanel','UtilityPipe']
    chosen.collections=names
for collection in chosen.collections:
    parent_name=collection.name
    for obj in collection.objects:
        # The roof library spreads out its source displays. Restore the module origin.
        indices={'Duct':(5,0),'WaterTank':(10,0),'AccessBulkhead':(0,5),
            'Antenna':(5,5),'SolarPanel':(0,10),'UtilityPipe':(5,10)}
        x,y=indices[parent_name]
        obj.location.x-=x
        obj.location.y-=y
    locations={'Duct':(29.3,29.9,21.22),'WaterTank':(26.8,33.8,21.12),
        'AccessBulkhead':(29.8,25.5,21.12),'Antenna':(30.4,25.5,24.14),
        'SolarPanel':(22.4,27.5,21.12),'UtilityPipe':(26.2,30.5,21.12)}
    instance('Corner roof '+parent_name,collection,locations[parent_name],.11)
for x in (16,36):
    box('Roof parapet',(x,27,21.36),(.21,24,.51),stone)
for y in (15,39):
    box('Roof parapet',(26,y,21.36),(20,.21,.51),stone)
for y in (23.1,25.2,27.3,29.4,31.5):
    box('Maintenance paver',(24.7,y,21.15),(.92,1.06,.075),stone)
scene.world=bpy.data.worlds.new('Helix sky')
scene.world.use_nodes=True
tree=scene.world.node_tree
sky=tree.nodes.new('ShaderNodeTexSky')
sky.sky_type='NISHITA'
sky.sun_disc=False
sky.sun_elevation=.64
sky.sun_rotation=3.5
background=tree.nodes.get('Background')
tree.links.new(sky.outputs['Color'],background.inputs['Color'])
background.inputs['Strength'].default_value=.22
bpy.ops.object.light_add(type='SUN')
sun=bpy.context.object
sun.rotation_euler=(.65,-.41,-.62)
sun.data.angle=.17
sun.data.energy=2.20
scene.render.engine='BLENDER_EEVEE_NEXT'
scene.render.resolution_x=1440
scene.render.resolution_y=900
scene.render.image_settings.file_format='JPEG'
scene.render.image_settings.quality=93
scene.view_settings.view_transform='AgX'

def camera(name,position,target,focal):
    data=bpy.data.cameras.new(name)
    data.lens=focal
    obj=bpy.data.objects.new(name,data)
    scene.collection.objects.link(obj)
    obj.location=position
    obj.rotation_euler=(Vector(target)-obj.location).to_track_quat('-Z','Y').to_euler()
    return obj

views={
 '01_ThirdPerson':((9.2,-43.5,2.74),(8.9,-10,2.6),31),
 '02_Commercial':((8.68,8.4,1.77),(13,29,3.0),29),
 '03_Intersection':((-8.24,-14.7,1.82),(13,18,3.9),28),
 '04_Residential':((8.75,-48.2,1.77),(13,-29,3.2),31),
 '05_Rooftop':((16.8,34.6,27.1),(26.7,26.8,22.55),29),
 '06_Skyline':((166,-147,111),(0,23,69),29),
 '07_Aerial':((229,-225,177),(0,10,68),29)
}
def shot(name,cam):
    scene.camera=cam
    scene.render.filepath=str(SHOTS/(name+'.jpg'))
    bpy.ops.render.render(write_still=True)

cameras={name:camera(name,*spec) for name,spec in views.items()}
# The old street camera crossed the former Aurora footprint. It is now along the sidewalk.
for name,cam in cameras.items():
    shot(name,cam)
comparison=cameras['03_Intersection']
shot('_V2_Matched',comparison)
for original,replacement in [(old_a,financial),(old_b,brick),(old_c,corner)]:
    baseline=instance('Original comparison '+original.name,original,replacement.location,replacement.rotation_euler.z)
    replacement.hide_render=True
shot('_Original_Matched',comparison)
for obj in scene.objects:
    if obj.name.startswith('Original comparison'):obj.hide_render=True
for obj in (financial,brick,corner):obj.hide_render=False
shot('_Day_Matched',comparison)

def night_lamp(name,position,target,power,tint,size):
    data=bpy.data.lights.new(name,'AREA')
    data.energy=power
    data.color=tint
    data.size=size
    obj=bpy.data.objects.new(name,data)
    scene.collection.objects.link(obj)
    obj.location=position
    obj.rotation_euler=(Vector(target)-obj.location).to_track_quat('-Z','Y').to_euler()
    return obj

lamps=[]
for x in (-8.1,8.1):
    for y in (-51,-26,3,44,67):
        lamps.append(night_lamp('Warm avenue luminaire',(x,y,5.50),(x,y,0),330,(1,.77,.51),.51))
for x,y in [(-11,21),(12,-32),(13,27)]:
    for offset in (-3,0,3):
        lamps.append(night_lamp('Shop spill',(x,y+offset,3.35),(0,y+offset,0),200,(1,.75,.45),1.4))
for x,y in [(6,-22),(6.1,34)]:
    lamps.append(night_lamp('Vehicle headlamp',(x,y-2.1,.72),(x,y-10,.19),110,(.76,.87,1),.16))
sun.data.energy=.11
sun.data.color=(.53,.64,1)
background.inputs['Strength'].default_value=.115
warm_shaders=[]
for material in bpy.data.materials:
    if material.use_nodes and material.name.startswith('Warm glazing'):
        shader=next((n for n in material.node_tree.nodes if n.type=='BSDF_PRINCIPLED'),None)
        if shader:
            warm_shaders.append(shader)
            shader.inputs['Emission Color'].default_value=(1,.67,.34,1)
            shader.inputs['Emission Strength'].default_value=1.12
shot('_Night_Matched',comparison)
for obj in lamps:obj.hide_render=True
for shader in warm_shaders:shader.inputs['Emission Strength'].default_value=0
sun.data.energy=1.65
sun.data.color=(1,.71,.44)
sun.rotation_euler=(1.14,-.31,-.68)
background.inputs['Strength'].default_value=.20
shot('GoldenHour',cameras['02_Commercial'])
sun.data.energy=2.2
sun.data.color=(1,1,1)
sun.rotation_euler=(.65,-.41,-.62)
background.inputs['Strength'].default_value=.22
scene.camera=cameras['01_ThirdPerson']
bpy.context.preferences.filepaths.save_version=0
bpy.ops.wm.save_as_mainfile(filepath=str(OUT/'Helix_Street_V2.blend'),compress=True)
