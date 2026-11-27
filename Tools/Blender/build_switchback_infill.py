"""Build the original Switchback Avenue infill and a Blender street review."""
import json
import math
from pathlib import Path

import bpy
from mathutils import Vector

ROOT = Path(__file__).resolve().parents[2]
ART = ROOT / 'Assets/HelixCity/Art/Production'
SCAN = ART.parent / 'ThirdParty/PolyHaven'
OUT = ART / 'SwitchbackInfill'
SHOTS = ROOT / 'Screenshots/SwitchbackInfill'
SHOTS.mkdir(parents=True, exist_ok=True)
# Keep the atlas coordinates available in Blender without requiring Pillow in its Python.
BRICK_RED, BRICK_OCHRE, BRICK_SOOT, STONE, CONCRETE, PITCH, IRON, BROWN, GREEN, AWNING = range(10)
LIGHT, DARK, BLINDS, SHOP, AMBER, SHUTTER, HARDWARE, LAUNDRY, GROCER, SERVICE, RUST, WOOD, POSTER, DOCK = range(10,24)
bpy.ops.wm.read_factory_settings(use_empty=True)
scene = bpy.context.scene
scene.unit_settings.system = 'METRIC'
scene.render.engine = 'BLENDER_EEVEE_NEXT'
scene.eevee.taa_render_samples = 48

def atlas_material():
    mat = bpy.data.materials.new('Switchback Atlas')
    mat.use_nodes = True
    nodes, links = mat.node_tree.nodes, mat.node_tree.links
    surface = nodes.get('Principled BSDF')
    textures = {}
    for tag in ('BaseColor','Normal','Mask'):
        tex = nodes.new('ShaderNodeTexImage')
        tex.image = bpy.data.images.load(str(OUT/f'Switchback_{tag}.png'))
        tex.image.colorspace_settings.name = 'sRGB' if tag == 'BaseColor' else 'Non-Color'
        tex.image.pack()
        textures[tag] = tex
    links.new(textures['BaseColor'].outputs['Color'],surface.inputs['Base Color'])
    normal = nodes.new('ShaderNodeNormalMap')
    normal.inputs['Strength'].default_value = .55
    links.new(textures['Normal'].outputs['Color'],normal.inputs['Color'])
    links.new(normal.outputs['Normal'],surface.inputs['Normal'])
    channels = nodes.new('ShaderNodeSeparateColor')
    links.new(textures['Mask'].outputs['Color'],channels.inputs[0])
    links.new(channels.outputs['Red'],surface.inputs['Metallic'])
    roughness = nodes.new('ShaderNodeMath')
    roughness.operation = 'SUBTRACT'
    roughness.inputs[0].default_value = 1
    links.new(textures['Mask'].outputs['Alpha'],roughness.inputs[1])
    links.new(roughness.outputs[0],surface.inputs['Roughness'])
    return mat

atlas = atlas_material()
folder = bpy.data.collections.new('Switchback infill FBX')
scene.collection.children.link(folder)

