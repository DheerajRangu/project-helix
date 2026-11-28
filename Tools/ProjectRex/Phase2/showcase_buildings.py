"""Thirty original Bazaar Avenue building designs and their modular elevations."""
from dataclasses import dataclass
import math
from random import Random

from showcase_geometry import *

@dataclass(frozen=True)
class Design:
    name: str
    style: str
    floors: int
    depth: float
    wall: int
    front: int
    roof: str
    sign: int = -1

DESIGNS=[
 Design('Mango courtyard house','courtyard',2,14,IVORY,WOOD,'terrace'),
 Design('Sangam tiled residence','gable',2,13,JADE,ROSE,'gable'),
 Design('Darpan corner house','angled',3,14,OCHRE,WOOD,'garden'),
 Design('Kalyani veranda house','veranda',2,16,IVORY,CERAMIC,'gable'),
 Design('Neela Clinic','clinic',4,17,IVORY,JADE,'service',4),
 Design('Banyan shared apartments','balcony',5,18,OCHRE,ROSE,'tanks'),
 Design('Old Mill workers apartments','arcade',5,19,BRICK,JADE,'solar'),
 Design('Mango Court apartments','terraced',6,18,JADE,CERAMIC,'garden',5),
 Design('Kaveri modern apartments','fins',7,18,CEMENT,GLASS,'solar'),
 Design('Swarna Chai corner','tea',3,15,ROSE,JADE,'tanks',1),
 Design('Nila Grocer','market',4,19,JADE,CERAMIC,'service',2),
 Design('Kadal Guest House','hotel',6,21,OCHRE,WOOD,'garden',6),
 Design('Pavani atrium lodge','gallery',5,17,IVORY,MAROON,'tanks',6),
 Design('Gulmohar restaurant','restaurant',3,17,BRICK,TEAL,'terrace',0),
 Design('Harbour textiles arcade','arcade',4,20,ROSE,WOOD,'tanks',0),
 Design('Konda fabrication workshop','workshop',2,17,CEMENT,IRON,'sawtooth',7),
 Design('Canal cycle repair','shed',2,13,JADE,IRON,'shed',7),
 Design('Lotus merchants bank','bank',5,19,CEMENT,ALLOY,'service',2),
 Design('Marigold community school','school',4,20,OCHRE,CERAMIC,'solar'),
 Design('Indigo offices','fins',6,18,JADE,ALLOY,'service'),
 Design('Rudra chamber offices','bay',7,20,IVORY,SHADE,'tanks'),
 Design('Gulmohar shopping arcade','podium',5,20,BRICK,TEAL,'service',0),
 Design('Canal corner supermarket','market',3,17,OCHRE,JADE,'solar',2),
 Design('Kadal thali house','restaurant',4,15,ROSE,WOOD,'garden',1),
 Design('Neela diagnostics annex','clinic',3,14,JADE,IVORY,'service',4),
 Design('Mango lane construction','construction',5,17,CEMENT,IRON,'crane'),
 Design('Civic infill under construction','construction',6,18,BRICK,IRON,'tanks'),
 Design('Peepal stepped apartments','terraced',6,20,ROSE,ALLOY,'garden'),
 Design('Sangam mixed use row','balcony',5,19,IVORY,JADE,'terrace',2),
 Design('Konda electrical workshop','workshop',3,16,BRICK,SHUTTER,'sawtooth',7),
]
def storeys(d):
    return [(3.82 if level==0 else 2.96+.09*((level+d.floors)%3)) for level in range(d.floors)]

def band(mesh,y,z,span,h,tile,depth=.25):
    count=max(1,math.ceil(span/3.4))
    w=span/count
    for i in range(count):
        mesh.box(-span*.5+(i+.5)*w,y,z,w-.002,depth,h,tile)

