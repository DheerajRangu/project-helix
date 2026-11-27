"""Build HC_ARCH_001. Run from the Unity project root with Blender in background."""
import math
import sys
from pathlib import Path
import bpy
import bmesh
from mathutils import Vector

ROOT = Path.cwd()
V2 = '--v2' in sys.argv
ASSET = 'HC_ARCH_001_V2' if V2 else 'HC_ARCH_001'
OUT = ROOT / 'Assets/HelixCity/Art/Production' / ASSET
SHOTS = ROOT / 'Screenshots' / ASSET
OUT.mkdir(parents=True, exist_ok=True)
SHOTS.mkdir(parents=True, exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)

PALETTE = {
    'Limestone': ((.52,.43,.32), 0, .79),
    'Stone trim': ((.72,.61,.45), 0, .65),
    'Granite': ((.16,.13,.12), 0, .67),
    'Bronze': ((.37,.21,.084), .68, .33),
    'Dark steel': ((.054,.065,.073), .72, .38),
    'Glazing': ((.125,.222,.278), .38, .19),
    'Warm glazing': ((.265,.221,.153), .35, .23),
    'Roof membrane': ((.105,.111,.109), 0, .9),
}
materials = {}
for name, (color, metal, rough) in PALETTE.items():
    mat = bpy.data.materials.new(name)
    mat.diffuse_color = (*color,1)
    mat.use_nodes = True
    bsdf = mat.node_tree.nodes.get('Principled BSDF')
    bsdf.inputs['Base Color'].default_value = (*color,1)
    bsdf.inputs['Metallic'].default_value = metal
    bsdf.inputs['Roughness'].default_value = rough
    if name in {'Limestone','Stone trim','Granite','Roof membrane'}:
        nodes, links = mat.node_tree.nodes, mat.node_tree.links
        pos = nodes.new('ShaderNodeTexCoord')
        noise = nodes.new('ShaderNodeTexNoise')
        noise.inputs['Scale'].default_value = 11
        links.new(pos.outputs['Object'], noise.inputs['Vector'])
        ramp = nodes.new('ShaderNodeValToRGB')
        for el, ratio in zip(ramp.color_ramp.elements, (.70,1.14)):
            el.color = (*(c*ratio for c in color),1)
        links.new(noise.outputs['Fac'],ramp.inputs[0])
        links.new(ramp.outputs[0],bsdf.inputs['Base Color'])
        bump = nodes.new('ShaderNodeBump')
        bump.inputs['Strength'].default_value = .19
        bump.inputs['Distance'].default_value = .042
        links.new(noise.outputs['Fac'],bump.inputs['Height'])
        links.new(bump.outputs[0],bsdf.inputs['Normal'])
    if V2 and name in {'Limestone', 'Stone trim', 'Granite'}:
        nodes, links = mat.node_tree.nodes, mat.node_tree.links
        uv = nodes.new('ShaderNodeTexCoord')
        maps = ROOT / 'Assets/HelixCity/Art/ThirdParty/PolyHaven'
        def scan(filename, linear=False):
            texture = nodes.new('ShaderNodeTexImage')
            texture.image = bpy.data.images.load(str(maps / filename), check_existing=True)
            if linear:
                texture.image.colorspace_settings.name = 'Non-Color'
            texture.image.pack()
            links.new(uv.outputs['UV'], texture.inputs['Vector'])
            return texture
        color_map = scan('concrete_wall_008_diffuse.jpg')
        packed = scan('concrete_wall_008_arm.jpg', True)
        normal_map = scan('concrete_wall_008_nor_gl.jpg', True)
        channels = nodes.new('ShaderNodeSeparateColor')
        links.new(packed.outputs['Color'], channels.inputs[0])
        links.new(channels.outputs['Green'], bsdf.inputs['Roughness'])
        masonry = nodes.new('ShaderNodeTexBrick')
        masonry.inputs['Scale'].default_value = 2.0
        masonry.inputs['Brick Width'].default_value = 1.0
        masonry.inputs['Row Height'].default_value = .56
        masonry.inputs['Mortar Size'].default_value = .008
        masonry.inputs['Color1'].default_value = (.88,.82,.72,1)
        masonry.inputs['Color2'].default_value = (.71,.65,.54,1)
        masonry.inputs['Mortar'].default_value = (.28,.24,.20,1)
        links.new(uv.outputs['UV'], masonry.inputs['Vector'])
        tint = nodes.new('ShaderNodeMixRGB')
        tint.blend_type = 'MULTIPLY'
        tint.inputs[0].default_value = .65
        links.new(color_map.outputs['Color'], tint.inputs[1])
        links.new(masonry.outputs['Color'], tint.inputs[2])
        shade = nodes.new('ShaderNodeMixRGB')
        shade.blend_type = 'MULTIPLY'
        shade.inputs[0].default_value = .62 if name == 'Granite' else .32
        shade.inputs[2].default_value = (*color, 1)
        links.new(tint.outputs[0], shade.inputs[1])
        links.new(shade.outputs[0], bsdf.inputs['Base Color'])
        normal = nodes.new('ShaderNodeNormalMap')
        normal.inputs['Strength'].default_value = .48
        links.new(normal_map.outputs['Color'], normal.inputs['Color'])
        joint = nodes.new('ShaderNodeBump')
        joint.inputs['Distance'].default_value = .013
        joint.invert = True
        links.new(masonry.outputs['Fac'], joint.inputs['Height'])
        links.new(normal.outputs['Normal'], joint.inputs['Normal'])
        links.new(joint.outputs['Normal'], bsdf.inputs['Normal'])
    materials[name] = mat

