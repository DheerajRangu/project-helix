"""Reconstruct Kael on the original Helix armature. Run after bake_kael_voss_v2.py."""
import math
import sys
from pathlib import Path

import bpy
from mathutils import Vector
from mathutils.bvhtree import BVHTree
from mathutils.kdtree import KDTree

ROOT = Path.cwd()
OUT = ROOT / 'Assets/HelixCity/Art/Production/Characters/HC_CHAR_001_V2'
REVIEW = ROOT / 'Screenshots/KaelVossV2'
NAME='HC_CHAR_001_V2_KaelVoss'
OUT.mkdir(parents=True,exist_ok=True)
REVIEW.mkdir(parents=True,exist_ok=True)
bpy.ops.wm.open_mainfile(filepath=str(ROOT/'Tools/Blender/HelixCharacter.blend'))
scene=bpy.context.scene
base=bpy.data.objects['Helix weighted humanoid']
rig=bpy.data.objects['CharacterRig']
rig.data.pose_position='REST'
rig.animation_data.action=None
bpy.ops.object.select_all(action='DESELECT')
for obj in list(scene.objects):
    if obj.type=='MESH' and obj!=base:
        bpy.data.objects.remove(obj,do_unlink=True)
base.hide_render=True
base.hide_set(True)
source_coords=[v.co.copy() for v in base.data.vertices]
source_faces=[tuple(p.vertices) for p in base.data.polygons]
deform_bones={bone.name for bone in rig.data.bones if bone.use_deform}
source_weights=[
    {base.vertex_groups[g.group].name:g.weight for g in v.groups
     if g.weight>.00001 and base.vertex_groups[g.group].name in deform_bones}
    for v in base.data.vertices
]
tree=BVHTree.FromPolygons(source_coords,source_faces)
kd=KDTree(len(source_coords))
for i,p in enumerate(source_coords):
    kd.insert(p,i)
kd.balance()

def collection(name):
    col=bpy.data.collections.new(name)
    scene.collection.children.link(col)
    return col

lods=[collection('LOD'+str(i)) for i in range(3)]
sculpt=collection('Head sculpt source')
forms=collection('Adaptive Flux visual modules')

def image(tag,linear):
    pic=bpy.data.images.load(str(OUT/'Textures'/(tag+'.png')),check_existing=True)
    pic.colorspace_settings.name='Non-Color' if linear else 'sRGB'
    pic.pack()
    return pic

def surface(name,family,subsurface=0):
    m=bpy.data.materials.new(name)
    m.use_nodes=True
    nodes,links=m.node_tree.nodes,m.node_tree.links
    p=nodes.get('Principled BSDF')
    p.inputs['Subsurface Weight'].default_value=subsurface
    p.inputs['Subsurface Scale'].default_value=.025
    for channel,socket in [('BaseColor','Base Color'),('Roughness','Roughness'),
                           ('Metallic','Metallic'),('Normal','Normal')]:
        tex=nodes.new('ShaderNodeTexImage')
        tex.image=image(f'{family}_{channel}',channel!='BaseColor')
        target=tex.outputs['Color']
        if channel=='Normal':
            node=nodes.new('ShaderNodeNormalMap')
            node.inputs['Strength'].default_value=.58 if subsurface else .8
            links.new(target,node.inputs['Color'])
            target=node.outputs['Normal']
        links.new(target,p.inputs[socket])
    return m

skin=surface('KaelV2 Skin','Skin',.075)
wardrobe=surface('KaelV2 Wardrobe','WardrobeAtlas')
hair_mat=surface('KaelV2 Hair','WardrobeAtlas')
hair_shader=hair_mat.node_tree.nodes.get('Principled BSDF')
hair_shader.inputs['Specular IOR Level'].default_value=.16
hair_normal=next(n for n in hair_mat.node_tree.nodes if n.type=='NORMAL_MAP')
hair_normal.inputs['Strength'].default_value=.22
for link in list(hair_shader.inputs['Roughness'].links):
    hair_mat.node_tree.links.remove(link)
hair_shader.inputs['Roughness'].default_value=.78
def glow(name,color,strength):
    mat=bpy.data.materials.new(name)
    mat.use_nodes=True
    node=mat.node_tree.nodes.get('Principled BSDF')
    node.inputs['Base Color'].default_value=(*color,1)
    node.inputs['Emission Color'].default_value=(*color,1)
    node.inputs['Emission Strength'].default_value=strength
    return mat
scar_mat=glow('KaelV2 Brow scar',(.32,.135,.091),0)
dormant_mat=glow('KaelV2 Dormant copper',(.24,.078,.038),0)
copper=glow('KaelV2 Copper Flux',(.8,.10,.028),2.2)
cyan=glow('KaelV2 Cyan Ion',(.023,.49,.96),3.2)
violet=glow('KaelV2 Violet Mass',(.39,.06,.81),2.7)

def atlas(tile,u,v):
    row,col=divmod(tile,4)
    return ((col+.035+.93*u)/4,(row+.035+.93*v)/3)

def weight(co):
    total={}
    for _,i,dist in kd.find_n(co,4):
        proximity=1/max(.004,dist)**2
        for name,val in source_weights[i].items():
            total[name]=total.get(name,0)+proximity*val
    strongest=sorted(total.items(),key=lambda entry:-entry[1])[:4]
    divisor=sum(v for _,v in strongest)
    return [(k,v/divisor) for k,v in strongest] if divisor else [('mixamorig:Spine2',1.0)]

def mesh(name,verts,faces,uv_coordinates,mat=wardrobe,layer=None,weights=None,fixed=None):
    data=bpy.data.meshes.new(name)
    data.from_pydata(verts,[],faces)
    data.update()
    uv=data.uv_layers.new(name='UVMap')
    face_uv=len(uv_coordinates)==len(faces) and bool(uv_coordinates) and isinstance(uv_coordinates[0][0],(tuple,list))
    for p in data.polygons:
        p.use_smooth=True
        for i,index in enumerate(p.loop_indices):
            uv.data[index].uv=uv_coordinates[p.index][i] if face_uv else uv_coordinates[data.loops[index].vertex_index]
    data.materials.append(mat)
    obj=bpy.data.objects.new(name,data)
    (layer or lods[0]).objects.link(obj)
    groups={}
    for v in data.vertices:
        entries=[(fixed,1.0)] if fixed else weights[v.index] if weights else weight(v.co)
        for name,value in entries:
            if name not in groups:
                groups[name]=obj.vertex_groups.new(name=name)
            groups[name].add([v.index],value,'REPLACE')
    obj.parent=rig
    mod=obj.modifiers.new('Helix humanoid skin','ARMATURE')
    mod.object=rig
    return obj

