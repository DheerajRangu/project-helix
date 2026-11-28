"""Generate Phase 3 assets and previews from the preserved Phase 2 source scene."""
from array import array
import gzip
import json
import math
from pathlib import Path
import struct
import sys
from random import Random

import bpy
from mathutils import Vector
from mathutils.geometry import normal

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[2]
sys.dont_write_bytecode=True
sys.path.insert(0,str(HERE.parent/'Phase2'))
sys.path.insert(0,str(HERE))
from showcase_geometry import *
from showcase_street import STALLS
from neighborhood_stock import stock
from neighborhood_vehicles import fleet, rounded_normals
from neighborhood_blocks import market_infill, alley_service

ART = ROOT/'Assets/ProjectRex/Art'
OUT = ART/'Phase3'
SCREENS = ROOT/'Screenshots/ProjectRex/Phase3'
plan = json.loads((ART/'Buildings/BazaarAvenue_Layout.json').read_text())
buildings = {b['id']: b for b in plan['buildings']}
# Each fixture faces the existing avenue from its assigned plot.
SHOPS = [
    (6, 'groceries', 'Neelam Kirana', 'नीलम किराना', 'నీలం కిరాణా', TEAL),
    (5, 'medical', 'Jeevan Medicals', 'जीवन दवा भंडार', 'జీవన్ మెడికల్స్', JADE),
    (10, 'tea', 'Swarna Chai', 'स्वर्ण चाय', 'స్వర్ణ టీ', MAROON),
    (14, 'restaurant', 'Kaveri Mess', 'कावेरी भोजनालय', 'కావేరి భోజనశాల', ROSE),
    (9, 'bakery', 'Copper Oven Bakery', 'कॉपर ओवन बेकरी', 'కాపర్ ఓవెన్ బేకరీ', OCHRE),
    (21, 'mobile', 'Bharat Mobile Repair', 'भारत मोबाइल मरम्मत', 'భారత్ మొబైల్ రిపేర్', TEAL),
    (13, 'electronics', 'Ravi Electronics', 'रवि इलेक्ट्रॉनिक्स', 'రవి ఎలక్ట్రానిక్స్', IRON),
    (11, 'clothing', 'Gulmohar Cloth House', 'गुलमोहर वस्त्र भंडार', 'గుల్మోహర్ వస్త్రాలయం', MAROON),
    (23, 'tailor', 'Asha Tailors', 'आशा दर्ज़ी', 'ఆశా టైలర్స్', JADE),
    (7, 'barber', 'Naveen Hair Salon', 'नवीन हेयर सैलून', 'నవీన్ హెయిర్ సెలూన్', TEAL),
    (17, 'hardware', 'Konda Hardware', 'कोंडा हार्डवेयर', 'కొండ హార్డ్‌వేర్', OCHRE),
    (18, 'supermarket', 'Mango Square Market', 'मैंगो स्क्वायर सुपरमार्केट', 'మ్యాంగో స్క్వేర్ సూపర్‌మార్కెట్', JADE),
    (20, 'stationery', 'Aakriti Stationery', 'आकृति स्टेशनरी', 'ఆకృతి స్టేషనరీ', TEAL),
    (24, 'eatery', 'Annapurna Tiffins', 'अन्नपूर्णा नाश्ता गृह', 'అన్నపూర్ణ టిఫిన్స్', MAROON),
]
STALL_SIGNS = [
    ('Fresh Vegetables','ताज़ी सब्ज़ियाँ','తాజా కూరగాయలు'),
    ('Seasonal Fruit','मौसमी फल','సీజనల్ పండ్లు'),
    ('Flowers & Garlands','फूल और मालाएँ','పూలు, దండలు'),
    ('Tea & Biscuits','चाय और बिस्कुट','టీ, బిస్కెట్లు'),
    ('Hot Snacks','गरम नाश्ता','వేడి చిరుతిండి'),
    ('Textiles & Sandals','कपड़े और चप्पलें','బట్టలు, చెప్పులు'),
    ('Fresh Fish','ताज़ी मछली','తాజా చేపలు'),
    ('Spices & Groceries','मसाले और किराना','మసాలాలు, కిరాణా'),
    ('Daily Papers','दैनिक अख़बार','దినపత్రికలు'),
    ('Batteries & Repairs','बैटरी और मरम्मत','బ్యాటరీలు, రిపేర్లు'),
    ('Gulmohar Service Lane','गुलमोहर सेवा गली','గుల్మోహర్ సర్వీస్ వీధి'),
]
SIGN_ROWS = len(SHOPS)+len(STALL_SIGNS)


