"""Check the checked-in Rudrapur layout and Unity asset references without opening the editor."""
import itertools
import json
import math
import re
from pathlib import Path

root=Path(__file__).resolve().parents[2]
world=root/'Assets/ProjectRex'
map_data=json.loads((world/'Data/Rudrapur.json').read_text())
nodes={node['id']:(node['x'],node['z']) for node in map_data['nodes']}
river=[(p['x'],p['z']) for p in map_data['river']]

def channel_distance(x,z):
    distances=[]
    for (ax,az),(bx,bz) in zip(river,river[1:]):
        dx,dz=bx-ax,bz-az
        t=max(0,min(1,((x-ax)*dx+(z-az)*dz)/(dx*dx+dz*dz)))
        distances.append(math.hypot(x-ax-t*dx,z-az-t*dz))
    return min(distances)

def submerged(x,z):
    west=-2530+math.sin((z+920)/630)*185+math.sin(z/260)*49
    south=-2240+math.sin((x+240)/710)*145+math.cos(x/360)*40
    return (x<west or z<south or math.hypot(x+1240,z-2600)<157
            or channel_distance(x,z)<55+math.sin(z/450)*13)

def sub(a,b):
    return a[0]-b[0],a[1]-b[1]

def cross(a,b):
    return a[0]*b[1]-a[1]*b[0]

def bounds(x,z,w,d):
    return x-w*.5,x+w*.5,z-d*.5,z+d*.5

def overlap(a,b):
    return a[0]<b[1] and a[1]>b[0] and a[2]<b[3] and a[3]>b[2]

assert map_data['halfSize']==4000 and map_data['tileSize']==500
assert len(nodes)==len(map_data['nodes'])
assert all(not submerged(p['x'],p['z']) for p in map_data['districts']+map_data['landmarks'])
assert sorted(d['id'] for d in map_data['districts'])==[f'D{i:02}' for i in range(1,17)]
roads=map_data['links']
edges=set()
adjacent={name:set() for name in nodes}
for road in roads:
    a,b=road['a'],road['b']
    assert a!=b and frozenset((a,b)) not in edges
    assert road['lanes'] in {1,2,4,6,8}
    edges.add(frozenset((a,b)))
    adjacent[a].add(b)
    adjacent[b].add(a)
    ax,az=nodes[a]; bx,bz=nodes[b]
    assert not submerged(ax,az) and not submerged(bx,bz),(a,b)
    if road['kind']!='bridge':
        assert all(not submerged(ax+(bx-ax)*k/160,az+(bz-az)*k/160) for k in range(161)),(a,b)
connected={'B20'}
pending=['B20']
while pending:
    for other in adjacent[pending.pop()]-connected:
        pending.append(other)
        connected.add(other)
assert len(connected)==len(nodes)
assert all(link['a'] in nodes and link['b'] in nodes for link in map_data['rail'])
for left,right in itertools.combinations(roads,2):
    endpoints={left['a'],left['b']}
    if 'bridge' in (left['kind'],right['kind']) or endpoints & {right['a'],right['b']}:
        continue
    a,b=nodes[left['a']],nodes[left['b']]
    c,d=nodes[right['a']],nodes[right['b']]
    u,v=sub(b,a),sub(d,c)
    determinant=cross(u,v)
    if abs(determinant) < 1e-8:
        continue
    t=cross(sub(c,a),v)/determinant
    s=cross(sub(c,a),u)/determinant
    assert not (0.00001<t<.99999 and 0.00001<s<.99999),(left,right)

plots=[]
for plot in map_data['plots']:
    w,d=plot['width'],plot['depth']
    if plot['yaw']%180:
        w,d=d,w
    box=bounds(plot['x'],plot['z'],w+.5,d+.5)
    assert 710<=box[0]<box[1]<=1210 and -600<=box[2]<box[3]<=-100
    assert all(not overlap(box,other) for other in plots),plot
    plots.append(box)
for court in map_data['markets']:
    box=bounds(court['x'],court['z'],court['width'],court['depth'])
    assert all(not overlap(box,plot) for plot in plots),court
assert sum(p['roofAccess'] for p in map_data['plots'])==2

scene=(world/'Scenes/Rudrapur.unity').read_text()
guids={}
for path in (root/'Assets').rglob('*.meta'):
    match=re.search(r'^guid: ([0-9a-f]{32})$',path.read_text(errors='ignore'),re.MULTILINE)
    if match:
        guids.setdefault(match[1],[]).append(path)
for key,file,identifier in re.findall(r'(?m)^  (\w+): \{fileID: (\d+), guid: ([0-9a-f]{32}), type: [23]\}$',scene):
    assert len(guids.get(identifier,[]))==1,(key,identifier)
    asset=guids[identifier][0].with_suffix('')
    assert asset.is_file(),(key,asset)
    if asset.suffix=='.prefab':
        assert re.search(rf'(?m)^--- !u!1 &{file}$',asset.read_text()),(key,file)
print(f"{len(nodes)} connected road nodes, {len(roads)} road links and {len(plots)} disjoint plot footprints verified.")
print("All 16 districts, canal crossings, market court clearances and Rudrapur scene references verified.")
