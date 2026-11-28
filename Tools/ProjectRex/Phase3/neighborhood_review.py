"""Render the actual authored geometry in the preserved Phase 2 Blender scene."""
import math

import bpy
from mathutils import Vector
from neighborhood_vehicles import rounded_normals


def add_mesh(name, batch, material, collection):
    mesh=bpy.data.meshes.new(name)
    mesh.from_pydata(batch.points, [], batch.faces)
    mesh.materials.append(material)
    rounded=rounded_normals(batch)
    if rounded:
        mesh.update()
        normals=[]
        for index,polygon in enumerate(mesh.polygons):
            curved=index in batch.smooth_faces
            polygon.use_smooth=curved
            for i in polygon.vertices:
                normals.append(rounded.get(batch.points[i],polygon.normal) if curved else polygon.normal)
        mesh.normals_split_custom_set(normals)
    for coordinate, loop in zip(batch.uv, mesh.uv_layers.new(name='UVMap').data):
        loop.uv=coordinate
    obj=bpy.data.objects.new(name,mesh)
    collection.objects.link(obj)
    return obj


def rickshaw_material(atlas):
    result=atlas.copy()
    result.name='Rickshaw enamel and dark glass'
    nodes,links=result.node_tree.nodes,result.node_tree.links
    surface=nodes.get('Principled BSDF')
    color=surface.inputs['Base Color'].links[0].from_socket
    coords=next(node for node in nodes if node.type=='SEPXYZ')
    paint=[(1,(.016,.20,.074,1)),(30,(.73,.42,.034,1)),(9,(.024,.037,.048,1))]
    for slot,tint in paint:
        masks=[]
        for axis,center,width in [('X',(slot%8+.5)/8,.0625),('Y',(slot//8+.5)/4,.125)]:
            mask=nodes.new('ShaderNodeMath')
            mask.operation='COMPARE'
            links.new(coords.outputs[axis],mask.inputs[0])
            mask.inputs[1].default_value=center
            mask.inputs[2].default_value=width
            masks.append(mask.outputs[0])
        blend=nodes.new('ShaderNodeMath')
        blend.operation='MULTIPLY'
        links.new(masks[0],blend.inputs[0])
        links.new(masks[1],blend.inputs[1])
        mix=nodes.new('ShaderNodeMixRGB')
        links.new(blend.outputs[0],mix.inputs[0])
        links.new(color,mix.inputs[1])
        mix.inputs[2].default_value=tint
        color=mix.outputs[0]
    links.new(color,surface.inputs['Base Color'])
    tangent=next(node for node in nodes if node.type=='NORMAL_MAP')
    tangent.inputs['Strength'].default_value=.12
    surface.inputs['Coat Weight'].default_value=.28
    surface.inputs['Coat Roughness'].default_value=.28
    return result


def position(x,z,y=0):
    return (x-960,-z-350,y)


def camera(collection,name,x,z,h,tx,tz,th,lens):
    data=bpy.data.cameras.new(name)
    obj=bpy.data.objects.new(name,data)
    collection.objects.link(obj)
    obj.location=position(x,z,h)
    obj.rotation_euler=(Vector(position(tx,tz,th))-obj.location).to_track_quat('-Z','Y').to_euler()
    data.lens=lens
    data.clip_end=1100
    return obj


def mood(scene,atlas,lamps,mode,wide):
    night=mode=='night'
    wet=mode=='monsoon'
    bpy.data.lights['Warm humid sun'].energy=.31 if night else .45 if wet else 2.3
    bpy.data.lights['Market bounce'].energy=420 if night else 870 if wet else 1420
    bpy.data.lights['Night ambient bounce'].energy=6900 if night else 0
    scene.world.node_tree.nodes['Background'].inputs['Strength'].default_value=.14 if night else .27 if wet else .47
    for lamp in bpy.data.lights:
        if lamp.name.startswith('Warm local lamp'):
            lamp.energy=390 if night else 75 if wet else 0
    for lamp in lamps:
        lamp.energy=73 if night else 16 if wet else 0
    bpy.data.collections['Staged Blender rain'].hide_render=not wet
    puddles=bpy.data.collections.get('Phase 3 monsoon puddles')
    if puddles:
        puddles.hide_render=not wet
    lamp_power=2.2 if night else .55 if wet else .14
    atlas.node_tree.nodes['Lamp power'].inputs[1].default_value=lamp_power
    bpy.data.materials['Rickshaw enamel and dark glass'].node_tree.nodes['Lamp power'].inputs[1].default_value=lamp_power
    for label in ('Sampled asphalt','Concrete footpaths'):
        mat=bpy.data.materials.get(label)
        if mat:
            surface=mat.node_tree.nodes.get('Principled BSDF')
            surface.inputs['Coat Weight'].default_value=.42 if wet else 0
            surface.inputs['Coat Roughness'].default_value=.21 if wet else .67
    scene.view_settings.exposure=.39 if night else .48 if wet else .54
    scene.node_tree.nodes.get('Math').inputs[1].default_value=.11 if wide else .57 if wet else .21 if night else .29
    scene.node_tree.nodes.get('Mix').inputs[2].default_value=(.26,.28,.29,1) if wet else (.049,.064,.079,1) if night else (.43,.38,.27,1)


def review(here,out,screen,geometry,fleet,manifest,args):
    bpy.ops.wm.open_mainfile(filepath=str(here.parent/'Phase2/BazaarAvenue_Phase2.blend'))
    scene=bpy.context.scene
    district=bpy.data.collections.new('Rudrapur Phase 3 storefronts and stock')
    scene.collection.children.link(district)
    atlas=bpy.data.materials['Rudrapur shared PBR']
    enamel=rickshaw_material(atlas)
    signs=bpy.data.materials['Original multilingual signs'].copy()
    signs.name='Rudrapur Phase 3 multilingual signs'
    tex=next(node for node in signs.node_tree.nodes if node.type=='TEX_IMAGE')
    tex.image=bpy.data.images.load(str(out/'NeighborhoodSignage.png'),check_existing=True)
    tex.image.pack()
    for key,batch in geometry.items():
        if not key.endswith(('_far','_farSign','_wet')):
            add_mesh('Phase 3 '+key,batch,signs if key.endswith('Sign') else atlas,district)
    posed=bpy.data.collections['Preview vehicle placement']
    by_kind={vehicle['id']:vehicle for vehicle in manifest['vehicles']}

    def put_vehicle(kind,location,yaw):
        entry=by_kind[kind]
        car=add_mesh('Phase 3 '+kind,fleet[entry['mesh']],enamel if kind=='auto' else atlas,district)
        car.location=location
        car.rotation_euler.z=yaw
        for wheel in entry['wheels']:
            pivot=add_mesh(wheel['mesh'],fleet[wheel['mesh']],atlas,district)
            pivot.parent=car
            pivot.location=(wheel['x'],-wheel['z'],wheel['y'])
        return car

    for old in list(posed.objects):
        kind=old.name.split()[-1]
        if kind in by_kind:
            old.hide_render=True
            old.hide_set(True)
            put_vehicle(kind,old.location,old.rotation_euler.z)
    for kind,x,z,direction in [
        ('motorcycle',955,-451.0,math.pi),('scooter',955,-448.7,math.pi),
        ('hatchback',957.0,-462.7,math.pi),('auto',961.7,-469.7,0),
        ('suv',961.7,-479.5,0),('auto',957.6,-488.0,math.pi),
        ('truck',961.9,-508.6,0),('motorcycle',956.6,-432.7,math.pi),
    ]:
        put_vehicle(kind,position(x,z,.087),direction)

    puddles=bpy.data.collections.new('Phase 3 monsoon puddles')
    district.children.link(puddles)
    wet_surface=bpy.data.materials.new('Shallow water over asphalt')
    wet_surface.use_nodes=True
    shader=wet_surface.node_tree.nodes.get('Principled BSDF')
    shader.inputs['Base Color'].default_value=(.066,.071,.076,1)
    shader.inputs['Roughness'].default_value=.15
    shader.inputs['Metallic'].default_value=.18
    shader.inputs['Coat Weight'].default_value=.72
    for key,mesh in geometry.items():
        if key.endswith('_wet'):
            add_mesh(key,mesh,wet_surface,puddles)
    rain_objects=bpy.data.collections['Staged Blender rain'].objects
    for obj in rain_objects:
        obj.location.y=49

    lights=[]
    for shop in manifest['shops']:
        if not shop['open']:
            continue
        data=bpy.data.lights.new(shop['name']+' warm practical','POINT')
        data.color=(1,.76,.5)
        data.shadow_soft_size=.31
        data.use_shadow=False
        light=bpy.data.objects.new(data.name,data)
        light.location=position(shop['x']+(.6 if shop['x']<960 else -.6),shop['z'],2.44)
        district.objects.link(light)
        lights.append(data)
    for item in manifest['market'][::3]:
        data=bpy.data.lights.new('Market counter practical','POINT')
        data.color=(1,.78,.52)
        data.shadow_soft_size=.36
        data.use_shadow=False
        light=bpy.data.objects.new(data.name,data)
        light.location=position(item['x'],item['z'],2.08)
        district.objects.link(light)
        lights.append(data)

    people=bpy.data.collections['Blender review crowd poses']
    # Blender-only figures keep the same source pose library used for Phase 2.
    if len(people.objects):
        samples=list(people.objects)
        player=samples[0].copy()
        player.name='Staged third person explorer'
        player.location=position(963.52,-546.92,.084)
        player.rotation_euler.z=math.radians(2)
        player.scale=(1.025,)*3
        people.objects.link(player)
        for i,(x,z,yaw) in enumerate([
            (951.98,-451,80),(952.60,-447.8,-8),(968,-449.4,-81),
            (967.75,-444.7,134),(951.94,-431.8,96),(951.70,-439.7,-77),
            (882.94,-410.62,0),(895.05,-410.42,20),(906.4,-399.63,180),
            (893.7,-407.3,32),(894.77,-407.9,91),(903.45,-403.6,-30),
            (881.52,-405.02,143),(916.1,-405.5,-12),(909.3,-405,72),
        ]):
            source=samples[i%len(samples)]
            person=source.copy()
            person.name='Phase 3 market visitor or vendor'
            person.location=position(x,z,.19 if x>950 else .054)
            person.rotation_euler.z=math.radians(yaw)
            person.scale=(1.01+i%4*.039,)*3
            people.objects.link(person)
    C=lambda name,*args: camera(district,name,*args)
    shots=[
        ('01_Entering_Bazaar_Avenue',bpy.data.objects['Showcase approach'],'day'),
        ('02_Commercial_Intersection',C('Crossing street level',955.3,-473.5,2.14,962,-436,3.4,32),'day'),
        ('03_Active_Storefronts',C('Counter facing street',955.3,-436.7,1.57,951,-443.2,1.82,35),'day'),
        ('04_Gulmohar_Entrance',C('Look into west market',942.6,-401.8,1.75,915,-402.7,2.15,36),'day'),
        ('05_Stocked_Market_Aisle',bpy.data.objects['Gulmohar Market'],'day'),
        ('06_Market_Vendor',C('Fruit counter at shoulder height',881.2,-407.6,1.51,882.95,-410.13,1.06,35),'day'),
        ('07_Auto_Rickshaw',C('Rickshaw front three quarter',965.45,-400.59,1.34,961.6,-404.7,.97,50),'day'),
        ('08_Motorcycle_and_Scooter',C('Two-wheeler lineup',958.1,-455.2,1.32,955,-449.7,.65,44),'day'),
        ('09_Residential_Street',C('Southern mixed use homes',955.25,-554,1.74,954,-529,3.73,34),'day'),
        ('10_Service_Alley',C('West service connection',936.0,-402.8,1.75,955,-402.6,2.26,28),'day'),
        ('11_Rooftop_Route',bpy.data.objects['Roof route'],'day'),
        ('12_Neighborhood_Aerial',bpy.data.objects['Bazaar Ward'],'day'),
        ('13_Nighttime_Bazaar',C('Market at night',894.1,-405.6,1.75,915.3,-403.3,2.09,32),'night'),
        ('14_Monsoon_Road',C('Monsoon at the junction',960.1,-475.9,1.56,963.5,-427,2.44,32),'monsoon'),
    ]
    mood(scene,atlas,lights,'day',False)
    scene.camera=shots[2][1]
    scene.eevee.taa_render_samples=48
    scene.render.resolution_x=1616
    scene.render.resolution_y=960
    scene.render.resolution_percentage=100
    bpy.context.preferences.filepaths.save_version=0
    bpy.ops.wm.save_as_mainfile(filepath=str(here/'BazaarAvenue_Phase3.blend'),compress=True)
    if '--scene-only' in args:
        return
    for name,view,mode in shots:
        if '--shots' in args and name[:2] not in args[args.index('--shots')+1].split(','):
            continue
        mood(scene,atlas,lights,mode,name.startswith('12_'))
        scene.camera=view
        scene.render.filepath=str(screen/(name+'.jpg'))
        bpy.ops.render.render(write_still=True)
