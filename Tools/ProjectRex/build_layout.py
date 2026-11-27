"""Build the authoritative 8 km Rudrapur network and authored Bazaar Ward plot data."""
import json
from pathlib import Path

root=Path(__file__).resolve().parents[2]
directory=root/'Assets/ProjectRex/Data'
districts=[
    ('D01','City Centre',350,625,720),('D02','Old City',-1520,120,610),
    ('D03','Technology Park',2350,960,720),('D04','Residential Colonies',1780,-1100,820),
    ('D05','Bazaar Ward',960,-350,430),('D06','Foundry District',-1650,-1100,690),
    ('D07','Seafront',750,-2070,880),('D08','Rudrapur Port',-1330,-1770,470),
    ('D09','Railway District',-486,630,570),('D10','International Airport',2850,-600,820),
    ('D11','Sentinel Cantonment',2700,2550,590),('D12','Monsoon Research Campus',1000,2540,620),
    ('D13','Terrace Housing',-1280,1440,520),('D14','Civic Quarter',200,1330,630),
    ('D15','Rudrapur University',1750,1800,670),('D16','Konda Hills',-1350,2910,1040),
]
landmarks=[
    ('D01','Rudra Exchange',340,635),('D02','Sangam Gateway',-1530,195),
    ('D03','Nila Technology Park',2310,990),('D04','Mango Court',1785,-1140),
    ('D05','Gulmohar Market',905,-300),('D06','Foundry Crane Yard',-1690,-1140),
    ('D07','Kadal Lighthouse',680,-2070),('D08','South Cargo Quay',-1330,-1855),
    ('D09','Rudrapur Junction',-476,735),('D10','Terminal One',3040,-650),
    ('D11','Sentinel Gate',2710,2490),('D12','Monsoon Observatory',980,2480),
    ('D13','Terrace Commons',-1320,1470),('D14','Civic Plaza',210,1280),
    ('D15','South Campus Gate',1740,1710),('D16','Konda Fort',-1480,3235),
]
nodes={}
links=[]
def node(name,x,z):
    assert name not in nodes
    nodes[name]=(x,z)

def route(names,lanes,kind='street'):
    for a,b in zip(names,names[1:]):
        assert a in nodes and b in nodes
        assert not any({link['a'],link['b']}=={a,b} for link in links)
        links.append(dict(a=a,b=b,lanes=lanes,kind=kind))

for ix,x in enumerate((728,842,960,1078,1192)):
    for iz,z in enumerate((-582,-466,-350,-234,-118)):
        node(f'B{ix}{iz}',x,z)
for ix in (0,2,4):
    route([f'B{ix}{iz}' for iz in range(5)],4 if ix==2 else 2)
for iz in (0,2,4):
    route([f'B{ix}{iz}' for ix in range(5)],4 if iz==2 else 2)
for ix in (1,3):
    route([f'B{ix}{iz}' for iz in range(5)],1,'alley')
for iz in (1,3):
    route([f'B{ix}{iz}' for ix in range(5)],2)

for name,x,z in (
    ('MarketSouth',960,-870),('Seafront',750,-2030),('PortEast',-1320,-1770),
    ('Foundry',-1680,-1090),('CanalWest',-1150,-630),('CanalEast',-305,-630),
    ('OldCity',-1510,155),('RailWest',-1210,665),('RailEast',-425,665),
    ('Exchange',365,625),('Civic',220,1320),('HillsEast',-305,2150),
    ('Terraces',-1340,1510),('FortRoad',-1440,3190),('HillGate',-700,2720),
    ('University',1740,1730),('Technology',2260,975),('Research',985,2490),
    ('Cantonment',2670,2510),('AirportNorth',3160,550),('Airport',3060,-660),
    ('Residential',1775,-1070),('AirportRing',2670,-1300),
):
    node(name,x,z)
route(['B20','MarketSouth','Seafront'],4)
route(['Seafront','PortEast'],4,'bridge')
route(['PortEast','Foundry','CanalWest','OldCity','RailWest','Terraces','FortRoad'],2)
route(['CanalWest','CanalEast'],6,'bridge')
route(['CanalEast','B00'],6)
route(['RailWest','RailEast'],4,'bridge')
route(['RailEast','Exchange','B24'],6)
route(['Exchange','Civic','HillsEast'],4)
route(['HillsEast','HillGate'],4,'bridge')
route(['HillGate','FortRoad'],4)
route(['Civic','Research','Cantonment'],4)
route(['Civic','University','Technology','B44'],6)
route(['Research','University'],2)
route(['Technology','AirportNorth','Airport','AirportRing','Residential','MarketSouth'],8)
route(['Residential','B40'],4)
route(['Airport','B42'],6)