def thickness(obj,value):
    mod=obj.modifiers.new('Pattern thickness and sealed edges','SOLIDIFY')
    mod.thickness=value
    mod.offset=-.32
    # Bake before FBX and preserve skin weights on the duplicate surface.
    bpy.context.view_layer.objects.active=obj
    bpy.ops.object.modifier_move_up(modifier=mod.name)
    bpy.ops.object.modifier_apply(modifier=mod.name)

def bone(name):
    return rig.data.bones['mixamorig:'+name].head_local.copy()

def from_base(name,predicate,move,uv_func,mat=skin,layer=None,lookup_weights=True):
    ids={}
    verts=[]
    faces=[]
    uv=[]
    weights=[]
    for p,old in zip(base.data.polygons,source_faces):
        if not predicate(p.center,p):
            continue
        corners=[]
        for key in old:
            if key not in ids:
                co=move(source_coords[key].copy(),base.data.vertices[key].normal.copy())
                ids[key]=len(verts)
                verts.append(co)
                uv.append(uv_func(co))
                data=sorted(source_weights[key].items(),key=lambda entry:-entry[1])[:4]
                total=sum(w for _,w in data)
                weights.append([(k,w/total) for k,w in data] if total else weight(co))
            corners.append(ids[key])
        faces.append(tuple(corners))
    return mesh(name,verts,faces,uv,mat=mat,layer=layer,weights=weights if lookup_weights else None)

def skin_uv(p):
    if p.z>1.32:
        u=.5+math.atan2(p.x,-(p.y+.047))/(2*math.pi)
        v=max(.02,min(.98,(p.z-1.377)/.248))
        return u,v
    return .38+p.x*.19,.59+(p.z-1.04)*.36

def reshape_face(p,n):
    x,y,z=p
    if z<1.378 or y>-.020:
        return p
    front=min(1,max(0,(-y-.025)/.104))
    cheek=math.exp(-((abs(x)-.051)/.023)**2-((z-1.470)/.023)**2)
    jaw=math.exp(-((abs(x)-.048)/.027)**2-((z-1.425)/.025)**2)
    brow=math.exp(-((abs(x)-.035)/.023)**2-((z-1.522)/.012)**2)
    nasal=math.exp(-(x/.018)**2-((z-1.487)/.021)**2)
    p.x += front*(math.copysign(.004,x)*jaw + .0017*cheek)
    p.y -= front*(.0037*cheek+.0027*brow+.0015*nasal)
    return p

head=from_base('Head and neck | facial topology',
    lambda c,p:c.z>1.345 and abs(c.x)<(.065 if c.z<1.387 else .101),
    reshape_face,skin_uv)
head_tree=BVHTree.FromPolygons([v.co for v in head.data.vertices],
                               [tuple(p.vertices) for p in head.data.polygons])

def face_point(x,z,offset):
    hit,normal,_,_=head_tree.ray_cast(Vector((x,-.32,z)),Vector((0,1,0)),.42)
    if hit is None:
        return Vector((x,-.133,z))
    return hit+normal*offset

head.shape_key_add(name='Basis')
for label in ('Blink_L','Blink_R','JawOpen','Anger','Determination','Pain','Exertion'):
    sk=head.shape_key_add(name=label)
    for i,v in enumerate(head.data.vertices):
        x,y,z=v.co
        if y>-.083:
            continue
        eye=math.exp(-((abs(x)-.030)/.020)**2-((z-1.504)/.012)**2)
        mouth=math.exp(-(x/.035)**2-((z-1.430)/.023)**2)
        brow=math.exp(-((abs(x)-.032)/.026)**2-((z-1.521)/.013)**2)
        lower=max(0,min(1,(1.461-z)/.034))
        if label.startswith('Blink') and ((label.endswith('_L') and x>0) or (label.endswith('_R') and x<0)):
            sk.data[i].co.z-=(.008 if z>1.494 else -.002)*eye
        elif label=='JawOpen':
            sk.data[i].co.z-=.023*mouth*lower
            sk.data[i].co.y+=.003*mouth*lower
        elif label=='Anger':
            sk.data[i].co.z-=.010*brow*math.exp(-(x/.048)**2)
            sk.data[i].co.z+=.0025*mouth*(abs(x)/.04)
        elif label=='Determination':
            sk.data[i].co.z-=.005*brow
            sk.data[i].co.y-=.003*mouth
        elif label=='Pain':
            sk.data[i].co.z+=.008*brow*math.exp(-(x/.062)**2)
            sk.data[i].co.z-=.009*mouth*lower
        elif label=='Exertion':
            sk.data[i].co.z-=.007*brow+.012*mouth*lower

source=head.copy()
source.data=head.data.copy()
source.name='Head sculpt | subdivided review source'
sculpt.objects.link(source)
sub=source.modifiers.new('Sculpt surface subdivision','SUBSURF')
sub.levels=2
sub.render_levels=2
detail=source.modifiers.new('Pore relief from rasterised height normals','DISPLACE')
texture=bpy.data.textures.new('Sculpt pores',type='CLOUDS')
texture.noise_scale=.009
detail.texture=texture
detail.strength=.0009
detail.mid_level=.5
source.hide_render=True
source.hide_set(True)
sculpt.hide_render=True
sculpt.hide_viewport=True