def pane(mesh,x,y,z,w,h,d,geo,tile):
    mesh.plate(x,y+.073,z,w,h,tile)
    if not geo: return
    frame=WOOD if d.style in {'courtyard','veranda','gable','gallery'} else IRON
    for ox in (-w*.5,w*.5):
        mesh.box(x+ox,y+.02,z-.06,.085,.27,h+.12,frame)
    for oz in (-.037,h):
        mesh.box(x,y+.018,z+oz,w+.12,.26,.052,frame)
    mesh.box(x,y-.068,z-.145,w+.27,.42,.095,CEMENT)
    mesh.box(x,y+.04,z+h*.57,w,.11,.055,frame)
    if w>1.2: mesh.box(x-.12*w,y+.052,z,.047,.085,h,frame)
    if d.wall in (OCHRE,BRICK) and w<1.45:
        for j in range(3): mesh.box(x+(j-1)*w*.22,y-.015,z,.024,.045,h*.73,IRON)

def balcony(mesh,x,y,z,w,seed,detail):
    mesh.box(x,y-.46,z-.16,w+.41,1.03,.18,CEMENT)
    mesh.box(x,y-.948,z+.68,w+.39,.064,.071,IRON)
    for side in (-1,1):
        mesh.box(x+side*(w*.5+.17),y-.49,z,.058,.97,.77,IRON if not detail else IRON)
    posts=4 if detail else 2
    for i in range(posts):
        mesh.box(x+(i/(posts-1)-.5)*w,y-.945,z-.008,.044,.045,.72,IRON)
    if detail and seed%3==1:
        a=x-.42
        mesh.beam((a,y-.849,z+.47),(a+.72,y-.86,z+.48),.008,IRON,count=4,cap=False)
        for i,tile in enumerate((TEAL,MAROON,IVORY)):
            mesh.plate(a+.22*i,y-.881,z+.18-.045*i,.15,.28,tile)

def canopy(mesh,x,y,z,w,depth,tile,detail):
    strips=7 if detail else 3
    for i in range(strips):
        a=x+w*(i/strips-.5)
        b=x+w*((i+1)/strips-.5)
        sag=.025*math.sin(i*3.7+w)
        fabric=tile if i%4!=3 else IVORY
        mesh.face(((a,y-depth,z-.27+sag),(b,y-depth,z-.27-sag),(b,y,z),(a,y,z)),fabric)
        mesh.plate((a+b)*.5,y-depth-.009,z-.39+sag,b-a,.13,fabric)
        if detail:
            mesh.beam((a,y,z-.014),(a,y-depth,z-.285+sag),.018,IRON,count=4,cap=False)

def front_floor(mesh,signs,d,w,face,near,seed):
    style=d.style
    if style in {'courtyard','gable','angled','veranda'}:
        band(mesh,face+.16,0,w,.42,CEMENT,.31)
        pane(mesh,-w*.31,face+.02,1.04,1.18,1.43,d,near,SHADE)
        pane(mesh,w*.27,face+.02,1.10,1.38,1.38,d,near,GLASS)
        mesh.box(w*.08,face-.02,.32,1.24,.27,2.26,d.front)
        mesh.box(w*.08,face-.31,.0,1.82,.65,.21,CEMENT)
        canopy(mesh,w*.08,face,2.94,2.74,.69,MAROON,near)
        if style in {'veranda','courtyard'}:
            for x in (-w*.39,0,w*.39): mesh.box(x,face-.65,.21,.19,.21,2.58,d.front)
            mesh.box(0,face-.49,2.74,w-.50,1.12,.19,WOOD)
        return
    if style in {'workshop','shed'}:
        mesh.box(0,face+.08,0,w,.36,.38,CEMENT)
        mesh.box(-w*.17,face+.033,.24,w*.57,.18,2.61,SHUTTER)
        for x in (-w*.48,w*.14,w*.44): mesh.box(x,face-.01,.20,.18,.32,2.82,d.front)
        pane(mesh,w*.29,face+.05,.84,w*.22,1.63,d,near,SHADE)
    else:
        stores=3 if w>9.8 and style not in ('clinic','hotel','bank') else 2
        span=w/stores
        for i in range(stores):
            x=(i+.5-stores*.5)*span
            mesh.box(x,face+.18,.19,span-.16,.25,2.69,d.front)
            if (i+seed)%5==3 and style in {'tea','restaurant','market','podium','arcade'}:
                mesh.box(x,face+.004,.27,span-.41,.16,2.33,SHUTTER)
            else:
                pane(mesh,x-.13,face-.067,.46,span-.51,2.18,d,near,SHADE if i%2 else GLASS)
                if near:
                    mesh.box(x+.23*span,face-.188,.39,.055,.075,2.26,IRON)
                    mesh.box(x-.41*span,face-.103,.20,.116,.23,2.67,d.front)
                    if (i+seed)%3==1: mesh.box(x,face-.30,.21,span-.46,.45,.54,CERAMIC)
            if near and style in {'tea','restaurant','market','arcade','podium','workshop'}:
                canvas=(TEAL,MAROON,SAFFRON)[(i+seed)%3]
                canopy(mesh,x,face-.053,2.67,span-.15,1.16+.20*((seed+i)%2),canvas,True)
            if style in {'clinic','bank','hotel','school','gallery','podium'}:
                mesh.box(x,face-.14,0,span-.40,.42,.16,CEMENT)
                mesh.box((i-stores*.5)*span+.16,face-.36,.12,.22,.35,2.93,CEMENT if i%2 else d.front)
    if d.sign>=0:
        mesh.box(0,face-.04,3.00,w-.47,.28,.59,d.front)
        signs.plate(0,face-.187,3.035,w-.54,.48,d.sign)
    else:
        mesh.box(0,face-.015,3.03,w-.19,.26,.27,CEMENT)
    if near and style in {'hotel','bank','clinic'}:
        mesh.box(0,face-.61,2.91,w*.73,1.37,.15,ALLOY)
        mesh.box(0,face-.81,2.876,w*.38,.26,.034,LAMP)

