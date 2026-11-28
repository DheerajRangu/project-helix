"""Original curved rickshaw coachwork, shared fleet refresh and separate wheels."""
from mathutils.geometry import normal
from showcase_geometry import *
import showcase_street as baseline


def rounded_auto(mesh, near):
    # Each transverse station closes the underbody and follows the cowl's compound curve.
    steps = 18 if near else 10
    profiles = [(-1.30,.115,.38,.65),(-1.24,.235,.29,.76),(-1.13,.375,.24,.87),
                (-.97,.509,.245,.95),(-.74,.617,.25,.965),(-.45,.68,.25,.925)]
    sections = []
    for y,r,lo,hi in profiles:
        sections.append([(r*math.cos(math.tau*i/steps),y,
                          (hi+lo)/2-(hi-lo)/2*math.sin(math.tau*i/steps)) for i in range(steps)])
    cowl=len(mesh.faces)
    baseline.tiered_sections(mesh,sections,[JADE if math.sin(math.tau*(i+.5)/steps)>-.64 else YELLOW for i in range(steps)])
    mesh.smooth_faces=set(range(cowl,len(mesh.faces)-2))
    mesh.box(0,.301,.24,1.327,1.47,.12,IRON)
    mesh.box(0,.75,.355,1.31,.616,.42,JADE)
    mesh.box(0,1.055,.485,1.31,.11,.29,JADE)
    mesh.box(0,.607,.711,1.14,.44,.12,RUBBER)
    mesh.box(0,.865,.784,1.10,.127,.36,IRON)
    mesh.ellipsoid(0,-.34,.657,.249,.238,.077,IRON,steps,4)
    mesh.box(0,-.345,.366,.226,.25,.28,IRON)
    arches = []
    for y,width,edge,crown in [(-.914,.494,1.622,1.749),(-.744,.58,1.66,1.834),
                                (-.431,.644,1.678,1.879),(.58,.65,1.66,1.854),(.93,.615,1.54,1.737),(1.045,.583,1.475,1.623)]:
        arches.append([(width*(2*i/steps-1),y,edge+(crown-edge)*math.sin(math.pi*i/steps)) for i in range(steps+1)])
    canopy=len(mesh.faces)
    for a,b in zip(arches,arches[1:]):
        for i in range(steps):
            mesh.face((a[i],a[i+1],b[i+1],b[i]),SAFFRON)
    mesh.smooth_faces.update(range(canopy,len(mesh.faces)))
    for side in (-1,1):
        front=(side*.475,-.99,.96)
        top=(side*.49,-.899,1.624)
        mesh.beam(front,top,.033,IRON,9)
        mesh.beam((side*.637,.625,.625),(side*.643,.58,1.665),.035,IRON,8)
        mesh.beam((side*.641,-.23,.38),(side*.641,.69,.39),.035,ALLOY,8)
        mesh.box(side*.641,.799,.764,.046,.33,.758,SAFFRON)
        mesh.ellipsoid(side*.587,1.109,.571,.069,.018,.099,RED,10,5)
        mesh.ellipsoid(side*.403,-1.031,.773,.072,.038,.041,SAFFRON,10,4)
        mesh.beam((side*.49,-.897,1.21),(side*.75,-.95,1.289),.014,ALLOY,7)
        mesh.ellipsoid(side*.758,-.946,1.293,.071,.026,.052,IRON,10,4)
    mesh.face(((-.464,-.999,.982),(.464,-.999,.982),(.477,-.915,1.62),(-.477,-.915,1.62)),GLASS)
    mesh.beam((-.49,-.992,.974),(.49,-.992,.974),.027,ALLOY,8)
    mesh.beam((-.49,-.914,1.621),(.49,-.914,1.621),.024,IRON,8)
    mesh.beam((.17,-1.012,1.011),(-.12,-.951,1.479),.009,IRON,6)
    mesh.ellipsoid(0,-1.285,.59,.124,.052,.122,ALLOY,steps,5)
    mesh.ellipsoid(0,-1.329,.59,.092,.025,.09,LAMP,steps,5)
    mesh.ellipsoid(0,-.992,.535,.132,.27,.09,JADE,steps,5)
    mesh.box(0,1.118,.431,.32,.021,.083,PAPER)
    mesh.box(0,-1.287,.40,.271,.033,.077,PAPER)
    mesh.beam((-.565,1.115,.28),(.565,1.115,.28),.028,IRON,9)
    if near:
        for side in (-1,1):
            for i in range(5):
                mesh.box(side*.685,.664+.065*i,.525,.019,.038,.111,IRON)
            mesh.beam((side*.07,-.983,.243),(side*.072,-.843,.565),.025,ALLOY,9)
    baseline.wheel(mesh,0,-.983,.257,.253,.139,near)
    for side in (-1,1):
        baseline.wheel(mesh,side*.555,.702,.263,.259,.163,near)


def model(kind, near):
    if kind=='auto':
        body=Batch()
        rounded_auto(body,near)
        return body
    body=baseline.vehicle(kind,near)
    if kind in ('motorcycle','scooter'):
        for side in (-1,1):
            body.beam((side*.14,.24,.725),(side*.14,.625,.37),.027,ALLOY,8)
            body.beam((side*.14,.32,.65),(side*.14,.53,.445),.039,IRON,8)
        body.ellipsoid(0,-.654,.621,.138,.32,.065,RED if kind=='motorcycle' else PLASTIC,12,4)
        if kind=='motorcycle':
            body.beam((.16,-.182,.39),(.235,.55,.33),.042,ALLOY,10)
            body.beam((.235,.55,.33),(.235,.835,.369),.078,ALLOY,10)
        else:
            body.box(0,-.078,.369,.456,.39,.062,IRON)
    return body


def fleet(meshes, dimensions):
    original_wheel = baseline.wheel
    records=[]
    for original in dimensions:
        kind=original['id']
        wheels=[]
        def extract(_body,x,y,z,radius,width,near):
            if near:
                key=f'{kind}_wheel_{len(wheels)}'
                wheel=Batch()
                original_wheel(wheel,0,0,0,radius,width,True)
                meshes[key]=wheel
                low=Batch()
                original_wheel(low,0,0,0,radius,width,False)
                meshes[key+'_far']=low
                wheels.append(dict(mesh=key,far=key+'_far',x=x,y=z,z=-y,radius=radius))
        try:
            baseline.wheel=extract
            meshes[f'{kind}_body']=model(kind,True)
            meshes[f'{kind}_far']=model(kind,False)
        finally:
            baseline.wheel=original_wheel
        records.append(dict(original,mesh=f'{kind}_body',far=f'{kind}_far',wheels=wheels))
    return records

def rounded_normals(batch):
    points={}
    for face_index in getattr(batch,'smooth_faces',()):
        face=[batch.points[i] for i in batch.faces[face_index]]
        direction=normal(face)
        for point in face:
            if point in points:
                points[point]+=direction
            else:
                points[point]=direction.copy()
    return {point:direction.normalized() for point,direction in points.items()}
