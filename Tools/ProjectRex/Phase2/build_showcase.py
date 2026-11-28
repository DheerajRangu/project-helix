"""Author and export the exact Bazaar Avenue Phase 2 meshes used by Unity."""
from array import array
from collections import defaultdict
import gzip
import json
import math
from pathlib import Path
from random import Random
import struct
import sys

import bpy
from mathutils import Vector
from mathutils.geometry import normal

sys.path.insert(0,str(Path(__file__).parent))
sys.dont_write_bytecode=True
from showcase_buildings import DESIGNS, building, storeys
from showcase_geometry import *
from showcase_street import STALLS, VEHICLES, street_pole, cable, drain, market_stall, tree, vehicle

ROOT=Path(__file__).resolve().parents[3]
ART=ROOT/'Assets/ProjectRex/Art'
BUILD=ART/'Buildings'
SCREEN=ROOT/'Screenshots/ProjectRex/Phase2'
SCREEN.mkdir(parents=True,exist_ok=True)
SOURCE=Path(__file__).parent/'BazaarAvenue_Phase2.blend'
plan=json.loads((ROOT/'Assets/ProjectRex/Data/Rudrapur.json').read_text())
rng=Random(692133)
bpy.ops.wm.read_factory_settings(use_empty=True)
scene=bpy.context.scene

ORIGIN_X,ORIGIN_Y,ORIGIN_Z=960,4,-350
# This axis basis matches RexLayout.At and the existing live road.
def local(x,z,y=0):
    return (x-ORIGIN_X,-z+ORIGIN_Z,y)
def world(p):
    return (p[0]+ORIGIN_X,p[2]+ORIGIN_Y,ORIGIN_Z-p[1])

groups={}
def group(id,x,z):
    if id not in groups:
        groups[id]=dict(id=id,x=x,z=z,near=Batch(),sign=Batch(sign=True),far=Batch(),farSign=Batch(sign=True),collision=Batch(),boxes=[])
    return groups[id]
meshes={}
manifest=dict(version=2,groups=[],vehicles=[],buildings=[],removedPlots=[],westMarket=True)
used=[]
def record_box(g, p, scale):
    x,y,z=world(p)
    if min(scale)<=0:raise ValueError((p,scale))
    g['boxes'].append(dict(x=x,y=y,z=z,sx=scale[0],sy=scale[1],sz=scale[2]))

def terrain_rect(mesh,x,y,z,w,d,tile):
    mesh.face(((x-w/2,y-d/2,z),(x+w/2,y-d/2,z),(x+w/2,y+d/2,z),(x-w/2,y+d/2,z)),tile)

