"""Export the street review's companion modules and simplified floor collision."""
import sys
from pathlib import Path
import bpy

sys.path.insert(0,str(Path(__file__).resolve().parent))
from build_architecture_collection import ART, solid, loft, chamfer, face, mesh_objects, export

bpy.ops.wm.read_factory_settings(use_empty=True)
OUT=ART/'StreetV2'
scene=bpy.context.scene
scene.unit_settings.system='METRIC'
modules=[]

def write(name, design):
    collection=bpy.data.collections.new(name)
    scene.collection.children.link(collection)
    design()
    objects=mesh_objects(collection)
    export(OUT/(name+'.fbx'),objects)
    modules.append(collection)

def lane(w,d=16):
    solid(0,0,-.15,w,d,.15,'Roof','Road surface')
    if w>7:
        for x in (-w/4,w/4):
            solid(x,0,.001,.095,2.45,.008,'Trim','Lane paint')
    for x in (-.12,.12):
        solid(x,0,.002,.075,d-.01,.009,'Sign','Centre paint')
    for x in (-w/2,w/2):
        solid(x,0,.02,.23,d,.13,'Concrete','Curb')

def crossing(t=False):
    solid(0,0,-.15,15.6,24,.15,'Roof','Main carriageway')
    solid(0 if not t else 7.5,0,-.149,26 if not t else 15,11,.15,'Roof','Cross carriageway')
    for y in (-6.91,6.91):
        for x in range(-7,8):
            solid(x*.95,y,.003,.57,2.10,.008,'Trim','Crosswalk paint')
    if not t:
        for x in (-8.6,8.6):
            for y in range(-4,5):
                solid(x,y,.003,1.95,.61,.008,'Trim','Crosswalk paint')

def curve():
    from math import cos,sin,pi
    radii=(13,20.2)
    for i in range(12):
        a,b=i*pi/24,(i+1)*pi/24
        near,far=radii
        face('Roof',[(near*cos(a),near*sin(a),0),(far*cos(a),far*sin(a),0),
                     (far*cos(b),far*sin(b),0),(near*cos(b),near*sin(b),0)],'Curved asphalt')
        r=16.6
        for delta in (-.085,.085):
            face('Sign',[((r+delta-.034)*cos(a),(r+delta-.034)*sin(a),.01),
              ((r+delta+.034)*cos(a),(r+delta+.034)*sin(a),.01),
              ((r+delta+.034)*cos(b),(r+delta+.034)*sin(b),.01),
              ((r+delta-.034)*cos(b),(r+delta-.034)*sin(b),.01)],'Curved centre paint')

def sidewalk():
    solid(0,0,-.10,4.2,8,.15,'Concrete','Sidewalk')
    solid(-2.08,0,.03,.25,8,.16,'Trim','Granite curb')
    solid(-1.37,0,.055,.72,1.22,.045,'Sign','Tactile panel')

def garage():
    slab=chamfer(38,28,2)
    for floor in range(7):
        z=floor*3.25
        if floor==0:
            loft(slab,slab,z,.27,'Concrete','Parking decks')
        else:
            opening=-11 if (floor-1)%2==0 else 11
            left,right=opening-2.02,opening+2.02
            for start,end in [(-18,left),(right,18)]:
                solid((start+end)*.5,0,z,end-start,16.1,.27,'Concrete','Deck around ramp opening')
            for y in (-10.91,10.91):
                solid(0,y,z,37.9,5.82,.27,'Concrete','Deck end platform')
        x=-11 if floor%2==0 else 11
        if floor<6:
            direction=1 if floor%2==0 else -1
            ramp(x,-8*direction,8*direction,z+.27,z+3.52,3.45,'Vehicle ramps')
        for sign in (-1,1):
            solid(0,sign*13.5,z+.26,36.2,.21,.68,'Concrete','Deck parapets')
    for x in (-12,0,12):
        for y in (-8,8):
            solid(x,y,0,.54,.54,22.75,'Concrete','Major columns')
    solid(0,0,0,5.3,7.2,22.75,'Concrete','Stair and lift core')

def ramp(x,y0,y1,z0,z1,width,key):
    a,b=x-width/2,x+width/2
    top=[(a,y0,z0),(b,y0,z0),(b,y1,z1),(a,y1,z1)]
    if y1<y0:top.reverse()
    bottom=[(u,v,z-.25) for u,v,z in top]
    face('Concrete',top,key)
    face('Concrete',bottom[::-1],key)
    for i in range(4):
        j=(i+1)%4
        face('Concrete',[bottom[i],bottom[j],top[j],top[i]],key)

def site():
    outline=chamfer(29,24,1)
    for floor in range(24):
        loft(outline,outline,floor*3.82,.27,'Concrete','Construction slabs')
    for x in (-14,-7,0,7,14):
        for y in (-11.4,0,11.4):
            solid(x,y,0,.54,.54,91.68,'Concrete','Major columns')
    solid(0,0,0,5.3,7.2,91.68,'Concrete','Core')

def stair():
    for i in range(8):
        solid(0,-1.15+i*.27,0,1.53,.28,.16*(i+1),'Concrete','Stair treads')

