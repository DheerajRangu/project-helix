"""Rasterise the original Kael textile atlas and face shading maps.

Run from the Unity project root with Python, NumPy and Pillow.
"""
from pathlib import Path

import numpy as np
from PIL import Image

OUT = Path('Assets/HelixCity/Art/Production/Characters/HC_CHAR_001_V2/Textures')
OUT.mkdir(parents=True, exist_ok=True)
rng = np.random.default_rng(182)

def save(name, pixels):
    image = np.rint(np.clip(pixels, 0, 1) * 255).astype(np.uint8)
    Image.fromarray(image).save(OUT / f'{name}.png', optimize=True)

def normal(height, strength):
    dx = (np.roll(height, 1, 1) - np.roll(height, -1, 1)) * strength
    dy = (np.roll(height, -1, 0) - np.roll(height, 1, 0)) * strength
    direction = np.stack((dx, dy, np.ones_like(dx)), -1)
    return .5 + .5 * direction / np.linalg.norm(direction, axis=2, keepdims=True)

def maps(name, color, height, ao, metal, rough, bump):
    save(name + '_BaseColor', color)
    save(name + '_Normal', normal(height, bump))
    save(name + '_AO', ao)
    save(name + '_Roughness', rough)
    save(name + '_Metallic', metal)
    save(name + '_MetalSmooth', np.stack((metal, ao, np.zeros_like(ao), 1 - rough), -1))

size = 1024
u, v = np.meshgrid((np.arange(size) + .5) / size, 1 - (np.arange(size) + .5) / size)
rand = rng.random((size,size))
pores = np.maximum(.0, (.087-rand) / .087)
fine = .008 * (rand - .5) + .006 * np.sin(u*127) * np.cos(v*219)
def spot(x,y,w,h):
    horizontal=np.minimum(np.abs(u-x), 1-np.abs(u-x))
    return np.exp(-((horizontal/w)**2 + ((v-y)/h)**2)*2)
cheeks=spot(.403,.41,.054,.15)+spot(.597,.40,.054,.15)
lips=spot(.5,.242,.031,.029)
stubble=spot(.50,.17,.18,.18)*.66+(spot(.38,.28,.058,.15)+spot(.62,.28,.058,.15))*.63
follicles=(rand>.87)*stubble*.09
tone = .040*np.sin((u-.5)*10)+.044*np.cos(v*4.7)
color = np.zeros((size,size,3),dtype=np.float32)
for channel,(base,rose,lip) in enumerate(zip((.55,.358,.263),(.055,.016,.010),(.043,-.051,-.038))):
    color[:,:,channel] = base+tone+cheeks*rose+lips*lip-follicles+fine
height = np.clip(.57 + fine - .026 * pores,0,1)
ao = np.clip(.985 - stubble*.085 - pores*.041,0,1)
rough = np.clip(.565 + fine + stubble*.08 - cheeks*.031,0,1)
maps('Skin',color,height,ao,np.zeros_like(u),rough,6)

# Each cell repeats independently. Two percent padding leaves room for UV gutters.
tile=512
u,v=np.meshgrid((np.arange(tile)+.5)/tile, 1-(np.arange(tile)+.5)/tile)
colors=[(.125,.137,.155),(.314,.135,.168),(.296,.286,.264),(.119,.127,.136),
        (.112,.105,.099),(.109,.116,.123),(.209,.167,.139),(.083,.070,.062),
        (.68,.65,.59),(.111,.067,.040),(.44,.467,.49),(.155,.173,.184)]
shape=(tile*3,tile*4)
outcolor=np.zeros((*shape,3))
outh=np.zeros(shape)
outao=np.zeros(shape)
outmet=np.zeros(shape)
outrough=np.zeros(shape)
for index,base in enumerate(colors):
    random=rng.random((tile,tile))
    cloth=.006*np.sin(u*2*np.pi*90)*np.sin(v*2*np.pi*83)
    twill=.0038*np.sin((u+v)*2*np.pi*55)
    folds=.0045*np.sin(v*29+np.sin(u*13)*1.4)+.003*np.cos(u*49-v*27)
    pattern=cloth+twill+folds
    metal=.0
    rough=.79
    if index in (4,5):
        pattern=.024*np.sin(u*157+random*.4)*np.sin(v*173)+.025*(random-.5)
        rough=.64 if index==4 else .72
    if index in (6,10):
        pattern=.019*np.sin(v*410)+.013*(random-.5)
        metal=.73 if index==6 else .41
        rough=.43
    if index==7:
        pattern=.022*np.cos(u*880+8*np.sin(v*6)+v*18)+.025*np.cos(u*252+3*np.sin(v*8)+v*7)
        rough=.57
    if index>=8 and index<=9:
        dx,dy=u-.5,v-.5
        rad=np.sqrt(dx*dx+dy*dy)
        angle=np.arctan2(dy,dx)
        pattern=.024*np.sin(angle*65+rad*40)-(.08 if index==9 else .02)*(rad>.4)
        rough=.29
    if index==11:
        pattern=.026*np.cos((u+v)*280)+.041*np.sin((v-u)*23)
        metal=.51
        rough=.34
    row,col=divmod(index,4)
    area=(slice((2-row)*tile,(3-row)*tile),slice(col*tile,(col+1)*tile))
    outcolor[area]=np.array(base)+pattern[...,None]
    outh[area]=.55+pattern
    outao[area]=np.clip(.97+pattern*.52,.75,1)
    outmet[area]=metal
    outrough[area]=rough+pattern
maps('WardrobeAtlas',outcolor,outh,outao,outmet,outrough,5)