def strip(name,path,radius,tile,layer=None,fixed=None,mat=wardrobe,sides=7):
    points=[Vector(p) for p in path]
    verts=[]
    uv=[]
    for i,p in enumerate(points):
        axis=(points[min(i+1,len(points)-1)]-points[max(0,i-1)]).normalized()
        u=axis.cross(Vector((0,1,0)))
        if u.length<.002:u=axis.cross(Vector((0,0,1)))
        u.normalize()
        v=axis.cross(u)
        r=radius(i/(len(points)-1)) if callable(radius) else radius
        for j in range(sides):
            a=j*math.tau/sides
            verts.append(p+r*(math.cos(a)*u+math.sin(a)*v))
            uv.append(atlas(tile,j/sides,i/(len(points)-1)))
    faces=[(i*sides+j,i*sides+(j+1)%sides,(i+1)*sides+(j+1)%sides,(i+1)*sides+j)
           for i in range(len(points)-1) for j in range(sides)]
    return mesh(name,verts,faces,uv,mat,layer=layer,fixed=fixed)

# Swept brows and tapered lashes sit on the original eye topology.
for sign,side in ((1,'Left'),(-1,'Right')):
    coords=[(sign*(.011+i*.0062),1.518+.0057*math.sin(i*math.pi/7)) for i in range(8)]
    strip(side+' tapered eyebrow',[face_point(x,z,.0016) for x,z in coords],
        lambda t:.0024*(.42+.58*math.sin(t*math.pi)),7,
        fixed='mixamorig:Head',mat=hair_mat,sides=6)
    coords=[(sign*(.015+i*.0045),1.500+.0039*math.sin(i*math.pi/7)) for i in range(8)]
    strip(side+' upper lash line',[face_point(x,z,.0010) for x,z in coords],.00072,7,
          fixed='mixamorig:Head',sides=5)
strip('Right brow scar',[face_point(x,z,.0017) for x,z in [(-.038,1.533),(-.041,1.524),(-.043,1.516),(-.046,1.508)]],
      lambda t:.00068*(.45+.55*math.sin(t*math.pi)),7,mat=scar_mat,fixed='mixamorig:Head',sides=5)

def globe(name,center,radii,tile,fixed,segments=28,rings=15,layer=None,iris=False):
    c=Vector(center)
    rx,ry,rz=radii
    coords=[]
    uv=[]
    for ring in range(1,rings):
        beta=math.pi*ring/rings
        for j in range(segments):
            a=j*math.tau/segments
            d=Vector((rx*math.sin(beta)*math.cos(a),ry*math.sin(beta)*math.sin(a),rz*math.cos(beta)))
            coords.append(c+d)
            uv.append(atlas(tile,.5+d.x/(rx*2),.5+d.z/(rz*2)) if iris else atlas(tile,j/segments,ring/rings))
    top=len(coords)
    coords.extend((c+Vector((0,0,rz)),c+Vector((0,0,-rz))))
    uv+= [atlas(tile,.5,1),atlas(tile,.5,0)]
    faces=[]
    for j in range(segments):
        k=(j+1)%segments
        faces.append((top,j,k))
        for row in range(rings-2):
            t=row*segments
            faces.append((t+j,t+segments+j,t+segments+k,t+k))
        row=(rings-2)*segments
        faces.append((row+k,row+j,top+1))
    return mesh(name,coords,faces,uv,layer=layer,fixed=fixed)

for side in ('Left','Right'):
    center=bone(side+'Eye')+Vector((0,-.003,-.0004))
    globe(side+' eyeball',center,(.014,.014,.014),8,'mixamorig:'+side+'Eye')
    globe(side+' iris',center+Vector((0,-.0135,0)),(.0060,.0014,.0060),9,'mixamorig:'+side+'Eye',18,8,iris=True)
    globe(side+' pupil',center+Vector((0,-.0150,0)),(.00265,.0007,.00265),7,'mixamorig:'+side+'Eye',14,7)

def scalp(name,layer,resolution,include_locks):
    verts=[]
    uv=[]
    cy,cz=-.046,1.539
    rows=19 if resolution>=36 else 8
    for i in range(rows):
        t=i/(rows-1)
        for j in range(resolution):
            a=math.tau*j/resolution
            front=math.cos(a)
            limit=1.58-.54*max(0,front)+.22*max(0,-front)+.029*math.sin(a*5)+.024*math.cos(a*11)
            beta=.022+t*limit
            wave=math.sin(a*5+1.9*t)*.35+math.cos(a*3-.8*t)*.44+math.sin(a*7)*.21
            swell=(.0063+.0071*wave)*math.sin(math.pi*t)**1.45*(.6+.4*max(0,front))
            relief=.0022*math.sin(a*18+2.6*t+math.sin(a*3)*.7)*math.sin(math.pi*t)**1.5 if include_locks else 0
            swept=.006*math.sin(math.pi*t)*max(0,front)
            verts.append(((.077+swell+relief)*math.sin(a)*math.sin(beta)-swept,
                          cy-(.104+relief)*math.cos(a)*math.sin(beta)+.008*(1-t),
                          cz+(.087+swell+relief)*math.cos(beta)+.008*wave*math.sin(math.pi*t)**1.1))
            uv.append(atlas(7,j/resolution,t))
    faces=[(i*resolution+j,(i+1)*resolution+j,(i+1)*resolution+(j+1)%resolution,i*resolution+(j+1)%resolution)
           for i in range(rows-1) for j in range(resolution)]
    faces.append(tuple(reversed(range(resolution))))
    return mesh(name,verts,faces,uv,mat=hair_mat,layer=layer,fixed='mixamorig:Head')

scalp('Swept scalp and fade',lods[0],52,True)

# The jacket and shirt use their own pattern shells, not a partition of the body mesh.
TORSO=[
    (.865,.161,.111,.112,-.020),(.887,.165,.112,.115,-.021),
    (.931,.151,.116,.100,-.024),(.996,.145,.117,.096,-.027),
    (1.049,.149,.119,.101,-.027),(1.103,.168,.125,.104,-.025),
    (1.157,.191,.127,.105,-.026),(1.207,.199,.123,.104,-.025),
    (1.250,.190,.107,.092,-.021),(1.282,.166,.095,.085,-.016),
    (1.316,.141,.079,.075,-.013),(1.348,.082,.059,.062,-.012),
]