assignment={
    -1:(0,1,5,2,18,16,14,25,9,13,6,7,23,17,27),
    1:(4,3,24,29,8,20,26,12,10,22,11,28,19,21,15),
}
access_rows={6,7}
slot_id=0
market_entry_z=None
for side in (-1,1):
    index=0
    for begin,end,count,tag in [(-558,-473,8,'south'),(-458,-384,7,'north')]:
        gaps=[.70]*(count-1)
        if side<0 and tag=='north': gaps[4]=3.25
        weights=[1+.27*math.sin((k+1)*1.9+side) for k in range(count)]
        widths=[(end-begin-sum(gaps))*val/sum(weights) for val in weights]
        cursor=begin
        prior=None
        for i,width in enumerate(widths):
            design_index=assignment[side][index]
            design=DESIGNS[design_index]
            access=side==-1 and design_index in access_rows
            if access and design_index==7:
                from dataclasses import replace
                design=replace(design,floors=5)
            middle=cursor+width/2
            g_id=('west' if side<0 else 'east')+'_'+tag+('_A' if middle<-500 else '_B')
            g=group(g_id,969 if side>0 else 951,middle)
            x=960+side*(8.73+design.depth/2)
            pos=local(x,middle,.086)
            angle=-side*math.pi/2
            house,sign,height=building(design,width,True,design_index,access)
            far,far_sign,_=building(design,width,False,design_index,access)
            for id,batch in [('near',house),('sign',sign),('far',far),('farSign',far_sign)]:
                g[id].append(batch,pos,angle)
            bodyHeight=sum(storeys(design))+.1
            record_box(g,(pos[0],pos[1],pos[2]+bodyHeight/2),(design.depth,bodyHeight,width))
            # The house model and its exported module retain an independently editable origin.
            meshes[f'arch_{design_index+1:02d}']=(house,'solid')
            meshes[f'arch_{design_index+1:02d}_far']=(far,'solid')
            if sign.faces: meshes[f'arch_{design_index+1:02d}_sign']=(sign,'sign')
            if far_sign.faces: meshes[f'arch_{design_index+1:02d}_farSign']=(far_sign,'sign')
            rear_extension=1.19 if design.style in ('courtyard','bay','clinic','angled') else .3
            bounds=(x-design.depth/2-(rear_extension if side<0 else .3),
                    x+design.depth/2+(rear_extension if side>0 else .3),cursor-.19,cursor+width+.19)
            if rear_extension>.3:
                record_box(g,(pos[0]+side*(design.depth*.5+.26),pos[1]-side*width*.18,pos[2]+min(bodyHeight,7.5)*.5),
                           (2.36,min(bodyHeight,7.5),width*.37))
            used.append(bounds)
            manifest['buildings'].append(dict(id=f'REX-BLD-{design_index+1:02d}',name=design.name,
                style=design.style,floors=design.floors,width=round(width,3),depth=design.depth,height=round(height,3),
                x=x,z=middle,access=access))
            if access:
                # Access ramps use the same stepping envelope as the authored concrete switchbacks.
                # Run along the rear service side, plus an opening into the flat roof.
                back=x+side*(design.depth/2)
                tgroup=g
                stair=tgroup['near']
                ramps=tgroup['collision']
                rise=height/10
                for flight in range(10):
                    z0=middle-2.13 if flight%2==0 else middle+1.33
                    z1=middle+1.33 if flight%2==0 else middle-2.13
                    lane=back+side*(.79 if flight%2==0 else 1.94)
                    for tread in range(12):
                        z=z0+(z1-z0)*(tread+.5)/12
                        stair.box(*local(lane,z,.086+(flight+(tread+1)/12)*rise-.114),.98,.313,.114,CEMENT)
                    p0=local(lane,z0,.086+flight*rise);p1=local(lane,z1,.086+(flight+1)*rise)
                    a,b=(p0,p1) if p0[1]<p1[1] else (p1,p0)
                    ramps.face(((a[0]-.49,a[1],a[2]),(a[0]+.49,a[1],a[2]),
                                (b[0]+.49,b[1],b[2]),(b[0]-.49,b[1],b[2])),CEMENT)
                    for outward in (-.50,.50):
                        rail_a=(p0[0]+outward,p0[1],p0[2]+.81);rail_b=(p1[0]+outward,p1[1],p1[2]+.81)
                        stair.beam(rail_a,rail_b,.034,IRON,6)
                        stair.beam((rail_b[0],rail_b[1],p1[2]),rail_b,.027,IRON,6)
                    deckz=z1+( .52 if flight%2==0 else -.52)
                    deckx=back+side*1.28
                    top=.086+(flight+1)*rise
                    if flight==9:
                        deckx=back+side*.62
                    stair.box(*local(deckx,deckz,top-.13),2.72,1.07,.13,CEMENT)
                    terrain_rect(ramps,*local(deckx,deckz,top),2.72,1.07,CEMENT)
                g['far'].box(*local(back+side*1.29,middle-2.64,.086+height-.12),2.57,1.08,.16,CEMENT)
                if prior is not None:
                    # A local joint between neighboring decks avoids a forced jump at the access route.
                    last_end,last_height,last_x=prior
                    midx=(last_x+x)/2
                    zmid=(last_end+cursor)/2
                    deck=(height+last_height)*.5+.096
                    for entry in (g['near'],g['far']):
                        entry.box(*local(midx,zmid,deck-.14),1.62,cursor-last_end+.44,.14,ALLOY)
                    terrain_rect(ramps,*local(midx,zmid,deck),1.62,cursor-last_end+.44,CEMENT)
                prior=(cursor+width,height,x)
            else:
                prior=None
            if side<0 and tag=='north' and i==4: market_entry_z=cursor+width+gaps[i]/2
            cursor+=width+(gaps[i] if i<len(gaps) else 0)
            index+=1;slot_id+=1
