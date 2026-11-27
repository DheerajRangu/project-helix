"""Bake shared Helix architectural maps from the checked-in CC0 scan and trim design."""
from pathlib import Path
import numpy as np
from PIL import Image

ROOT = Path('Assets/HelixCity/Art')
OUT = ROOT / 'Production/ArchitecturalMaterials'
SCAN = ROOT / 'ThirdParty/PolyHaven'
SIZE = 1024
x, y = np.meshgrid(np.arange(SIZE)/SIZE, np.arange(SIZE)/SIZE)
OUT.mkdir(parents=True, exist_ok=True)

def read(name):
    return np.asarray(Image.open(SCAN/f'concrete_wall_008_{name}.jpg').convert('RGB').resize((SIZE,SIZE)), dtype=np.float32)/255

def save(material, channel, pixels):
    Image.fromarray(np.uint8(np.clip(pixels,0,1)*255+.5)).save(OUT/f'{material}_{channel}.png')

scan, normal, arm = (read(name) for name in ('diffuse','nor_gl','arm'))
grey = scan @ np.array([.2126,.7152,.0722])
row = np.floor(y*4)
brick_x = (x*2+(row%2)*.5)%1
brick_y = (y*4)%1
gap = np.minimum(np.minimum(brick_x,1-brick_x),np.minimum(brick_y,1-brick_y))
joints = np.clip(gap/.025,0,1)
dirt = (1-brick_y)**7*(.45+.25*np.sin(x*2*np.pi*7)+.20*np.sin(x*2*np.pi*17))
blocks = .025*np.cos((np.floor(x*2+(row%2)*.5)+row*7)*2.19)
ridge = np.exp(-10*np.minimum(x%0.25,.25-x%0.25))
brush = .5+.19*np.sin(y*2*np.pi*129)+.16*np.sin(y*2*np.pi*241)
one, zero = np.ones_like(x), np.zeros_like(x)

def pack(name, color, normals, ao, metallic, rough, emission=None):
    save(name,'BaseColor',color)
    save(name,'Normal',normals)
    save(name,'AO',ao)
    save(name,'Metallic',metallic)
    save(name,'Roughness',rough)
    save(name,'MetalSmooth',np.stack((metallic,ao,zero,1-rough),-1))
    if emission is not None:
        save(name,'Emission',emission)

def rgb(value, tint):
    return value[...,None]*np.array(tint)

def bump(height, detail=None):
    dx=(np.roll(height,1,1)-np.roll(height,-1,1))*2.8
    dy=(np.roll(height,-1,0)-np.roll(height,1,0))*2.8
    n=np.stack((dx,dy,one),-1)
    if detail is not None:
        n[:,:,:2]+=(detail[:,:,:2]-.5)*.67
    return n/np.linalg.norm(n,axis=2,keepdims=True)*.5+.5

for name,tint in [('Limestone',(1,.978,.915)),('Granite',(.60,.585,.57)),('Trim',(1,.95,.84))]:
    is_trim=name=='Trim'
    level=.57+.37*grey+blocks-.055*dirt
    if is_trim:
        level+=.026*ridge
    ao=np.clip(arm[:,:,0]*.18+.82,0,1)*(.81+.19*joints)
    height=joints*.14+(ridge*.04 if is_trim else 0)
    pack(name,rgb(level*(.68+.32*joints),tint),bump(height,normal),ao,zero,
         np.clip(.57+arm[:,:,1]*.23+dirt*.10,.0,1.0))

oxidation=np.clip((.62-grey)*.8,0,.35)
pack('Bronze',rgb(.66+brush*.21-oxidation,(.91,.71,.43)),bump(brush*.046),
     .95+zero,.80+zero,np.clip(.31+oxidation+brush*.14,.0,1.0))
panel=np.floor(x*4)
variation=np.choose(panel.astype(int),[.81,.94,1.04,.89])
tone=(.24+.09*grey+.025*np.sin(y*2*np.pi*37)) * variation
window_color=rgb(tone,(.67,.83,.94))
pattern=.52+.20*np.cos(y*2*np.pi)*np.cos(x*2*np.pi)
warm=rgb(pattern,(1,.71,.39))
cool=rgb(pattern,(.65,.82,1))
pack('WindowAtlas',window_color,bump(grey*.014),one,.47+zero,
     .17+grey*.17,np.where((panel%2==0)[...,None],warm,cool))