def torso(name,profile,tile,layer,panels,opening,gain,puff,thick=.004):
    verts=[]
    uv=[]
    for idx,(z,rx,front,back,cy) in enumerate(profile):
        for j in range(panels+1):
            t=j/panels
            gap=opening(idx/(len(profile)-1))
            a=gap+t*(math.tau-2*gap)
            detail=puff*(math.sin(a*6+z*43)*.42+math.cos(a*11-z*57)*.27)
            side=math.sin(a)
            rear=math.cos(a)
            verts.append(((rx*gain+detail)*side,cy-(rear*(front if rear>0 else back)*gain)-detail*rear,z))
            uv.append(atlas(tile,t,idx/(len(profile)-1)))
    faces=[]
    for i in range(len(profile)-1):
        k=i*(panels+1)
        for j in range(panels):
            a=k+j
            faces.append((a,a+1,a+panels+2,a+panels+1))
    obj=mesh(name,verts,faces,uv,layer=layer)
    if thick:thickness(obj,thick)
    return obj,verts

def open_jacket(t):
    return .30+.23*t+.14*max(0,t-.75)*4

def build_torso(layer,index):
    suffix=f' LOD{index}'
    count=(44,30,18)[index]
    shirt_profile=[(.851,.151,.105,.108,-.018)]+[(z,rx*.965,fo*.973,ba*.99,cy)
                  for z,rx,fo,ba,cy in TORSO[1:]]
    torso('Grey Henley shirt'+suffix,shirt_profile,2,layer,count,lambda t:.02,1,.002,.0025 if index<2 else 0)
    profile=[(z,rx,fo,ba,cy) for z,rx,fo,ba,cy in TORSO]
    jacket,verts=torso('Charcoal jacket outer pattern'+suffix,profile,0,layer,count,
                     open_jacket,1.071,.008,.004 if index<2 else 0)
    collar=[(1.315,.093,.078,.073,-.017),(1.341,.078,.066,.067,-.014),
            (1.369,.076,.063,.065,-.011),(1.388,.072,.064,.061,-.010)]
    _,collar_verts=torso('Standing collar denim'+suffix,collar,0,layer,count,lambda t:.75+.14*t,1.04,.001,.004 if index<2 else 0)
    torso('Burgundy collar facing'+suffix,collar[1:],1,layer,count,lambda t:.79+.13*t,.965,.001,.002 if index==0 else 0)
    hem=profile[:3]
    hem=[(z-.013,rx*.983,fo*.982,ba*.982,cy) for z,rx,fo,ba,cy in hem]
    torso('Ribbed bomber hem'+suffix,hem,5,layer,count,lambda t:.43,1.13,.002,.003 if index==0 else 0)
    for sign,side in ((1,'Left'),(-1,'Right')):
        globe(side+f' tailored shoulder yoke LOD{index}',(sign*.153,-.014,1.267),
              (.077,.080,.072),0,None,24 if index==0 else 14,11 if index==0 else 7,layer)
    if index==0:
        for side in (0,count):
            path=[verts[i*(count+1)+side] for i in range(len(profile))]
            strip('Zipper binding and facing',path,.0043,1)
            strip('Oxidised zipper teeth',[Vector(p)+Vector((0,-.0024,.0002)) for p in path],.0018,6,sides=5)
            top=[collar_verts[i*(count+1)+side] for i in range(len(collar))]
            strip('Collar edge stitching',top,.0013,6,sides=5)
        for x in (-.023,.023):
            strip('Henley placket edge',[(x,-.145,1.297),(x,-.154,1.234),(x,-.161,1.179)],.0014,2)
        for z,y in [(1.266,-.142),(1.229,-.151),(1.193,-.160)]:
            globe('Henley fastener',(0,y-.003,z),(.0042,.0022,.0042),6,'mixamorig:Spine2',10,6)
        globe('Zip pull tab',(.060,-.141,.988),(.006,.004,.015),6,'mixamorig:Spine1',12,7)
    return jacket

def neck_join(layer,index):
    profiles=[(1.298,.066,.055,.062,-.013),(1.331,.058,.056,.060,-.017),
              (1.354,.053,.051,.054,-.018),(1.376,.050,.049,.051,-.021),
              (1.397,.049,.052,.047,-.025)]
    vertices=[]
    coords=[]
    n=26 if index<2 else 14
    for z,rx,front,back,cy in profiles:
        for j in range(n):
            a=j*math.tau/n
            y=cy-math.cos(a)*(front if math.cos(a)>0 else back)
            p=(rx*math.sin(a),y,z)
            vertices.append(p)
            coords.append((.5+math.atan2(p[0],-(p[1]+.047))/(2*math.pi),.07+.09*(z-1.298)/.10))
    faces=[(i*n+j,i*n+(j+1)%n,(i+1)*n+(j+1)%n,(i+1)*n+j)
           for i in range(len(profiles)-1) for j in range(n)]
    mesh(f'Neck lining transition LOD{index}',vertices,faces,coords,mat=skin,layer=layer)

