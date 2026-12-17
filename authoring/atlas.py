"""Build an offline field notebook using the same source as the mod."""

from pathlib import Path
import json

import subprocess
import sys

HERE = Path(__file__).resolve().parent
ROOT = HERE.parent


def read(path):
    return json.loads(path.read_text('utf-8-sig'))



import base64,math,struct
class Soundings:
    """Use the two triangles of each baked cell, as in the server."""
    def __init__(self, bounds, water, grid):
        self.bounds=bounds
        self.water=water
        self.grid=grid
        self.depths=[a/100 for a, in struct.iter_unpack('<h', base64.b64decode(grid['depthCM']))]

    def sample(self,x,z):
        b=self.grid
        u,v=(x-b["x"])/b["step"], (z-b["z"])/b["step"]
        i,j,w=int(u),int(v),b["width"]
        if u<0 or v<0 or i+1>=w or j+1>=b["height"]:return 0.
        u-=i;v-=j
        n=j*w+i
        a,c=self.depths[n],self.depths[n+w+1]
        if u<=v:return (1-v)*a+(v-u)*self.depths[n+w]+u*c
        return (1-u)*a+(u-v)*self.depths[n+1]+v*c

    def zone(self,x,z):
        def contains(r):return abs(x-r['x'])<=r['sx']/2 and abs(z-r['z'])<=r['sz']/2
        if not contains(self.bounds) or self.sample(x,z)<=0 or any(map(contains,self.water['dryRects'])):return None
        if any(math.hypot(x-p['x'],z-p['z'])<=p['radius'] for p in self.water['islands']):return None
        return next((p['id'] for p in self.water['zones'] if contains(p)),None)

    def passage(self,points,margin):
        for a,b in zip(points,points[1:]):
            steps=math.ceil(math.dist(a,b))
            if not steps:raise ValueError('相邻航点重合')
            for i in range(steps+1):
                for dx,dz in self.clearance(margin):
                    x=a[0]+(b[0]-a[0])*i/steps+dx
                    z=a[1]+(b[1]-a[1])*i/steps+dz
                    if self.sample(x,z)<1.5 or not self.zone(x,z):
                        raise ValueError(f'航路水深或净空不足：{x:.1f} / {z:.1f}')

    @staticmethod
    def clearance(radius):
        yield 0,0
        for r in range(1,radius+1):
            for j in range(8):
                yield r*math.cos(j*math.pi/4),r*math.sin(j*math.pi/4)


def routes(info):
    survey=Soundings(info['bounds'],dict(dryRects=info['dry'],islands=info['isles'],zones=info['zones']),info['grid'])
    journal=info['journal']
    start=next(v for v in info['fleet'] if v['kind']=='skiff')
    berth=[start['x'],start['z']]
    outer=[start['x'],start['z']+11]
    survey.passage([berth,outer],1)
    info['tracks']={}
    for key,(x,z,place,_,_) in journal['marks'].items():
        if survey.zone(x,z)!=key:raise ValueError(f'{key}: 推荐落点越界')
        if isinstance(place,list):
            track=[outer,*journal['legs'].get(key,[]),place]
            survey.passage(track,5)
            info['tracks'][key]=[berth,*track]
            start_at=place
        else:
            pose=next(p for p in info['sites'] if p['id']==place)['position']
            start_at=[pose[0],pose[2]]
        if not 3<=math.dist(start_at,[x,z])<=40:raise ValueError(f'{key}: 落点距离异常')

