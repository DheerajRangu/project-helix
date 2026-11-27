"""Bake the original Switchback masonry, storefront and trim atlas with Pillow and NumPy."""
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw, ImageFont, ImageOps

ROOT = Path(__file__).resolve().parents[2]
OUT = ROOT / 'Assets/HelixCity/Art/Production/SwitchbackInfill'
SCANS = ROOT / 'Assets/HelixCity/Art/ThirdParty/PolyHaven'
SIZE = 256
COLS, ROWS = 8, 4
FONT = next(path for path in (
    Path('/System/Library/Fonts/Supplemental/Arial Bold.ttf'),
    Path('/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf'),
) if path.exists())

# Indices are also used by the mesh authoring script.
TILES = {
    'red brick': (0, (116, 73, 59), 'brick_wall_001', .19, .0),
    'ochre brick': (1, (134, 108, 82), 'brick_wall_001', .20, .0),
    'soot brick': (2, (83, 69, 64), 'brick_wall_001', .22, .0),
    'stone': (3, (143, 135, 121), 'concrete_wall_008', .27, .0),
    'old concrete': (4, (113, 112, 106), 'concrete_wall_008', .23, .0),
    'pitch': (5, (57, 55, 52), 'asphalt_track', .17, .0),
    'painted iron': (6, (59, 64, 62), None, .34, .34),
    'brown enamel': (7, (74, 51, 46), None, .32, .15),
    'green enamel': (8, (45, 70, 64), None, .31, .15),
    'awning': (9, (90, 54, 42), None, .19, .0),
    'light glass': (10, (95, 111, 113), None, .58, .15),
    'dark glass': (11, (42, 53, 57), None, .49, .10),
    'blind glass': (12, (103, 102, 89), None, .46, .10),
    'shop glass': (13, (63, 79, 80), None, .52, .12),
    'amber glass': (14, (160, 126, 84), None, .38, .06),
    'shutter': (15, (80, 80, 72), None, .42, .38),
    'northline': (16, (67, 50, 43), None, .29, .05),
    'mercer': (17, (41, 67, 61), None, .30, .05),
    'alder': (18, (78, 51, 45), None, .31, .05),
    'switchback': (19, (70, 75, 70), None, .30, .05),
    'rust': (20, (101, 64, 47), None, .35, .18),
    'wood': (21, (96, 76, 58), None, .22, .0),
    'poster': (22, (111, 98, 73), None, .16, .0),
    'dock number': (23, (86, 78, 64), None, .24, .0),
}
SIGNS = {
    'northline': ('NORTHLINE', 'HARDWARE  |  46'),
    'mercer': ('MERCER', 'LAUNDROMAT'),
    'alder': ('ALDER', 'GROCER  |  17'),
    'switchback': ('SWITCHBACK', 'SERVICE WORKS'),
    'poster': ('HELIX', 'NIGHT BUS'),
    'dock number': ('DOCK 03', 'DELIVERY ONLY'),
}

def luminance(path):
    source = Image.open(path).convert('L')
    # Each authored tile has a matching scale and consistent brick courses.
    return np.asarray(source.resize((SIZE, SIZE), Image.Resampling.LANCZOS), dtype=float)

def noise(rng, size):
    data = rng.integers(0, 256, (size, size), dtype=np.uint8)
    return np.asarray(Image.fromarray(data).resize((SIZE, SIZE), Image.Resampling.BICUBIC), dtype=float)/255-.5