def wall(mesh,signs,d,w,face,levels,side,near,seed):
    front=side==0
    if front: front_floor(mesh,signs,d,w,face,near,seed)
    else:
        band(mesh,face+.10,0,w,.48,CEMENT)
        band(mesh,face+.10,.49,w,levels[0]-.49,d.wall)
        if near:
            for i in range(max(2,round(w/3.9))):
                x=(i+.5)*w/max(2,round(w/3.9))-w*.5
                pane(mesh,x,face-.047,.78,min(1.50,w*.16),1.70,d,near,SHADE)
    floor=levels[0]
    for i,h in enumerate(levels[1:],1):
        setback=(i-2)*.35 if d.style in {'terraced','hotel'} and i>2 and front else (.35 if d.style=='podium' and i>=2 and front else 0)
        face_y=face+setback
        count=max(2,round(w/(2.68 if d.style not in ('workshop','market','fins') else 3.05)))
        pitch=w/count
        low=.48 if d.style in {'fins','bay','bank','hotel','clinic'} else .72
        ph=min(h-low-.42,1.78 if d.style in {'balcony','terraced','gable','arcade'} else 2.12)
        band(mesh,face_y+.075,floor,w,low,d.wall)
        band(mesh,face_y+.083,floor+low+ph,w,h-low-ph,d.wall)
        for j in range(count):
            x=(j+.5)*pitch-w*.5
            outer=min(pitch-.50,2.03 if d.style in {'bank','fins','bay','hotel','workshop','school'} else 1.62)
            panel=(pitch-outer)*.5
            if d.style=='construction' and front and j%3!=seed%3:
                mesh.box(x-pitch*.5+.12,face+.17,floor,.22,.49,h,CEMENT)
                if near: mesh.beam((x-pitch*.38,face-.26,floor),(x+pitch*.40,face-.26,floor+h),.032,IRON,5,cap=False)
                continue
            for sign in (-1,1): mesh.box(x+sign*(outer*.5+panel*.5),face_y+.08,floor+low,panel-.003,.28,ph,d.wall)
            tile=GLASS if (i+j*3+seed+side)%5<2 else SHADE
            if d.style=='school' and near and front:
                for l in range(4): mesh.box(x+(l-1.5)*.35,face_y-.02,floor+low,.021,.041,ph,IRON)
            pane(mesh,x,face_y+.015,floor+low,outer,ph,d,near and (front or i%2==1),tile)
            if front and d.style in {'balcony','terraced','gallery','veranda','hotel','courtyard','angled'} and (j+i+seed)%4!=0:
                balcony(mesh,x,face_y,floor+low,outer,seed+j+i,near)
            elif near and (i+j+side+seed)%7==2:
                mesh.box(x+.24,face_y-.23,floor+low-.38,.59,.41,.31,CEMENT)
                for f in range(4): mesh.box(x+.24,face_y-.442,floor+low-.32+f*.05,.45,.022,.015,IRON)
        if front and d.style in {'fins','bank','gallery'}:
            for j in range(count+1): mesh.box(-w*.5+j*pitch,face_y-.037,floor,.095,.29,h,d.front)
        if near and (front or side==2):
            band(mesh,face_y-.025,floor+.038,w,.086,CEMENT,.25)
        floor+=h
    if near:
        pipe=w*.5-.22
        mesh.beam((pipe,face-.143,.30),(pipe,face-.143,floor+.49),.038,IRON,6,cap=False)
        for level in (1.4,3.8,floor*.48,floor*.72):
            mesh.box(pipe,face-.126,level,.097,.144,.058,ALLOY)

