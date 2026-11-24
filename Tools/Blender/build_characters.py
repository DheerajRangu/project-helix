"""Build clothed Helix humanoids from the official MPFB core data.

Blender --background --python build_characters.py
Requires the official MPFB extension to be installed and enabled.
"""
from pathlib import Path
from math import radians, sin, pi
import importlib

import bpy
from mathutils import Quaternion, Vector

OUT = Path("Assets/HelixCity/Art/Production/Characters").resolve()
OUT.mkdir(parents=True, exist_ok=True)
extension = next((name for name in bpy.context.preferences.addons.keys() if name.endswith(".mpfb")), None)
if extension is None:
    raise RuntimeError("Install and enable the official MPFB Blender extension before exporting.")
HumanService = importlib.import_module(extension + ".services.humanservice").HumanService
TargetService = importlib.import_module(extension + ".services.targetservice").TargetService

def tint(name, color, roughness):
    material = bpy.data.materials.new(name)
    material.diffuse_color = (*color, 1)
    material.use_nodes = True
    shader = material.node_tree.nodes.get("Principled BSDF")
    shader.inputs["Base Color"].default_value = (*color, 1)
    shader.inputs["Roughness"].default_value = roughness
    return material

def assign_clothes(body, height):
    colors = [
        ("Skin", (.43,.246,.167), .62),
        ("Charcoal jacket", (.065,.072,.08), .77),
        ("Cargo trousers", (.078,.083,.078), .86),
        ("Black boot leather", (.028,.031,.034), .52),
        ("Dark hair", (.045,.028,.020), .83),
        ("Shirt and zipper tape", (.028,.031,.033), .81),
        ("Oxblood seam", (.29,.044,.036), .68),
        ("Eye white", (.54,.48,.41), .39),
        ("Eye iris", (.047,.032,.022), .44),
    ]
    for name,color,roughness in colors:
        body.data.materials.append(tint(name,color,roughness))
    vertex_region={}
    for face in body.data.polygons:
        x,y,z=face.center
        z*=1.80/height
        # MPFB faces forward along negative Y. The clothing layer is fitted to the
        # actual UV-mapped torso and limbs, while hands and face keep the base mesh.
        if z < .13:
            slot=3
        elif z < .944:
            slot=2
        elif (z < 1.538 and abs(x)<.245) or (z < 1.523 and .21<=abs(x)<.421 and z>1.025):
            slot=1
            if y<-.06 and abs(x)<.042: slot=5 if abs(x)>.009 else 6
            if abs(x)>.39 and abs(z-1.34)<.025: slot=6
        elif z>1.684 and (y>-.065 or z>1.74):
            slot=4
        else:
            slot=0
        face.material_index=slot
        face.use_smooth=True
        for index in face.vertices:
            if slot in (1,2,3,5,6):
                vertex_region[index]=slot
    for vertex in body.data.vertices:
        slot=vertex_region.get(vertex.index)
        if slot is None: continue
        x,y,z=vertex.co
        garment=.009 if slot in (1,5,6) else .012
        wrinkle=sin(z*53 + abs(x)*17)*sin(y*39+z*8)*.003
        vertex.co += vertex.normal * (garment+wrinkle)
    return len(colors)

def trim_pocket(name, body, group, center, size, material):
    bpy.ops.mesh.primitive_cube_add(size=1,location=center)
    pocket=bpy.context.object
    pocket.name=name
    pocket.dimensions=size
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    bevel=pocket.modifiers.new("Rolled stitch edge", 'BEVEL')
    bevel.width=.009;bevel.segments=3
    bpy.ops.object.modifier_apply(modifier=bevel.name)
    pocket.data.materials.append(material)
    weight=pocket.vertex_groups.new(name=group)
    weight.add(list(range(len(pocket.data.vertices))),1,'REPLACE')
    armature=next(m.object for m in body.modifiers if m.type=='ARMATURE')
    mod=pocket.modifiers.new("Clothing skin", 'ARMATURE');mod.object=armature
    pocket.parent=armature
    pocket.matrix_parent_inverse=armature.matrix_world.inverted()

