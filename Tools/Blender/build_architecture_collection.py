"""Export the nineteen original Helix buildings from authored architectural sections."""
import math
from pathlib import Path
import bpy
from mathutils import Vector

ROOT=Path.cwd()
ART=ROOT/'Assets/HelixCity/Art/Production'
SHOTS=ROOT/'Screenshots/FinancialCollection'
SHOTS.mkdir(parents=True,exist_ok=True)

def chamfer(w,d,c,x=0,y=0):
    w,d=w/2,d/2
    return [(x+a,y+b) for a,b in [(-w+c,-d),(w-c,-d),(w,-d+c),(w,d-c),(w-c,d),(-w+c,d),(-w,d-c),(-w,-d+c)]]

def ellipse(w,d,x=0,y=0):
    return [(x+w/2*math.cos(i*math.tau/24),y+d/2*math.sin(i*math.tau/24)) for i in range(24)]

# Each section specifies floor count, floor pitch, lower and upper plan, and elevation system.
def section(n,pitch,plan,style,top=None):
    return n,pitch,plan,top or plan,style

DESIGNS=[
 ('002','Aurora Financial Tower',[
    (0,[section(3,5,chamfer(46,34,5),'atrium'),section(23,4.1,chamfer(39,30,4),'glass',chamfer(34,26,7,2)),
        section(10,4.1,chamfer(31,25,6,2),'glass',chamfer(28,22,7,4)),section(6,4,chamfer(25,20,5,4),'fin',chamfer(20,17,6,5))])]),
 ('003','Meridian Corporate Centre',[
    (0,[section(2,4.8,chamfer(41,33,2),'retail'),section(20,3.65,chamfer(32,24,1),'concrete')])]),
 ('004','Crescent Glass Tower',[
    (0,[section(3,4.8,ellipse(45,33),'atrium'),section(23,3.85,ellipse(39,28),'glass',ellipse(35,25,2)),
        section(9,3.8,ellipse(31,22,2),'glass',ellipse(26,18,4))])]),
 ('005','Nexus Twin Towers',[
    (0,[section(3,4.7,chamfer(60,32,4),'retail')]),
    (14.1,[section(29,3.95,chamfer(22,24,2,-17),'glass',chamfer(21,21,4,-17))]),
    (14.1,[section(25,4.15,chamfer(23,23,3,17),'fin')])]),
 ('006','Grand Meridian Hotel',[
    (0,[section(3,4.6,chamfer(48,34,4),'retail'),section(14,3.7,chamfer(38,25,2),'hotel'),
        section(3,3.7,chamfer(29,20,2),'hotel')])]),
]

