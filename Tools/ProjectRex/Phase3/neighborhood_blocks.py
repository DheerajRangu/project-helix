"""Authored infill on a vacant strip along Gulmohar Market's south edge."""
from dataclasses import replace

from showcase_buildings import DESIGNS, building, storeys
from showcase_geometry import *


INFILL = [
    ('Marigold Lane House', 880.0, -428.3, 10.4, 7.8, 0, 3),
    ('Gulmohar Terraces', 891.7, -428.7, 11.5, 8.4, 7, 4),
    ('Lal Gali Apartments', 904.5, -428.0, 11.9, 7.2, 6, 4),
    ('Clockmaker Courtyard', 917.9, -428.8, 11.7, 8.1, 3, 3),
]


def market_infill(group, position):
    records, boxes = [], []
    for index,(name,x,z,width,depth,design,floors) in enumerate(INFILL):
        original=DESIGNS[design]
        layout=replace(original,name=name,depth=depth,floors=floors,sign=-1)
        for lod in ('near','far'):
            batch,_,_=building(layout,width,lod=='near',104+index)
            group[lod].append(batch,position(x,z,.076))
        height=sum(storeys(layout))+.10
        boxes.append(dict(x=x,y=4.076+height/2,z=z,sx=width,sy=height,sz=depth))
        if original.style=='courtyard':
            boxes.append(dict(x=x+width*.18,y=7.826,z=z-depth*.5-.26,sx=width*.37,sy=7.50,sz=2.36))
        records.append(dict(name=name,x=x,z=z,width=width,depth=depth,floors=floors,height=height,style=original.style))
        for lod in ('near','far'):
            sidewalk=group[lod]
            a,b,c=position(x,z+depth/2+.645,.071)
            sidewalk.box(a,b,c,width-.05,1.11,.095,PAVERS)
            if lod=='near':
                for offset in(-width*.37,width*.34):
                    sidewalk.box(a+offset,b-.42,c+.083,.67,.43,.31,BRICK)
                    sidewalk.ellipsoid(a+offset,b-.43,c+.41,.31,.22,.23,LEAVES,8,4)
    return records,boxes


def alley_service(mesh, sign, position, entrance):
    for x,z,side in [(934.9,entrance+1.65,-1),(942.35,entrance-1.65,1),(947.20,entrance+1.65,-1)]:
        a,b,c=position(x,z,.147)
        mesh.box(a,b,c+.85,.39,.16,.47,IRON)
        mesh.box(a,b+side*.095,c+.919,.29,.033,.28,ALLOY)
        mesh.beam((a+.13,b,c+1.21),(a+.13,b,c+3.2),.018,IRON,6)
        mesh.beam((a+.13,b,c+3.2),(a+.89,b,c+3.2),.017,IRON,6)
        mesh.box(a+.91,b+side*.052,c+3.16,.22,.12,.112,LAMP)
    x,y,z=position(943.2,entrance+1.57,2.7)
    sign.origin=Vector((x,y,z))
    sign.rotation=math.pi
    sign.plate(0,0,0,1.23,.22,24)
    sign.rotation=0
    sign.origin=Vector()