def eyes(body, rig):
    for side in ("Left", "Right"):
        name="mixamorig:"+side+"Eye"
        point=rig.matrix_world@rig.data.bones[name].head_local
        for part,radius,offset,slot,scale in (
            ("globe",.0145,-.012,7,(1,1,1)),("iris",.0063,-.0255,8,(1,.38,1))):
            bpy.ops.mesh.primitive_uv_sphere_add(segments=12,ring_count=8,radius=radius,
                location=point+Vector((0,offset,0)))
            eye=bpy.context.object; eye.name=side+" eye "+part
            eye.scale=scale
            for face in eye.data.polygons: face.use_smooth=True
            eye.data.materials.append(body.data.materials[slot])
            group=eye.vertex_groups.new(name=name)
            group.add(list(range(len(eye.data.vertices))),1,'REPLACE')
            eye.parent=rig
            eye.matrix_parent_inverse=rig.matrix_world.inverted()
            modifier=eye.modifiers.new("Eye skin",'ARMATURE')
            modifier.object=rig

def bake_actions(rig):
    bpy.context.scene.render.fps=30
    prefix="mixamorig:"
    def bone(name): return rig.pose.bones[prefix+name]
    axes={}
    for name in ("LeftArm","RightArm","LeftForeArm","RightForeArm","LeftUpLeg","RightUpLeg",
                 "LeftLeg","RightLeg","LeftFoot","RightFoot","Spine","Spine1","Head"):
        axes[name]=bone(name).bone.matrix_local.to_3x3().inverted()
    def rotate(name, angle, axis=(1,0,0)):
        bone(name).rotation_mode='QUATERNION'
        bone(name).rotation_quaternion=Quaternion(axes[name]@Vector(axis), radians(angle))
    def lower_arms(swing, forward, bend):
        for sign,side in ((1,"Left"),(-1,"Right")):
            arm=bone(side+"Arm")
            world_z=Vector((0,1,0))
            # The fitted base is already an A-pose. Lower the remaining angle.
            direction=arm.bone.tail_local-arm.bone.head_local
            down=1 if direction.x>0 else -1
            lower=Quaternion(axes[side+"Arm"]@world_z,radians(down*24))
            pump=Quaternion(axes[side+"Arm"]@Vector((1,0,0)),radians(sign*swing+forward))
            arm.rotation_mode='QUATERNION';arm.rotation_quaternion=pump@lower
            rotate(side+"ForeArm",bend)
    settings={"Idle":(60,0,0,0),"Walk":(30,28,37,16),"Jog":(23,46,61,44),
              "Sprint":(19,57,77,63),"Rise":(14,12,45,40),"Fall":(18,17,32,34),"Land":(12,8,53,48)}
    rig.animation_data_create()
    for state,(length,amplitude,knee,elbow) in settings.items():
        action=bpy.data.actions.new(state)
        action.use_fake_user=True
        rig.animation_data.action=action
        for frame in range(1,length+2,2):
            t=min(1,(frame-1)/length)
            phase=2*pi*t
            if state in ("Idle","Walk","Jog","Sprint"):
                swing=sin(phase)*amplitude
                lower_arms(-swing*.72, -(5 if amplitude else 0), -elbow if amplitude else 13)
                rotate("LeftUpLeg",swing);rotate("RightUpLeg",-swing)
                rotate("LeftLeg",-max(0,sin(phase+.7))*knee)
                rotate("RightLeg",-max(0,sin(phase+pi+.7))*knee)
                rotate("LeftFoot",3+sin(phase)*8 if amplitude else 0)
                rotate("RightFoot",3-sin(phase)*8 if amplitude else 0)
                rotate("Spine", 1+amplitude*.10+sin(phase)*1.3)
                rotate("Spine1", sin(phase)*amplitude*.075,(0,0,1))
                rotate("Head", -amplitude*.045+sin(phase)*1.2)
            else:
                impact=sin(t*pi) if state=="Land" else .72+.28*sin(t*pi/2)
                lower_arms(7, -20*impact, -elbow*impact)
                rotate("LeftUpLeg",amplitude*impact)
                rotate("RightUpLeg",amplitude*.58*impact)
                rotate("LeftLeg",-knee*impact);rotate("RightLeg",-knee*.74*impact)
                rotate("LeftFoot",12*impact);rotate("RightFoot",9*impact)
                rotate("Spine",9*impact);rotate("Spine1",0);rotate("Head",-4*impact)
            for name in axes: bone(name).keyframe_insert(data_path='rotation_quaternion',frame=frame,group=name)
        rig.animation_data.action=None
    for item in rig.pose.bones: item.rotation_quaternion=(1,0,0,0)