groups = {}
def prism(group, material, outline, z, h):
    vertices, faces = groups.setdefault((group,material), ([],[]))
    start = len(vertices)
    n = len(outline)
    vertices.extend((x,y,height) for height in (z,z+h) for x,y in outline)
    faces.extend([tuple(start+i for i in reversed(range(n))),tuple(start+n+i for i in range(n))])
    for i in range(n):
        j = (i+1)%n
        faces.append((start+i,start+j,start+n+j,start+n+i))

def block(group, material, x,y,z,w,d,h,clip=0):
    a,b=w/2,d/2
    outline=[(-a+clip,-b),(a-clip,-b),(a,-b+clip),(a,b-clip),(a-clip,b),(-a+clip,b),(-a,b-clip),(-a,-b+clip)] if clip else [(-a,-b),(a,-b),(a,b),(-a,b)]
    prism(group,material,[(x+i,y+j) for i,j in outline],z,h)

def cylinder(group,mat,x,y,z,r,h,n=12):
    prism(group,mat,[(x+r*math.cos(i*math.tau/n),y+r*math.sin(i*math.tau/n)) for i in range(n)],z,h)

# Five explicitly proportioned tiers. The first three storeys are in the podium.
TIERS=[(0,12,42,32,13,9),(12,68,35,26,11,8),(68,86,28,21,9,7),
       (86,99,21,16,7,5),(99,109,15,12,5,4)]