# Use the same geographic nodes for map, road preview and future railway construction.
rail=[]
for kind,names in (
    ('rail',['PortEast','Foundry','CanalWest','RailWest','RailEast','Exchange','University','Cantonment']),
    ('metro',['Seafront','MarketSouth','B20','B22','B24','Exchange','Civic','University','Technology','AirportNorth','Airport']),
):
    for a,b in zip(names,names[1:]):
        rail.append(dict(a=a,b=b,kind=kind))

# Three paths per 114 m cell. Fine-grained plots use deep plots and room for service alleys.
plots=[]
for ix,x in enumerate((728,842,960,1078)):
    for iz,z in enumerate((-582,-466,-350,-234)):
        cell_width=(114,118,118,114)[ix]
        cell_depth=116
        for end in (0,1):
            zz=z+(17 if end==0 else cell_depth-17)
            yaw=180 if end==0 else 0
            for bay in range(4):
                xx=x+19+bay*((cell_width-38)/3)
                shop_row=(ix in (1,2) and (iz==1 and end==1 or iz==2 and end==0))
                style=('banyan','lime','terracotta','terrace')[(bay+ix*3+iz*2+end)%4]
                plots.append(dict(style='bazaar' if shop_row else style,x=round(xx,2),z=zz,
                                  width=13+(bay+iz)%3*1.4,depth=13+(ix+bay)%3*1.7,
                                  floors=2+(2*bay+ix+iz+end)%4,yaw=yaw,
                                  roofAccess=shop_row and bay==1 and ((ix==1 and iz==1) or (ix==2 and iz==2))))
        for end in (0,1):
            xx=x+(15 if end==0 else cell_width-15)
            for bay in range(2):
                plots.append(dict(style=('lime','terracotta','terrace')[(ix+iz+end+bay)%3],x=xx,
                                  z=z+46+bay*23,width=13.2,depth=12+(ix+iz+bay)%3*1.3,
                                  floors=2+(bay+ix+iz)%4,yaw=-90 if end==0 else 90,roofAccess=False))

# Node references and connectivity are checked before writing the data.
neighbours={name:[] for name in nodes}
for link in links:
    a,b=link['a'],link['b']
    neighbours[a].append(b)
    neighbours[b].append(a)
visited={'B20'}
pending=['B20']
while pending:
    for name in neighbours[pending.pop()]:
        if name not in visited:
            visited.add(name)
            pending.append(name)
assert len(visited)==len(nodes)
assert all(abs(x)<=4000 and abs(z)<=4000 for x,z in nodes.values())

data=dict(version=1,halfSize=4000,tileSize=500,slice=dict(x=960,z=-350,width=500),
    spawn=dict(x=966,z=-555),seaLevel=0,
    river=[dict(x=x,z=z) for x,z in [(-810,3850),(-620,2800),(-548,1820),(-703,950),
             (-905,220),(-795,-630),(-790,-1210),(-1130,-1770),(-1400,-2220)]],
    districts=[dict(id=id,name=name,x=x,z=z,radius=radius) for id,name,x,z,radius in districts],
    landmarks=[dict(district=id,name=name,x=x,z=z) for id,name,x,z in landmarks],
    nodes=[dict(id=id,x=x,z=z) for id,(x,z) in nodes.items()],links=links,rail=rail,plots=plots,
    markets=[dict(x=902,z=-402,width=58,depth=36),dict(x=1017,z=-294,width=56,depth=32)],
    palms=[dict(x=x,z=z) for x,z in [(874,-417),(931,-417),(875,-384),(930,-385),
                                   (991,-307),(1043,-307),(993,-280),(1041,-280)]],
    busStops=[dict(x=951.55,z=-435,yaw=90),dict(x=968.45,z=-270,yaw=-90)])

directory.mkdir(parents=True,exist_ok=True)
(directory/'Rudrapur.json').write_text(json.dumps(data,indent=2,ensure_ascii=False)+'\n')
print(f"{len(districts)} districts, {len(nodes)} road nodes, {len(links)} road links, {len(plots)} plots")