def build():
    bpy.ops.object.select_all(action='SELECT')
    bpy.ops.object.delete(use_global=False)
    defaults=TargetService.get_default_macro_info_dict()
    defaults.update(gender=.93, age=.37, muscle=.57, weight=.45, height=.55)
    body=HumanService.create_human(macro_detail_dict=defaults)
    body.name="Helix weighted humanoid"
    rig=HumanService.add_builtin_rig(body,"mixamo_unity")
    rig.name="CharacterRig"
    bpy.context.view_layer.objects.active=body
    bpy.ops.object.select_all(action='DESELECT')
    body.select_set(True)
    # Bake the morph and strip helper geometry before export. Skin weights live
    # on the retained vertices and continue to use the original armature.
    bpy.ops.object.shape_key_remove(all=True,apply_mix=True)
    for mod in list(body.modifiers):
        if mod.type=='MASK': bpy.ops.object.modifier_apply(modifier=mod.name)
    bpy.context.view_layer.update()
    body.data.update()
    start=min(v.co.z for v in body.data.vertices)
    end=max(v.co.z for v in body.data.vertices)
    print("Character height and floor",end-start,start)
    assign_clothes(body,end-start)
    eyes(body,rig)
    for sign,side in ((1,"Left"),(-1,"Right")):
        name=next((b.name for b in rig.data.bones if b.name.endswith(side+"UpLeg")),None)
        if name:
            x=rig.data.bones[name].head_local.x
            trim_pocket(side+" cargo flap",body,name,(x+sign*.061,-.09,.741*(end-start)/1.80),(.093,.040,.105),body.data.materials[2])
    for level,ratio in ((1,.29),(2,.105)):
        lod=body.copy()
        lod.data=body.data.copy()
        bpy.context.collection.objects.link(lod)
        lod.name=f"Helix weighted humanoid LOD{level}"
        bpy.ops.object.select_all(action='DESELECT')
        lod.select_set(True)
        bpy.context.view_layer.objects.active=lod
        decimate=lod.modifiers.new("Distance reduction", 'DECIMATE')
        decimate.ratio=ratio
        bpy.ops.object.modifier_apply(modifier=decimate.name)
    bpy.ops.object.select_all(action='DESELECT')
    body.select_set(True)
    bpy.context.view_layer.objects.active=body
    reduction=body.modifiers.new("Near render budget", 'DECIMATE')
    reduction.ratio=.71
    bpy.ops.object.modifier_apply(modifier=reduction.name)
    bake_actions(rig)
    meshes=[o for o in bpy.context.scene.objects if o.type=="MESH"]
    for obj in meshes:
        obj.data.calc_loop_triangles()
        print(obj.name,len(obj.data.loop_triangles),"triangles",len(obj.data.materials),"materials")
    bpy.context.preferences.filepaths.save_version=0
    bpy.ops.wm.save_as_mainfile(filepath=str(OUT.parents[4]/"Tools/Blender/HelixCharacter.blend"))
    bpy.ops.export_scene.fbx(filepath=str(OUT/"HelixCharacter.fbx"),object_types={'MESH','ARMATURE'},
        axis_forward='-Z',axis_up='Y',apply_unit_scale=True,add_leaf_bones=False,use_mesh_modifiers=True,
        bake_anim=True,bake_anim_use_nla_strips=False,bake_anim_use_all_actions=True,bake_anim_simplify_factor=.30)

build()