def mechanical():
    solid(0,0,0,3.4,.17,2.4,'Steel','Grille backing')
    for j in range(12):
        solid(0,-.11,.13+j*.18,3.25,.10,.054,'Bronze','Vent louvers')
    for x in (-1.68,1.68):
        solid(x,-.13,.03,.076,.17,2.34,'Trim','Grille frame')

def door(width,height,kind):
    window='Glass pale' if kind in ('Bronze','Trim') else 'Glass'
    for sign in (-1,1):
        x=sign*(width*.5-.065)
        solid(x,0,0,.14,.21,height,kind,'Door jambs')
        solid(sign*width*.25,.026,.14,width*.46,.10,height-.34,window,'Door glazing')
        solid(sign*.16,-.14,1.07,.048,.17,.47,kind,'Pull handles')
    for z in (.05,height-.65,height-.095):
        solid(0,-.06,z,width,.19,.10,kind,'Door transoms')
    solid(0,0,height-.66,width,.04,.51,'Glass pale','Transom glazing')
    solid(0,-.17,-.03,width+.16,.49,.10,'Trim','Threshold')

def hotel_window():
    door(1.72,2.38,'Bronze')
    solid(0,-.21,-.15,1.96,.58,.21,'Trim','Hotel window sill')

def shutter():
    solid(0,.05,.04,3.76,.26,3.29,'Steel','Loading shutter')
    for z in range(18):
        solid(0,-.12,.12+z*.173,3.67,.10,.052,'Bronze','Shutter slats')
    for x in (-1.94,1.94):
        solid(x,-.13,.02,.18,.36,3.47,'Concrete','Shutter guides')

def awning():
    ramp(0,-1.39,-.12,2.95,3.57,3.65,'Avenue awning')
    for x in (-1.72,1.72):
        solid(x,-1.32,.05,.09,.11,2.92,'Steel','Awning supports')

def condenser():
    solid(0,0,0,1.02,.61,.74,'Steel','Condensing unit')
    for j in range(6):
        solid(0,-.32,.12+j*.087,.91,.055,.039,'Trim','Grille slats')

def exterior_pipe():
    from build_architecture_collection import ellipse
    ring=ellipse(.17,.17)
    loft(ring,ring,0,3.2,'Steel','Drainpipe')
    for z in (.53,2.61):
        solid(0,.10,z,.26,.31,.081,'Bronze','Pipe clips')

def bench():
    for j in range(4):
        solid(0,-.28+j*.149,.46,1.74,.13,.06,'Bronze','Seat slats')
    for x in (-.63,.63):
        solid(x,0,.02,.07,.57,.45,'Steel','Bench legs')
        solid(x,.24,.46,.068,.12,.52,'Steel','Back supports')
    for z in (.63,.79,.92):
        solid(0,.25,z,1.74,.074,.104,'Bronze','Back slats')

for name,design in [
 ('Road_TwoLane',lambda:lane(7.2)),('Road_FourLane',lambda:lane(15.6)),('Road_Curved',curve),
 ('Road_FourWay',crossing),('Road_TJunction',lambda:crossing(True)),
 ('Road_Alley',lambda:solid(0,0,-.10,4.0,12,.14,'Roof','Alley')),
 ('Road_ParkingLane',lambda:(solid(0,0,-.07,2.45,10,.13,'Roof','Parking lane'),
                             solid(0,0,.001,2.39,.075,.009,'Trim','Bay line'))),
 ('Sidewalk_Section',sidewalk),('Entrance_Stairs',stair),
 ('Entrance_Ramp',lambda:ramp(0,-3,3,.01,.48,1.65,'Accessible ramp')),
 ('Mechanical_Grille',mechanical),('Window_Hotel',hotel_window),
 ('Entry_Office_Bronze',lambda:door(3.2,3.76,'Bronze')),
 ('Entry_Office_Glass',lambda:door(3.7,3.65,'Steel')),
 ('Entry_Apartment',lambda:door(1.77,2.79,'Trim')),
 ('Entry_Hotel',lambda:door(4.11,3.63,'Bronze')),
 ('Entry_Service',lambda:door(1.53,2.46,'Steel')),
 ('Entry_LoadingShutter',shutter),('Entry_Awning',awning),('AC_Window',condenser),
 ('Facade_Drainpipe',exterior_pipe),('Street_Bench',bench),

 ('Facade_LimestonePilaster',lambda:solid(0,0,0,.63,.48,3.72,'Trim','Pilaster')),
 ('Facade_ConcretePier',lambda:solid(0,0,0,.87,.82,4.03,'Concrete','Pier')),
 ('Facade_MetalFin',lambda:solid(0,0,0,.12,.49,4.1,'Steel','Fin')),
 ('Collision_HC_ARCH_017_Decks_Ramps',garage),('Collision_HC_ARCH_018_Floors',site)
]:
    write(name,design)
for index,collection in enumerate(modules):
    for obj in collection.objects:
        obj.location.x=25*(index%4)
        obj.location.y=32*(index//4)
bpy.context.preferences.filepaths.save_version=0
bpy.ops.wm.save_as_mainfile(filepath=str(OUT/'StreetV2_Modules.blend'),compress=True)
