"""Indexed geometry and material coordinates shared by the Blender showcase assets."""
import math

from mathutils import Vector

IVORY, JADE, OCHRE, ROSE, BRICK, CEMENT, ASPHALT, PAVERS, CERAMIC, GLASS, SHADE, SHUTTER, IRON, ALLOY, RUST, WOOD = range(16)
PLASTIC, TEAL, SAFFRON, MAROON, SOIL, SAND, LEAVES, LAMP, PITCH, PAINT, RUBBER, GREENS, FRUIT, PAPER, YELLOW, RED = range(16,32)

def atlas(tile, uv, signed=False):
    u,v=uv
    if signed:
        return (.012+.976*u,(7-tile+.07+.86*v)/8)
    return ((tile%8+.026+.948*u)/8,(tile//8+.026+.948*v)/4)

class Batch:
    def __init__(self, sign=False):
        self.points, self.faces, self.uv = [], [], []
        self.sign=sign
        self.origin=Vector()
        self.rotation=0

    def face(self, points, tile, uv=None):
        start=len(self.points)
        cosine,sine=math.cos(self.rotation),math.sin(self.rotation)
        self.points.extend((self.origin.x+cosine*x-sine*y,self.origin.y+sine*x+cosine*y,self.origin.z+z) for x,y,z in points)
        self.faces.append(tuple(range(start,len(self.points))))
        if uv is None:
            uv=((0,0),(1,0),(1,1),(0,1)) if len(points)==4 else [(0.5+math.cos(i*math.tau/len(points))*.47,.5+math.sin(i*math.tau/len(points))*.47) for i in range(len(points))]
        self.uv.extend(atlas(tile, p, self.sign) for p in uv)

    def box(self,x,y,z,w,d,h,tile):
        a,b=x-w*.5,x+w*.5
        c,e=y-d*.5,y+d*.5
        p=(a,c,z),(b,c,z),(b,e,z),(a,e,z)
        q=(a,c,z+h),(b,c,z+h),(b,e,z+h),(a,e,z+h)
        for i in range(4):
            j=(i+1)%4
            self.face((p[i],p[j],q[j],q[i]),tile)
        self.face(q,tile)
        self.face(tuple(reversed(p)),tile)

    def plate(self,x,y,z,w,h,tile):
        self.face(((x-w*.5,y,z),(x+w*.5,y,z),(x+w*.5,y,z+h),(x-w*.5,y,z+h)),tile)

    def beam(self, a, b, radius, tile, count=7, radius_end=None, cap=True):
        a,b=Vector(a),Vector(b)
        direction=(b-a).normalized()
        u=direction.cross(Vector((0,0,1)))
        if u.length<.01: u=direction.cross(Vector((0,1,0)))
        u.normalize()
        v=direction.cross(u)
        end=radius if radius_end is None else radius_end
        top=[];bottom=[]
        for i in range(count):
            theta=math.tau*i/count
            vertex=u*math.cos(theta)+v*math.sin(theta)
            top.append(b+vertex*end)
            bottom.append(a+vertex*radius)
        for i in range(count):
            j=(i+1)%count
            self.face([bottom[i],bottom[j],top[j],top[i]],tile)
        if cap:
            self.face(top,tile)
            self.face(list(reversed(bottom)),tile)

    def ellipsoid(self,x,y,z,sx,sy,sz,tile,sides=9,rings=4):
        ringset=[]
        for h in range(1,rings):
            v=math.pi*h/rings
            ringset.append([(x+sx*math.sin(v)*math.cos(i*math.tau/sides),y+sy*math.sin(v)*math.sin(i*math.tau/sides),z+sz*math.cos(v)) for i in range(sides)])
        for i in range(sides):
            j=(i+1)%sides
            self.face(((x,y,z+sz),ringset[0][i],ringset[0][j]),tile)
            for k in range(len(ringset)-1):
                self.face((ringset[k][i],ringset[k+1][i],ringset[k+1][j],ringset[k][j]),tile)
            self.face((ringset[-1][j],ringset[-1][i],(x,y,z-sz)),tile)

    def append(self, other, loc=(0,0,0), angle=0):
        cosine,sine=math.cos(angle),math.sin(angle)
        x,y,z=loc
        start=len(self.points)
        self.points.extend((x+cosine*a-sine*b,y+sine*a+cosine*b,z+c) for a,b,c in other.points)
        self.faces.extend(tuple(start+i for i in face) for face in other.faces)
        self.uv.extend(other.uv)
