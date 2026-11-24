"""Bake original metre-scale vehicle meshes to Unity FBX."""
from pathlib import Path
from math import cos, sin, pi
import bpy

OUT = Path("Assets/HelixCity/Art/Production/Vehicles").resolve()
OUT.mkdir(parents=True, exist_ok=True)
SPECS = [
    ("Meridian",4.57,1.82,1.47,.33,(.09,.22,.29)),
    ("Signal",4.47,1.81,1.49,.33,(.81,.52,.055)),
    ("Pioneer",4.71,1.95,1.75,.37,(.28,.065,.064)),
    ("Quay",5.02,1.99,2.20,.37,(.65,.64,.57)),
    ("Shuttle",6.21,2.17,2.50,.40,(.075,.34,.32)),
]

def material(name,color,metal=0,rough=.45):
    m=bpy.data.materials.new(name);m.diffuse_color=(*color,1);m.use_nodes=True
    node=m.node_tree.nodes.get('Principled BSDF')
    node.inputs['Base Color'].default_value=(*color,1)
    node.inputs['Metallic'].default_value=metal;node.inputs['Roughness'].default_value=rough
    return m

def object_mesh(name,points,faces,mat,smooth=False):
    mesh=bpy.data.meshes.new(name)
    mesh.from_pydata(points,[],faces);mesh.update()
    obj=bpy.data.objects.new(name,mesh);bpy.context.collection.objects.link(obj)
    mesh.materials.append(mat)
    uv=mesh.uv_layers.new(name="Surface")
    for poly in mesh.polygons:
        poly.use_smooth=smooth
        axis=max(range(3),key=lambda k:abs(poly.normal[k]))
        for loop_index in poly.loop_indices:
            v=mesh.vertices[mesh.loops[loop_index].vertex_index].co
            uv.data[loop_index].uv=tuple(v[i] for i in range(3) if i!=axis)
    return obj

def loft(name,sections,mat):
    points=[v for ring in sections for v in ring]; n=len(sections[0])
    faces=[tuple(reversed(range(n)))]
    for row in range(len(sections)-1):
        for i in range(n):
            k=(i+1)%n
            faces.append((row*n+i,row*n+k,(row+1)*n+k,(row+1)*n+i))
    faces.append(tuple(range((len(sections)-1)*n,len(sections)*n)))
    obj=object_mesh(name,points,faces,mat,True)
    bpy.context.view_layer.objects.active=obj;obj.select_set(True)
    bpy.ops.object.mode_set(mode='EDIT');bpy.ops.mesh.select_all(action='SELECT')
    bpy.ops.mesh.normals_make_consistent(inside=False);bpy.ops.object.mode_set(mode='OBJECT')
    obj.select_set(False)
    return obj

def section(y,w,z0,z1):
    # Shoulder, rocker and bonnet edges are eased by a multi-point transverse profile.
    return [(x*w,y,z0+z*(z1-z0)) for x,z in
        [(-.77,0),(-.94,.08),(-1,.34),(-1,.69),(-.93,.91),(-.80,1),(.80,1),(.93,.91),
         (1,.69),(1,.34),(.94,.08),(.77,0)]]

def bevel_box(name,center,dim,mat,bevel=.034):
    bpy.ops.mesh.primitive_cube_add(size=1,location=center)
    obj=bpy.context.object;obj.name=name;obj.dimensions=dim
    bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
    mod=obj.modifiers.new("Rounded edges","BEVEL");mod.width=bevel;mod.segments=3
    bpy.ops.object.modifier_apply(modifier=mod.name)
    obj.data.materials.append(mat)
    return obj

def wheel(label,center,radius,tire,alloy,detail):
    root=bpy.data.objects.new(label,None);bpy.context.collection.objects.link(root);root.location=center
    rings=[]
    for x,r in [(-.113,.81),(-.099,.96),(-.067,1),(.067,1),(.099,.96),(.113,.81)]:
        rings.append([(x,cos(a*2*pi/28)*radius*r,sin(a*2*pi/28)*radius*r) for a in range(28)])
    tire_mesh=loft("Rubber tire",rings,tire);tire_mesh.parent=root
    for side in (-1,1):
        rim=loft("Bead and alloy",[
            [(side*x,cos(i*2*pi/24)*radius*r,sin(i*2*pi/24)*radius*r) for i in range(24)]
            for x,r in [( .114,.72),(.131,.68),(.136,.60)]],alloy)
        rim.parent=root
        for spoke in range(6):
            a=spoke*pi/3
            obj=bevel_box("Alloy spoke",(side*.143,cos(a)*radius*.31,sin(a)*radius*.31),
                          (.016,radius*.55,.038),detail,.006)
            obj.rotation_euler.x=a;obj.parent=root
    return root

