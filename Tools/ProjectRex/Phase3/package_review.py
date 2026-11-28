"""Create a three-view matched comparison and archive the reviewed Blender JPEGs."""
from pathlib import Path
from zipfile import ZIP_STORED, ZipFile

from PIL import Image, ImageDraw, ImageFont


ROOT=Path(__file__).resolve().parents[3]
PHOTOS=ROOT/'Screenshots/ProjectRex'
PHASE2=PHOTOS/'Phase2'
PHASE3=PHOTOS/'Phase3'
REPORT=ROOT/'Assets/ProjectRex/Documentation/PHASE3_NEIGHBORHOOD.md'
PAIRS=(
    ('Bazaar Avenue entrance','09_Showcase_Entrance.jpg','01_Entering_Bazaar_Avenue.jpg'),
    ('Gulmohar Market aisle','02_Gulmohar_Market.jpg','05_Stocked_Market_Aisle.jpg'),
    ('Bazaar Ward aerial','03_Bazaar_Ward.jpg','12_Neighborhood_Aerial.jpg'),
)


def typeface(size):
    path=Path('/System/Library/Fonts/Helvetica.ttc')
    return ImageFont.truetype(str(path),size) if path.exists() else ImageFont.load_default()


def compose():
    width,height=760,452
    pad,title,row,gap=22,96,482,18
    canvas=Image.new('RGB',(2*width+pad*2+gap,title+row*3+pad),(20,23,26))
    draw=ImageDraw.Draw(canvas)
    draw.text((pad,15),'Rudrapur on the same cameras',font=typeface(33),fill='#F4EEE4')
    draw.text((pad,60),'Phase 2  /  Blender',font=typeface(21),fill='#F4EEE4')
    draw.text((pad+gap+width,60),'Phase 3  /  Blender',font=typeface(21),fill='#F4EEE4')
    for i,(label,left,right) in enumerate(PAIRS):
        y=title+i*row
        for offset,path in enumerate((PHASE2/left,PHASE3/right)):
            with Image.open(path) as raw:
                assert raw.size==(1616,960),path
                canvas.paste(raw.resize((width,height),Image.Resampling.LANCZOS),(pad+offset*(width+gap),y))
        draw.text((pad,y+height+4),label,font=typeface(17),fill='#F4EEE4')
    canvas.save(PHASE3/'15_Matched_Phase2_Phase3.jpg',quality=93)


def package():
    paths=sorted(PHASE3.glob('[0-9][0-9]_*.jpg'))
    assert [int(path.name[:2]) for path in paths]==list(range(1,16))
    with ZipFile(PHASE3/'Rudrapur_Phase3_Blender_Review.zip','w',compression=ZIP_STORED) as archive:
        for path in paths:
            archive.write(path,path.name)
        archive.write(REPORT,REPORT.name)


if __name__=='__main__':
    compose()
    package()