def rooftop(mesh,d,w,depth,h,near,seed,access):
    mesh.box(0,0,h-.11,w+.14,depth+.14,.21,PITCH)
    parapet=.48 if access else .69+.11*(seed%2)
    mesh.box(0,-depth*.5,h+.10,w+.11,.18,parapet,CEMENT)
    for side in (-1,1):
        if not access: mesh.box(side*w*.5,0,h+.10,.18,depth,parapet,d.wall)
        else:
            mesh.box(side*w*.5,-depth*.29,h+.10,.18,depth*.42,parapet,d.wall)
            mesh.box(side*w*.5,depth*.28,h+.10,.18,depth*.44,parapet,d.wall)
    if not access: mesh.box(0,depth*.5,h+.10,w+.11,.20,parapet,d.wall)
    else:
        for a,b in ((-w*.5,2.00),(3.42,w*.5)):
            if b>a: mesh.box((a+b)*.5,depth*.5,h+.10,b-a,.20,parapet,d.wall)
    if d.roof in {'gable','shed','sawtooth'}:
        ridge=.98 if d.roof=='gable' else .58
        mesh.face(((-w*.49,-depth*.47,h+.23),(0,-depth*.47,h+.23+ridge),(0,depth*.47,h+.23+ridge),(-w*.49,depth*.47,h+.23)),ROSE if d.roof=='gable' else SHUTTER)
        mesh.face(((0,-depth*.47,h+.23+ridge),(w*.49,-depth*.47,h+.23),(w*.49,depth*.47,h+.23),(0,depth*.47,h+.23+ridge)),ROSE if d.roof=='gable' else SHUTTER)
    if not access:
        mesh.box(-w*.19,depth*.18,h+.10,2.22,2.68,1.95,d.wall)
        mesh.box(-w*.19,depth*.18,h+2.055,2.44,2.87,.18,CEMENT)
    if d.roof!='gable':
        cx,cy=w*.27,depth*.26
        mesh.box(cx,cy,h+.10,1.67,1.60,.21,CEMENT)
        mesh.beam((cx,cy,h+.31),(cx,cy,h+1.35),.68,PLASTIC,12 if near else 8)
        for dz in (.49,1.15): mesh.beam((cx,cy,h+dz),(cx,cy,h+dz+.061),.691,IRON,12 if near else 8)
        if near:
            mesh.beam((cx+.28,cy-.40,h+1.38),(cx+.28,cy-.90,h+1.38),.031,ALLOY)
            mesh.beam((cx+.28,cy-.90,h+1.38),(cx+.28,cy-.90,h+.16),.031,ALLOY)
    if not near: return
    if d.roof in {'solar','terrace','service','garden'}:
        for i in range(2):
            x=w*.16+i*1.13
            mesh.face(((x-.49,-.56,h+.47),(x+.49,-.56,h+.47),(x+.49,.86,h+.77),(x-.49,.86,h+.77)),GLASS)
            for sx in (-1,1): mesh.beam((x+sx*.41,.76,h+.09),(x+sx*.41,.76,h+.74),.025,IRON)
    if d.roof in {'service','tanks','crane'}:
        mesh.box(-.9,-depth*.19,h+.10,1.49,1.49,.50,ALLOY)
        mesh.beam((-.85,-depth*.19,h+.61),(-.85,-depth*.19,h+.655),.47,IRON,12)
        mesh.box(-.9,-depth*.19+1.18,h+.22,.56,1.75,.51,ALLOY)
    if d.roof in {'terrace','garden','tanks'}:
        for side in (-1,1): mesh.beam((side*1.67,-depth*.28,h+.10),(side*1.67,-depth*.28,h+1.64),.039,IRON)
        mesh.beam((-1.67,-depth*.28,h+1.56),(1.67,-depth*.28,h+1.56),.007,IRON,4,cap=False)
        for i,t in enumerate((IVORY,SAFFRON,TEAL,MAROON)):
            mesh.plate(-1.12+i*.62,-depth*.28-.017,h+1.05-.068*(i%2),.41,.50,t)
    if d.roof!='gable' and seed%3!=0:
        x,y=-w*.29,-depth*.29
        mesh.beam((x,y,h+.10),(x,y,h+.81),.044,IRON)
        mesh.ellipsoid(x,y,h+.84,.34,.12,.37,ALLOY,10,4)