def build(index,spec):
    name,length,width,height,r,paint=spec
    bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete(use_global=False)
    lacquer=material("Paint",paint,.58,.25)
    glass=material("Tinted glass",(.081,.127,.156),.50,.21)
    rubber=material("Rubber",(.025,.028,.030),0,.92)
    black=material("Grille and seals",(.048,.052,.053),.21,.52)
    silver=material("Machined alloy",(.45,.46,.45),.78,.29)
    lamp=material("Headlight lens",(.71,.81,.94),.2,.19)
    tail=material("Tail light lens",(.61,.049,.043),.17,.3)
    L=length/2;W=width/2
    belt=[.87,.89,1.06,1.13,1.36][index]
    loft("Curved body panels",[section(y,W*w,z,belt+h) for y,w,z,h in
        [(-L,.79,.41,-.17),(-L+.12,.91,.30,-.11),(-L+.34,.98,.25,-.07),(-L+.86,1,.25,.015),
         (-L+1.34,.98,.24,.04),(0,.99,.24,.045),(L-1.05,.99,.25,.025),(L-.36,.96,.27,-.03),
         (L-.12,.90,.31,-.08),(L,.81,.39,-.13)]],lacquer)
    front=-L+(.97 if index<3 else .37)
    back=L-(.70 if index<2 else .19)
    rake=.50 if index<3 else .30
    rear_rake=.43 if index<3 else .10
    loft("Continuous tinted glazing",[
        section(front,W*.90,belt-.013,belt+.09),
        section(front+rake,W*.78,belt-.028,height-.052),
        section(back-rear_rake,W*.79,belt-.030,height-.046),
        section(back,W*.88,belt-.02,belt+.09)],glass)
    loft("Formed roof",[
        section(front+rake-.04,W*.76,height-.096,height-.063),
        section(front+rake+.06,W*.77,height-.082,height-.013),
        section(back-rear_rake-.065,W*.77,height-.082,height),
        section(back-rear_rake+.05,W*.76,height-.093,height-.063)],lacquer)
    bevel_box("Bumper intake",(0,-L-.012,belt-.30),(width*.50,.10,.16),black)
    bevel_box("Rear trim",(0,L+.01,.46),(width*.76,.10,.096),black)
    bevel_box("Registration backing",(0,L+.069,.57),(.37,.035,.11),silver,.012)
    for side in (-1,1):
        bevel_box("Raised headlamp",(side*W*.62,-L+.033,belt-.139),(.36,.18,.117),lamp,.047)
        bevel_box("Wraparound rear lamp",(side*W*.70,L-.014,belt-.122),(.30,.147,.13),tail,.046)
        bevel_box("Mirror",(side*(W+.038),front+rake+.02,belt+.16),(.203,.20,.103),lacquer,.035)
        bevel_box("Door sill",(side*(W-.009),.05,.422),(.038,length*.58,.06),black,.016)
        for y in (-.26,.77):
            bevel_box("Recessed handle",(side*(W-.011),y,belt-.096),(.036,.14,.034),silver,.013)
        for z in (-L*.59,L*.62):
            label="Wheel_"+("Front" if z<0 else "Rear")+("_L" if side<0 else "_R")
            wheel(label,(side*(W-.032),z,r),r,rubber,silver,black)
    if index==1:
        bevel_box("Taxi roof beacon",(0,0,height+.065),(.50,.24,.14),lamp)
    if index==3:
        bevel_box("Sliding cargo panel",(W-.145,back-.64,1.36),(.095,1.03,1.12),lacquer)
        bevel_box("Sliding cargo panel",(-W+.145,back-.64,1.36),(.095,1.03,1.12),lacquer)
    def join_parts(objects,name):
        if not objects: return
        bpy.ops.object.select_all(action='DESELECT')
        for obj in objects: obj.select_set(True)
        bpy.context.view_layer.objects.active=objects[0]
        bpy.ops.object.join()
        objects[0].name=name
    for pivot in [obj for obj in bpy.context.scene.objects if obj.type=='EMPTY']:
        join_parts([obj for obj in pivot.children if obj.type=='MESH'],pivot.name+" rim and tire")
    join_parts([obj for obj in bpy.context.scene.objects if obj.type=='MESH' and not obj.parent],"Coachwork")
    for source in [obj for obj in bpy.context.scene.objects if obj.type=='MESH']:
        if source.name != "Coachwork" and not source.parent: continue
        lod=source.copy();lod.data=source.data.copy()
        bpy.context.collection.objects.link(lod)
        lod.name=source.name+" LOD1"
        bpy.ops.object.select_all(action='DESELECT')
        lod.select_set(True);bpy.context.view_layer.objects.active=lod
        decimate=lod.modifiers.new("Traffic distance budget","DECIMATE")
        decimate.ratio=.27
        bpy.ops.object.modifier_apply(modifier=decimate.name)
    count=0
    for obj in bpy.context.scene.objects:
        if obj.type=='MESH': obj.data.calc_loop_triangles();count+=len(obj.data.loop_triangles)
    print(name,count,"triangles")
    bpy.ops.export_scene.fbx(filepath=str(OUT/f"{name}.fbx"),object_types={'MESH','EMPTY'},
        axis_forward='-Z',axis_up='Y',apply_unit_scale=True,add_leaf_bones=False,bake_anim=False)

for i,spec in enumerate(SPECS):
    build(i,spec)