def provisions(info):
    from pack import diet_table
    gear=read(HERE/'tackle.json')
    entries=gear['items']
    prefix=read(ROOT/'mod.json')['id']+'.'
    diet=diet_table(info['fish'],entries,prefix)
    names=info['journal']['baitNames']
    favorites={prefix+p['key']:p['name'] for p in entries if p['slot'] in ('bait','lure')}
    for f in info['fish']:
        f.pop('art')
        f['baits']=diet[f['id']]
    if set().union(*map(lambda f:set(f['baits']),info['fish']))!=names.keys()|favorites.keys():
        raise ValueError('鱼种饵谱与手记索引不一致')
    info['journal']['baitNames']={**favorites,**names}
    info['shops']={p['key']:p['manufacturer'] for p in gear['stalls']}
    info['shops']['office']=next(p['displayName'] for p in info['sites'] if p['id']=='office')
    installed={p['spool']:p['key'] for p in entries if 'spool' in p}
    goods=[]
    for p in entries:
        item={key:p[key] for key in ('key','name','description','category','slot','silverCents','units','portions','spool') if key in p}
        item.update(store=p.get('store','shop'),image=p['model']+'Icon')
        if p['key'] in installed:
            item['installedIn']=installed[p['key']]
        goods.append(item)
    goods.append(dict(key='chart',name=info['title']+'水域图',description='沿岸地形、等深线与青屿港详图。购入后按 M 展开。',
                      category=40,slot='map',silverCents=info['paperSilverCents'],store='office',image='ChartIcon'))
    info['goods']=goods
    info['prefix']=prefix
    return [p['image'] for p in goods]

def check_loadouts(info):
    products = {p['key']: p for p in info['goods'] if not p.get('installedIn')}
    zones = {z['id']: z for z in info['zones']}
    supported = {p for p, row in products.items() if row['category'] == 3}
    kits = read(HERE/'guide/loadouts.json')
    if not kits or len(kits) != len(supported) or {k['parts'][0] for k in kits} != supported:
        raise ValueError('每款钓竿应有一套推荐组合。')
    for k in kits:
        items, zone = k['parts'], zones[k['zone']]
        if any(name not in products for name in items):
            raise ValueError('组合中含未上架配件：' + k['title'])
        bait = info['prefix'] + items[-1]
        if not any(zone['weights'].get(f['id'],0)>0 and bait in f['baits'] for f in info['fish']):
            raise ValueError('钓组与推荐钓点的鱼饵不匹配：' + k['title'])
    info['kits'] = kits


def make():
    subprocess.run([sys.executable, '-B', str(HERE/'pack.py'), '--check'], check=True)
    info = read(HERE/'island.json')
    layout = read(HERE/'water.json')
    data = read(ROOT/'content/island.json')['content'][0]['data']
    info.update(zones=layout['waterRuntime']['zones'], dry=layout['waterRuntime']['dryRects'],
                isles=layout['waterRuntime']['islands'], sites=layout['pointsOfInterest'],
                fleet=layout["waterRuntime"]["transport"]["vehicles"], bounds=layout['waterRects'][0], grid=read(HERE/'bake.json')['grid'],
                hours=data['waterRuntime']['climate']['hours'], journal=read(HERE/'guide/routes.json'))
    if {s['id'] for s in info['zones']} != set(info['journal']['marks']):
        raise ValueError('请为每个钓区标注一个实测落点。')
    routes(info)
    keys=provisions(info)
    check_loadouts(info)
    keys+=['Chart','Navigation','Qingyu','Ways','Pots','Helm','Seat','Headlights','Homeward','Shower','Market','boatyard','galley']
    keys+=[p[3] for p in info['journal']['marks'].values()]
    keys.extend(row['id']+'_mIcon' for row in info['fish'])
    info['images'] = {name: 'data:image/png;base64,'+base64.b64encode(
        (HERE/'gallery'/f'{name}.png').read_bytes()).decode() for name in dict.fromkeys(keys)}
    text = (HERE/'guide/page.html').read_text('utf-8')
    body = json.dumps(info, ensure_ascii=False, allow_nan=False, separators=(',', ':')).replace('<', '\\u003c')
    out = ROOT/'dist'/f"{info['title']}图鉴.html"
    out.parent.mkdir(exist_ok=True)
    out.write_bytes(text.replace('/* SOURCE */', body).encode())
    print(out.name, out.stat().st_size)


if __name__ == '__main__':
    make()