def building(d,width,near,seed,access=False):
    mesh=Batch(); signs=Batch(sign=True)
    w,depth=width,d.depth
    levels=storeys(d); h=sum(levels)
    if d.style=='construction':
        floor=0
        for level in levels:
            mesh.box(0,0,floor,w-.16,depth-.21,.22,CEMENT)
            floor+=level
        for x in (-w*.43,0,w*.43):
            for y in (-depth*.39,0,depth*.39):
                mesh.box(x,y,0,.32,.32,h,CEMENT)
    else:
        mesh.box(0,0,0,w-.37,depth-.49,h,d.wall)
    if d.style in ('courtyard','bay','clinic','angled'):
        mesh.box(w*.18,depth*.5+.26,.0,w*.37,2.36,min(h,7.50),d.wall)
        mesh.box(w*.18,depth*.5+.26,min(h,7.50),w*.41,2.48,.18,CEMENT)
    for i in range(4):
        mesh.rotation=signs.rotation=i*math.tau/4
        span,face=(depth,-w*.5) if i%2 else (w,-depth*.5)
        if near:
            wall(mesh,signs,d,span,face,levels,i,True,seed)
        else:
            mesh.plate(0,face,.03,span,h-.032,d.wall)
            if i==0: front_floor(mesh,signs,d,span,face,False,seed)
            base=levels[0]
            count=max(2,round(span/3.13))
            for level,height in enumerate(levels[1:],1):
                for j in range(count):
                    x=(j+.5-count*.5)*span/count
                    mesh.plate(x,face-.02,base+.68,min(1.68,span/count-.63),1.79,
                               (SHADE,GLASS,SHADE)[(level+j+seed)%3])
                if i==0 and d.style in ('balcony','terraced','hotel','gallery'):
                    mesh.box(0,face-.30,base+.38,span-.13,.71,.13,CEMENT)
                base+=height
    mesh.rotation=signs.rotation=0
    rooftop(mesh,d,w,depth,h,near,seed,access)
    if d.style in {'angled','bay','gallery'}:
        for i in range(1,d.floors):
            z=sum(levels[:i])
            mesh.box(w*.28,-depth*.5-.14,z,w*.26,.61,.23,CEMENT)
            if near: mesh.box(w*.28,-depth*.5-.29,z+.23,w*.22,.095,1.68,GLASS)
    if d.style=='construction' and near:
        for x in (-w*.42,0,w*.42):
            mesh.beam((x,-depth*.5-.88,.08),(x,-depth*.5-.88,h+.7),.046,IRON)
        for i in range(d.floors):
            z=.36+sum(levels[:i+1])
            mesh.box(0,-depth*.5-.62,z,w-.30,.58,.11,WOOD)
            mesh.beam((-w*.44,-depth*.5-.90,z+.85),(w*.44,-depth*.5-.90,z+.85),.031,IRON)
    return mesh,signs,h+.10