assert len(manifest['buildings'])==30
assert market_entry_z is not None
used.append((927,950.90,market_entry_z-1.45,market_entry_z+1.45))
manifest['marketEntranceZ']=market_entry_z

for i,plot in enumerate(plan['plots']):
    w,d=plot['width'],plot['depth']
    if plot['yaw']%180: w,d=d,w
    overlaps=lambda box: (plot['x']+w*.5+.72>box[0] and plot['x']-w*.5-.72<box[1]
        and plot['z']+d*.5+.72>box[2] and plot['z']-d*.5-.72<box[3])
    if any(overlaps(b) for b in used):
        manifest['removedPlots'].append(i)

def court_detail():
    g=group('gulmohar_market',903,-400)
    for name,detail in [('near',True),('far',False)]:
        batch=g[name]
        signs=g['sign' if detail else 'farSign']
        # Court surface and one connected central passage from the original road.
        for j in range(8):
            for i in range(10):
                terrain_rect(batch,*local(875.5+i*5.62,-417.5+j*4.49,.054),5.62,4.49,PAVERS if (i+j)%7 else CEMENT)
        for row in range(2):
            for i in range(12):
                x=879+i*3.92+(row%2)*.43
                z=-410.3+row*10.21+.35*math.sin(i*3.17+row)
                type_index=(i+row*3)%10
                mesh=market_stall(type_index,93+i*8+row,detail)
                angle=(0 if row%2==0 else math.pi)+.051*math.sin(row+i*2.1)
                batch.append(mesh,local(x,z,.054),angle)
                if detail: record_box(g,local(x,z,.48),(2.61,.88,1.01))
        for j in range(6):
            x,z=875+j*9.8,-402+math.sin(j*3.2)*.34
            if detail:
                terrain_rect(batch,*local(x,z,.058),3.81,.94,PAVERS)
                batch.box(*local(x,z-1.15,.057),1.36,.43,.46,WOOD)
        for i,(x,z) in enumerate(((876,-419),(922,-418),(876,-383),(920,-383),(930,-390))):
            batch.append(tree(53+i*2,detail),local(x,z,.0))
        for i in range(8):
            terrain_rect(batch,*local(926+i*2.75,market_entry_z,.065),2.75,2.62,PAVERS)
        base=local(927,market_entry_z,.05)
        batch.box(base[0],base[1]-2.38,base[2],.21,.26,3.49,IRON)
        batch.box(base[0],base[1]+2.38,base[2],.21,.26,3.49,IRON)
        batch.box(base[0],base[1],base[2]+3.15,.29,5.24,.65,JADE)
        for flip in (0,math.pi):
            origin=Vector((base[0]+(.152 if flip==0 else -.152),base[1],base[2]+3.23))
            signs.origin=origin;signs.rotation=math.pi/2+flip
            signs.plate(0,0,0,5.11,.46,0)
            signs.origin=Vector();signs.rotation=0
        if detail:
            for x,z in [(922,-413),(922,-393),(889,-411),(899,-392)]:
                v=local(x,z,.07)
                batch.beam(v,(v[0],v[1],v[2]+3.64),.064,IRON,8)
                batch.ellipsoid(v[0],v[1],v[2]+3.69,.128,.128,.082,LAMP,9,4)
            for j in range(19):
                x=879.1+j*2.32
                z=-405.74+math.sin(j*.34)*1.02
                y=local(x,z)[1]
                h=3.67+.38*math.cos(j*.43)
                batch.ellipsoid(x-960,y,h,.044,.044,.068,LAMP,7,3)
                if j>0:
                    prev=local(x-2.32,-405.74+math.sin((j-1)*.34)*1.02,3.67+.38*math.cos((j-1)*.43))
                    cable(batch,prev,(x-960,y,h+.044),.13,False)
        for x,z,key,yaw in ((930,-407,'scooter',.09),(929,-413,'motorcycle',.13),(928.1,-395.5,'auto',3.0)):
            batch.append(vehicle(key,detail),local(x,z,.06),yaw)
            if detail:
                w,h,l,_,_=VEHICLES[key]
                record_box(g,local(x,z,.06+h/2),(w,h,l))