def fitted_arm(side,layer,index):
    upper=bone(side+'Arm')
    elbow=bone(side+'ForeArm')
    wrist=bone(side+'Hand')
    samples=[(-.21,.039),(-.065,.061),(.067,.079),(.21,.076),(.39,.068),(.61,.060),(.80,.057),(.94,.055),
             (1.04,.053),(1.18,.055),(1.32,.051),(1.42,.045),(1.49,.044)]
    panels=(30,18,12)[index]
    verts=[]
    uv=[]
    for n,(t,r) in enumerate(samples):
        c=upper.lerp(elbow,t) if t<=1 else elbow.lerp(wrist,t-1)
        c.y-=.005
        c.z+=.005-(.026 if t<.02 else 0)
        axis=(elbow-upper).normalized() if t<.9 else (wrist-elbow).normalized() if t>1.09 else (wrist-upper).normalized()
        u=axis.cross(Vector((0,1,0))).normalized()
        v=axis.cross(u)
        for j in range(panels):
            a=math.tau*j/panels
            wrinkle=.0046*math.sin(a*4+n*2.35)+.0026*math.cos(n*2.8-a*7)
            verts.append(c+(r+wrinkle)*(u*math.cos(a)+v*math.sin(a)))
            uv.append(atlas(5 if n>=10 else 0,j/panels,n/(len(samples)-1)))
    faces=[(i*panels+j,i*panels+(j+1)%panels,(i+1)*panels+(j+1)%panels,(i+1)*panels+j)
           for i in range(len(samples)-1) for j in range(panels)]
    face_uv=[]
    for row in range(len(samples)-1):
        tile=5 if row>=len(samples)-3 else 0
        for j in range(panels):
            a,b=j/panels,(j+1)/panels
            c,d=row/(len(samples)-1),(row+1)/(len(samples)-1)
            face_uv.append([atlas(tile,a,c),atlas(tile,b,c),atlas(tile,b,d),atlas(tile,a,d)])
    obj=mesh(side+f' jacket sleeve LOD{index}',verts,faces,face_uv,layer=layer)
    if index<2:thickness(obj,.004)
    if index==0:
        stripe=[verts[i*panels+panels//3] for i in range(1,len(samples)-2)]
        strip(side+' sleeve topstitch',stripe,.0015,5,sides=5)
    return verts,panels

def leg_offset(p,n):
    x,y,z=p
    knee=math.exp(-((z-.466)/.112)**2)
    ankle=math.exp(-((z-.147)/.062)**2)
    thigh=math.exp(-((z-.627)/.157)**2)
    folds=(.0056*math.sin(z*91+4*y)*knee+.0043*math.cos(z*145+abs(x)*17)*ankle)
    p+=n*(.015+.010*thigh+.007*knee+folds)*min(1, max(.32,(.90-z)/.09))
    return p

def pants(layer,index):
    trousers=from_base(f'Relaxed cargo trousers LOD{index}',lambda c,p:.098<c.z<.895 and abs(c.x)<.288,
        leg_offset,lambda p:atlas(3,.5+math.atan2(p.x-math.copysign(.13,p.x),-p.y)/(2*math.pi),(p.z-.095)/.82),
        wardrobe,layer)
    if index>0:
        dec=trousers.modifiers.new('Distance reduction','DECIMATE')
        dec.ratio=.50 if index==1 else .15
        bpy.context.view_layer.objects.active=trousers
        bpy.ops.object.modifier_move_up(modifier=dec.name)
        bpy.ops.object.modifier_apply(modifier=dec.name)
    if index==0:
        for sign,side in ((1,'Left'),(-1,'Right')):
            coords=[]
            for x,z in [(sign*.16,.724),(sign*.206,.711),(sign*.211,.610),(sign*.193,.574),(sign*.148,.594),(sign*.137,.690)]:
                hit,normal,_,_=tree.ray_cast(Vector((x,-.40,z)),Vector((0,1,0)),.52)
                coords.append((hit+normal*.036) if hit is not None else Vector((x,-.055,z)))
            mid=sum(coords,Vector())/len(coords)+Vector((0,-.012,0))
            pocket=mesh(side+' shaped bellows cargo pocket',coords+[mid],
                [(i,(i+1)%6,6) for i in range(6)],[atlas(3,.5+.36*math.sin(i*math.tau/6),.5+.36*math.cos(i*math.tau/6)) for i in range(6)]+[atlas(3,.5,.5)])
            thickness(pocket,.0045)
            strip(side+' cargo pocket topstitch',coords+[coords[0]],.00155,5)
            flap=[coords[0]+Vector((0,-.004,.008)),coords[1]+Vector((0,-.005,.008)),
                  coords[1]+Vector((-.003*sign,-.014,-.025)),coords[0]+Vector((.001*sign,-.012,-.024))]
            lid=mesh(side+' angled cargo flap',flap,[(0,1,2,3)],
                     [atlas(3,u,v) for u,v in [(0,1),(1,1),(1,0),(0,0)]])
            thickness(lid,.004)
            for z in (.453,.503):
                seam=[]
                for theta in range(9):
                    a=-.96+1.92*theta/8
                    x=sign*.137+math.sin(a)*.064
                    hit,normal,_,_=tree.ray_cast(Vector((x,-.35,z)),Vector((0,1,0)),.52)
                    if hit is not None:seam.append(leg_offset(hit.copy(),normal)+normal*.001)
                if len(seam)>2:strip(side+' articulated knee stitch',seam,.0015,5)
    return trousers

def shoe(side,layer,index):
    sign=1 if side=='Left' else -1
    cx=sign*.187
    # Each ring has its own forefoot/heel length so the toe box rounds into the ankle.
    profiles=[(.005,-.077,.111,.054),(.021,-.077,.139,.062),(.038,-.077,.141,.061),
              (.054,-.071,.137,.060),(.077,-.055,.115,.054),(.104,-.030,.085,.049),
              (.131,-.010,.069,.047),(.155,-.004,.064,.047)]
    n=(42,26,14)[index]
    verts=[]
    uv=[]
    for row,(z,cy,ry,rx) in enumerate(profiles):
        for j in range(n):
            a=j*math.tau/n
            # Broad outside forefoot, narrower heel.
            h=math.cos(a)
            x=cx+math.sin(a)*rx*(.92+.13*max(h,0))
            y=cy-h*ry
            vz=z+.013*max(0,h)**4 if row<4 else z
            verts.append((x,y,vz))
            tile=5 if row<4 else 4
            uv.append(atlas(tile,j/n,row/(len(profiles)-1)))
    faces=[(row*n+j,row*n+(j+1)%n,(row+1)*n+(j+1)%n,(row+1)*n+j)
           for row in range(len(profiles)-1) for j in range(n)]
    faces.append(tuple(reversed(range(n))))
    faces.append(tuple((len(profiles)-1)*n+j for j in range(n)))
    # Shoe deforms with the foot and toe, without exposing any underlying toes.
    w=[]
    for x,y,z in verts:
        toe=max(0,min(.62,(-y-.12)*8))*(1 if z<.084 else .15)
        w.append([('mixamorig:'+side+'Foot',1-toe),('mixamorig:'+side+'ToeBase',toe)])
    face_uv=[]
    for row in range(len(profiles)-1):
        tile=5 if row<3 else 4
        for j in range(n):
            a,b=j/n,(j+1)/n
            c,d=row/(len(profiles)-1),(row+1)/(len(profiles)-1)
            face_uv.append([atlas(tile,a,c),atlas(tile,b,c),atlas(tile,b,d),atlas(tile,a,d)])
    face_uv.append([atlas(5,.5+.46*math.cos(j*math.tau/n),.5+.46*math.sin(j*math.tau/n)) for j in reversed(range(n))])
    face_uv.append([atlas(4,.5+.46*math.cos(j*math.tau/n),.5+.46*math.sin(j*math.tau/n)) for j in range(n)])
    obj=mesh(side+f' combat sneaker LOD{index}',verts,faces,face_uv,layer=layer,weights=w)
    if index==0:
        for i in range(5):
            y=-.134+i*.016
            z=.091+i*.010
            strip(side+' fitted cross lace',[(cx-.027,y,z),(cx,y+.008,z+.006),(cx+.026,y+.016,z+.011)],
                  .0022,5,fixed='mixamorig:'+side+'Foot')
            for bump in (-.030,.030):
                globe(side+' lace eyelet',(cx+bump,y+.006,z),(.0047,.006,.0024),6,'mixamorig:'+side+'Foot',10,6)
        for sign in (-1,1):
            strip(side+' leather side reinforcement',[(cx+sign*.048,-.150,.057),(cx+sign*.053,-.106,.058),
                (cx+sign*.046,-.065,.074),(cx+sign*.044,-.024,.116)],.003,4,fixed='mixamorig:'+side+'Foot')
        for i in range(8):
            y=-.050-i*.018
            strip(side+' sole tread',[(cx-.036,y,.013),(cx,y-.003,.010),(cx+.036,y,.013)],
                  .003,5,fixed='mixamorig:'+side+'Foot')
    return obj

def glove(side,layer,index):
    sign=(1 if side=='Left' else -1)
    wrist=bone(side+'Hand')
    axis=(rig.data.bones['mixamorig:'+side+'Hand'].tail_local-wrist).normalized()
    def hand_region(c):
        distance=(c-wrist).dot(axis)
        return c.x*sign>.40 and c.z<1.066 and c.y<-.131 and distance>-.011
    hand=from_base(side+f' hand and forearm skin LOD{index}',
        lambda c,p: c.x*sign>.347 and c.z<1.086 and c.y<-.054,
        lambda p,n:p,skin_uv,skin,layer)
    obj=from_base(side+f' open finger glove LOD{index}',
        lambda c,p:hand_region(c) and (c-wrist).dot(axis)<.055,
        lambda p,n:p+n*.004,lambda p:atlas(4,abs(p.x)*2.5%1,abs(p.y)*3%1),
        wardrobe,layer)
    if index==0:
        thickness(obj,.0026)
        u=axis.cross(Vector((0,0,1))).normalized()
        v=axis.cross(u).normalized()
        cuff=[wrist+axis*.002+(u*math.cos(i*math.tau/20)+v*math.sin(i*math.tau/20))*.037 for i in range(21)]
        strip(side+' fastening wrist strap',cuff,.0048,5,fixed='mixamorig:'+side+'Hand')
        for i in range(3):
            start=wrist+axis*.046+u*((i-1)*.012)+v*.018
            strip(side+' segmented knuckle guard',[start-axis*.007,start,start+axis*.009],.006,4,
                  fixed='mixamorig:'+side+'Hand',sides=7)
    if index>0:
        for piece,ratio in [(hand,.55 if index==1 else .26),(obj,.6 if index==1 else .24)]:
            dec=piece.modifiers.new('Reduce distant hand detail','DECIMATE')
            dec.ratio=ratio
            bpy.context.view_layer.objects.active=piece
            bpy.ops.object.modifier_move_up(modifier=dec.name)
            bpy.ops.object.modifier_apply(modifier=dec.name)
    return hand,obj

for index,layer in enumerate(lods):
    build_torso(layer,index)
    neck_join(layer,index)
    pants(layer,index)
    for side in ('Left','Right'):
        fitted_arm(side,layer,index)
        shoe(side,layer,index)
        glove(side,layer,index)
    if index>0:
        proxy=from_base(f'Head proxy LOD{index}',lambda c,p:c.z>1.345 and abs(c.x)<(.065 if c.z<1.387 else .101),
                       reshape_face,skin_uv,skin,layer)
        dec=proxy.modifiers.new('Face proxy budget','DECIMATE')
        dec.ratio=.56 if index==1 else .27
        bpy.context.view_layer.objects.active=proxy
        bpy.ops.object.modifier_move_up(modifier=dec.name)
        bpy.ops.object.modifier_apply(modifier=dec.name)
        scalp(f'Hair silhouette LOD{index}',layer,24 if index==1 else 16,False)
        for side in ('Left','Right'):
            center=bone(side+'Eye')+Vector((0,-.003,-.0004))
            globe(side+f' eye LOD{index}',center,(.014,.014,.014),8,'mixamorig:'+side+'Eye',12 if index==1 else 8,7,layer)
            globe(side+f' iris LOD{index}',center+Vector((0,-.0135,0)),(.0060,.0014,.0060),9,
                  'mixamorig:'+side+'Eye',10 if index==1 else 7,6,layer,True)

# Emblem is placed on the left shoulder with a clipped triangular silhouette.
def shoulder_point(z,t):
    return Vector((.187+t*.074,-.068-(1-t)*.011,z))
for i,points in enumerate([[(1.277,.34),(1.265,.78),(1.251,.48)],
                           [(1.273,.29),(1.247,.42),(1.222,.31)],
                           [(1.249,.51),(1.260,.78),(1.223,.40)]]):
    glyph=mesh(f'Left shoulder emblem shard {i+1}',[shoulder_point(z,t) for z,t in points],
        [(0,1,2)],[atlas(10,0,1),atlas(10,1,1),atlas(10,.5,0)],
        fixed='mixamorig:LeftArm')
    thickness(glyph,.0012)

# Discrete Flux layers are skinned against the same rig and exported separately.
arm=bone('RightForeArm')
wrist=bone('RightHand')
axis=(wrist-arm).normalized()
out=Vector((-.8,-.6,.4)).normalized()
cross=axis.cross(out).normalized()
out=cross.cross(axis).normalized()
def on_arm(t,r=.047,offset=0):
    return arm.lerp(wrist,t)+out*r+cross*offset

for j in range(3):
    path=[on_arm(.47+i*.085,.034+(.004 if i%2 else .002),
                .008*(j-1)+.003*math.sin(i*1.9+j)) for i in range(5)]
    strip('Dormant copper forearm trace',path,.00062,6,mat=dormant_mat,
          fixed='mixamorig:RightForeArm',sides=5)

power={}
power['Awakened']=[]
for side in (-1,1):
    for branch in range(4):
        path=[on_arm(.34+branch*.11+j*.041,.036+(.009 if j%2 else .006),
              side*(.004+j*.005)) for j in range(5)]
        power['Awakened'].append(strip('Branching copper trace',path,.00155,6,
              layer=forms,fixed='mixamorig:RightForeArm',mat=copper, sides=5))
power['FluxEdge']=[]
for i in range(7):
    t=.20+i*.095
    verts=[on_arm(t-.035,.044,-.029),on_arm(t-.023,.057,.026),on_arm(t+.034,.073,.026),
           on_arm(t+.075,.089,-.020),on_arm(t+.045,.064,-.038),on_arm(t+.016,.082,0)]
    plate=mesh(f'Flux organic plate {i+1}',verts,[(j,(j+1)%5,5) for j in range(5)],
              [atlas(11,u,v) for u,v in [(0,0),(1,0),(1,.6),(.6,1),(0,.6),(.5,.5)]],
              layer=forms,fixed='mixamorig:RightForeArm')
    thickness(plate,.008)
    power['FluxEdge'].append(plate)
for i in range(4):
    t=.56+i*.10
    edge=[on_arm(t-.10,.067,-.023),on_arm(t-.055,.092,-.031),
          on_arm(t+.055,.126+i*.014,-.046),on_arm(t+.17,.091,-.021)]
    blade=mesh('Segmented Flux crescent',edge,[(0,1,2,3)],[atlas(11,0,0),atlas(11,.4,.2),
              atlas(11,1,1),atlas(11,0,1)],layer=forms,fixed='mixamorig:RightForeArm')
    thickness(blade,.009)
    power['FluxEdge'].extend((blade,strip('Copper crescent seam',edge[1:3],.002,6,
                              layer=forms,fixed='mixamorig:RightForeArm',mat=copper,sides=5)))
power['Armor']=[]
for i in range(3):
    z=1.255-i*.061
    verts=[(-.184,-.084,z+.038),(-.089,-.159,z+.029),(-.039,-.166,z+.005),
           (-.060,-.171,z-.032),(-.147,-.143,z-.040),(-.203,-.111,z-.013),
           (-.119,-.183,z-.002)]
    plate=mesh('Asymmetric chest armor',verts,[(j,(j+1)%6,6) for j in range(6)],
        [atlas(11,u,v) for u,v in [(0,1),(.7,1),(1,.8),(1,0),(.4,0),(0,.4),(.5,.5)]],layer=forms)
    thickness(plate,.008)
    power['Armor'].extend((plate,strip('Armor copper inset',verts[1:4],.00165,6,layer=forms,mat=copper,sides=5)))
for i in range(3):
    center=bone('RightArm')+Vector((-.016-i*.022,-.027, .072-i*.014))
    plate=globe('Layered shoulder scale',center,(.049,.076,.026),11,'mixamorig:RightArm',14,7,forms)
    power['Armor'].append(plate)

power['Ion']=[]
for phase in (0,1,2):
    pts=[on_arm(.26+j*.103,.045+.019*math.sin(j*2.14+phase),.021*math.sin(j*2.7+phase)) for j in range(9)]
    power['Ion'].append(strip('Cyan energy fork',pts,lambda t:.0024*(.45+.55*math.sin(t*math.pi)),
                              6,layer=forms,fixed='mixamorig:RightForeArm',mat=cyan,sides=5))
power['Mass']=[]
for i in range(2):
    points=[wrist+Vector((.07*math.cos(j*.28),-.079+.043*math.sin(j*.28),.035*math.sin(j*.46+i))) for j in range(21)]
    power['Mass'].append(strip('Directional Mass field arc',points,lambda t:.0013*(.28+.72*math.sin(t*math.pi)),6,
                         layer=forms,fixed='mixamorig:RightHand',mat=violet,sides=5))
for i in range(5):
    pos=wrist+Vector((.105*math.cos(i*1.85),-.106-.041*math.sin(i*3),.09*math.sin(i*1.85)))
    vertices=[pos+Vector(d) for d in [(0,0,.014),(.010,-.006,-.005),(-.008,-.010,-.003),(-.004,.009,-.006)]]
    power['Mass'].append(mesh('Suspended rubble fragment',vertices,[(0,1,2),(0,2,3),(0,3,1),(1,3,2)],
       [atlas(11,0,1),atlas(11,1,0),atlas(11,0,0),atlas(11,.6,.6)],layer=forms,fixed='mixamorig:RightHand'))

# Skin group/source mesh are omitted from individual FBXs unless explicitly selected.
def prune_blended_skin_weights(obj):
    # Decimation can merge vertices whose influencing bones differ.
    for vertex in obj.data.vertices:
        if len(vertex.groups) <= 4:
            continue
        influences = sorted(((g.group, g.weight) for g in vertex.groups), key=lambda entry: -entry[1])
        strongest = influences[:4]
        total = sum(value for _, value in strongest)
        for index, _ in influences[4:]:
            obj.vertex_groups[index].remove([vertex.index])
        for index, value in strongest:
            obj.vertex_groups[index].add([vertex.index], value / total, 'REPLACE')

for layer in lods[1:]:
    for obj in layer.objects:
        prune_blended_skin_weights(obj)

def output(name,objects,animated,shape=False):
    rig.data.pose_position='POSE'
    rig.animation_data.action=None
    bpy.ops.object.select_all(action='DESELECT')
    rig.select_set(True)
    for obj in objects:
        obj.hide_set(False)
        obj.select_set(True)
    bpy.context.view_layer.objects.active=rig
    # Shape key target is exported on the head because its only modifier is the skin.
    bpy.ops.export_scene.fbx(filepath=str(OUT/(NAME+name+'.fbx')),use_selection=True,
        object_types={'ARMATURE','MESH'},axis_forward='-Z',axis_up='Y',add_leaf_bones=False,
        use_mesh_modifiers=not shape,apply_unit_scale=True,bake_anim=animated,
        bake_anim_use_nla_strips=False,bake_anim_use_all_actions=animated,bake_anim_simplify_factor=.28)
    count=sum(len(p.vertices)-2 for obj in objects for p in obj.data.polygons)
    print('EXPORT',name,len(objects),count,flush=True)

if '--preview-only' not in sys.argv:
    for i,layer in enumerate(lods):
        assembled=collection(f'Temporary FBX work LOD{i}')
        by_material={}
        for original in layer.objects:
            duplicate=original.copy()
            duplicate.data=original.data.copy()
            assembled.objects.link(duplicate)
            key=original.name if original.data.shape_keys else original.data.materials[0].name
            by_material.setdefault(key,[]).append(duplicate)
        for name,parts in by_material.items():
            if len(parts)<2:
                continue
            bpy.ops.object.select_all(action='DESELECT')
            for obj in parts:
                obj.select_set(True)
            bpy.context.view_layer.objects.active=parts[0]
            bpy.ops.object.join()
            bpy.context.object.name=name+f' LOD{i}'
        output('_LOD'+str(i),list(assembled.objects),i==0,i==0)
        for obj in list(assembled.objects):
            bpy.data.objects.remove(obj,do_unlink=True)
        bpy.data.collections.remove(assembled)
    output('_FluxModules',list(forms.objects),False)

def set_visual(lod=0,active=()):
    for i,layer in enumerate(lods):
        layer.hide_render=i!=lod
        for obj in layer.objects:
            obj.hide_set(i!=lod)
    for mode,items in power.items():
        for obj in items:
            obj.hide_render=mode not in active
            obj.hide_set(mode not in active)

set_visual()
scene.render.engine='BLENDER_EEVEE_NEXT'
scene.render.resolution_x=1000
scene.render.resolution_y=1120
scene.view_settings.view_transform='AgX'
scene.world=bpy.data.worlds.new('Neutral studio')
scene.world.use_nodes=True
scene.world.node_tree.nodes.get('Background').inputs['Color'].default_value=(.233,.261,.312,1)
scene.world.node_tree.nodes.get('Background').inputs['Strength'].default_value=.48
bpy.ops.mesh.primitive_plane_add(size=200,location=(0,0,-.003))
floor=bpy.context.object
floor.name='Neutral studio floor'
floor.data.materials.append(glow('Slate studio floor',(.065,.077,.091),0))

def aim(obj,target):
    obj.rotation_euler=(Vector(target)-obj.location).to_track_quat('-Z','Y').to_euler()

for loc,energy,size,tint in [
        ((-2,-3,4),525,3.4,(1,.90,.81)),((2,-1.2,2.5),255,2.6,(.79,.87,1)),((-.6,2.8,2.5),490,2.0,(.79,.86,1))]:
    bpy.ops.object.light_add(type='AREA',location=loc)
    light=bpy.context.object
    light.data.energy=energy
    light.data.size=size
    light.data.color=tint
    aim(light,(0,0,1.0))
bpy.ops.object.camera_add()
camera=bpy.context.object
scene.camera=camera
camera.data.type='ORTHO'
camera.data.ortho_scale=1.91
camera.location=(-2.4,-4,1.12)
aim(camera,(0,0,.83))

def pose(action=None,frame=1):
    rig.data.pose_position='POSE' if action else 'REST'
    rig.animation_data.action=bpy.data.actions.get(action) if action else None
    scene.frame_set(frame)

pose('Idle',9)
bpy.context.preferences.filepaths.save_version=0
bpy.ops.wm.save_as_mainfile(filepath=str(OUT/(NAME+'.blend')),compress=True)

def shot(name,position,target,scale,action=None,frame=1,lod=0,active=()):
    pose(action,frame)
    set_visual(lod,active)
    camera.location=position
    aim(camera,target)
    camera.data.ortho_scale=scale
    scene.render.filepath=str(REVIEW/(name+'.png'))
    bpy.ops.render.render(write_still=True)

full=(0,0,.83)
for title,pos in [('Front',(0,-4,1.04)),('Rear',(0,4,1.04)),
                  ('Left',(4,0,1.02)),('Right',(-4,0,1.02))]:
    shot(title,pos,full,1.88)
shot('Portrait',(-2.1,-4.1,1.19),full,1.91,'Idle',11)
shot('Face',(-.34,-2.5,1.61),(0,-.046,1.476),.36)
shot('Hair',(-.63,-2.1,1.85),(0,-.025,1.557),.31)
shot('Jacket',(-1.1,-2.3,1.32),(0,-.028,1.113),.76)
shot('Cargo',(-.79,-2.3,.76),(0,-.013,.517),.90)
shot('Sneakers',(-.66,-1.42,.39),(0,-.05,.115),.47)
shot('Glove',(-1.18,-1.54,1.11),(-.45,-.217,.981),.35)
for name,clip,frame in [('Running','Sprint',8),('Jumping','Rise',9),('Landing','Land',5)]:
    shot(name,(-2.8,-3.3,1.0),full,1.89,clip,frame)
for mode,modes in [('Dormant',()),('Awakened',('Awakened',)),('FluxEdge',('Awakened','FluxEdge')),
                   ('AdaptiveArmor',('Armor','FluxEdge','Awakened')),('IonSurge',('Ion',)),
                   ('MassField',('Mass',)),('Overdrive',tuple(power))]:
    shot(mode,(-1.63,-3.2,1.43),(-.12,0,1.14),1.16,active=modes)
for i in range(3):
    scene.render.resolution_x=650
    scene.render.resolution_y=800
    shot('_LOD'+str(i),(-1.72,-3.04,1.10),full,1.91,lod=i)
scene.render.resolution_x=1000
scene.render.resolution_y=1120
wire=[]
for obj in lods[0].objects:
    mod=obj.modifiers.new('Review wireframe','WIREFRAME')
    mod.thickness=.00055
    wire.append((obj,mod))
shot('Wireframe',(-1.63,-3.4,1.04),full,1.86)
for obj,mod in wire:obj.modifiers.remove(mod)