def tower(lod):
    for index,(base,top,w,d,across,side) in enumerate(TIERS):
        g=f'{index+1:02} architectural tier'
        block(g,'Limestone',0,0,base,w-.70,d-.70,top-base,.8)
        block(g,'Stone trim',0,0,top-.4,w+.34,d+.34,.45,.8)
        if index:
            block(g,'Stone trim',0,0,base,w+.12,d+.12,.29,.8)
        if V2 and index in (0,1,2):
            z=top-.75
            for scale, height in [(1.012,.23),(1.022,.14),(1.006,.10)]:
                block(g,'Stone trim',0,0,z,w*scale,d*scale,height,.84)
                z+=height
        if lod==3:
            continue
        floors=[(0,4.55),(5.05,2.9),(8.2,3.2)] if not index else [(y+.68,2.42) for y in range(base,top-2,4)]
        for face in range(4):
            count,span,depth=(across,w,d) if face%2==0 else (side,d,w)
            width=(span-2.6)/count
            def strip(material,u,z,ww,h,reach=.23,offset=0):
                a=face*math.pi/2
                x,y=u,-depth/2+offset
                px,py=x*math.cos(a)-y*math.sin(a),x*math.sin(a)+y*math.cos(a)
                block(g,material,px,py,z,ww if face%2==0 else reach,reach if face%2==0 else ww,h)
                if V2:
                    # The rear of each façade strip is buried in the shell.
                    faces = groups[g,material][1]
                    del faces[-4 + (face+2)%4]
                    if lod in (1,2) and material in {'Glazing','Warm glazing'}:
                        face_mesh=faces[-5:]
                        outward = face+2
                        faces[-5:]=[face_mesh[outward - int(face > (face+2)%4)]]
            for bay in range(count):
                u=(bay-(count-1)/2)*width
                strip('Stone trim',u-width/2,base,.35 if index else .45,top-base-.4,.31)
                if V2 and lod <= 1 and bay % 3 == 0:
                    strip('Limestone',u-width/2,base,.53 if index else .69,top-base-.65,.51,-.18)
                    strip('Stone trim',u-width/2,top-1.15,.71,.51,.55,-.21)
                for floor,(z,h) in enumerate(floors):
                    if V2 and ((lod==2 and (floor%3 or bay%3)) or (lod==1 and (bay+floor)%2)):
                        continue
                    if V2 and index==0 and floor==0:
                        if (face==0 and abs(u)<4.6) or (face==2 and abs(u)<3.0):
                            continue
                        strip('Granite',u,.02,width*.87,.46,.25,-.05)
                        z,h=.51,4.03

                    if lod==2 and floor%2:
                        continue
                    entrance=index==0 and floor==0 and ((face==0 and abs(u)<width*1.44) or (face==2 and abs(u)<width*.52))
                    mechanical=index>0 and (index,floor) in {(1,13),(2,0),(3,2)}
                    mat='Dark steel' if mechanical else ('Warm glazing' if (bay*7+floor*3+face)%17==0 else 'Glazing')
                    strip('Bronze' if entrance else 'Dark steel',u,z,width*.83,h,.15,.075)
                    pane_width=width*(.62 if V2 and index>=2 else .72)
                    strip(mat,u,z+.12,pane_width,h-.24,.10,.005)
                    if V2 and lod==0:
                        if index==0 or (floor%4==0 and bay%2==0):
                            strip('Bronze',u,z+h*.66,pane_width,.066,.10,-.08)
                        if (floor+bay+face)%6==0:
                            strip('Stone trim',u,z+h+.24,width*.51,.135,.20,-.07)
                        if index==1 and floor in (4,9,13):
                            strip('Granite',u,z-.59,width*.78,.32,.24,-.07)

                    if lod>0:
                        continue
                    strip('Bronze' if entrance else 'Dark steel',u,z+.12,.078,h-.24,.17,-.095)
                    strip('Stone trim',u,z-.08,width*.86,.115,.35,-.02)
                    if mechanical:
                        for slat in range(5):
                            strip('Bronze',u,z+.32+slat*.39,width*.69,.045,.1,-.14)
                    if index==0 and floor==0:
                        strip('Bronze',u,z+h-.8,width*.74,.085,.24,-.065)
            for u in (-span/2+1.04,span/2-1.04):
                strip('Stone trim',u,base,.69,top-base-.4,.51,-.09)
    g='06 lobby and street furniture'
    block(g,'Granite',0,0,0,42.15,32.15,.26,1.15)
    block(g,'Granite',0,-16.62,0,11,2.2,.19,.28)
    block(g,'Stone trim',0,-16.4,.19,10.5,1.4,.16,.25)
    block(g,'Bronze',0,-16.76,4.67,10.8,2.5,.38,.36)
    block(g,'Dark steel',0,-16.76,4.63,10.2,2.4,.1,.3)
    for x in (-4.9,4.9):
        block(g,'Stone trim',x,-16.5,.17,.64,.68,4.5,.13)
        block(g,'Bronze',x,-16.5,4.33,.82,.82,.34,.13)
    block(g,'Dark steel',0,16.22,3.5,4.2,1.26,.23,.15)
    if lod <= 1:
        # Stepped entrance portal and bronze sunburst are exclusive to the avenue elevation.
        for x in (-5.5, 5.5):
            for shift in (-.23, 0, .23):
                block(g,'Stone trim',x+shift,-16.32,.32,.15,.68,6.24-abs(shift)*2,.04)
        for z,w in [(5.07,10.3),(5.29,9.8),(5.51,9.2),(5.73,8.5)]:
            block(g,'Stone trim',0,-16.34,z,w,.67,.17,.12)
        for i in range(-9,10):
            x=i*.23
            height=1.28*(1-abs(i)/12)
            block(g,'Bronze',x,-16.69,5.98,.087,.16,height,.025)
        block(g,'Granite',0,-16.48,5.91,4.85,.25,1.52,.14)
        block(g,'Bronze',0,-16.75,5.91,4.82,.13,.09)
    if V2 and lod<=1:
        block(g,'Granite',0,-16.54,7.34,5.2,.26,.47,.08)
        block(g,'Granite',0,-16.07,.24,8.4,.28,4.42,.10)
        for x in (-2.7,0,2.7):
            block(g,'Bronze',x,-16.37,.28,2.22,.31,3.24,.06)
            for door in (-.54,.54):
                block(g,'Glazing',x+door,-16.54,.43,.97,.07,2.91,.04)
                block(g,'Bronze',x+door*.25,-16.61,1.38,.17,.14,.07)
            block(g,'Warm glazing',x,-16.57,3.64,2.19,.07,.57,.04)
        block(g,'Granite',0,16.06,.18,6.4,.32,3.66,.12)
        for x in (-2.9,2.9):
            block(g,'Bronze',x,16.28,.25,.20,.24,3.30)
        for z in (i*.28+.52 for i in range(11)):
            block(g,'Dark steel',0,16.25,z,5.4,.09,.067)
        for x in (-6.5,8.8):
            cylinder(g,'Dark steel',x,16.32,0,.085,11)
            block(g,'Bronze',x+.83,16.22,.38,1.06,.45,1.67,.07)
        for side in (-1,1):
            block(g,'Bronze',side*21.18,7.2,.23,.34,2.2,2.84,.08)
            block(g,'Dark steel',side*21.36,7.2,.42,.12,1.91,2.53,.05)
    g='07 crown and roof equipment' 
    for z,w,d,h in [(109,12.6,10,1.8),(110.8,10,8.2,1.45),(112.25,7.2,6,1.23),(113.48,4.6,4.4,1.05)]:
        block(g,'Stone trim',0,0,z,w,d,h,.55)
    if lod <= 2:
        for face in range(4):
            angle=face*math.pi/2
            depth=5.0 if face%2==0 else 6.3
            for i in range(-4,5):
                x,y=i*.59,-depth-.12
                block(g,'Bronze',x*math.cos(angle)-y*math.sin(angle),
                      x*math.sin(angle)+y*math.cos(angle),109.48,
                      .18 if face%2==0 else .30,.30 if face%2==0 else .18,
                      3.35-abs(i)*.43,.04)
    cylinder(g,'Bronze',0,0,114.53,.38,4.25)
    cylinder(g,'Dark steel',0,0,118.78,.14,5)
    if lod<=1:
        for x in (-10,10):
            block(g,'Roof membrane',x,2.5,86,.0+3.1,3.2,.16)
            cylinder(g,'Dark steel',x,2.5,86.16,1.52,1.1)
            cylinder(g,'Bronze',x,2.5,87.26,1.38,2.13,20)
            cylinder(g,'Dark steel',x,2.5,89.39,1.45,.23,20)
        block(g,'Granite',-12.8,0,68,3.8,5.4,3.2,.18)
        for x in (-13,13):
            block(g,'Dark steel',x,7,68,2,3.1,1.05,.14)
            for i in range(8):
                block(g,'Bronze',x,5.72+i*.29,69.05,1.8,.065,.08)
        for z,w,d in [(68,35,26),(86,28,21),(99,21,16),(109,15,12)]:
            for side in (-1,1):
                block(g,'Stone trim',0,side*(d/2-.29),z,w-.82,.25,.73)
                block(g,'Stone trim',side*(w/2-.29),0,z,.25,d-.82,.73)

    if V2 and lod<=1:
        for x in (-10,10):
            for y in (1.45,3.55):
                for offset in (-1,1):
                    block(g,'Dark steel',x+offset,y,86,.18,.19,1.36,.038)
            block(g,'Bronze',x,2.5,89.54,1.5,.18,.27,.051)
        block(g,'Dark steel',-14.80,0,68.15,.16,1.19,2.38,.05)
        for x in (-12.8,12.8):
            block(g,'Roof membrane',x,5.8,68.03,.93,5.05,.07)
            block(g,'Dark steel',x,8.5,68.49,1.05,2.52,.62,.14)
            cylinder(g,'Bronze',x,6.4,68.19,.13,1.22)
        for x in (-1.18,1.18):
            block(g,'Dark steel',x,0,114.50,.24,1.79,1.64,.08)
        cylinder(g,'Warm glazing',0,0,123.51,.22,.27)