court_detail()

for south,begin,end in [(True,-559,-502),(False,-497,-386)]:
    g=group('avenue_start' if south else 'avenue_market',960,(begin+end)/2)
    for key,detail in [('near',True),('far',False)]:
        b=g[key]
        for ind,z in enumerate(range(begin+8,end-4,18)):
            y=local(960,z)[1]
            for side in (-1,1):
                bx=side*(8.23 if ind%2 else 8.40)
                street_pole(b,bx,y,.19,detail)
                drain(b,side*6.16,y-1.18,.088)
                if detail and ind%3==1:
                    b.box(bx+side*.46,y-1.21,.185,.33,.32,.57,IRON)
                    b.box(bx+side*.46,y-1.21,.758,.37,.36,.049,ALLOY)
            for wire in (-.21,-.076,.115):
                cable(b,(-8.25,y+wire,6.69),(8.26,y+wire,6.69),.66+abs(wire)*.75,detail)
            if ind%2==0 and abs(z+466)>11:
                b.append(tree(ind+4,detail),(-8.50 if ind%4 else 8.5,y+3,.19))
            if detail:
                for k in range(2):
                    cx=(-1 if ind%2 else 1)*(2.1+k*1.85)
                    patch=[]
                    for corner in range(8):
                        theta=corner*math.tau/8
                        patch.append((cx+math.cos(theta)*(.75+.12*k),y+3.7+math.sin(theta)*(1.59+k*.31),.091))
                    b.face(patch,PITCH if k==0 else ASPHALT)
                    points=[(cx+.24*j+.06*math.sin(j*4.9+ind),y+5.0+.37*j+.09*math.sin(j*3.1),.092) for j in range(6)]
                    for a,c in zip(points,points[1:]):
                        b.face(((a[0]-.012,a[1],a[2]),(a[0]+.012,a[1],a[2]),
                                (c[0]+.010,c[1],c[2]),(c[0]-.010,c[1],c[2])),RUBBER)
        if not south:
            for x,z in ((951.58,-465.8),(968.49,-465.8)):
                px,py,pz=local(x,z,.198)
                b.beam((px,py,pz),(px,py,pz+4.0),.086,IRON,9)
                b.box(px,py,pz+3.12,.43,.39,.91,IRON)
                for i,t in enumerate((RED,LAMP,JADE)):
                    b.ellipsoid(px,py-.23,pz+3.25+i*.26,.104,.048,.09,t,9,3)
        for z,side in [(-530,-1),(-484,1),(-421,-1)]:
            if not begin<z<end: continue
            x=side*7.65
            y=local(960,z)[1]
            b.box(x,y,.185,.96,3.96,.090,CEMENT)
            b.box(x,y+.04,2.58,1.42,4.19,.13,ALLOY)
            for dy in (-1.9,1.9): b.beam((x+side*.55,y+dy,.20),(x+side*.55,y+dy,2.68),.049,IRON,8)
            b.box(x+side*.43,y,.62,.39,3.2,.13,WOOD)
            signage=g['sign' if detail else 'farSign']
            signage.origin=Vector((x-side*.70,y,2.19))
            signage.rotation=-side*math.pi/2
            signage.plate(0,0,0,3.44,.37,3)
            signage.origin=Vector();signage.rotation=0

for kind,spec in VEHICLES.items():
    w,h,l,_,_=spec
    mesh=vehicle(kind,True); proxy=vehicle(kind,False)
    meshes['veh_'+kind]=(mesh,'solid')
    meshes['veh_'+kind+'_far']=(proxy,'solid')
    manifest['vehicles'].append(dict(id=kind,mesh='veh_'+kind,far='veh_'+kind+'_far',width=w,height=h,length=l))