def main():
    OUT.mkdir(parents=True, exist_ok=True)
    base = Image.new('RGB', (SIZE*COLS, SIZE*ROWS), (72, 71, 68))
    normal = Image.new('RGB', base.size, (128, 128, 255))
    mask = Image.new('RGBA', base.size, (0, 223, 0, 66))
    yy, xx = np.indices((SIZE, SIZE))
    x, y = xx/SIZE, yy/SIZE
    for name, (idx, tint, scan, smooth, metallic) in TILES.items():
        rng = np.random.default_rng(1441 + idx)
        medium = noise(rng, 13)
        coarse = noise(rng, 5)
        grain = noise(rng, 90)
        streak = noise(rng, 27).mean(axis=0)[None,:]
        underneath = np.clip((y-.63)*2.5,0,1)
        tone = 1 + .21*coarse + .17*medium + .09*grain + .26*streak - .16*underneath
        detail = medium*.13 + grain*.05
        if scan:
            lum = luminance(SCANS/f'{scan}_diffuse.jpg')
            tone *= 1 + (lum - np.median(lum))*.006
        if 'glass' in name:
            # Suggest interior blinds and reflected block forms in opaque mobile glazing.
            shape = ((x > .10) & (x < .40) & (y > .45 + .16*x)) | ((x > .69) & (y > .30 - .12*x))
            slats = .084*np.sin(yy*.47)*(y>.37) if name == 'blind glass' else 0
            tone += .31*(1-y) - .27*shape + slats + .09*np.sin(x*5-y*6)
            detail *= .1
        if name == 'shutter':
            relief = np.cos(yy*.50)
            tone += .18*relief
            detail += .11*relief
        if name == 'awning':
            tone += .09*np.cos(xx*.19)
        if name == 'wood':
            tone += .2*np.sin(xx*.26+yy*.02+medium*1.6)
        pixels = np.clip(tone[:,:,None]*tint,0,255).astype(np.uint8)
        label = Image.fromarray(pixels)
        if 16<=idx<=19:
            sign = label.resize((1024,96),Image.Resampling.BICUBIC)
            draw = ImageDraw.Draw(sign)
            draw.rounded_rectangle((17,6,1006,89),5,outline=(164,149,116),width=2)
            first,second = SIGNS[name]
            draw.text((92,48),first,font=ImageFont.truetype(str(FONT),55),anchor='lm',fill=(222,209,178))
            draw.text((930,49),second,font=ImageFont.truetype(str(FONT),30),anchor='rm',fill=(191,181,150))
            label = sign.resize((SIZE,SIZE),Image.Resampling.LANCZOS)
        elif name in SIGNS:
            draw = ImageDraw.Draw(label)
            draw.rounded_rectangle((11,23,245,233),6,outline=(154,140,111),width=3)
            first,second = SIGNS[name]
            size = 44
            while ImageFont.truetype(str(FONT),size).getlength(first) > 218:
                size -= 1
            for text, at, fsize in [(first,104,size),(second,164,20)]:
                font = ImageFont.truetype(str(FONT),fsize)
                draw.text((128,at+1),text,font=font,anchor='mm',fill=(39,35,30))
                draw.text((127,at),text,font=font,anchor='mm',fill=(207,194,163))
            label = Image.blend(label, Image.fromarray(pixels), .08)

        pos = (idx%COLS*SIZE, (ROWS-1-idx//COLS)*SIZE)
        base.paste(label,pos)
        if scan:
            normal.paste(Image.open(SCANS/f'{scan}_nor_gl.jpg').convert('RGB').resize((SIZE,SIZE),Image.Resampling.LANCZOS),pos)
        else:
            dy,dx = np.gradient(detail)
            n = np.stack((-dx*2,dy*2,np.ones_like(dx)),axis=-1)
            n /= np.linalg.norm(n,axis=-1)[:,:,None]
            normal.paste(Image.fromarray(np.rint((n*.5+.5)*255).astype(np.uint8)),pos)
        packed = np.empty((SIZE,SIZE,4),dtype=np.uint8)
        packed[:,:,0] = int(metallic*255)
        packed[:,:,1] = np.clip(238 - underneath*35 + medium*19,0,255)
        packed[:,:,2] = 0
        packed[:,:,3] = np.clip((smooth+medium*.11)*255,0,255)
        mask.paste(Image.fromarray(packed),pos)
    base.save(OUT/'Switchback_BaseColor.png',optimize=True)
    normal.save(OUT/'Switchback_Normal.png',optimize=True)
    mask.save(OUT/'Switchback_Mask.png',optimize=True)

if __name__ == '__main__':
    main()
