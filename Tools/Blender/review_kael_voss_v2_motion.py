"""Render Kael V2 motion checks and save editable animation blocking.

The source character actions remain unmodified. The separate motion review stores
crossfades and blocking takes on the same 64-bone skeleton.
"""
from math import floor, radians, sin, pi
from pathlib import Path

import bpy
from mathutils import Quaternion, Vector

ROOT=Path.cwd()
OUT=ROOT/'Assets/HelixCity/Art/Production/Characters/HC_CHAR_001_V2'
VIDEO=ROOT/'Screenshots/KaelVossV2/Motion'
VIDEO.mkdir(parents=True,exist_ok=True)
bpy.ops.wm.open_mainfile(filepath=str(OUT/'HC_CHAR_001_V2_KaelVoss.blend'))
scene=bpy.context.scene
rig=bpy.data.objects['CharacterRig']
rig.data.pose_position='POSE'
camera=scene.camera
camera.location=(-3.0,-3.9,1.34)
camera.rotation_euler=(Vector((0,-.03,.97))-camera.location).to_track_quat('-Z','Y').to_euler()
camera.data.ortho_scale=2.22
fps=18
scene.render.fps=fps
scene.render.resolution_x=476
scene.render.resolution_y=506
scene.render.resolution_percentage=100
if hasattr(scene.eevee,'taa_render_samples'):
    scene.eevee.taa_render_samples=8

source={name:bpy.data.actions[name] for name in ('Idle','Walk','Jog','Sprint','Rise','Fall','Land')}
bones={p.name.split(':')[-1]:p for p in rig.pose.bones}
identity=Quaternion()
channels=('Hips','Spine','Spine1','Spine2','Head','LeftArm','RightArm','LeftForeArm','RightForeArm',
          'LeftHand','RightHand','LeftUpLeg','RightUpLeg','LeftLeg','RightLeg','LeftFoot','RightFoot')
snapshots={}

def evaluate_clip(name):
    if name in snapshots:
        return snapshots[name]
    action=source[name]
    rig.animation_data.action=action
    a,b=(round(n) for n in action.frame_range)
    poses=[]
    for frame in range(a,b+1):
        scene.frame_set(frame)
        poses.append({key:bones[key].rotation_quaternion.copy() for key in channels})
    snapshots[name]=poses
    return poses

def sample(name,phase):
    frames=evaluate_clip(name)
    point=max(0,min(1,phase))*(len(frames)-1)
    i=floor(point)
    return {part:frames[i][part].slerp(frames[min(i+1,len(frames)-1)][part],point-i) for part in channels}

def mix(a,b,x):
    return {part:a[part].slerp(b[part],x) for part in channels}

def edit_pose(pose, angles):
    result=pose.copy()
    for part,(angle,axis) in angles.items():
        local=bones[part].bone.matrix_local.to_3x3().inverted()@Vector(axis)
        result[part]=Quaternion(local,radians(angle))@result[part]
    return result

def eased(t):
    return t*t*(3-2*t)

def new_action(name,frames):
    old=bpy.data.actions.get(name)
    if old:bpy.data.actions.remove(old)
    action=bpy.data.actions.new(name)
    action.use_fake_user=True
    rig.animation_data.action=action
    for frame,pose,lift,lateral in frames:
        for key in channels:
            item=bones[key]
            item.rotation_mode='QUATERNION'
            item.rotation_quaternion=pose[key]
            item.keyframe_insert(data_path='rotation_quaternion',frame=frame,group=item.name)
        hips=bones['Hips']
        hips.location=hips.bone.matrix_local.to_3x3().inverted()@Vector((lateral,0,lift))
        hips.keyframe_insert(data_path='location',frame=frame,group=hips.name)
    return action

def crossfade(first,second):
    result=[]
    for i in range(1,37):
        target=eased(max(0,min(1,(i-9)/12)))
        phase1=(i/21)%1
        phase2=((i-9)/18)%1
        result.append((i,mix(sample(first,phase1),sample(second,phase2),target),0,0))
    return result

def jump():
    result=[]
    for i in range(1,44):
        if i<9:
            p=mix(sample('Idle',.3),sample('Land',.38),eased((i-1)/8))
            lift=-.058*sin((i-1)/8*pi/2)
        elif i<19:
            t=(i-9)/10
            p=mix(sample('Land',.38),sample('Rise',t),eased(t))
            lift=.36*sin(t*pi/2)
        elif i<32:
            t=(i-19)/13
            p=mix(sample('Rise',1),sample('Fall',t),eased(t))
            lift=.36*(1-t*t)
        else:
            t=(i-32)/11
            p=sample('Land',t)
            lift=-.085*sin(pi*t)
        result.append((i,p,lift,0))
    return result

