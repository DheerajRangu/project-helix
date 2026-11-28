"""Modular bazaar stock for counters, shelving and street displays."""
from showcase_geometry import *


def tray(mesh, x, y, z, width, depth, tile=WOOD):
    mesh.box(x, y, z, width, depth, .035, tile)
    for side in (-1, 1):
        mesh.box(x+side*width*.48, y, z+.035, .026, depth, .085, tile)
        mesh.box(x, y+side*depth*.48, z+.035, width, .026, .085, tile)


def produce(mesh, x, y, z, kind, rng, count):
    tile = {'banana': YELLOW, 'mango': FRUIT, 'apple': RED, 'guava': GREENS,
            'orange': SAFFRON, 'tomato': RED, 'onion': ROSE, 'potato': OCHRE,
            'greens': GREENS, 'chilli': JADE}[kind]
    for i in range(count):
        a = x + (i % 4 - 1.5) * .084 + rng.uniform(-.014, .014)
        b = y + (i // 4 - .5) * .11 + rng.uniform(-.016, .016)
        if kind in ('banana', 'chilli'):
            length = .088 if kind == 'banana' else .071
            points = [(a-.025, b-length, z+.013), (a+.015, b, z+.038), (a-.021, b+length*.68, z+.019)]
            for start, end in zip(points, points[1:]):
                mesh.beam(start, end, .021 if kind=='banana' else .012, tile, 6)
        elif kind == 'greens':
            for j in range(4):
                mesh.ellipsoid(a+(j%2-.5)*.047, b+(j//2-.5)*.072, z+.024,
                               .034, .067, .032, tile if j%3 else JADE, 6, 3)
        else:
            sx, sy = (.039, .061) if kind in ('mango', 'potato') else (.044, .044)
            mesh.ellipsoid(a, b, z+.039, sx, sy, .044, tile, 10, 5)
            if kind in ('apple', 'tomato', 'guava'):
                mesh.beam((a,b,z+.066),(a+.009,b,z+.08),.006,WOOD if kind=='apple' else JADE,5)


def scale(mesh, x, y, z):
    mesh.box(x,y,z,.21,.16,.043,ALLOY)
    mesh.box(x,y+.039,z+.043,.18,.10,.10,TEAL)
    mesh.box(x,y-.015,z+.077,.098,.017,.039,GLASS)
    mesh.beam((x,y,z+.14),(x,y,z+.156),.109,ALLOY,12)


def stock(mesh, kind, width, rng, market=False):
    """Place merchandise around local counter height z=0 and aisle y<0."""
    count = 5 if kind in ('fruit','vegetables') else 4
    for i in range(count):
        x = (i-(count-1)/2)*width/count
        tile = (TEAL, MAROON, SAFFRON, JADE, ROSE, PAPER)[i%6]
        y = -.21 if market else -.03
        if kind in ('fruit', 'vegetables'):
            flavors = ('banana','mango','apple','guava','orange') if kind=='fruit' else ('tomato','onion','potato','greens','chilli')
            tray(mesh,x,y,.0,width/count*.87,.43)
            produce(mesh,x,y,.08,flavors[i],rng,12)
            if kind=='vegetables' and i%2==0:
                mesh.ellipsoid(x,.39,-.41,.21,.17,.26,SAND,9,4)
        elif kind == 'flowers':
            tray(mesh,x,y,0,width/count*.88,.38)
            for j in range(7):
                a=x+(j%3-1)*.105
                b=y+(j//3-1)*.12
                mesh.beam((a,b,.041),(a+.012,b,.154),.008,JADE,5)
                for k in range(4):
                    angle=math.tau*k/4
                    mesh.ellipsoid(a+math.cos(angle)*.021,b+math.sin(angle)*.018,.149,.026,.025,.020,tile,6,3)
        elif kind in ('tea','street food','restaurant','eatery'):
            mesh.beam((x,y,0),(x,y,.045),.131,ALLOY,14)
            if kind=='tea' or i%2==0:
                mesh.ellipsoid(x,y,.12,.093,.088,.088,ALLOY,12,5)
                mesh.beam((x,y,.208),(x+.008,y,.23),.023,IRON,7)
                mesh.beam((x+.06,y,.13),(x+.135,y,.172),.024,ALLOY,7,radius_end=.014)
                mesh.beam((x-.066,y,.13),(x-.117,y,.153),.014,IRON,6)
            else:
                for j in range(5):
                    mesh.ellipsoid(x+(j%3-1)*.074,y+(j//3-.5)*.083,.068,.047,.04,.023,FRUIT,7,4)
        elif kind == 'fish':
            tray(mesh,x,y,0,width/count*.89,.43,ALLOY)
            for j in range(3):
                a=x+(j-1)*.104
                mesh.ellipsoid(a,y,.062,.047,.117,.042,ALLOY,9,4)
                mesh.face(((a,y+.09,.064),(a+.051,y+.155,.085),(a-.051,y+.15,.058)),TEAL)
                mesh.ellipsoid(a,y-.074,.093,.012,.012,.012,IRON,6,3)
        elif kind in ('clothing','tailor'):
            for j in range(5):
                mesh.box(x+.014*j,y+.013*j,.04*j,.30,.31,.029,(tile,IVORY,TEAL,JADE,MAROON)[j])
            mesh.beam((x-.13,y+.16,.43),(x+.13,y+.16,.43),.011,IRON,6)
            mesh.face(((x-.11,y+.16,.43),(x+.105,y+.16,.43),(x+.092,y+.167,.17),(x-.134,y+.173,.18)),tile)
        elif kind in ('newspapers','stationery'):
            for j in range(5):
                mesh.box(x+j*.008,y-j*.009,.027*j,.29,.24,.02,PAPER if j%3 else tile)
            for j in range(3):
                mesh.box(x-.014,y-.067+.036*j,.137,.19,.012,.004,IRON)
        elif kind in ('electronics','mobile'):
            for j in range(3):
                a=x+(j-1)*.114
                mesh.box(a,y,.03,.092,.157,.017,IRON)
                mesh.box(a,y-.007,.047,.073,.126,.003,GLASS)
            mesh.box(x,y+.22,0,.28,.12,.22,tile)
            mesh.plate(x,y+.154,.044,.22,.149,GLASS)
        elif kind == 'hardware':
            tray(mesh,x,y,0,width/count*.91,.4,ALLOY)
            for j in range(4):
                a=x+(j-1.5)*.08
                mesh.beam((a,y-.105,.055),(a,y+.11,.073),.016,IRON,6)
                mesh.beam((a,y-.11,.06),(a,y-.088,.06),.032,ALLOY,6)
        elif kind == 'bakery':
            tray(mesh,x,y,0,width/count*.88,.38,WOOD)
            for j in range(5):
                mesh.ellipsoid(x+(j%3-1)*.115,y+(j//3-.5)*.127,.086,.071,.082,.047,FRUIT,9,4)
        else:
            for j in range(5):
                a=x+(j%3-1)*.102
                b=y+(j//3-.5)*.117
                h=.09+(.035*j if kind!='barber' else .025)
                if j%2:
                    mesh.box(a,b,0,.082,.089,h,tile)
                    mesh.plate(a,b-.047,h*.27,.073,h*.50,PAPER)
                else:
                    mesh.beam((a,b,0),(a,b,h),.038,tile,8)
                    mesh.beam((a,b,h),(a,b,h+.019),.026,IVORY,8)
    if kind in ('fruit','vegetables','groceries') and market:
        scale(mesh,width*.38,.37,.04)
