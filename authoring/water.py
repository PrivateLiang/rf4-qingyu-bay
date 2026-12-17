"""Authored ground, chart and habitat are compiled from the same coordinates."""
import json
import sys
from pathlib import Path

def water():
    return json.loads(Path(__file__).with_name('water.json').read_text('utf-8-sig'))


def serialize():
    return json.dumps(water(), ensure_ascii=False, indent=2)+'\n'

def art():
    # Only appearance enters the bake key; tuning bites never rebuilds meshes.
    fish = json.loads(Path(__file__).with_name('island.json').read_text('utf-8-sig'))['fish']
    return json.dumps({'fish': [dict(id=f['id'], **f['art']) for f in fish]}, indent=2) + '\n'


def geometry():
    # The terrain needs zone outlines and depths, not population weights.
    data = water()
    for zone in data['waterRuntime']['zones']:
        zone.pop('weights')
    return json.dumps(data, ensure_ascii=False, indent=2) + '\n'


if __name__ == '__main__':
    Path(sys.argv[1]).write_text(geometry(), encoding='utf8', newline='\n')
    Path(sys.argv[1]).with_name('fish.json').write_text(art(), encoding='utf8', newline='\n')