def oversprint():
    result=[]
    for i in range(1,33):
        t=eased(min(1,(i-1)/15))
        p=mix(sample('Jog',(i*.056)%1),sample('Sprint',(i*.084)%1),t)
        p=edit_pose(p,{'Spine':(12*t,(1,0,0)),'Spine1':(5*t,(1,0,0)),
                       'Head':(-6*t,(1,0,0))})
        result.append((i,p,.035*t*abs(sin(i*.57)),0))
    return result

def wallrun():
    result=[]
    for i in range(1,32):
        t=(i-1)/30
        contact=eased(min(1,t*4))
        p=edit_pose(sample('Sprint',(i*.086)%1),{'Spine':(19*contact,(0,1,0)),
          'LeftArm':(38*contact,(1,0,0)),'LeftForeArm':(-20*contact,(1,0,0)),
          'RightArm':(-21*contact,(0,0,1)),'Head':(-14*contact,(0,1,0))})
        result.append((i,p,.42*t,.11*contact))
    return result

def dash():
    start=sample('Rise',.55)
    travel=edit_pose(sample('Fall',.4),{'Spine':(29,(1,0,0)),'Spine1':(14,(1,0,0)),
        'Head':(-11,(1,0,0)),'LeftArm':(-21,(1,0,0)),'RightArm':(-27,(1,0,0)),
        'LeftLeg':(19,(1,0,0)),'RightLeg':(-15,(1,0,0))})
    recovery=sample('Land',.46)
    frames=[]
    for i in range(1,34):
        t=(i-1)/32
        pose=mix(start,travel,eased(min(1,t*3))) if t<.55 else mix(travel,recovery,eased((t-.55)/.45))
        frames.append((i,pose,.28*sin(t*pi),.5*eased(t)-.19))
    return frames

def transformation():
    idle=sample('Idle',.2)
    charge=edit_pose(idle,{'Spine':(12,(1,0,0)),'RightArm':(33,(1,0,0)),
        'RightForeArm':(-29,(1,0,0)),'Head':(-12,(1,0,0)),'LeftLeg':(-9,(1,0,0))})
    return [(i,mix(idle,charge,sin(pi*(i-1)/44)**1.2),-.045*sin(pi*(i-1)/44),0)
            for i in range(1,46)]

takes=[
    ('Idle_to_Walk',crossfade('Idle','Walk')),
    ('Walk_to_Jog',crossfade('Walk','Jog')),
    ('Jog_to_Sprint',crossfade('Jog','Sprint')),
    ('Super_Sprint_Blocking',oversprint()),
    ('Jump_and_Land',jump()),
    ('Wall_Run_Blocking',wallrun()),
    ('Air_Dash_Blocking',dash()),
    ('Flux_Formation_Blocking',transformation()),
]
actions={name:new_action(name,frames) for name,frames in takes}

for obj in bpy.data.collections['Adaptive Flux visual modules'].objects:
    obj.hide_set(False)
    obj.hide_render=True
    # Use object visibility keys over a short sequential reveal for the Flux take.
    obj.keyframe_insert(data_path='hide_render',frame=1)
    if obj.name.startswith('Branching copper'):
        activation=8
    elif obj.name.startswith(('Flux','Segmented','Copper crescent')):
        activation=15
    elif obj.name.startswith(('Asymmetric','Layered','Armor copper')):
        activation=23
    elif obj.name.startswith('Cyan'):
        activation=27
    else:
        activation=31
    obj.keyframe_insert(data_path='hide_render',frame=activation-1)
    obj.hide_render=False
    obj.keyframe_insert(data_path='hide_render',frame=activation)
    obj.keyframe_insert(data_path='hide_render',frame=37)
    obj.hide_render=True
    obj.keyframe_insert(data_path='hide_render',frame=41)

# Keep the supplied renderable material and skinned geometry for the videos.
scene.render.image_settings.file_format='FFMPEG'
scene.render.ffmpeg.format='MPEG4'
scene.render.ffmpeg.codec='H264'
scene.render.ffmpeg.constant_rate_factor='MEDIUM'
forms=bpy.data.collections['Adaptive Flux visual modules']
rig.animation_data.action=actions['Flux_Formation_Blocking']
scene.frame_start=1
scene.frame_end=45
scene.frame_set(1)
bpy.context.preferences.filepaths.save_version=0
bpy.ops.wm.save_as_mainfile(filepath=str(OUT/'KaelV2_MotionReview.blend'),compress=True)
for name,frames in takes:
    forms.hide_render=name!='Flux_Formation_Blocking'
    rig.animation_data.action=actions[name]
    scene.frame_start=1
    scene.frame_end=len(frames)
    scene.frame_set(1)
    scene.render.filepath=str(VIDEO/(name+'.mp4'))
    bpy.ops.render.render(animation=True)
    print('VIDEO',name,len(frames),flush=True)
