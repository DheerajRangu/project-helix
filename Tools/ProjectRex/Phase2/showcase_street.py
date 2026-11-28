"""Production props, vendors and original traffic meshes for the showcase."""
import math
from random import Random
from showcase_geometry import *

STALLS=('vegetables','fruit','flowers','tea','street food','clothing','fish','groceries','newspapers','electronics')

def market_stall(kind, seed, detail):
    rng=Random(seed)
    p=Batch()
    timber=(WOOD,IRON,CEMENT)[kind%3]
    front=(TEAL,MAROON,SAFFRON,JADE,ROSE)[kind%5]
    width=(2.93,2.64,2.34,2.14,2.73,3.04,2.54,2.85,2.15,2.31)[kind]
    for side in (-1,1):
        for back in (-.62,.62):
            p.beam((side*(width*.5-.11),back,0),(side*(width*.5-.088),back,2.34+.15*(back>0)),.049,timber,6)
    p.box(0,-.17,.66,width-.20,.93,.135,timber)
    p.box(0,-.65,.17,width-.26,.064,.49,front if kind!=6 else ALLOY)
    p.box(0,.63,.28,width-.39,.41,.088,WOOD)
    for stripe in range(7 if detail else 4):
        n=7 if detail else 4
        a=width*(stripe/n-.5)-.12
        b=width*((stripe+1)/n-.5)+.12
        wave=.067*math.sin(stripe*3.55+seed)
        color=front if (stripe+kind)%4!=1 else IVORY
        p.face(((a,-1.01,2.28+wave),(b,-1.01,2.28-wave),(b,-.12,2.63),(a,-.12,2.63)),color)
        p.face(((a,-.12,2.63),(b,-.12,2.63),(b,.84,2.41),(a,.84,2.41)),color)
        p.plate((a+b)*.5,-1.013,2.12+wave,b-a,.172,color)
    if detail:
        p.beam((0,-.42,2.39),(0,-.42,1.99),.012,IRON,5)
        p.ellipsoid(0,-.42,1.95,.069,.069,.078,LAMP,8,4)
    n=0
    for k in range(3 if detail else 2):
        x=(k-(1 if detail else .5))*width*.285
        if kind in (0,1,2,6,7):
            p.box(x,-.27,.79,width*.25,.57,.090,ALLOY if kind==6 else WOOD)
            if kind==6:
                for j in range(5 if detail else 2):
                    p.ellipsoid(x+(j%3-1)*.105,-.35+.18*(j//3),.91,.038,.142,.034,ALLOY,7,3)
            else:
                for j in range(8 if detail else 3):
                    color=(GREENS if (j+kind)%3!=1 else FRUIT) if kind in (0,1) else (ROSE if j%2 else SAFFRON) if kind==2 else PAPER
                    p.ellipsoid(x+rng.uniform(-.22,.22),-.29+rng.uniform(-.22,.22),.91+rng.uniform(0,.075),.073,.082,.063,color,6,3)
            if kind in (0,7):
                p.box(x,.51,0,.33,.38,.24,WOOD)
        elif kind==3:
            p.beam((x,-.34,.795),(x,-.34,1.04+k*.028),.099 if k!=1 else .062,ALLOY,10)
            p.ellipsoid(x,-.31,1.0,.07,.067,.059,ALLOY,8,4)
            if k==0: p.beam((x+.052,-.32,.95),(x+.19,-.33,1.06),.022,ALLOY,6)
        elif kind==4:
            p.beam((x,-.30,.803),(x,-.30,.866),.19,IRON,12)
            for j in range(5): p.ellipsoid(x+rng.uniform(-.11,.11),-.26+rng.uniform(-.12,.12),.875,.07,.044,.025,FRUIT,6,3)
        elif kind in (5,8):
            for j in range(3 if detail else 1): p.box(x,-.29+j*.028,.797+j*.046,.41,.47,.033,PAPER if kind==8 else (MAROON,IVORY,TEAL)[j])
            if kind==5 and detail:
                p.plate(x,-.46,1.48,.32,.51,(TEAL,ROSE,IVORY)[k])
        else:
            p.box(x,-.37,.797,.245,.095,.10,IRON)
            p.plate(x,-.423,.808,.221,.089,GLASS)
            p.beam((x,.09,.8),(x,.10,1.18),.048,ALLOY,8)
        n+=1
    p.box(-width*.30,.22,0,.44,.40,.34,WOOD)
    p.box(width*.38,.27,0,.37,.45,.22,PAPER if kind in (7,8) else PLASTIC)
    return p

def tree(seed, near):
    rng=Random(seed)
    mesh=Batch()
    height=5.5+seed%3*.58
    mesh.beam((0,0,0),(.18,.09,height*.72),.23,WOOD,9,radius_end=.096)
    for i in range(7 if near else 5):
        angle=i*2.4
        radius=1.16+rng.random()*.77
        x,y=math.cos(angle)*radius,math.sin(angle)*radius
        z=height*.7+rng.random()*height*.34
        mesh.beam((.09,0,height*.47),(.73*x,.73*y,z-.18),.083,WOOD,6,.023,False)
        mesh.ellipsoid(x,y,z,1.10,1.0,.89,LEAVES,sides=9 if near else 6,rings=4)
        if near:
            for j in range(20):
                xx=x+rng.uniform(-1.16,1.16);yy=y+rng.uniform(-1.09,1.09);zz=z+rng.uniform(-.63,.66)
                radius=rng.uniform(.12,.31)
                mesh.face(((xx-radius,yy,zz),(xx,yy-radius,zz+.095),(xx+radius,yy,zz+.093),(xx,yy+radius,zz+.012)),LEAVES)
    return mesh

def street_pole(mesh,x,y,z,near):
    mesh.beam((x,y,z),(x+.10,y,z+6.72),.13,CEMENT,9,.084)
    mesh.beam((x+.07,y-.49,z+6.38),(x+.07,y+.45,z+6.38),.044,IRON,6)
    mesh.beam((x+.10,y,z+5.64),(x-.94 if x>0 else x+.94,y,z+5.83),.042,IRON,7)
    mesh.box(x-.96 if x>0 else x+.96,y,z+5.78,.35,.22,.09,LAMP)
    if near:
        for d in (-.34,-.15,.16,.34):
            mesh.beam((x+.07,y+d,z+6.40),(x+.07,y+d,z+6.56),.038,CERAMIC,8)
        mesh.box(x,y+.16,z+.90,.30,.26,.38,ALLOY)
        mesh.beam((x-.095,y-.08,z+.28),(x-.04,y-.08,z+4.54),.028,IRON,6)

def cable(mesh,a,b,sag,near):
    previous=a
    divisions=11 if near else 5
    for i in range(1,divisions+1):
        t=i/divisions
        current=(a[0]+(b[0]-a[0])*t,a[1]+(b[1]-a[1])*t,a[2]+(b[2]-a[2])*t-sag*4*t*(1-t))
        mesh.beam(previous,current,.023 if near else .031,IRON,4,cap=False)
        previous=current

def drain(mesh,x,y,z):
    mesh.box(x,y,z,.47,1.05,.018,IRON)
    for i in range(6): mesh.box(x,y-.42+i*.167,z+.018,.36,.039,.011,ALLOY)

def tiered_sections(mesh,rings,tiles):
    for a,b in zip(rings,rings[1:]):
        for i in range(len(a)):
            j=(i+1)%len(a)
            mesh.face((a[i],a[j],b[j],b[i]),tiles[i])
    mesh.face(list(reversed(rings[0])),tiles[0])
    mesh.face(rings[-1],tiles[0])

def ring(y,width,lo,hi,roof=0.72):
    a=width*.5
    return [(-a*.71,y,lo),(-a,y,lo+.155),(-a*.997,y,hi-.17),(-a*roof,y,hi),
            (a*roof,y,hi),(a*.997,y,hi-.17),(a,y,lo+.155),(a*.71,y,lo)]

def wheel(mesh,x,y,z,radius,width,near):
    n=18 if near else 10
    mesh.beam((x-width*.5,y,z),(x+width*.5,y,z),radius,RUBBER,n)
    for side in (-1,1):
        at=x+side*(width*.5+.006)
        mesh.beam((at,y,z),(at+side*.020,y,z),radius*.58,ALLOY,10 if near else 6)
        if near: mesh.beam((at+side*.023,y,z),(at+side*.034,y,z),radius*.19,IRON,9)

def open_auto(p,near):
    tiered_sections(p,[ring(-1.218,.49,.30,.73),ring(-.94,.80,.29,1.00),ring(-.54,1.27,.29,1.0),
                  ring(.64,1.41,.29,.83),ring(1.05,1.37,.31,.74)],[YELLOW]*8)
    canopy=[ring(-.85,1.11,1.05,1.61,.73),ring(-.63,1.33,1.46,1.82,.84),
            ring(.69,1.37,1.45,1.84,.86),ring(1.03,1.34,1.31,1.60,.86)]
    tiered_sections(p,canopy,[IRON]*8)
    p.face(((-.47,-.836,1.06),(.47,-.836,1.06),(.45,-.73,1.55),(-.45,-.73,1.55)),GLASS)
    for sign in (-1,1):
        p.beam((sign*.52,-.84,.99),(sign*.51,-.72,1.57),.046,IRON,8)
        p.beam((sign*.654,.82,.75),(sign*.61,.80,1.64),.052,IRON,8)
        p.box(sign*.61,.16,.48,.096,.75,.414,YELLOW)
        if near:
            p.beam((sign*.52,-.70,1.13),(sign*.75,-.81,1.20),.025,ALLOY,6)
            p.ellipsoid(sign*.762,-.827,1.21,.117,.036,.063,IRON,8,4)
            p.ellipsoid(sign*.477,1.056,.54,.115,.030,.081,RED,7,3)
    p.ellipsoid(0,-1.224,.646,.134,.041,.128,LAMP,12,4)
    p.box(0,.49,.77,1.13,.31,.102,IRON)
    p.box(0,.65,.84,1.12,.13,.39,IRON)
    wheel(p,0,-.985,.24,.238,.150,near)
    for s in (-1,1): wheel(p,s*.56,.61,.266,.261,.175,near)
    p.box(0,1.058,.405,.322,.023,.096,PAPER)

def two_wheeler(p,kind,near):
    scooter=kind=='scooter'
    tint=PLASTIC if scooter else RED
    wheel(p,0,-.67,.318,.311,.14 if scooter else .16,near)
    wheel(p,0,.65,.335,.331,.17,near)
    for s in (-1,1):
        p.beam((s*.11,-.67,.33),(s*.11,-.49,1.09),.028,ALLOY,8)
        p.beam((s*.14,-.28,.68),(s*.18,.64,.341),.037,IRON,8)
        p.beam((0,-.51,1.09),(s*.36,-.53,1.08),.026,IRON,8)
        p.beam((s*.28,-.53,1.08),(s*.37,-.53,1.08),.036,RUBBER,8)
    p.ellipsoid(0,.24,.82,.244,.49,.077,IRON,12,5)
    if scooter:
        p.ellipsoid(0,.28,.62,.275,.62,.23,tint,12,5)
        p.ellipsoid(0,-.49,.793,.253,.138,.305,tint,11,6)
    else:
        p.ellipsoid(0,-.21,.73,.228,.43,.19,tint,11,5)
        p.ellipsoid(0,.14,.46,.195,.213,.127,ALLOY,12,5)
    p.ellipsoid(0,-.55,1.02,.157,.091,.114,IRON,10,5)
    p.ellipsoid(0,-.64,1.025,.100,.027,.085,LAMP,10,4)
    p.box(0,.91,.59,.20,.025,.097,RED)
    if near:
        for s in (-1,1):
            p.beam((s*.28,-.54,1.07),(s*.39,-.58,1.26),.014,IRON,6)
            p.ellipsoid(s*.402,-.596,1.273,.081,.037,.050,ALLOY,8,4)

VEHICLES={
    'auto':(1.43,1.84,2.28,2.2,YELLOW), 'motorcycle':(.77,1.37,2.0,1.65,RED),
    'scooter':(.77,1.31,1.96,1.64,PLASTIC), 'hatchback':(1.73,1.56,3.75,2.59,PAINT),
    'sedan':(1.86,1.48,4.63,2.79,PLASTIC), 'suv':(1.94,1.84,4.63,2.8,ROSE),
    'bus':(2.49,3.20,8.25,4.59,JADE), 'van':(1.94,2.18,4.92,2.94,PAINT),
    'truck':(2.32,2.79,6.27,3.79,SAFFRON),
}
def vehicle(kind,near):
    w,h,l,wb,paint=VEHICLES[kind]
    p=Batch()
    if kind=='auto': open_auto(p,near); return p
    if kind in ('scooter','motorcycle'): two_wheeler(p,kind,near); return p
    tall=kind in ('bus','van','truck')
    tire=.365 if tall else .303 if kind!='suv' else .354
    low=tire*.85
    belt=h*(.56 if tall else .55)
    profiles=[ring(-l*.50,w*.85,low,belt*.85,.82),ring(-l*.40,w,low-.035,belt*.98),
              ring(l*.34,w*.98,low-.035,belt*.98),ring(l*.50,w*.87,low,belt*.86,.82)]
    tiered_sections(p,profiles,[paint,paint,paint,paint,paint,paint,paint,paint])
    cabin_y=(-l*.46,-l*.29,l*.29,l*.45) if tall and kind!='truck' else (-l*.28,-l*.12,l*.10,l*.30)
    if kind=='hatchback': cabin_y=(-l*.29,-l*.13,l*.29,l*.43)
    tiered_sections(p,[ring(cabin_y[0],w*.84,belt*.968,belt*1.06),
        ring(cabin_y[1],w*.89,belt*.98,h*.985,.95),ring(cabin_y[2],w*.88,belt*.98,h*.998,.95),
        ring(cabin_y[3],w*.78,belt*.983,belt*1.06)], [paint,paint,GLASS,paint,GLASS,paint,paint,paint])
    p.face(((-w*.337,cabin_y[0]-.006,belt*1.025),(w*.337,cabin_y[0]-.006,belt*1.025),
            (w*.361,cabin_y[1]-.019,h*.920),(-w*.361,cabin_y[1]-.019,h*.920)),GLASS)
    if kind=='truck':
        p.box(0,l*.20,low,w*.89,l*.52,h*.86,ALLOY)
        for i in range(4): p.box(0,l*.44+.01,low+.27+i*.40,w*.86,.05,.051,IRON)
    for side in (-1,1):
        for delta in (-1,1): wheel(p,side*w*.421,delta*wb*.5,tire,tire,tire*.66,near)
        p.box(side*w*.27,-l*.49,low+.11,w*.21,.067,.17,LAMP)
        p.box(side*w*.31,l*.499,low+.15,w*.15,.06,.18,RED)
        if near:
            for k in range(4 if kind=='bus' else 2):
                p.box(side*w*.434,cabin_y[1]+(k+1)*(cabin_y[2]-cabin_y[1])/(5 if kind=='bus' else 3),belt+.12,.030,.048,h*.28,IRON)
            p.beam((side*w*.40,cabin_y[0]+.09,belt*1.14),(side*w*.57,cabin_y[0]+.05,belt*1.25),.024,IRON,7)
            p.ellipsoid(side*w*.57,cabin_y[0]+.042,belt*1.245,.068,.101,.057,ALLOY,9,4)
    p.box(0,-l*.504,low+.16,w*.28,.024,.103,PAPER)
    p.box(0,l*.505,low+.16,w*.28,.024,.103,PAPER)
    if near:
        for i in range(4): p.box(0,-l*.505,low+.29+i*.036,w*.25,.022,.017,IRON)
    return p