DESIGNS += [
 ('007','Historic Brick Apartments',[(0,[section(1,4,chamfer(35,21,1),'retail'),section(5,3.45,chamfer(33,20,1),'brick')])]),
 ('008','Skyline Luxury Residences',[(0,[section(2,4,chamfer(36,32,3),'atrium'),section(13,3.58,chamfer(30,22,3),'balcony'),section(3,3.5,chamfer(23,19,3,2),'balcony')])]),
 ('009','Brownstone Townhouses',[(0,[section(3,3.65,chamfer(6.4,12,.45,x),'brick')]) for x in (-7,0,7)]),
 ('010','Suburban Residential House',[(0,[section(2,3.2,chamfer(13,11,.22),'house')]),(0,[section(1,3.05,chamfer(6.5,6,.26,9,1),'house')])]),
 ('011','Residential Courtyard Complex',[(0,[section(8,3.45,chamfer(48,12,1,0,14),'balcony')]),(0,[section(7,3.5,chamfer(13,29,1,-17,-4),'brick')]),(0,[section(6,3.5,chamfer(13,29,1,17,-4),'brick')])]),
 ('012','Mixed-Use Corner Apartments',[(0,[section(1,4.9,chamfer(32,27,7),'retail'),section(4,3.7,chamfer(29,25,6),'brick')])]),
 ('013','Helix Shopping Centre',[(0,[section(3,5.1,chamfer(49,37,4),'retail')]),(15.3,[section(1,6,chamfer(39,28,7),'atrium')]),(0,[section(3,5.2,chamfer(22,22,4,-31,3),'retail')])]),
 ('014','Commercial Retail Complex',[(0,[section(1,4.8,chamfer(38,19,2),'retail'),section(2,3.9,chamfer(36,17,1),'retail')])]),
 ('015','Helix General Hospital',[(0,[section(2,4.7,chamfer(46,30,3),'atrium')]),(9.4,[section(6,4.10,chamfer(21,28,2,-10),'medical')]),(9.4,[section(5,4.05,chamfer(17,25,2,12),'medical')])]),
 ('016','Police Headquarters',[(0,[section(2,4.25,chamfer(39,28,3),'concrete'),section(2,4.25,chamfer(29,21,4),'concrete')])]),
 ('017','Parking Garage',[(0,[section(7,3.25,chamfer(38,28,2),'garage')])]),
 ('018','Construction Site',[(0,[section(24,3.82,chamfer(29,24,1),'structure')])]),
 ('019','Industrial Warehouse',[(0,[section(1,8.10,chamfer(53,34,1),'industry')])]),
 ('020','Central Railway Station',[(0,[section(2,5.2,chamfer(38,22,2),'retail')]),(0,[section(3,4.6,chamfer(17,20,3,-24,1),'brick')]),(0,[section(3,4.6,chamfer(17,20,3,24,1),'brick')])]),
]

COLORS={'Stone':(.63,.58,.49),'Trim':(.73,.66,.51),'Concrete':(.44,.43,.40),
        'Steel':(.16,.21,.23),'Glass':(.15,.27,.34),'Glass pale':(.22,.36,.41),
        'Warm glazing':(.29,.23,.17),'Bronze':(.58,.36,.16),'Roof':(.17,.18,.17),'Brick':(.37,.15,.098),'Sign':(.80,.49,.13)}
materials={}
geo={}

def material(name):
    if name in materials:return materials[name]
    m=bpy.data.materials.new(name)
    m.diffuse_color=(*COLORS[name],1)
    m.use_nodes=True
    tree=m.node_tree
    node=tree.nodes.get('Principled BSDF')
    node.inputs['Base Color'].default_value=m.diffuse_color
    node.inputs['Metallic'].default_value=.60 if name in {'Glass','Glass pale','Steel','Bronze'} else .06
    node.inputs['Roughness'].default_value=.22 if 'Glass' in name else .62
    family={'Stone':'Limestone','Trim':'Trim','Concrete':'Granite','Bronze':'Bronze',
            'Brick':None,'Glass':'WindowAtlas','Glass pale':'WindowAtlas','Warm glazing':'WindowAtlas'}.get(name)
    if name=='Brick':
        tex=tree.nodes.new('ShaderNodeTexImage')
        tex.image=bpy.data.images.load(str(ART.parent/'ThirdParty/PolyHaven/brick_wall_001_diffuse.jpg'),check_existing=True)
        tex.image.pack()
        tree.links.new(tex.outputs['Color'],node.inputs['Base Color'])
    if family:
        for suffix,input_name,linear in [('BaseColor','Base Color',False),('Roughness','Roughness',True),
                                         ('Metallic','Metallic',True),('Normal','Normal',True)]:
            if suffix=='BaseColor' and name in {'Glass pale','Warm glazing'}:continue
            path=ART/'ArchitecturalMaterials'/f'{family}_{suffix}.png'
            tex=tree.nodes.new('ShaderNodeTexImage')
            tex.image=bpy.data.images.load(str(path),check_existing=True)
            if linear:tex.image.colorspace_settings.name='Non-Color'
            tex.image.pack()
            output=tex.outputs['Color']
            if suffix=='Normal':
                normal=tree.nodes.new('ShaderNodeNormalMap')
                normal.inputs['Strength'].default_value=.35
                tree.links.new(output,normal.inputs['Color'])
                output=normal.outputs['Normal']
            tree.links.new(output,node.inputs[input_name])
    materials[name]=m
    return m

