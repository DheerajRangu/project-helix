"""Build a reusable roof-service library at metre scale."""
from pathlib import Path
from math import tau,sin,cos
import bpy
import sys
sys.path.insert(0,str(Path(__file__).resolve().parent))
from build_architecture_collection import ART, ellipse, scaled, face, solid, loft, mesh_objects, export, materials

bpy.ops.wm.read_factory_settings(use_empty=True)
materials.clear()
out=ART/'RooftopComponents'
out.mkdir(exist_ok=True)
scene=bpy.context.scene
scene.unit_settings.system='METRIC'

def cylinder(x,y,z,d,h,mat):
    plan=ellipse(d,d,x,y)
    loft(plan,plan,z,h,mat)

def hvac():
    solid(0,0,.15,2.25,1.75,1.12,'Steel')
    for x in (-.51,.51):
        cylinder(x,0,1.26,.88,.035,'Roof')
    for z in (.4,.52,.64,.76,.88,1):
        solid(0,-.89,z,1.92,.061,.045,'Trim')
    for x in (-.82,.82):
        solid(x,0,0,.15,1.51,.25,'Concrete')

def duct():
    solid(-.75,0,.30,2.2,.52,.49,'Steel')
    solid(.64,.40,.30,.58,1.36,.49,'Steel')
    for x in (-1.58,-.74,.06):
        solid(x,0,.25,.065,.64,.59,'Trim')
    for y in (.42,.90):
        solid(.64,y,.25,.68,.065,.59,'Trim')

def tank():
    cylinder(0,0,1.46,2.62,2.17,'Bronze')
    plan=ellipse(2.70,2.70)
    loft(plan,scaled(plan,.18),3.63,.59,'Roof')
    for x in (-.79,.79):
        for y in (-.79,.79):
            solid(x,y,0,.14,.14,1.47,'Steel')
        solid(x,0,1.29,.14,1.78,.16,'Steel')

def access():
    solid(0,0,0,3.1,2.55,2.8,'Concrete')
    solid(0,0,2.8,3.3,2.75,.20,'Roof')
    solid(0,-1.31,.14,1.07,.12,2.15,'Steel')
    solid(.35,-1.40,1.07,.13,.11,.07,'Bronze')

def aerial():
    solid(0,0,0,.79,.79,.15,'Concrete')
    cylinder(0,0,.15,.12,3.55,'Steel')
    for z in (2.51,3.08,3.44):
        solid(0,0,z,1.47,.07,.054,'Steel')
    cylinder(0,0,3.70,.19,.13,'Bronze')

def dish():
    cylinder(0,0,0,.16,1.22,'Steel')
    rings=[]
    for factor in (.022,.54,1):
        rings.append([(factor*.69*cos(i*tau/20),-.42*factor**2,1.32+factor*.69*sin(i*tau/20))
                      for i in range(20)])
    for inner,outer in zip(rings,rings[1:]):
        for i in range(20):
            j=(i+1)%20
            face('Trim',[inner[i],outer[i],outer[j],inner[j]])
    face('Trim',rings[0])
    solid(0,-.45,1.31,.083,.53,.083,'Steel')

def solar():
    face('Glass',[(-1.1,-.7,.42),(1.1,-.7,.42),(1.1,.7,.92),(-1.1,.7,.92)])
    for x in (-.94,.94):
        solid(x,-.44,0,.09,.09,.51,'Steel')
        solid(x,.55,0,.09,.09,.87,'Steel')
    for y,z in [(-.7,.42),(.7,.92)]:
        solid(0,y,z,2.24,.06,.08,'Steel')

def pipe():
    cylinder(-.42,0,0,.29,1.05,'Steel')
    cylinder(.46,0,0,.29,1.05,'Steel')
    solid(0,0,.90,.89,.28,.25,'Steel')
    for x in (-.42,.46):
        cylinder(x,0,.08,.42,.10,'Bronze')

def exterior_stairs():
    for i in range(10):
        solid(0,-1.2+i*.27,i*.173,1.14,.29,.075,'Steel')
    for x in (-.62,.62):
        solid(x,-1.2,.06,.075,.075,.92,'Steel')
        solid(x,1.23,1.56,.075,.075,.92,'Steel')
        face('Steel',[(x,-1.24,.91),(x,1.25,2.50),(x,1.25,2.55),(x,-1.24,.96)])

for name,build in [('Condenser',hvac),('Duct',duct),('WaterTank',tank),('AccessBulkhead',access),
                   ('Antenna',aerial),('SatelliteDish',dish),('SolarPanel',solar),('UtilityPipe',pipe),
                   ('MetalStairs',exterior_stairs)]:
    collection=bpy.data.collections.new(name)
    scene.collection.children.link(collection)
    build()
    pieces=mesh_objects(collection)
    export(out/f'HC_ROOF_{name}.fbx',pieces)
# Keep all components visible and apart in the edit library.
for index,collection in enumerate(scene.collection.children):
    for obj in collection.objects:
        obj.location.x+=5*(index%3)
        obj.location.y+=5*(index//3)
bpy.context.preferences.filepaths.save_version=0
bpy.ops.wm.save_as_mainfile(filepath=str(out/'HC_RooftopComponents.blend'),compress=True)