class SignBatch(Batch):
    def __init__(self):
        super().__init__(sign=True)

    def face(self, points, tile, uv=None):
        super().face(points, 0, uv)
        offset = len(points)
        for i in range(len(self.uv)-offset,len(self.uv)):
            u,v=self.uv[i]
            self.uv[i]=(u,(SIGN_ROWS-1-tile+(v*8-7))/SIGN_ROWS)


def pos(x,z,y=0):
    return (x-960,-z-350,y)


def frontage(kind,tile,index,width,open_shop,near):
    mesh, sign=Batch(),SignBatch()
    skin=(CERAMIC,BRICK,CEMENT,IVORY,WOOD,ALLOY)[index%6]
    mesh.box(0,.15,0,width,.26,3.49,skin)
    mesh.box(0,-.22,.06,width,.37,.12,CEMENT)
    mesh.box(0,-.16,2.96,width,.45,.49,tile)
    sign.plate(0,-.388,3.01,width*.93,.36,index)
    wall_y = -.245
    for x in (-width*.47,width*.47):
        mesh.box(x,wall_y,.19,width*.063,.32,2.74,skin)
    for x in (-width*.30,width*.35):
        mesh.box(x,-.207,2.655,.32,.31,.083,LAMP)
    if open_shop:
        display=width*.35
        mesh.box(-width*.103,-.035,.19,width*.61,.29,2.66,SHADE)
        mesh.box(width*.315,-.053,.19,width*.24,.30,2.67,GLASS)
        mesh.box(width*.315,-.216,.19,.035,.04,2.64,ALLOY)
        mesh.box(width*.286,-.256,1.10,.116,.053,.02,ALLOY)
        mesh.box(-width*.143,-.27,.19,display*1.35,.48,.73,tile)
        mesh.box(-width*.143,-.29,.90,display*1.44,.51,.061,ALLOY if kind in ('tea','medical','bakery') else WOOD)
        if kind in ('mobile','electronics','medical','bakery','barber'):
            mesh.box(-width*.243,-.219,1.38,.039,.18,1.33,ALLOY)
            mesh.box(-width*.064,-.219,1.38,.039,.18,1.33,ALLOY)
        if near:
            merchandise=Batch()
            stock(merchandise,kind,display*1.20,Random(227+index))
            mesh.append(merchandise,(-width*.143,-.32,.965))
            for level in range(2):
                y=-.188
                z=1.45+level*.47
                mesh.box(-width*.134,y,z,display*1.44,.22,.045,WOOD if index%2 else ALLOY)
                for i in range(12):
                    x=-width*.134+(i-5.5)*display*.113
                    pack=(SAFFRON,ROSE,IVORY,JADE,PAPER,TEAL)[(i+level*3+index)%6]
                    mesh.box(x,y,z+.045,display*.073,.10,.11+.026*((i+index)%4),pack)
            mesh.box(width*.42,-.20,2.36,.26,.31,.26,ALLOY)
            mesh.beam((width*.424,-.315,2.37),(width*.424,-.315,2.74),.014,IRON,6)
            if kind in ('groceries','supermarket','eatery','stationery'):
                for i in range(5):
                    x=-width*.375+i*.092
                    for j in range(4):
                        mesh.box(x,-.444,2.53-j*.105,.069,.031,.079,(YELLOW,RED,TEAL,PAPER)[(i+j)%4])
            if kind in ('clothing','tailor'):
                for i in range(4):
                    mesh.box(-width*.395+i*.145,-.399,2.01,.102,.047,.53-.034*i,(ROSE,TEAL,IVORY,SAFFRON)[i])
    else:
        mesh.box(0,-.244,.19,width*.88,.15,2.71,SHUTTER)
        for i in range(19 if near else 3):
            mesh.box(0,-.326,.24+i*(.132 if near else .80),width*.86,.018,.018,IRON)
    if index%3!=1:
        # Short chajja above the footway leaves the sidewalk clear below.
        for i in range(6 if near else 2):
            panels=6 if near else 2
            a,b=width*(i/panels-.5),width*((i+1)/panels-.5)
            roof=(tile,IVORY,tile)[i%3]
            mesh.face(((a,-.91,2.53),(b,-.91,2.53),(b,-.30,2.77),(a,-.30,2.77)),roof)
            mesh.plate((a+b)/2,-.913,2.48,b-a,.05,roof)
    return mesh,sign


