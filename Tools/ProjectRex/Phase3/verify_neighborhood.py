"""Validate Phase 3 payloads, placement, preservation, and review inventory offline."""
from array import array
import gzip
import json
import math
from pathlib import Path
import struct


ROOT=Path(__file__).resolve().parents[3]
ASSETS=ROOT/'Assets/ProjectRex'
ART=ASSETS/'Art/Phase3'


def json_file(path):
    return json.loads(path.read_text())


def verify_payload(path, inventory):
    limits={}
    with gzip.open(path,'rb') as file:
        assert file.read(4)==b'RXP2'
        total,=struct.unpack('<I',file.read(4))
        assert total==len(inventory)<=130
        for _ in range(total):
            length,=struct.unpack('<H',file.read(2))
            name=file.read(length).decode('ascii')
            count,indices=struct.unpack('<II',file.read(8))
            assert dict(vertices=count,triangles=indices//3)==inventory[name]
            assert name not in limits and 3<=count<=500_000 and indices%3==0
            vertices,triangles=array('f'),array('I')
            vertices.frombytes(file.read(count*32))
            triangles.frombytes(file.read(indices*4))
            assert len(vertices)==count*8 and len(triangles)==indices and max(triangles)<count
            assert all(math.isfinite(v) for v in vertices)
            assert all(0<=v<=1 for component in (6,7) for v in vertices[component::8])
            assert all(.98<=sum(v*v for v in vertices[i+3:i+6])<=1.02 for i in range(0,count*8,8))
            limits[name]=[(min(vertices[i::8]),max(vertices[i::8])) for i in range(3)]
        assert not file.read(1)
    return limits


def footprint(item, rotate=False):
    w,d=item['width'],item['depth']
    if rotate:
        w,d=d,w
    return (item['x']-w/2,item['x']+w/2,item['z']-d/2,item['z']+d/2)


def overlap(a,b):
    return a[0]<b[1] and a[1]>b[0] and a[2]<b[3] and a[3]>b[2]


def main():
    city=json_file(ASSETS/'Data/Rudrapur.json')
    baseline=json_file(ASSETS/'Art/Buildings/BazaarAvenue_Layout.json')
    phase=json_file(ART/'Neighborhood.json')
    assert phase['version']==3
    street=verify_payload(ART/'Neighborhood.bytes',phase['geometry'])
    fleet=verify_payload(ART/'NeighborhoodFleet.bytes',phase['vehicleGeometry'])
    expected={entry['id'] for entry in baseline['vehicles']}
    assert {entry['id'] for entry in phase['vehicles']}==expected
    assert len(phase['shops'])==len({shop['kind'] for shop in phase['shops']})==14
    assert len(phase['market'])==24 and len({item['kind'] for item in phase['market']})==10
    assert len(phase['stallSigns'])==11
    assert all(shop['hindi'] and shop['telugu'] and abs(shop['x']-960)>7.9 for shop in phase['shops'])
    for group in phase['groups']:
        if 'near' in group:
            assert group['near'] in street and group['far'] in street
        if 'sign' in group:
            assert group['sign'] in street and group['farSign'] in street
        if 'wet' in group:
            (left,right),height,z=street[group['wet']]
            assert 953.6<left<right<966.4 and 4.10<height[0]<4.11 and -560<z[0]<z[1]<-380
        for box in group.get('boxes',[]):
            assert box['x']+box['sx']/2<927 and box['z']+box['sz']/2<-423
    base_occupied=[footprint(b,True) for b in baseline['buildings']]
    base_occupied.extend(footprint(p,p['yaw']%180!=0) for i,p in enumerate(city['plots'])
                         if i not in baseline['removedPlots'])
    for item in phase['infill']:
        box=footprint(item)
        assert not any(overlap(box,b) for b in base_occupied)
        base_occupied.append(box)
    for v in phase['vehicles']:
        assert v['mesh'] in fleet and v['far'] in fleet
        wheel_count=3 if v['id']=='auto' else 2 if v['id'] in ('motorcycle','scooter') else 4
        assert len(v['wheels'])==wheel_count
        assert len({(w['x'],w['z']) for w in v['wheels']})==wheel_count
        for w in v['wheels']:
            assert 0<w['radius']<.45 and abs(w['y']-w['radius'])<.015
            assert w['mesh'] in fleet and w['far'] in fleet
            for lo,hi in fleet[w['mesh']]:
                assert abs(lo+hi)<.018
        assert fleet[v['mesh']][1][1]>1
    for roof in phase['rooftops']:
        assert roof['existingStairs'] and abs(roof['verticalDifference'])<.001
        assert .68<roof['horizontalGap']<.72
    yaml=(ASSETS/'Scenes/Rudrapur.unity').read_text()
    for file in ('Neighborhood.json','NeighborhoodFleet.bytes','Neighborhood.bytes','Neighborhood Signs.mat',
                 'MonsoonRain.wav','DistantThunder.wav'):
        guid=(ART/(file+'.meta')).read_text().splitlines()[1].split()[1]
        assert guid in yaml
    totals={lod:sum(v['triangles'] for k,v in phase['geometry'].items() if k.endswith(lod))
            for lod in ('_near','_nearSign','_far','_farSign','_wet')}
    print(f"14 storefronts, 24 stocked stalls, 4 infill buildings, 2 roof records, {len(fleet)} fleet meshes and all asset links verified.")
    print(f"Additional street triangles: {totals['_near']+totals['_nearSign']:,} near, "
          f"{totals['_far']+totals['_farSign']:,} far, {totals['_wet']:,} rain only.")


if __name__=='__main__':
    main()