def objects(collection):
    result=[]
    for (name,material),(verts,faces) in groups.items():
        mesh=bpy.data.meshes.new(name+' '+material)
        mesh.from_pydata(verts,[],faces)
        mesh.update()
        uv=mesh.uv_layers.new(name='World metres')
        for polygon in mesh.polygons:
            axis=max(range(3),key=lambda i:abs(polygon.normal[i]))
            u,v=[i for i in range(3) if i!=axis]
            for loop in polygon.loop_indices:
                co=mesh.vertices[mesh.loops[loop].vertex_index].co
                uv.data[loop].uv=(co[u]/2,co[v]/2)
        obj=bpy.data.objects.new(name+' '+material,mesh)
        collection.objects.link(obj)
        obj.data.materials.append(materials[material])
        result.append(obj)
    groups.clear()
    return result

def export(name,objs):
    bpy.ops.object.select_all(action='DESELECT')
    for obj in objs:
        obj.select_set(True)
    bpy.context.view_layer.objects.active=objs[0]
    bpy.ops.export_scene.fbx(filepath=str(OUT/f'{ASSET}_{name}.fbx'),use_selection=True,
                            axis_forward='-Z',axis_up='Y',add_leaf_bones=False)
    print(name, sum(len(p.vertices)-2 for o in objs for p in o.data.polygons), 'triangles',flush=True)