def face(mat,points,key='Envelope'):
    verts,polys=geo.setdefault((key,mat),([],[]))
    index=len(verts)
    verts.extend(points)
    polys.append(tuple(range(index,index+len(points))))

def loft(plan,top,z,h,mat,key='Envelope'):
    for i,a in enumerate(plan):
        j=(i+1)%len(plan)
        face(mat,[(*a,z),(*plan[j],z),(*top[j],z+h),(*top[i],z+h)],key)
    face(mat,[(*xy,z) for xy in reversed(plan)],key)
    face(mat,[(*xy,z+h) for xy in top],key)

def solid(x,y,z,w,d,h,mat,key='Envelope'):
    plan=chamfer(w,d,min(w,d)*.085,x,y)
    loft(plan,plan,z,h,mat,key)

def scaled(plan,factor):
    cx=sum(x for x,y in plan)/len(plan)
    cy=sum(y for x,y in plan)/len(plan)
    return [(cx+(x-cx)*factor,cy+(y-cy)*factor) for x,y in plan]

def elevation(plan,top,z,n,pitch,style,lod):
    if style in {'garage','structure'}:
        open_frame(plan,z,n,pitch,style,lod)
        return
    structural='Brick' if style in {'brick','house'} else 'Concrete' if style=='concrete' else 'Stone' if style in {'hotel','retail'} else 'Steel'
    height=n*pitch
    loft(plan,top,z,height,structural)
    if lod==3:return
    for edge,a in enumerate(plan):
        j=(edge+1)%len(plan)
        A,B=Vector(a),Vector(plan[j])
        T,U=Vector(top[edge]),Vector(top[j])
        direction=(B-A).normalized()
        outward=Vector((direction.y,-direction.x))
        width=(B-A).length
        bays=max(1,round(width/(3.2 if style in {'hotel','brick','house'} else 3.8)))
        def panel(mat,u,v,lo,hi,projection):
            def vertex(s,t):
                xy=A.lerp(B,s).lerp(T.lerp(U,s),t/height)+outward*projection
                return (*xy,z+t)
            face(mat,[vertex(u,lo),vertex(v,lo),vertex(v,hi),vertex(u,hi)],'Facade')
        glass_ratio={'glass':.94,'fin':.76,'concrete':.64,'hotel':.64,'retail':.78,'atrium':.88,'brick':.52,'house':.45,'balcony':.71,'medical':.68,'industry':.54}[style]
        for bay in range(bays):
            center=(bay+.5)/bays
            spread=glass_ratio/(2*bays)
            for floor in range(n):
                if lod==2 and (bay+floor)%2:continue
                start=floor*pitch
                mech=n>13 and floor in (n-1,n//2)
                window='Steel' if mech else 'Warm glazing' if (edge+bay*3+floor*7)%29==0 else 'Glass pale' if (edge+bay+floor)%7==0 else 'Glass'
                bottom=.16 if style in {'glass','atrium'} else .70
                head=pitch-(.22 if style in {'glass','atrium'} else .45)
                panel(window,center-spread,center+spread,start+bottom,start+head,.045)
                if lod==0:
                    panel('Steel',center-.012/bays,center+.012/bays,start+bottom,start+head,.062)
                    if mech:
                        for slat in range(4):
                            q=start+.64+slat*.56
                            panel('Bronze',center-spread,center+spread,q,q+.08,.08)
                    if style=='balcony' or (style=='hotel' and (floor+bay)%3==0):
                        panel('Bronze',center-spread,center+spread,start+.33,start+.63,.24)
            if lod==0 and style in {'concrete','fin','glass','hotel'} and width>5:
                strip='Trim' if style in {'concrete','hotel'} else 'Steel'
                u=bay/bays
                panel(strip,u,u+.09/bays,.09,height-.09,.095)

def open_frame(plan,z,n,pitch,style,lod):
    x0,x1=min(x for x,y in plan),max(x for x,y in plan)
    y0,y1=min(y for x,y in plan),max(y for x,y in plan)
    for floor in range(0,n,2 if lod==3 else 1):
        floor_z=z+floor*pitch
        loft(plan,plan,floor_z,.27,'Concrete','Slabs')
        for x in range(5):
            for y in ((0,1,2) if lod==0 else (0,2)):
                if lod>=2 and x%2:continue
                solid(x0+.52+x*(x1-x0-1.04)/4,y0+.52+y*(y1-y0-1.04)/2,
                      floor_z,.54,.54,min(pitch*(2 if lod==3 else 1), (n-floor)*pitch),'Concrete','Columns')
        if style=='garage':
            for sign in (-1,1):
                solid(0,sign*(y1-.17),floor_z+.27,x1-x0-.55,.19,.76,'Steel','Guard rails')
        elif lod<=1 and floor%3==0:
            solid(0,0,floor_z+.27,8,9,1.12,'Sign','Temporary works')
    solid(0,0,z,5.3,7.2,n*pitch,'Concrete','Lift and stairs core')

def roof_gable(x,y,w,d,z,rise,mat):
    a,b=w/2,d/2
    near=[(x-a,y-b,z),(x+a,y-b,z),(x,y-b,z+rise)]
    far=[(x-a,y+b,z),(x+a,y+b,z),(x,y+b,z+rise)]
    face(mat,[near[0],near[1],near[2]],'Gabled roof')
    face(mat,[far[2],far[1],far[0]],'Gabled roof')
    face(mat,[near[0],near[2],far[2],far[0]],'Gabled roof')
    face(mat,[near[2],near[1],far[1],far[2]],'Gabled roof')

def mesh_objects(collection):
    result=[]
    for (key,mat),(verts,faces) in geo.items():
        mesh=bpy.data.meshes.new(key+' '+mat)
        mesh.from_pydata(verts,[],faces)
        mesh.update()
        uv=mesh.uv_layers.new()
        for p in mesh.polygons:
            axis=max(range(3),key=lambda i:abs(p.normal[i]))
            u,v=[i for i in range(3) if i!=axis]
            for loop in p.loop_indices:
                co=mesh.vertices[mesh.loops[loop].vertex_index].co
                uv.data[loop].uv=(co[u]/2,co[v]/2)
        obj=bpy.data.objects.new(mesh.name,mesh)
        collection.objects.link(obj)
        mesh.materials.append(material(mat))
        result.append(obj)
    geo.clear()
    return result

def model(code,wings,lod):
    collision=lod==4
    for wing,(z,sections) in enumerate(wings):
        for index,(n,pitch,plan,top,style) in enumerate(sections):
            height=n*pitch
            if collision:
                loft(plan,top,z,height,'Concrete',f'Collision hull {wing+1} {index+1}')
            else:
                elevation(plan,top,z,n,pitch,style,lod)
                loft(scaled(top,1.014),scaled(top,1.014),z+height,.30,'Trim')
                if lod<=1 and index>0:
                    for x,y in top[::max(1,len(top)//4)]:
                        solid(x*.78,y*.78,z+height+.3,1.45,1.2,1.08,'Roof','Roof services')
            z+=height
    if code=='005':
        solid(0,0,67,17,7,4.25,'Concrete' if collision else 'Glass','Skybridge')
        if not collision:
            for x in range(-7,8,2):
                solid(x,0,67,.12,7.1,4.25,'Steel','Bridge framing')
    if collision:return
    if code=='010':
        roof_gable(0,0,13.65,11.6,6.4,1.6,'Roof')
        roof_gable(9,1,6.9,6.5,3.05,1.24,'Roof')
    if code=='019':
        for x in (-17.5,0,17.5):
            roof_gable(x,0,17.66,34.65,8.1,3.10,'Roof')
            solid(x,-17.10,.18,4.5,.25,3.82,'Steel','Loading shutters')
    if code=='020':
        for x in (-7.0,7.0):
            roof_gable(x,0,15.1,23,10.4,7.5,'Steel')
        solid(0,-9,10.4,6.6,6,11.4,'Trim','Station clock pavilion')
        solid(0,-12.03,17.5,2.8,.15,2.8,'Bronze','Clock face')
    if code=='018':
        solid(6,3,91.68,.95,.95,10,'Sign','Crane mast')
        solid(-1.5,3,101.2,23,.89,.55,'Sign','Crane jib')
        solid(-11,3,94.8,.085,.085,6.4,'Steel','Crane hoist')
    if code=='015':
        solid(-10,0,34.1,9,9,.26,'Roof','Roof landing pad')
        solid(-10,0,34.37,5,.25,.025,'Trim','Landing pad marking')
    if lod<=1:
        if code=='007':
            # Offset fire escape and ladder on the service elevation.
            for z in (4.1,7.55,11,14.45,17.9):
                solid(8,10.58,z,4.6,1.12,.11,'Steel','Fire escape landings')
                solid(8,11.13,z+.59,4.6,.055,.07,'Steel','Fire escape rails')
                for x in (5.75,8,10.25):
                    solid(x,11.13,z,.057,.055,.72,'Steel','Fire escape rails')
            for x in (9.75,10.12):
                solid(x,11.05,4.1,.052,.060,14.8,'Steel','Fire escape ladder')
            for step in range(40):
                solid(9.94,11.05,4.2+step*.36,.42,.09,.05,'Steel','Fire escape ladder')
            tank=ellipse(2.85,2.85,-6,1)
            loft(tank,tank,22.58,1.9,'Bronze','Roof water tank')
            loft(tank,scaled(tank,.16),24.48,.55,'Roof','Tank cap')
            solid(4,1,21.55,3.2,2.7,2.1,'Brick','Roof access bulkhead')
        if code=='009':
            for x in (-7,0,7):
                for step in range(4):
                    solid(x,-7.12+step*.25,.02,1.65,1.40-step*.23,.11+step*.13,'Trim','Individual stoops')
                solid(x,-6.25,.55,1.22,.18,2.72,'Steel','Townhouse doors')
                for side in (-1,1):
                    solid(x+side*.86,-7.04,.15,.06,.08,.81,'Steel','Stoop rail posts')
                    solid(x+side*.86,-6.93,.94,.065,1.23,.061,'Steel','Stoop rails')
                solid(x-1.5,6.2,0,.086,.11,10.89,'Steel','Rear gutters')
        if code=='010':
            solid(9,-2.08,.045,4.55,.20,2.52,'Steel','Panelled garage door')
            for step in range(5):
                solid(9,-2.21,.26+step*.44,4.51,.065,.072,'Trim','Garage door joints')
            solid(9,-4.75,.02,5.15,5.4,.06,'Concrete','Driveway')
            solid(-.65,-6.24,.14,4.3,1.88,.29,'Trim','Porch')
            for x in (-2.42,1.09):
                solid(x,-6.95,.40,.21,.24,2.67,'Trim','Porch posts')
            solid(-.65,-6.19,3.11,4.9,2.12,.26,'Roof','Porch roof')
        if code in {'002','003','006'}:
            rear=max(y for x,y in wings[0][1][0][2])
            solid(4,rear+.15,.12,5.1,.20,3.55,'Steel','Delivery shutter')
            for z in (.46,1.03,1.60,2.17,2.74,3.31):
                solid(4,rear+.27,z,4.93,.08,.06,'Bronze','Shutter joints')
            solid(4,rear+.63,3.67,6.1,1.65,.31,'Steel','Loading canopy')
        if code=='020':
            for x in (-7.0,7.0):
                for y in (-.5,3.5,7.5):
                    solid(x,y,16.45,2.12,2.62,.11,'Glass pale','Train hall roof lights')
    if code in {'017','018','019'}:
        return
    first=wings[0][1][0][2]
    depth=-min(y for x,y in first)
    width={'002':16,'003':11,'004':14,'005':17,'006':18,'009':4.1,'010':3.5}.get(code,10)
    solid(0,-depth-1.35,4.05,width,3.8,.49,'Bronze' if code=='006' else 'Steel','Entrance canopy')
    solid(0,-depth-1.1,.02,width,3.4,.20,'Trim','Entrance landing')
    for x in (-width*.43,width*.43):
        solid(x,-depth-2.3,.22,.37,.40,3.84,'Trim','Entrance supports')
    for x in (-2.5,0,2.5):
        solid(x,-depth-.04,.21,2.15,.18,3.66,'Steel','Entrance frames')
        solid(x,-depth-.15,.39,1.89,.07,3.27,'Glass pale','Entrance glazing')
    if code=='002':
        crown=chamfer(20,17,6,5)
        loft(crown,chamfer(13,12,4,6),174.3,2.3,'Steel','Sloping crown')
    if code=='004':
        crown=ellipse(26,18,4)
        loft(crown,ellipse(22,16,4),137.8,2.4,'Steel','Elliptical crown')

def export(path,objs):
    bpy.ops.object.select_all(action='DESELECT')
    for obj in objs:obj.select_set(True)
    bpy.context.view_layer.objects.active=objs[0]
    bpy.ops.export_scene.fbx(filepath=str(path),use_selection=True,axis_forward='-Z',axis_up='Y',add_leaf_bones=False)

def studio():
    scene=bpy.context.scene
    scene.render.engine='BLENDER_EEVEE_NEXT'
    scene.render.image_settings.file_format='JPEG'
    scene.render.image_settings.quality=88
    scene.render.resolution_x=880
    scene.render.resolution_y=780
    scene.world=bpy.data.worlds.new('Daylight')
    scene.world.use_nodes=True
    tree=scene.world.node_tree
    # Eevee uses an HDR environment for the visible sky and glass reflections.
    env=tree.nodes.new('ShaderNodeTexEnvironment')
    env.image=bpy.data.images.load(str(ART.parent/'ThirdParty/PolyHaven/kloofendal_48d_partly_cloudy_1k.hdr'),check_existing=True)
    env.image.pack()
    tree.links.new(env.outputs['Color'],tree.nodes.get('Background').inputs['Color'])
    bpy.ops.object.light_add(type='SUN')
    bpy.context.object.rotation_euler=(.58,-.41,-.68)
    bpy.context.object.data.energy=2.4
    bpy.context.object.data.angle=.14
    bpy.ops.object.camera_add()
    scene.camera=bpy.context.object
    return scene

def shot(scene,path,pos,target,lens,ortho=0):
    cam=scene.camera
    cam.location=pos
    cam.rotation_euler=(Vector(target)-cam.location).to_track_quat('-Z','Y').to_euler()
    cam.data.type='ORTHO' if ortho else 'PERSP'
    cam.data.lens=lens
    if ortho:cam.data.ortho_scale=ortho
    scene.render.filepath=str(path)
    bpy.ops.render.render(write_still=True)

if __name__=='__main__':
    import sys
    selection=set(sys.argv[sys.argv.index('--')+1:]) if '--' in sys.argv else set()
    review_only='--review' in selection or '--elevations' in selection
    elevations_only='--elevations' in selection
    selection.discard('--elevations')
    selection.discard('--review')

    for code,name,wings in DESIGNS:
        if selection and code not in selection:continue
        bpy.ops.wm.read_factory_settings(use_empty=True)
        materials.clear()
        scene=bpy.context.scene
        scene.unit_settings.system='METRIC'
        id='HC_ARCH_'+code
        out=ART/id
        out.mkdir(exist_ok=True)
        if review_only:
            bpy.ops.wm.open_mainfile(filepath=str(out/f'{id}.blend'))
            materials.clear()
            scene=bpy.context.scene
        else:
            for i,label in enumerate(('LOD0','LOD1','LOD2','LOD3','Collision')):
                collection=bpy.data.collections.new(label)
                scene.collection.children.link(collection)
                model(code,wings,i)
                objs=mesh_objects(collection)
                export(out/f'{id}_{label}.fbx',objs)
                count=sum(len(p.vertices)-2 for ob in objs for p in ob.data.polygons)
                print('GEOMETRY',id,label,count,len(objs),flush=True)
                collection.hide_render=i!=0
                collection.hide_viewport=i!=0
            bpy.context.preferences.filepaths.save_version=0
            bpy.ops.wm.save_as_mainfile(filepath=str(out/f'{id}.blend'),compress=True)
        h=max(z+sum(n*p for n,p,*_ in sections) for z,sections in wings)
        plan_points=[point for _,sections in wings for _,_,base,top,_ in sections for point in base+top]
        width=max(x for x,y in plan_points)-min(x for x,y in plan_points)
        depth=max(y for x,y in plan_points)-min(y for x,y in plan_points)
        scale=max(h*1.34,math.hypot(width,depth)*1.17)
        scene=studio()
        bpy.ops.mesh.primitive_plane_add(size=300,location=(0,0,-.04))
        bpy.context.object.data.materials.append(material('Concrete'))
        for view,pos,aim,scale in [
            ('Front',(0,-230,h/2),(0,0,h/2),scale),
            ('Rear',(0,215,h/2),(0,0,h/2),scale),
            ('Left',(-215,0,h/2),(0,0,h/2),scale),
            ('Right',(215,0,h/2),(0,0,h/2),scale),
            ('ThreeQuarter',(120,-190,h*.76),(0,0,h/2),scale),
            ('Roof',(72,-99,h+59),(0,0,h*.87),max(61,h*.55,width*1.12)),
            ('Street',(33,-51,2.2),(0,0,min(15,h*.45)),0)]:
            shot(scene,SHOTS/f'{id}_{view}.jpg',pos,aim,33,scale)

        if elevations_only:continue
        shot(scene,SHOTS/f'{id}_Daylight.jpg',(37,-62,3.1),(0,0,min(17,h*.5)),35)
        sun=next(obj for obj in scene.objects if obj.type=='LIGHT')
        sun.data.energy=.16
        scene.world.node_tree.nodes.get('Background').inputs['Strength'].default_value=.06
        for mat in bpy.data.materials:
            if mat.name.startswith('Warm glazing') and mat.use_nodes:
                shader=next(node for node in mat.node_tree.nodes if node.type=='BSDF_PRINCIPLED')
                shader.inputs['Emission Color'].default_value=(1,.69,.36,1)
                shader.inputs['Emission Strength'].default_value=1.1
        shot(scene,SHOTS/f'{id}_Night.jpg',(37,-62,3.1),(0,0,min(17,h*.5)),35)
        sun.data.energy=2.4
        scene.world.node_tree.nodes.get('Background').inputs['Strength'].default_value=1
        scene.render.resolution_x=410
        scene.render.resolution_y=520
        for lod in range(4):
            for i in range(4):
                bpy.data.collections[f'LOD{i}'].hide_render=i!=lod
            shot(scene,SHOTS/f'_{id}_LOD{lod}.jpg',(120,-188,h*.8),(0,0,h/2),33,max(53,h*1.45))