for g in groups.values():
    entry={k:g[k] for k in ('id','x','z','boxes')}
    for suffix,kind in [('near','solid'),('far','solid'),('sign','sign'),('farSign','sign'),('collision','collision')]:
        mesh=g[suffix]
        entry[suffix]=''
        if mesh.faces:
            entry[suffix]=g['id']+'_'+suffix
            meshes[entry[suffix]]=(mesh,kind)
    manifest['groups'].append(entry)

def write_payload(path, items, global_space):
    report={}
    with gzip.open(path,'wb',compresslevel=6) as file:
        file.write(b'RXP2')
        file.write(struct.pack('<I',len(items)))
        for id,(batch,kind) in items:
            name=id.encode('ascii')
            v=array('f'); t=array('I')
            isVehicle=id.startswith(('veh_','arch_'))
            for face in batch.faces:
                verts=[batch.points[k] for k in face]
                n=normal(verts)
                if n.length_squared<.1: raise ValueError(f'{id} has a zero normal near {verts[0]}')
                for idx in face:
                    p=batch.points[idx]
                    a,b,c=p[0],p[2],-p[1]
                    if global_space and not isVehicle:
                        a+=ORIGIN_X;b+=ORIGIN_Y;c+=ORIGIN_Z
                    v.extend((a,b,c,n[0],n[2],-n[1],*batch.uv[idx]))
                for i in range(1,len(face)-1):
                    t.extend((face[0],face[i],face[i+1]))
            file.write(struct.pack('<H',len(name)))
            file.write(name)
            file.write(struct.pack('<II',len(v)//8,len(t)))
            file.write(v.tobytes());file.write(t.tobytes())
            report[id]=dict(vertices=len(v)//8,triangles=len(t)//3,material=kind)
    return report

runtime=[(k,v) for k,v in meshes.items() if not k.startswith(('arch_','veh_'))]
vehicles=[(k,v) for k,v in meshes.items() if k.startswith('veh_')]
library=[(k,v) for k,v in meshes.items() if k.startswith('arch_')]
manifest['geometry']=write_payload(BUILD/'BazaarAvenue_Scene.bytes',runtime,True)
manifest['vehicleGeometry']=write_payload(ART/'Vehicles/BazaarVehicles.bytes',vehicles,False)
manifest['libraryGeometry']=write_payload(BUILD/'BazaarArchitecture.bytes',library,False)
stalls=[(f'stall_{kind.replace(" ","_")}',(market_stall(i,93+i,True),'solid')) for i,kind in enumerate(STALLS)]
vegetation=[(f'roadside_tree_{i+1}',(tree(i+51,True),'solid')) for i in range(3)]
power,utility,wires=Batch(),Batch(),Batch()
street_pole(power,0,0,0,True)
drain(utility,0,0,0)
cable(wires,(-8,0,6.65),(8,0,6.65),.8,True)
drivewear=Batch()
terrain_rect(drivewear,0,0,.0,1.76,3.35,PITCH)
for folder,file_name,items in [('StreetProps','BazaarStalls',stalls),('Vegetation','BazaarTrees',vegetation),
    ('Infrastructure','BazaarUtility',[('service_pole',(power,'solid')),('storm_drain',(utility,'solid')),('span_wires',(wires,'solid'))]),
    ('Decals','BazaarRoadWear',[('asphalt_repair',(drivewear,'solid'))])]:
    manifest[file_name]=write_payload(ART/folder/(file_name+'.bytes'),items,False)
(BUILD/'BazaarAvenue_Layout.json').write_text(json.dumps(manifest,indent=2)+'\n')
print(f"EXPORTED {len(manifest['buildings'])} designs, {len(groups)} streamed batches and {len(vehicles)//2} vehicles",flush=True)

# Materialized Blender source for visual review and an interoperable FBX library.
exec(compile((Path(__file__).parent/'showcase_review.py').read_text(), 'showcase_review.py','exec'))