class Mesh:
    """Combine building pieces into a single opaque material batch."""
    def __init__(self):
        self.verts, self.faces, self.uvs = [], [], []
        self.angle = 0

    def face(self, points, tile, coords=((0,0),(1,0),(1,1),(0,1))):
        offset = len(self.verts)
        sine,cosine = math.sin(self.angle),math.cos(self.angle)
        self.verts.extend((cosine*x-sine*y,sine*x+cosine*y,z) for x,y,z in points)
        self.faces.append(tuple(range(offset,len(self.verts))))
        self.uvs.append([((tile%8+.023+.954*u)/8,(tile//8+.023+.954*v)/4) for u,v in coords])

    def prism(self, x, y, z, width, depth, height, tile, tiles=None):
        lo,hi = x-width/2,x+width/2
        front,back = y-depth/2,y+depth/2
        n0,n1,n2,n3 = (lo,front,z),(hi,front,z),(hi,back,z),(lo,back,z)
        u0,u1,u2,u3 = [(a,b,z+height) for a,b,_ in (n0,n1,n2,n3)]
        surfaces = [(n0,n1,u1,u0),(n1,n2,u2,u1),(n2,n3,u3,u2),(n3,n0,u0,u3),(u0,u1,u2,u3),(n3,n2,n1,n0)]
        for face,color in zip(surfaces,tiles or (tile,)*6):
            self.face(face,color)

    def panel(self, x, y, z, width, height, tile):
        start,end = x-width/2,x+width/2
        self.face(((start,y,z),(end,y,z),(end,y,z+height),(start,y,z+height)),tile)

    def cylinder(self, x, y, z, radius, height, tile, count=12):
        points = [(x+radius*math.cos(i*math.tau/count),y+radius*math.sin(i*math.tau/count)) for i in range(count)]
        for i,(a,b) in enumerate(points):
            c,d = points[(i+1)%count]
            self.face(((a,b,z),(c,d,z),(c,d,z+height),(a,b,z+height)),tile)
            self.face(((x,y,z+height),(a,b,z+height),(c,d,z+height)),tile,((.5,.5),(.13,.13),(.87,.87)))
            self.face(((x,y,z),(c,d,z),(a,b,z)),tile,((.5,.5),(.87,.87),(.13,.13)))

    def object(self, name, collection, material, parent=None):
        mesh = bpy.data.meshes.new(name)
        mesh.from_pydata(self.verts,[],self.faces)
        mesh.update()
        if material:
            mesh.materials.append(material)
        uv = mesh.uv_layers.new(name='UVMap')
        for face,coords in zip(mesh.polygons,self.uvs):
            for index,coord in zip(face.loop_indices,coords):
                uv.data[index].uv=coord
        obj = bpy.data.objects.new(name,mesh)
        collection.objects.link(obj)
        obj.parent = parent
        return obj

# width, depth, floors, residential floor height, masonry, trim, shop sign
styles = {
    'Northline': (9.55,17.5,5,3.16,BRICK_RED,STONE,HARDWARE),
    'Mercer': (9.80,17.4,4,3.23,BRICK_OCHRE,STONE,LAUNDRY),
    'Alder': (9.32,16.1,3,3.35,BRICK_SOOT,CONCRETE,GROCER),
    'ServiceWorks': (9.84,18.1,2,3.64,BRICK_RED,CONCRETE,SERVICE),
}
# Coordinates are Unity X/Z. The artwork uses Blender X/-Y and +Z up.
placements = (
    ('Northline',120,-83.8,0),('Mercer',84,-120,-90),('Alder',120,-156.2,180),('ServiceWorks',156,-120,90),
    ('Alder',-120,-36.2,180),('Northline',-84,0,90),('Mercer',-120,36.2,0),('ServiceWorks',-156,0,-90),
)
GROUND = 4.15

def recessed_window(mesh, x, y, z, width, height, trim, glass, frame, near, industrial=False):
    if not near:
        mesh.panel(x,y-.08,z,width,height,glass)
        return
    mesh.panel(x,y-.033,z,width,height,glass)
    jamb=.108 if industrial else .135
    for direction in (-1,1):
        mesh.prism(x+direction*(width+jamb)/2,y-.03,z-.07,jamb,.24,height+.25,trim)
    mesh.prism(x,y-.074,z-.105,width+.36,.40,.13,trim)
    mesh.prism(x,y-.031,z+height,width+.30,.255,.17,trim)
    mesh.prism(x,y-.077,z,.048,.094,height,frame)
    mesh.prism(x,y-.077,z+height*.63,width,.094,.062,frame)
    if industrial:
        for step in (-1,1):
            mesh.prism(x+step*width*.25,y-.075,z,.045,.085,height,frame)

def band(mesh, y, z, start, end, tile, near, depth=.1, height=.34):
    if end-start < .001:
        return
    count=max(1,math.ceil((end-start)/2.85)) if near else 1
    w=(end-start)/count
    for index in range(count):
        mesh.panel(start+(index+.5)*w,y-depth,z,w,height,tile)

def elevation(mesh, style, width, depth, angle, face_index, near):
    _,_,floors,storey,brick,trim,sign=styles[style]
    mesh.angle=angle
    y=-depth/2
    x0,x1=-width/2,width/2
    main=face_index==0
    industrial=style=='ServiceWorks'
    frame=BROWN if style in ('Northline','Alder') else GREEN
    count=max(3,round(width/(2.68 if industrial else 2.62)))
    bay=width/count
    band(mesh,y,0,x0,x1,CONCRETE,near,height=.45)
    if not main:
        band(mesh,y,.45,x0,x1,brick,near,height=3.70)
        positions=[x0+(i+.5)*bay for i in range(count) if (i+face_index)%3!=1]
        for i,x in enumerate(positions):
            if face_index==2 and i==0:
                mesh.panel(x,y-.117,.44,1.35,2.48,SHUTTER)
                if near:
                    mesh.prism(x,y-.116,.29,1.62,.24,.18,trim)
                    mesh.panel(x,y-.132,3.16,1.05,.52,DOCK)
            else:
                recessed_window(mesh,x,y-.10,.98,min(1.63,bay-.62),1.59,trim,DARK if i%2 else BLINDS,IRON,near)
        if near:
            mesh.prism(x1-.35,y-.18,.51,.088,.103,GROUND+floors*storey-.65,IRON)
    elif industrial:
        band(mesh,y,.45,x0,x1,brick,near,height=3.70)
        mesh.panel(-1.85,y-.18,.42,4.84,2.87,SHUTTER)
        recessed_window(mesh,2.72,y-.11,.54,1.32,2.41,trim,BLINDS,IRON,near)
        if near:
            mesh.prism(-1.85,y-.25,3.36,5.65,.68,.23,IRON)
            mesh.prism(-4.34,y-.61,.22,.12,.14,.92,RUST)
            mesh.prism(.65,y-.61,.22,.12,.14,.92,RUST)
    else:
        landing= .42 if style=='Northline' else .25
        band(mesh,y,.45,x0,x1,brick,near,height=3.70)
        inset=.15
        for i,x in enumerate((x0+1.60, .10, x1-1.57)):
            ww=1.28 if i==1 else 2.27
            z = landing+.14 if i==1 else 1.0
            recessed_window(mesh,x,y-inset,z,ww,3.06-z,trim,AMBER if i==2 else SHOP,frame,near)
            if near:
                mesh.prism(x,y-.255,.53,ww+.28,.42,z-.51 if z>.62 else .14,frame)
        if near:
            for i in range(3 if style=='Northline' else 2):
                mesh.prism(.10,y-.73+i*.12,0,1.71,.83-i*.19,(i+1)*.142,STONE)
            mesh.prism(.10,y-.615,2.97,6.86,.77,.16,AWNING if style!='Mercer' else GREEN)
            for x in (-3.13,3.37):
                mesh.prism(x,y-.22,3.16,.06,.52,.059,IRON)
            mesh.panel(x1-.37,y-.126,1.26,.36,.59,POSTER)
    if main:
        mesh.prism(0,y-.12,3.42,min(width-1.48,7.28),.28,.64,frame if not industrial else IRON)
        mesh.panel(0,y-.266,3.45,min(width-1.66,7.1),.56,sign)
    if near:
        mesh.prism(0,y-.016,4.07,width+.12,.28,.17,trim)
        mesh.prism(0,y-.04,4.25,width+.19,.33,.085,trim)
    for floor in range(floors):
        base=GROUND+storey*floor
        glass_height=2.02 if industrial else 1.77+(.14 if floor==0 else 0)
        lower=.62 if industrial else .57
        if near:
            band(mesh,y,base,x0,x1,brick,True,height=lower)
            band(mesh,y,base+lower+glass_height,x0,x1,brick,True,height=storey-lower-glass_height)
        else:
            band(mesh,y,base,x0,x1,brick,False,depth=.05,height=storey)
        for i in range(count):
            x=x0+(i+.5)*bay
            ww=min(2.15,bay-.65) if industrial else min(1.56,bay-.69)
            if near:
                start=x-bay/2
                band(mesh,y,base+lower,start,x-ww/2,brick,True,height=glass_height)
                band(mesh,y,base+lower,x+ww/2,start+bay,brick,True,height=glass_height)
            glass=(LIGHT,BLINDS,DARK,BLINDS,LIGHT,DARK,DARK,AMBER)[(i*3+floor*5+face_index*2+sign)%8]
            recessed_window(mesh,x,y-.095 if near else y-.01,base+lower,ww,glass_height,trim,glass,frame,near,industrial)
            if near and (i+floor*2+sign)%6==1 and not industrial:
                mesh.prism(x+.34,y-.36,base+.40,.44,.44,.32,CONCRETE)
                mesh.panel(x+.34,y-.587,base+.43,.36,.25,SHUTTER)
        if near and (floor%2==0 or floor==floors-1):
            mesh.prism(0,y-.01,base+storey-.16,width+.07,.17,.079,trim)
    level=GROUND+storey*floors
    band(mesh,y,level,x0,x1,brick,near,height=.66)
    mesh.prism(0,y-.038,level+.61,width+.19,.26,.18,STONE)
    if near and (main or industrial):
        mesh.prism(0,y-.005,level+.34,width,.18,.10,trim)

def rooftop(mesh, style, width, depth, level, trim, near):
    mesh.angle=0
    mesh.prism(0,0,level-.01,width-.07,depth-.07,.12,PITCH)
    mesh.prism(-width*.25,depth*.27,level+.08,2.31,3.05,2.08,CONCRETE)
    mesh.prism(-width*.25,depth*.27,level+2.13,2.48,3.24,.18,PITCH)
    if style!='ServiceWorks':
        for x,y in ((0,1.25),(width*.32,-depth*.26)):
            mesh.prism(x,y,level+.10,.82,.75,.28,IRON)
            mesh.prism(x,y,level+.38,.68,.67,.47,CONCRETE)
    else:
        for i in range(3):
            mesh.cylinder(width*.26,depth*.32-i*.83,level+.07,.22,2.12+i*.22,IRON if i==1 else RUST)
    if not near:
        return
    mesh.panel(-width*.25,depth*.27-1.527,level+.21,1.02,1.77,SHUTTER)
    mesh.prism(width*.25,-1,level+.1,1.23,1.58,.85,IRON)
    mesh.panel(width*.25,-1.80,level+.29,.92,.46,SHUTTER)
    if style in ('Northline','Mercer'):
        for x in (-.79,.79):
            for y in (2.18,3.72):
                mesh.prism(x,y,level+.13,.094,.10,1.74,IRON)
        mesh.cylinder(0,2.95,level+1.61,.94,1.57,WOOD,16)
        mesh.cylinder(0,2.95,level+2.13,.95,.09,IRON,16)
        mesh.cylinder(0,2.95,level+2.79,.95,.085,IRON,16)
        mesh.cylinder(0,2.95,level+3.19,.99,.13,PITCH,16)

def service_details(mesh, width, depth, levels, style):
    mesh.angle=math.pi
    y=-depth/2-.62
    for row in range(min(levels,3)):
        z=GROUND+row*styles[style][3]+.32
        mesh.prism(.78,y,z,2.36,.93,.103,IRON)
        for x in (-.35,.08,.51,.95,1.38,1.88):
            mesh.prism(x,y-.48,z,.034,.043,.96,IRON)
        mesh.prism(.78,y-.48,z+.92,2.35,.05,.057,IRON)
        for i in range(7):
            mesh.prism(1.96-i*.24,y+.13,z-.20-i*.29,.34,.66,.063,IRON)
    mesh.angle=0
    for x in (-width/2+.47,width/2-.48):
        mesh.prism(x,-depth/2-.22,.61,.073,.089,4.6,IRON)
    mesh.prism(-width/2+.63,-depth/2-.31,.15,.49,.49,.82,IRON)
    mesh.prism(-width/2+.63,-depth/2-.31,.95,.56,.56,.08,IRON)
    mesh.prism(width/2-.68,depth/2+.34,.09,1.18,.80,.78,GREEN)
    mesh.prism(width/2-.68,depth/2+.34,.88,1.24,.82,.115,IRON)

def building(style, near):
    width,depth,floors,storey,brick,trim,_=styles[style]
    mesh=Mesh()
    height=GROUND+storey*floors
    # Solid inner shell closes all elevations. Recesses are formed by separate facing panels.
    mesh.prism(0,0,0,width-.31,depth-.31,height,brick)
    for index in range(4):
        side=index%2
        elevation(mesh,style,depth if side else width,width if side else depth,index*math.pi/2,index,near)
    rooftop(mesh,style,width,depth,height,trim,near)
    if near:
        service_details(mesh,width,depth,floors,style)
    return mesh

def empty(name, loc=(0,0,0), parent=None):
    obj=bpy.data.objects.new(name,None)
    folder.objects.link(obj)
    obj.parent=parent
    obj.location=loc
    return obj

def world_collision_audit():
    # CityLayout centres are 24 m from block centre with a maximum 36 m base shell.
    # Use a 36.8 m exclusion envelope to leave room for existing trim.
    min_gap = float('inf')
    envelopes=[]
    for name,x,z,yaw in placements:
        width,depth,*_=styles[name]
        wx,wz=(depth,width) if yaw%180 else (width,depth)
        # Large windows and stoops favour the street side. This conservative
        # rectangle uses the full facade extent on both street-facing ends.
        px,pz=(wx/2 + (.9 if yaw%180 else .4),wz/2 + (.4 if yaw%180 else .9))
        rect=(x-px,x+px,z-pz,z+pz)
        for road in (-180,-60,60,180):
            assert not (rect[0]<road+10 and rect[1]>road-10)
            assert not (rect[2]<road+10 and rect[3]>road-10)
        for block_x,block_z in ((120,-120),(-120,0)):
            for a in (-24,24):
                for c in (-24,24):
                    ox,oz=block_x+a,block_z+c
                    gap=max(abs(ox-x)-18.4-px,abs(oz-z)-18.4-pz)
                    assert gap>=0,(name,rect,ox,oz,gap)
                    min_gap=min(min_gap,gap)
        for other in envelopes:
            assert rect[0]>=other[1] or rect[1]<=other[0] or rect[2]>=other[3] or rect[3]<=other[2]
        envelopes.append(rect)
    return round(min_gap,4)

root=empty('Switchback Avenue Infill')
empty('NorthAxis',(0,-10,0),root)
report={'building_count':len(placements),'min_clearance_to_base_plot_envelope_m':world_collision_audit(),'buildings':[]}
mesh_sets={}
for index,(style,x,z,yaw) in enumerate(placements,1):
    group=empty(f'Building_{index:02}_{style}',(x,-z,.2),root)
    group.rotation_euler.z=math.radians(yaw)
    empty(f'Front_{index:02}', (0,-10,0), group)
    if style not in mesh_sets:
        mesh_sets[style]=[building(style,True),building(style,False)]
    near,far=[mesh.object(name,folder,atlas,group) for name,mesh in zip((f'Near_{index:02}',f'Far_{index:02}'),mesh_sets[style])]
    far.hide_render=True
    width,depth,floors,storey,*_=styles[style]
    level=GROUND+storey*floors
    collisions=Mesh()
    collisions.prism(0,0,0,width-.045,depth-.045,level+.10,CONCRETE)
    collisions.prism(-width*.25,depth*.27,level+.10,2.31,3.05,2.08,CONCRETE)
    if style!='ServiceWorks':
        for step in range(3 if style=='Northline' else 2):
            collisions.prism(.10,-depth/2-.73+step*.12,step*.142,1.71,.83-step*.19,.142,STONE)
    collider=collisions.object(f'Collision_{index:02}',folder,None,group)
    collider.hide_render=True
    collider.display_type='WIRE'
    for model in (near,far,collider):
        model.data.calc_loop_triangles()
    report['buildings'].append({'name':group.name,'x':x,'z':z,'yaw':yaw,'near_triangles':len(near.data.loop_triangles),
        'far_triangles':len(far.data.loop_triangles),'collision_triangles':len(collider.data.loop_triangles)})

bpy.ops.object.select_all(action='DESELECT')
for obj in folder.all_objects:
    obj.select_set(True)
bpy.context.view_layer.objects.active=root
bpy.ops.export_scene.fbx(filepath=str(OUT/'SwitchbackInfill.fbx'),use_selection=True,axis_forward='-Z',axis_up='Y',
    object_types={'EMPTY','MESH'},bake_anim=False,use_mesh_modifiers=False,add_leaf_bones=False,path_mode='STRIP')
(OUT/'GeometryReport.json').write_text(json.dumps(report,indent=2)+'\n')

# Review set uses original project architecture as context for the exported buildings.
context=bpy.data.collections.new('Review context')
scene.collection.children.link(context)
context_cache={}
def add_context(id, label, x,z,width,depth,height,angle=0):
    if id not in context_cache:
        path=ART/id/f'{id}.blend'
        with bpy.data.libraries.load(str(path),link=False) as (available,loaded):
            loaded.collections=['LOD0' if 'LOD0' in available.collections else 'LOD1']
        source=loaded.collections[0]
        scale=(max((o.matrix_world@Vector(c)).x for o in source.all_objects if o.type=='MESH' for c in o.bound_box)
              -min((o.matrix_world@Vector(c)).x for o in source.all_objects if o.type=='MESH' for c in o.bound_box),
              max((o.matrix_world@Vector(c)).y for o in source.all_objects if o.type=='MESH' for c in o.bound_box)
              -min((o.matrix_world@Vector(c)).y for o in source.all_objects if o.type=='MESH' for c in o.bound_box),
              max((o.matrix_world@Vector(c)).z for o in source.all_objects if o.type=='MESH' for c in o.bound_box))
        context_cache[id]=(source,scale)
    source,dims=context_cache[id]
    obj=bpy.data.objects.new(label,None)
    context.objects.link(obj)
    obj.instance_type='COLLECTION'
    obj.instance_collection=source
    obj.location=(x,-z,.21)
    obj.rotation_euler.z=math.radians(angle)
    obj.scale=(width/dims[0],depth/dims[1],height/dims[2])

for xSign in (-1,1):
    for index,(x,z,model,height) in enumerate((
        (96,-96,'HC_ARCH_007',24),(144,-96,'HC_ARCH_012',26),(96,-144,'HC_ARCH_003',38),(144,-144,'HC_ARCH_019',13),
        (96,-25,'HC_ARCH_009',15),(143,-25,'HC_ARCH_007',22),(143,12,'HC_ARCH_003',64),
        (28,-96,'HC_ARCH_012',24),(28,-143,'HC_ARCH_014',19),(28,-178,'HC_ARCH_003',85))):
        if xSign<0:
            if index<4:
                z+=120
            elif index<7:
                continue
        add_context(model,f'Review context {xSign} {index}',x*xSign,z,31,27,height)
for idx,(x,z,h,asset) in enumerate(((72,47,94,'HC_ARCH_003'),(180,65,103,'HC_ARCH_004'),
    (246,-25,78,'HC_ARCH_006'),(-78,32,108,'HC_ARCH_005'),(124,45,51,'HC_ARCH_008'),(270,-120,30,'HC_ARCH_015'))):
    add_context(asset,f'Review skyline {idx}',x,z,39,34,h)

def matte(name,color,rough=.67,scan=None):
    mat=bpy.data.materials.new(name)
    mat.use_nodes=True
    nodes,links=mat.node_tree.nodes,mat.node_tree.links
    shader=nodes.get('Principled BSDF')
    shader.inputs['Base Color'].default_value=(*color,1)
    shader.inputs['Roughness'].default_value=rough
    if scan:
        image=nodes.new('ShaderNodeTexImage')
        image.image=bpy.data.images.load(str(SCAN/f'{scan}_diffuse.jpg'),check_existing=True)
        image.image.pack()
        mix=nodes.new('ShaderNodeMixRGB')
        mix.blend_type='MULTIPLY'
        mix.inputs[0].default_value=1
        mix.inputs[1].default_value=(*color,1)
        links.new(image.outputs['Color'],mix.inputs[2])
        links.new(mix.outputs['Color'],shader.inputs['Base Color'])
        if scan in ('asphalt_track','pavement_01'):
            grain = nodes.new('ShaderNodeTexNoise')
            grain.inputs['Scale'].default_value = 8
            grain.inputs['Detail'].default_value = 3
            links.new(nodes.new('ShaderNodeTexCoord').outputs['UV'],grain.inputs['Vector'])
            bump = nodes.new('ShaderNodeBump')
            bump.inputs['Strength'].default_value = .38
            bump.inputs['Distance'].default_value = .04
            links.new(grain.outputs['Fac'],bump.inputs['Height'])
            links.new(bump.outputs['Normal'],shader.inputs['Normal'])
    return mat

asphalt=matte('Review surface asphalt',(.47,.50,.51),.63,'asphalt_track')
walk=matte('Review cut concrete',(.60,.59,.53),.82,'pavement_01')
civic=matte('Review marks',(.43,.40,.31),.72)
pale=matte('Review crosswalk',(.55,.54,.48),.72)
patch=matte('Review darker sealed tar',(.028,.031,.030),.74,'asphalt_track')
iron=matte('Review weathered lamp',(.067,.077,.070))
light=matte('Review warm lamp',(.63,.43,.25),.43)
dirt=matte('Review soil',(.08,.074,.056))
terrain=matte('Review platform paved aggregate',(.36,.35,.32),.8,'concrete_wall_008')

def flat(name, mat, patches, repeat):
    mesh=Mesh()
    for cx,cy,z,width,length in patches:
        w,l=width/2,length/2
        mesh.face(((cx-w,cy-l,z),(cx+w,cy-l,z),(cx+w,cy+l,z),(cx-w,cy+l,z)),0)
        mesh.uvs[-1]=[(0,0),(width/repeat,0),(width/repeat,length/repeat),(0,length/repeat)]
    return mesh.object(name,context,mat)

flat('Review base and block interiors',terrain,[(0,35,-.016,500,550)],3.5)
roads=(-180,-60,60,180)
surfaces=[(x,0,.03,20,380) for x in roads]
surfaces += [(x,-z,.03,100,20) for x in (-120,0,120) for z in roads]
flat('Review avenue asphalt',asphalt,surfaces,2.8)
walks=[(x,-z,.20,100,100) for x in (-120,0,120) for z in (-120,0,120)]
flat('Review block sidewalks and paving',walk,walks,3.6)
curb=Mesh()
for x,y,_,_,_ in walks:
    for edge in (-1,1):
        curb.prism(x+edge*49.88,y,.02,.24,100,.16,STONE)
        curb.prism(x,y+edge*49.88,.02,100,.24,.16,STONE)
curb.object('Review stone curb profiles',context,atlas)

line=[]
for x in range(-174,175,6):
    if all(abs(x-f)>15 for f in roads):
        line.extend([(x,60,.036,2.42,.13),(60,x,.036,.13,2.42)])
flat('Review centre line wear',civic,line,2)
cross=[]
for x in (-60,60,180):
    for mark in range(-6,7,2):
        for direction in (-1,1):
            cross.extend([(x+mark,60+direction*8.1,.037,.59,2.48),(x+direction*8.1,60+mark,.037,2.48,.59)])
flat('Review pedestrian crossing',pale,cross,2)
flat('Review asphalt repairs',patch,[(84,62,.035,5.4,.79),(111,66,.035,1.55,4.45),(61,89,.035,.53,3.2),
     (-115,58,.035,3.8,.72),(75,52,.035,1.1,1.64),(147,64,.035,6.2,1.24)],2)

street_fittings=Mesh()
for x in (-159,-132,-108,-83,83,106,134,159):
    for y in (48.5,71.18):
        street_fittings.cylinder(x,y,.2,.107,4.4,IRON)
        street_fittings.cylinder(x,y,.2,.23,.47,IRON)
        side=1 if y<50 else -1
        street_fittings.prism(x,y+side*.74,4.43,.082,1.54,.11,IRON)
        street_fittings.prism(x,y+side*1.56,4.36,.36,.60,.134,LIGHT)
for x in (-119,-117,116,118):
    street_fittings.prism(x,71.32,.21,.42,1.1,.065,IRON)
    for lo in range(6):
        street_fittings.prism(x,70.90+lo*.15,.29,.37,.055,.029,CONCRETE)
street_fittings.object('Review lamps and sidewalk drainage',context,atlas)

def fbx_prop(name, path, positions):
    before=set(bpy.data.objects)
    bpy.ops.import_scene.fbx(filepath=str(path))
    source=bpy.data.collections.new(name)
    for obj in set(bpy.data.objects)-before:
        if obj.type=='MESH' and ('LOD1' in obj.name or 'LOD2' in obj.name):
            bpy.data.objects.remove(obj,do_unlink=True)
            continue
        for collection in list(obj.users_collection):
            collection.objects.unlink(obj)
        source.objects.link(obj)
    for index,(x,z,ground,angle) in enumerate(positions):
        obj=bpy.data.objects.new(f'{name} {index}',None)
        context.objects.link(obj)
        obj.instance_type='COLLECTION'
        obj.instance_collection=source
        obj.location=(x,-z,ground)
        obj.rotation_euler.z=math.radians(angle)

fbx_prop('Review Meridian',ART/'Vehicles/Meridian.fbx',[(112,-66,.03,-90),(151,-65.8,.03,90),(-99,-65.8,.03,-90)])
fbx_prop('Review Quay',ART/'Vehicles/Quay.fbx',[(125.8,-64.9,.03,90),(64,-103,.03,0)])
fbx_prop('Review pedestrians',ART/'Characters/HelixCharacter.fbx',
         [(116.5,-71.5,.20,-70),(129,-71.3,.20,100),(142,-71.4,.20,-88),(87,-72.1,.20,0),(-115,-72.2,.20,-25)])

world=bpy.data.worlds.new('Switchback gray sky')
world.use_nodes=True
scene.world=world
nodes,links=world.node_tree.nodes,world.node_tree.links
shader=nodes.get('Background')
sky=nodes.new('ShaderNodeTexEnvironment')
sky.image=bpy.data.images.load(str(SCAN/'kloofendal_48d_partly_cloudy_1k.hdr'),check_existing=True)
sky.image.pack()
desat=nodes.new('ShaderNodeHueSaturation')
desat.inputs['Saturation'].default_value=.24
links.new(sky.outputs['Color'],desat.inputs['Color'])
links.new(desat.outputs['Color'],shader.inputs['Color'])
shader.inputs['Strength'].default_value=.45
world.mist_settings.start=40
world.mist_settings.depth=270
scene.view_layers[0].use_pass_mist=True
scene.use_nodes=True
nodes,links=scene.node_tree.nodes,scene.node_tree.links
nodes.clear()
render=nodes.new('CompositorNodeRLayers')
falloff=nodes.new('CompositorNodeMath')
falloff.operation='MULTIPLY'
falloff.inputs[1].default_value=.32
fog=nodes.new('CompositorNodeMixRGB')
fog.inputs[2].default_value=(.285,.305,.318,1)
output=nodes.new('CompositorNodeComposite')
links.new(render.outputs['Mist'],falloff.inputs[0])
links.new(falloff.outputs[0],fog.inputs[0])
links.new(render.outputs['Image'],fog.inputs[1])
links.new(fog.outputs[0],output.inputs[0])

sun_data=bpy.data.lights.new('Gray afternoon key', 'SUN')
sun_data.energy=1.33
sun_data.angle=math.radians(24)
sun_data.color=(.95,.96,1)
sun=bpy.data.objects.new(sun_data.name,sun_data)
scene.collection.objects.link(sun)
sun.rotation_euler=(math.radians(37),math.radians(-30),math.radians(18))
fill_data=bpy.data.lights.new('Street wall bounce', 'AREA')
fill_data.energy=6750
fill_data.shape='RECTANGLE'
fill_data.size=26
fill_data.size_y=14
fill=bpy.data.objects.new(fill_data.name,fill_data)
scene.collection.objects.link(fill)
fill.location=(118,52,10)
fill.rotation_euler=(Vector((119,75,6))-fill.location).to_track_quat('-Z','Y').to_euler()
scene.view_settings.view_transform='AgX'
scene.view_settings.look='AgX - Medium High Contrast'
scene.view_settings.exposure=.22
scene.render.resolution_x=1600
scene.render.resolution_y=980
scene.render.image_settings.file_format='JPEG'
scene.render.image_settings.quality=92

def camera(name,position,target,lens):
    data=bpy.data.cameras.new(name)
    obj=bpy.data.objects.new(name,data)
    scene.collection.objects.link(obj)
    obj.location=position
    obj.rotation_euler=(Vector(target)-obj.location).to_track_quat('-Z','Y').to_euler()
    data.lens=lens
    data.clip_end=850
    return obj

shots=[
    camera('01_Avenue',(102.1,58.8,1.77),(126,75.8,4.35),30),
    camera('02_Northline',(110.8,69.1,1.70),(119.5,75.5,4.47),27),
    camera('03_Cross_Street',(72.2,102.7,1.76),(78.3,120.2,4.75),30),
    camera('04_Block',(64,51,35),(112,100,9),26),
    camera('05_West_Block',(-104,54.4,1.76),(-123,42,4.2),29),
]
scene.camera=shots[0]
bpy.context.preferences.filepaths.save_version=0
bpy.ops.file.pack_all()
bpy.ops.wm.save_as_mainfile(filepath=str(Path(__file__).parent/'SwitchbackInfill_Review.blend'),compress=True)
for cam in shots:
    scene.camera=cam
    scene.render.filepath=str(SHOTS/(cam.name+'.jpg'))
    bpy.ops.render.render(write_still=True)
folder.hide_render=True
scene.camera=shots[0]
scene.render.filepath=str(SHOTS/'_Without_Infill.jpg')
bpy.ops.render.render(write_still=True)
