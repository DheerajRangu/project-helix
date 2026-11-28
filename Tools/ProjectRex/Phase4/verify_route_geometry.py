"""Check the benchmark waypoints against the existing authored collision."""
import json
import math
from pathlib import Path


ROOT = Path(__file__).resolve().parents[3]
REX = ROOT / 'Assets/ProjectRex'
layout = json.loads((REX / 'Data/Rudrapur.json').read_text())
showcase = json.loads((REX / 'Art/Buildings/BazaarAvenue_Layout.json').read_text())
upgrade = json.loads((REX / 'Art/Phase3/Neighborhood.json').read_text())
buildings = {building['id']: building for building in showcase['buildings']}
boxes = [box for group in showcase['groups'] for box in (group.get('boxes') or [])]
radius = .30


def near_coordinate(a, b):
    return abs(a - b) < .04


def wall_box(building):
    return next(box for box in boxes if
                near_coordinate(box['x'], building['x']) and near_coordinate(box['z'], building['z'])
                and near_coordinate(box['sx'], building['depth']) and near_coordinate(box['sz'], building['width']))


def overlaps(box, x, z):
    return abs(box['x'] - x) < box['sx'] / 2 + radius and abs(box['z'] - z) < box['sz'] / 2 + radius


def test():
    start = layout['spawn']
    assert (start['x'], start['z']) == (966, -555)
    assert start['z'] // layout['tileSize'] != showcase['marketEntranceZ'] // layout['tileSize']
    for marker in range(93):
        x = 922.75 + (967.45 - 922.75) * marker / 92
        assert not any(overlaps(box, x, showcase['marketEntranceZ']) for box in boxes), x
    starts = {'REX-BLD-08': (952.08, -421.55), 'REX-BLD-23': (967.91, -443.2),
              'REX-BLD-11': (967.91, -452.8)}
    for building_id, (x, z) in starts.items():
        building = buildings[building_id]
        box = wall_box(building)
        assert not any(overlaps(b, x, z) for b in boxes), building_id
        direction = math.copysign(1, box['x'] - x)
        side = box['x'] - direction * box['sx'] / 2
        gap = abs(side - x)
        assert radius < gap < 1.10 + .16, building_id
        assert abs(box['z'] - z) < box['sz'] / 2 - radius
        candidate = side + direction * 1.3
        assert abs(candidate - box['x']) < box['sx'] / 2 - radius
        assert box['y'] + box['sy'] / 2 > 13
    first, second = [wall_box(buildings[key]) for key in ('REX-BLD-08', 'REX-BLD-07')]
    assert abs(first['z'] - second['z']) - (first['sz'] + second['sz']) / 2 < .72
    assert abs(first['y'] + first['sy']/2 - second['y'] - second['sy']/2) < .002
    assert len(upgrade['rooftops']) == 2
    assert overlaps(second, 949.5, -430.15)
    print('Verified the original spawn, tile boundary, market clearance and three authored wall approaches.')
    print('The adjacent roof boxes have aligned tops and the original link gap.')
    print('Runtime movement, surface casts and collision response require Unity Play Mode.')


if __name__ == '__main__':
    test()