scene=bpy.context.scene
scene.unit_settings.system='METRIC'
if "--preview-only" in sys.argv:
    bpy.ops.wm.open_mainfile(filepath=str(OUT / f"{ASSET}.blend"))
    scene = bpy.context.scene
else:
    for lod in range(5):
        name=f'LOD{lod}' if lod<4 else 'Collision'
        collection=bpy.data.collections.new(name)
        scene.collection.children.link(collection)
        if lod<4:
            tower(lod)
        else:
            for i,(base,top,w,d,_,__) in enumerate(TIERS):
                block(f'Hull {i+1}','Granite',0,0,base,w,d,top-base,.9)
            if V2:
                block('Entrance landing','Granite',0,-16.51,0,10.2,1.8,.19,.12)
                block('Terrace access housing','Granite',-12.8,0,68,3.8,5.4,3.2,.18)
                for z,w,d in [(68,35,26),(86,28,21),(99,21,16),(109,15,12)]:
                    for sign in (-1,1):
                        block('Terrace parapets','Granite',0,sign*(d/2-.29),z,w-.82,.25,.73)
                        block('Terrace parapets','Granite',sign*(w/2-.29),0,z,.25,d-.82,.73)
        meshes=objects(collection)
        if V2 and lod<=1:
            lettering=bpy.data.curves.new('Metropolitan Exchange lettering','FONT')
            lettering.body='METROPOLITAN EXCHANGE'
            lettering.align_x='CENTER'
            lettering.size=.32
            lettering.extrude=.008
            lettering.materials.append(materials['Bronze'])
            sign=bpy.data.objects.new('Metropolitan Exchange',lettering)
            collection.objects.link(sign)
            sign.location=(0,-16.69,7.44)
            sign.rotation_euler.x=math.pi/2
            bpy.ops.object.select_all(action='DESELECT')
            sign.select_set(True)
            bpy.context.view_layer.objects.active=sign
            bpy.ops.object.convert(target='MESH')
            lettering_mesh=bmesh.new()
            lettering_mesh.from_mesh(sign.data)
            bmesh.ops.dissolve_degenerate(lettering_mesh,dist=.00002,edges=list(lettering_mesh.edges))
            tiny_faces=[face for face in lettering_mesh.faces if face.calc_area()<1e-8]
            bmesh.ops.delete(lettering_mesh,geom=tiny_faces,context='FACES_ONLY')
            lettering_mesh.to_mesh(sign.data)
            lettering_mesh.free()
            uv=sign.data.uv_layers.new(name='Lettering')
            for loop in sign.data.loops:
                vertex=sign.data.vertices[loop.vertex_index].co
                uv.data[loop.index].uv=(vertex.x/2,vertex.y/2)
            meshes.append(sign)
        export(name,meshes)
        collection.hide_render=lod!=0
        collection.hide_viewport=lod!=0

    bpy.context.preferences.filepaths.save_version = 0
    bpy.ops.wm.save_as_mainfile(filepath=str(OUT/f'{ASSET}.blend'))
