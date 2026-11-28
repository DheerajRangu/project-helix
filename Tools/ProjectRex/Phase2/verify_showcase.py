"""Verify payload integrity, asset counts and protected floor plan clearances."""
import gzip
import json
from pathlib import Path
import struct

import numpy as np

ROOT=Path(__file__).resolve().parents[3]
ART=ROOT/'Assets/ProjectRex/Art'
manifest=json.loads((ART/'Buildings/BazaarAvenue_Layout.json').read_text())
world=json.loads((ROOT/'Assets/ProjectRex/Data/Rudrapur.json').read_text())

def read_items(path, inventory):
    sizes={}
    with gzip.open(path,'rb') as f:
        assert f.read(4)==b'RXP2',path
        records,=struct.unpack('<I',f.read(4))
        for _ in range(records):
            n,=struct.unpack('<H',f.read(2))
            name=f.read(n).decode('ascii')
            v,c=struct.unpack('<II',f.read(8))
            points=np.frombuffer(f.read(v*32),dtype='<f4').reshape(v,8)
            indices=np.frombuffer(f.read(c*4),dtype='<i4').reshape(-1,3)
            assert name not in sizes and name in inventory,(path,name)
            assert 3<=v<=500_000 and 3<=c<=1_300_000
            assert v==inventory[name]['vertices'] and c==inventory[name]['triangles']*3,(path,name)
            assert np.isfinite(points).all() and ((points[:,6:]>=0)&(points[:,6:]<=1)).all(),name
            assert indices.min()>=0 and indices.max()<v,name
            assert np.allclose(np.linalg.norm(points[:,3:6],axis=1),1,atol=.002),name
            p=points[indices,:3].astype(np.float64)
            area=np.linalg.norm(np.cross(p[:,1]-p[:,0],p[:,2]-p[:,0]),axis=1)*.5
            assert (area>1e-9).all(),(name,int((area<=1e-9).sum()))
            if inventory[name]['material']=='collision':
                assert (np.cross(p[:,1]-p[:,0],p[:,2]-p[:,0])[:,1]>0).all(),name
            sizes[name]=(points[:,:3].min(axis=0),points[:,:3].max(axis=0))
        assert f.read()==b'' and len(sizes)==len(inventory),path
    return sizes

for folder,name,index in [('Buildings','BazaarAvenue_Scene','geometry'),('Buildings','BazaarArchitecture','libraryGeometry'),
    ('Vehicles','BazaarVehicles','vehicleGeometry'),('StreetProps','BazaarStalls','BazaarStalls'),
    ('Vegetation','BazaarTrees','BazaarTrees'),('Infrastructure','BazaarUtility','BazaarUtility'),
    ('Decals','BazaarRoadWear','BazaarRoadWear')]:
    read_items(ART/folder/(name+'.bytes'),manifest[index])

assert len(manifest['buildings'])==len({b['name'] for b in manifest['buildings']})==30
assert len({b['style'] for b in manifest['buildings']})>=18
assert len(manifest['vehicles'])==9 and len(manifest['BazaarStalls'])==10
assert all(0<=i<len(world['plots']) for i in manifest['removedPlots'])
market=manifest['marketEntranceZ']
assert -457<market<-385

for group in manifest['groups']:
    for box in group['boxes']:
        x,z,w,d=box['x'],box['z'],box['sx'],box['sz']
        assert box['y']>=4 and min(w,d,box['sy'])>0
        assert not (x+w/2>953.6 and x-w/2<966.4),'Avenue lane obstructed'
        assert not (z+d/2>-469.20 and z-d/2<-462.80),'Cross street obstructed'
        assert not (x+w/2>927 and x-w/2<949.8 and z+d/2>market-.65 and z-d/2<market+.65),('Market passage obstructed',group['id'],box)
near=sum(manifest['geometry'][g['near']]['triangles'] for g in manifest['groups'])
far=sum(manifest['geometry'][g['far']]['triangles'] for g in manifest['groups'])
assert far<near*.17
print(f"Verified {len(manifest['buildings'])} buildings, {len(manifest['BazaarStalls'])} stall types and {len(manifest['vehicles'])} vehicle types.")
print(f"{len(manifest['groups'])} showcase batches, {near:,} near triangles and {far:,} far triangles.")
print("All payloads passed bounds, UV, triangle and normal checks. Collision envelopes clear the avenue, cross street and market passage.")