def export_meshes(path, meshes, absolute):
    stats={}
    with path.open('wb') as file, gzip.GzipFile(filename='',fileobj=file,mode='wb',compresslevel=6,mtime=0) as zipfile:
        zipfile.write(b'RXP2'+struct.pack('<I',len(meshes)))
        for name,batch in meshes.items():
            coords,indices=array('f'),array('I')
            rounded=rounded_normals(batch)
            curved=getattr(batch,'smooth_faces',())
            for index,face in enumerate(batch.faces):
                direction=normal([batch.points[i] for i in face])
                if direction.length_squared<.1:
                    raise ValueError(f'Invalid face in {name} near {batch.points[face[0]]}')
                for i in face:
                    x,y,z=batch.points[i]
                    world=(x+960,z+4,-y-350) if absolute else (x,z,-y)
                    n=rounded.get((x,y,z),direction) if index in curved else direction
                    coords.extend((*world,n.x,n.z,-n.y,*batch.uv[i]))
                for i in range(1,len(face)-1):
                    indices.extend((face[0],face[i],face[i+1]))
            label=name.encode('ascii')
            zipfile.write(struct.pack('<H',len(label))+label+struct.pack('<II',len(coords)//8,len(indices)))
            zipfile.write(coords.tobytes())
            zipfile.write(indices.tobytes())
            stats[name]={'vertices':len(coords)//8,'triangles':len(indices)//3}
    return stats


def roof_entry(id, adjacent):
    b,other=buildings[id],buildings[adjacent]
    gap=abs(b['z']-other['z'])-(b['width']+other['width'])/2
    roof=4.086+b['height']
    rear=b['x']-b['depth']/2
    toward=math.copysign(1,other['z']-b['z'])
    landing_x=(b['x']+other['x'])/2
    landing_z=b['z']+toward*(b['width']/2-.85)
    return dict(building=id,elevation=roof,landing=[landing_x,roof,landing_z],landingWidth=1.62,
                adjacent=adjacent,horizontalGap=round(gap,3),verticalDifference=other['height']-b['height'],
                climbableCandidate=[rear,roof-1.2,b['z']],grappleCandidate=[rear,roof+.28,b['z']],
                stairAccess=[rear-.79,4.086,b['z']-2.13],existingStairs=b['access'])


def generate():
    batches={}
    records={}
    for group in plan['groups']:
        key=group['id']
        batches[key]={lod:SignBatch() if 'Sign' in lod else Batch() for lod in ('near','nearSign','far','farSign','wet')}
        records[key]={k:group[k] for k in ('id','x','z')}
    shops=[]
    for index,(number,kind,name,hindi,telugu,tile) in enumerate(SHOPS):
        b=buildings[f'REX-BLD-{number:02}']
        side=1 if b['x']>960 else -1
        front=b['x']-side*b['depth']/2
        width=min(6.5,b['width']-.6)
        side_name='east' if side>0 else 'west'
        sector='south' if b['z']<-466 else 'north'
        group=batches[f'{side_name}_{sector}_'+('A' if b['z']<-500 else 'B')]
        for lod in ('near','far'):
            geom,sign=frontage(kind,tile,index,width,index not in (6,10),lod=='near')
            location=pos(front-side*.675,b['z'],.086)
            rotation=-side*math.pi/2
            group[lod].append(geom,location,rotation)
            group[lod+'Sign'].append(sign,location,rotation)
        shops.append(dict(building=b['id'],kind=kind,name=name,hindi=hindi,telugu=telugu,
                          x=front-side*.675,z=b['z'],width=width,open=index not in (6,10)))
    market=[]
    widths=(2.93,2.64,2.34,2.14,2.73,3.04,2.54,2.85,2.15,2.31)
    for row in range(2):
        for i in range(12):
            x=879+i*3.92+row*.43
            z=-410.3+10.21*row+.35*math.sin(i*3.17+row)
            angle=row*math.pi+.051*math.sin(row+i*2.1)
            index=(i+row*3)%10
            kind=STALLS[index]
            market_key='gulmohar_market'
            group=batches[market_key]
            counter=Batch()
            raised=kind in ('fruit','vegetables')
            if raised:
                counter.box(0,-.185,-.151,widths[index]*.91,.60,.151,WOOD)
            stock(counter,kind,widths[index]*.90,Random(98+i+row*12),market=True)
            group['near'].append(counter,pos(x,z,1.105 if raised else .946),angle)
            backdrop=Batch()
            backdrop.box(0,-.97,2.03,widths[index]*.86,.064,.16,WOOD)
            backdrop.box(0,.49,.41,widths[index]*.76,.36,.12,PLASTIC if index%3 else WOOD)
            # Local lamps and storage stay inside the original stall footprint.
            if i%2==0:
                backdrop.beam((-.24,-.48,2.29),(.22,-.48,2.29),.016,IRON,5)
                backdrop.box(0,-.49,2.25,.40,.059,.038,LAMP)
            sign=SignBatch()
            sign.plate(0,-1.006,2.044,widths[index]*.82,.131,len(SHOPS)+index)
            for lod in ('near','far'):
                group[lod].append(backdrop,pos(x,z,.054),angle)
                group[lod+'Sign'].append(sign,pos(x,z,.054),angle)
            market.append(dict(kind=kind,x=x,z=z,stockMesh=market_key+'_near'))
    infill,boxes=market_infill(batches['gulmohar_market'],pos)
    records['gulmohar_market']['boxes']=boxes
    for lod in ('near','far'):
        alley_service(batches['west_north_B'][lod],batches['west_north_B'][lod+'Sign'],pos,plan['marketEntranceZ'])
    rng=Random(8926)
    for side in (-1,1):
        for i in range(16):
            x=960+side*(5.2+rng.random()*.55)
            z=-543+i*9.73+rng.uniform(-.85,.85)
            a,b,c=pos(x,z,.104)
            width=rng.uniform(.25,.54)
            length=rng.uniform(.84,1.75)
            if abs(z+466)<10:
                continue
            mesh=batches['avenue_start' if z<-503 else 'avenue_market']['wet']
            rim=[]
            for j in range(20):
                angle=math.tau*j/20
                radius=1+.13*math.sin(angle*3+.3)+.08*math.sin(angle*7+i)
                rim.append((a+radius*width*math.cos(angle),b+radius*length*math.sin(angle),c))
            for j in range(len(rim)):
                mesh.face(((a,b,c),rim[j],rim[(j+1)%len(rim)]),PITCH)
    geometry, groups={},[]
    for key,lods in batches.items():
        if not any(mesh.faces for mesh in lods.values()):
            continue
        record=records[key]
        record['id']='Phase 3 '+record['id']
        for lod,batch in lods.items():
            if batch.faces:
                name=key+'_'+lod
                record['sign' if lod=='nearSign' else lod]=name
                geometry[name]=batch
        groups.append(record)
    vehicles={}
    models=fleet(vehicles,plan['vehicles'])
    manifest=dict(version=3,groups=groups,shops=shops,market=market,vehicles=models,infill=infill,
                  stallSigns=[dict(name=name,hindi=hi,telugu=te) for name,hi,te in STALL_SIGNS],
                  rooftops=[roof_entry('REX-BLD-07','REX-BLD-08'),roof_entry('REX-BLD-08','REX-BLD-07')])
    manifest['geometry']=export_meshes(OUT/'Neighborhood.bytes',geometry,True)
    manifest['vehicleGeometry']=export_meshes(OUT/'NeighborhoodFleet.bytes',vehicles,False)
    (OUT/'Neighborhood.json').write_text(json.dumps(manifest,indent=2,ensure_ascii=False)+'\n')
    print(f"Phase 3 exported {len(shops)} shops, {len(market)} stalls, {len(models)} vehicles",flush=True)
    return geometry,vehicles,manifest


if __name__=='__main__':
    geometry,vehicles,manifest=generate()
    if '--geometry-only' not in sys.argv:
        from neighborhood_review import review
        review(HERE,OUT,SCREENS,geometry,vehicles,manifest,sys.argv)