scene.render.engine='BLENDER_EEVEE_NEXT' if bpy.app.version < (5,0,0) else 'BLENDER_EEVEE'
scene.render.resolution_x=1060
scene.render.resolution_y=900
scene.world = bpy.data.worlds.new("Neutral studio")
scene.world.color=(.25,.25,.25)
if V2:
    scene.world.use_nodes=True
    world=scene.world.node_tree
    environment=world.nodes.new('ShaderNodeTexEnvironment')
    environment.image=bpy.data.images.load(str(ROOT/'Assets/HelixCity/Art/ThirdParty/PolyHaven/kloofendal_48d_partly_cloudy_1k.hdr'))
    world.links.new(environment.outputs['Color'],world.nodes.get('Background').inputs['Color'])
    world.nodes.get('Background').inputs['Strength'].default_value=.58
bpy.ops.mesh.primitive_plane_add(size=560, location=(0,0,-.04))
floor=bpy.context.object
floor.name='Preview ground'
floor_mat=bpy.data.materials.new('Studio paving')
floor_mat.diffuse_color=(.25,.25,.25,1)
floor.data.materials.append(floor_mat)
if V2:
    # A neutral 1.78 m scale figure belongs to the review scene only.
    figure=bpy.data.materials.new('Scale reference charcoal')
    figure.diffuse_color=(.12,.14,.17,1)
    for x,y,z,sx,sy,sz in [
        (4,-19,1.65,.10,.09,.13),(4,-19,1.18,.22,.12,.34),
        (3.75,-19,1.12,.065,.065,.29),(4.25,-19,1.12,.065,.065,.29),
        (3.9,-19,.44,.083,.09,.43),(4.1,-19,.44,.083,.09,.43)]:
        bpy.ops.mesh.primitive_uv_sphere_add(segments=12,ring_count=8,location=(x,y,z))
        bpy.context.object.scale=(sx,sy,sz)
        bpy.context.object.data.materials.append(figure)
