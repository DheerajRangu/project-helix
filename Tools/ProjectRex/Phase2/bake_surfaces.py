"""Bake a shared weathered surface atlas for the Bazaar Avenue showcase."""
from pathlib import Path
import numpy as np
from PIL import Image, ImageFilter

ROOT=Path(__file__).resolve().parents[3]
OUT=ROOT/'Assets/ProjectRex/Art/Textures'
SCAN=ROOT/'Assets/HelixCity/Art/ThirdParty/PolyHaven'
SIZE=256
# RGB tint, physical smoothness, metallic and optional existing CC0 source.
TILES=[
 ('limewash',(186,164,114),.28,0,'concrete_wall_008'),
 ('jade plaster',(102,143,114),.22,0,'concrete_wall_008'),
 ('yellow paint',(194,146,74),.25,0,'concrete_wall_008'),
 ('rose plaster',(157,96,73),.25,0,'concrete_wall_008'),
 ('brick',(129,81,65),.24,0,'brick_wall_001'),
 ('concrete',(142,136,121),.23,0,'concrete_wall_008'),
 ('asphalt',(92,86,77),.21,0,'asphalt_track'),
 ('pavers',(148,133,106),.30,0,'pavement_01'),
 ('ceramic',(118,151,142),.62,0,None),
 ('teal glass',(83,116,122),.80,.11,None),
 ('shaded glazing',(61,63,55),.72,.10,None),
 ('steel shutter',(113,111,93),.42,.48,None),
 ('painted iron',(54,58,52),.44,.23,None),
 ('aluminium',(161,156,142),.61,.64,None),
 ('rust',(116,64,45),.29,.25,None),
 ('timber',(114,79,52),.26,0,None),
 ('blue plastic',(49,116,131),.49,0,None),
 ('teal canvas',(55,119,113),.18,0,None),
 ('saffron canvas',(173,128,64),.20,0,None),
 ('maroon canvas',(133,63,50),.19,0,None),
 ('soil',(124,108,81),.15,0,None),
 ('sand',(170,150,110),.15,0,None),
 ('foliage',(91,120,58),.30,0,None),
 ('warm lamp',(236,168,80),.54,0,None),
 ('pitch',(77,74,65),.21,0,'asphalt_track'),
 ('vehicle ivory',(190,178,148),.71,.13,None),
 ('tire',(47,46,40),.20,0,None),
 ('vegetables',(105,129,51),.31,0,None),
 ('citrus',(225,137,42),.45,0,None),
 ('paper',(206,188,148),.28,0,None),
 ('traffic yellow',(218,157,43),.73,.11,None),
 ('passenger red',(154,62,42),.62,.16,None),
]
def noise(rng, cells):
    values=rng.integers(0,256,(cells,cells),dtype=np.uint8)
    return np.asarray(Image.fromarray(values).resize((SIZE,SIZE),Image.Resampling.BICUBIC),dtype=np.float32)/255-.5
def reading(path):
    return np.asarray(Image.open(path).convert('RGB').resize((SIZE,SIZE),Image.Resampling.LANCZOS),dtype=np.float32)/255

def main():
    OUT.mkdir(parents=True,exist_ok=True)
    albedo=Image.new('RGB',(8*SIZE,4*SIZE))
    normal=Image.new('RGB',albedo.size)
    packed=Image.new('RGBA',albedo.size)
    yy,xx=np.indices((SIZE,SIZE))
    x,y=xx/SIZE,yy/SIZE
    for i,(tag,tint,smooth,metal,scan) in enumerate(TILES):
        rng=np.random.default_rng(7053+i)
        broad,small,grain=(noise(rng,n) for n in (5,18,108))
        upright=noise(rng,40).mean(axis=0)[None,:]
        tone=1+.27*broad+.17*small+.10*grain
        relief=small*.21+grain*.037
        ao=.95+small*.09
        if scan:
            source=reading(SCAN/(scan+'_diffuse.jpg'))
            intensity=source @ np.array([.23,.61,.16])
            scanmask=reading(SCAN/(scan+'_arm.jpg'))
            scale=.43 if i<4 else .89
            tone*=1+(intensity-np.median(intensity))*scale*2
            ao*=.77+.23*scanmask[:,:,0]
            roughness=scanmask[:,:,1]
            gloss=np.clip((1-roughness)*.8+smooth*.20,.05,.74)
            n=reading(SCAN/(scan+'_nor_gl.jpg'))
            if i<4:
                chip=(small*.76+broad*.36+grain*.16<-.31)
                tone-=.12*chip+.14*np.maximum(0,y-.7)+upright*.38
                relief+=chip*.013
                n[:,:,:2]=.5+(n[:,:,:2]-.5)*.42
        else:
            gloss=np.full_like(x,smooth,dtype=np.float32)
            n=None
            if tag in ('steel shutter','painted iron','aluminium'):
                band=np.sin(yy*(.72 if i==11 else .13))
                tone+=band*(.18 if i==11 else .055)+upright*.4
                relief+=band*(.095 if i==11 else .04)
            if i==8:
                joints=((xx%64)<3)|((yy%64)<3)
                tone-=joints*.32
                relief-=joints*.10
            if i in (9,10):
                vertical=(x>.18)&(x<.42)
                tone+=.32*(1-y)-.30*vertical*(y>.43)+.14*np.cos(x*17+y*4)
                if i==10: tone+=.12*np.sin(yy*.52)*(y>.31)
                relief*=.05
            if i in (15,17,18,19,22):
                tone+=.15*np.sin(xx*.42+small*1.2)
                relief+=.022*np.sin(xx*.42)
        base=np.clip(tone[:,:,None]*np.array(tint),0,255).astype(np.uint8)
        dy,dx=np.gradient(relief)
        local=np.stack((-dx*1.8,dy*1.8,np.ones_like(dx)),axis=-1)
        if n is not None:
            local[:,:,:2]+=(n[:,:,:2]-.5)*2
            local[:,:,2]=n[:,:,2]
        local/=np.linalg.norm(local,axis=-1)[:,:,None]
        mr=np.zeros((SIZE,SIZE,4),dtype=np.uint8)
        mr[:,:,0]=np.uint8(metal*255)
        mr[:,:,1]=np.clip(ao*255,0,255)
        mr[:,:,3]=np.clip((gloss+small*.075)*255,0,255)
        corner=(i%8*SIZE,(3-i//8)*SIZE)
        albedo.paste(Image.fromarray(base),corner)
        normal.paste(Image.fromarray(((local*.5+.5)*255).astype(np.uint8)),corner)
        packed.paste(Image.fromarray(mr),corner)
    albedo.save(OUT/'Showcase_BaseColor.png')
    normal.save(OUT/'Showcase_Normal.png')
    packed.save(OUT/'Showcase_MetalAOGloss.png')

if __name__=='__main__': main()