scene.view_settings.view_transform='AgX'
bpy.ops.object.light_add(type='SUN',location=(0,0,80))
sun=bpy.context.object
sun.rotation_euler=(.48,-.58,-.38)
sun.data.energy=3.1
sun.data.angle=.18
bpy.ops.object.camera_add()
camera=bpy.context.object
scene.camera=camera
views=[
 ('Front',(0,-190,62),(0,0,62),132),
 ('Rear',(0,190,62),(0,0,62),132),
 ('Side',(190,0,62),(0,0,62),132),
 ('Rooftop',(73,-94,158),(0,0,95),93),
 ('Street',(34,-51,2.1),(0,0,22),0),
 ('Wireframe',(109,-150,94),(0,0,61),142),
]
if V2:
    views=[
        ('Front',(0,-210,62),(0,0,62),136),('Rear',(0,210,62),(0,0,62),136),
        ('Left',(-210,0,62),(0,0,62),136),('Right',(210,0,62),(0,0,62),136),
        ('Aerial',(127,-167,156),(0,0,62),153),
        ('Street',(25,-45,2.2),(0,-4,23),0),('Entrance',(10,-31,2.2),(0,-16,4),0),
        ('Window',(14,-25,32),(8,-12.5,31),0),('Rooftop',(51,-61,115),(0,0,82),66),
        ('Crown',(30,-37,133),(0,0,112),37),
        ('Night',(48,-74,5),(0,0,27),0),
        ('Wireframe',(109,-150,94),(0,0,61),145),
    ]
for name,position,target,magnitude in views:
    if V2:
        elevation=name in {'Front','Rear','Left','Right'}
        scene.render.resolution_x=1080 if elevation else 1920
        scene.render.resolution_y=1680 if elevation else 1080
        strength=scene.world.node_tree.nodes.get('Background').inputs['Strength']
        sun.data.energy=.18 if name=='Night' else 2.35
        strength.default_value=.035 if name=='Night' else .58
        warm=bpy.data.materials['Warm glazing'].node_tree.nodes.get('Principled BSDF')
        warm.inputs['Emission Color'].default_value=(1,.58,.24,1)
        warm.inputs['Emission Strength'].default_value=1.15 if name=='Night' else 0

    camera.location=position
    camera.rotation_euler=(Vector(target)-camera.location).to_track_quat('-Z','Y').to_euler()
    camera.data.type='ORTHO' if magnitude else 'PERSP'
    camera.data.ortho_scale=magnitude or 100
    camera.data.lens=25
    if name=='Wireframe':
        for obj in bpy.data.collections['LOD0'].objects:
            mod=obj.modifiers.new('Wireframe preview','WIREFRAME')
            mod.thickness=.035
    scene.render.filepath=str(SHOTS/f'{ASSET}_{name}.png')
    bpy.ops.render.render(write_still=True)

if V2:
    for obj in bpy.data.collections['LOD0'].objects:
        obj.modifiers.remove(obj.modifiers.get('Wireframe preview'))
    camera.location=(105,-172,95)
    camera.rotation_euler=(Vector((0,0,62))-camera.location).to_track_quat('-Z','Y').to_euler()
    camera.data.type='ORTHO'
    camera.data.ortho_scale=138
    scene.render.resolution_x=620
    scene.render.resolution_y=1080
    for lod in range(4):
        for index in range(4):
            bpy.data.collections[f'LOD{index}'].hide_render=index!=lod
        scene.render.filepath=str(SHOTS/f'_LOD{lod}.png')
        bpy.ops.render.render(write_still=True)

    for index in range(4):
        bpy.data.collections[f'LOD{index}'].hide_render=True
    v1=ROOT/'Assets/HelixCity/Art/Production/HC_ARCH_001/HC_ARCH_001.blend'
    with bpy.data.libraries.load(str(v1), link=True) as (source, target):
        target.collections=['LOD0']
    scene.collection.children.link(target.collections[0])
    scene.render.filepath=str(SHOTS/'_V1.png')
    bpy.ops.render.render(write_still=True)
