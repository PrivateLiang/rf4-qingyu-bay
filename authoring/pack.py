"""Build a data-only OFCM package, with or without the Unity editor."""
import argparse
import base64
import hashlib
import json
import math
from pathlib import Path
import re
import shutil
import tempfile
import zipfile

import water

author = Path(__file__).resolve().parent
root = author.parent
art_files = ('qingyu.bundle', 'bay.bundle')


def sha(data):
    return hashlib.sha256(data).hexdigest()


def read_json(path):
    return json.loads(path.read_text(encoding='utf-8-sig'))


def write_json(path, data):
    # Preserve the bytes of the tested package on every platform.
    path.write_bytes((json.dumps(data, ensure_ascii=False, indent=2, allow_nan=False) + '\n')
                     .replace('\n', '\r\n').encode('utf-8'))


def art_sources(folder):
    # Text hashes survive CRLF conversions when a sample is unpacked on Windows.
    scripts = sorted((folder/'Editor').glob('Qingyu*.cs'))
    shaders = sorted((folder if folder == author else folder/'Qingyu').glob('Qingyu*.shader'))
    inputs = {p.name: sha(p.read_text('utf-8-sig').encode('utf-8')) for p in scripts + shaders}
    for texture in sorted((folder/'Biome').glob('*.png')):
        inputs['Biome/' + texture.name] = sha(texture.read_bytes())
    return inputs


def geometry(build):
    sources = art_sources(author)
    layout = sha((water.geometry() + water.art()).encode('utf-8'))
    if build is None:
        cache = read_json(author / 'bake.json')
        if not sources or cache.get('sources') != sources:
            raise ValueError('生成器或着色器发生变化，请重新烘焙美术资源。')
        if cache['layout'] != layout:
            raise ValueError('布局已变更，请重新生成 Unity 场景和水深数据。')
        source = root / 'assets'
    else:
        source = build.resolve()
        if not sources or art_sources(source.parent/'Assets') != sources:
            raise ValueError('Unity 工程使用的美术脚本或着色器与作者目录不一致。')
        if (source / 'water.json').read_text('utf-8-sig') != water.geometry():
            raise ValueError('Unity 工程的 water.json 与当前布局不匹配。')
        if (source / 'fish.json').read_text('utf-8-sig') != water.art():
            raise ValueError('Unity 工程的鱼种美术参数与当前内容不匹配。')
        cache = dict(layout=layout, sources=sources, grid=read_json(build / 'bathymetry.json'), bundles={})
        for file in art_files:
            lines = (source / (file+'.manifest')).read_text('utf-8-sig').splitlines()
            assets = sorted(line[2:].lower() for line in lines if line.startswith('- Assets/'))
            cache['bundles'][file] = dict(sha256=sha((source/file).read_bytes()), paths=assets)
    for file in art_files:
        if sha((source/file).read_bytes()) != cache['bundles'][file]['sha256']:
            raise ValueError('资源与构建记录不匹配：' + file)
    grid = cache['grid']
    if len(base64.b64decode(grid['depthCM'], validate=True)) != grid['width']*grid['height']*2:
        raise ValueError('水深网格长度不匹配。')
    return source, cache

def validate(settings, layout):
    def integer(key, high):
        value = settings[key]
        if type(value) is not int or not 1 <= value <= high:
            raise ValueError(f'{key} 必须是 1 至 {high} 的整数。')

    if not re.fullmatch(r'[0-9]+\.[0-9]+\.[0-9]+', settings['version']):
        raise ValueError('版本号必须使用 x.y.z 格式。')
    integer('paperSilverCents', 2**31-1)
    integer('marketPercent', 500)
    ratings = settings.get("techniqueRatings")
    if not isinstance(ratings, list) or len(ratings) != 4 or any(
            type(n) is not int or not 0 <= n <= 10 for n in ratings):
        raise ValueError('请按浮子、纺车、沉底、海钓顺序填写四个 0 至 10 的整数。')
    optics = settings.get('optics')
    if optics is not None:
        if not isinstance(optics, dict) or type(optics.get('version')) is not int or optics['version'] != 1:
            raise ValueError('不支持的水面参数版本。')
        def check(key, value, low, high):
            if type(value) not in (float, int) or not low <= value <= high:
                raise ValueError(f'水面参数 {key} 需要在 {low} 至 {high} 之间。')
        for key in ('deep', 'grazing', 'scatter', 'attenuation'):
            if not isinstance(optics.get(key), list) or len(optics[key]) != 3:
                raise ValueError(f'水面参数 {key} 需要 RGB 三个分量。')
            limits = (.01, 64) if key == 'attenuation' else (0, 1)
            for channel in optics[key]:
                check(key, channel, *limits)
        for key, limits in dict(subsurface=(0, 2), sunScatter=(0, 4), sunFalloff=(1, 32),
                                fresnel=(1, 10), roughness=(0, 1)).items():
            check(key, optics.get(key), *limits)
    if not 1 <= len(settings['weather']) <= 31:
        raise ValueError('天气周期应为 1 至 31 个整天。')
    for day, row in enumerate(settings['weather'], 1):
        low, high, clouds, rain, thunder, wind, direction, fog, temp = row
        if not (-60 <= low <= high <= 60 and 0 <= wind <= 180 and
                all(0 <= x <= 1 for x in (clouds, rain, thunder, fog)) and
                type(direction) is int and 0 <= direction <= 8 and type(temp) is int and 0 <= temp <= 3):
            raise ValueError(f'第 {day} 天天气超出允许范围。')
    rows = settings['fish'] + settings['nativeFish']
    species = {f['id'] for f in rows}
    if len(rows) != len(species) or len(rows) > 256:
        raise ValueError('原版鱼与包内鱼的编号必须唯一，合计最多 256 种。')
    seen = set()
    for zone in layout['waterRuntime']['zones']:
        weights = zone['weights']
        if not weights or set(weights) - species or not all(0 < w <= 100 for w in weights.values()):
            raise ValueError('钓区权重与鱼种清单不匹配：' + zone['id'])
        seen.update(weights)
    for row in rows:
        key = row['id']
        low, high = row['depthM']
        activity = row['activity']
        if not (key in seen and 0 < row['weight'] <= 1e6 and 0 <= low < high <= 300 and
                len(activity) == 6 and all(.05 <= n <= 5 for n in activity) and
                .1 <= row['rainFactor'] <= 5):
            raise ValueError('缺少有效栖息地：' + key)
    for row in settings['fish']:
        if not row['baits'] or not row['description'].strip():
            raise ValueError('缺少鱼饵或鱼种说明：' + row['id'])


def diet_table(fish, items, prefix):
    """Resolve the pack's lure/food affinities into exact IDs, never the other way around."""
    local = {p['key']:p for p in items if p['slot'] in ('bait', 'lure')}
    paired = {}
    for key, item in local.items():
        if 'dietAs' in item:
            token = item['dietAs']
            if not token or token.startswith('@'):
                raise ValueError('无效饵谱来源：'+key)
            paired.setdefault(token, []).append(key)
    concrete = {}
    assigned = set()
    for f in fish:
        entries = []
        for token in f['baits']:
            if token.startswith('@'):
                key = token[1:]
                if key not in local:
                    raise ValueError(f"{f['id']} 引用了不存在的钓饵：{token}")
                entries.append(prefix+key)
                assigned.add(key)
            else:
                entries.append(token)
                for key in paired.get(token, ()):
                    entries.append(prefix+key)
                    assigned.add(key)
        concrete[f['id']] = list(dict.fromkeys(entries))
    unserved = local.keys() - assigned
    if unserved:
        raise ValueError('缺少适用鱼种：'+', '.join(sorted(unserved)))
    return concrete


def compile_pack(target, source, cache):
    settings = read_json(author / 'island.json')
    validate(settings, water.water())
    for folder in ['assets', 'content']:
        (target / folder).mkdir()

    def dump(path, obj):
        write_json(target / path, obj)

    def bundle(file):
        shutil.copyfile(source/file, target/'assets'/file)
        return {'sha256':cache['bundles'][file]['sha256'], 'unityVersion':'2022.3.62f3'}

    specs={f['id']:f for f in settings['fish']}
    if len(specs)!=len(settings['fish']): raise ValueError('Duplicate fish key')
    fishset=[tuple(f[k] for k in ('id','name','min','max','qualifying','star','blue','weight')) for f in specs.values()]
    for key,_,lo,hi,qualify,star,blue,_ in fishset:
        if not (0 < lo < qualify < star < blue <= hi):
            raise ValueError(f'{key}: expected min < qualifying < star < blue <= max (grams)')
    art=bundle('qingyu.bundle')
    scene=bundle('bay.bundle')
    owner='fieldlab.qingyu'
    pk=owner+'.'
    level='level_qingyu_bay'
    caps=['content.items','content.maps','content.fish']
    files=['content/tackle.json','content/island.json']
    dump('mod.json',dict(id=owner,name='威海 · 青屿湾',version=settings['version'],apiVersion='0.9.0',gameVersion='4.0.25034',scope='player',enabled=True,dependencies=[],
     client=dict(enabled=True,runtime='declarative',contentFiles=files,capabilities=caps+['content.assets']),
     server=dict(enabled=True,required=False,runtime='none',protocol='ofcm.mod.v1',contentFiles=files,capabilities=caps)))
    def asset(name,kind='ItemModel',ext='prefab',**props):
        return dict(id=pk+'art.'+name,kind='asset',assetKind=kind,bundleFile='assets/qingyu.bundle',
            assetPath='assets/qingyu/'+name.lower()+'.'+ext,properties={**art,**props})
    body=water.water()
    body['travel']=dict(mode='independent',defaultSpot=0)
    body['pointsOfInterest'].append(dict(id='Land',kind='spawn',**body['spawn']))
    body['spotSpawns']=[dict(spot=0,poiId='Land')]
    body['mapViews']=dict(minimapAssetId=pk+'art.Navigation',previewAssetId=pk+'art.IslandCard')
    if settings.get('optics') is not None:
        body['waterRuntime']['optics'] = settings['optics']
    hours=[]
    for low,high,cloud,rain,thunder,wind,direction,fog,temp in settings['weather']:
        for h in range(24):
            warmth=(1+math.cos((h-15)*math.pi/12))/2
            hours.append([round(low+(high-low)*warmth,2),cloud,rain,thunder,round(wind*(.55+.45*warmth),2),
                          direction,round(fog*(1-warmth),3),temp])
    body['waterRuntime'].update(climate=dict(version=1,hours=hours),services=dict(
        version=1,paperItemId=pk+'paper',marketPercent=settings['marketPercent']))
    tackle=read_json(author/'tackle.json')
    diets=diet_table(settings['fish'], tackle['items'], pk)
    stalls={s['key']:s['manufacturer'] for s in tackle['stalls']}
    if len(stalls)!=len(tackle['stalls']) or 'office' in stalls:
        raise ValueError('Duplicate or reserved shelf')
    nodes={}
    for poi in body['pointsOfInterest']:
        poi.pop('frontage',None)
        if poi['kind']=='shop':
            key=poi.pop('shelf')
            if not key or key in nodes or (poi['interaction']=='administration') != (key=='office'):
                raise ValueError('Unmatched or repeated counter: '+key)
            nodes[key]=poi['interaction']
            poi['properties']={'shopId':pk+key}
        if poi['kind']=='market':
            poi['properties']={'marketId':pk+'market'}
    if nodes.keys()!=stalls.keys()|{'office'}:
        raise ValueError('Every store needs exactly one counter and a stocked shelf.')
    body['waterRuntime']['grid']=cache['grid']
    isle=[dict(id=pk+'island',kind='map',mapKey=level,displayName=settings['title'],sceneName=level,
     assetBundleFile='assets/bay.bundle',sceneAssetPath='Assets/Qingyu/'+level+'.unity',serverLocationKey=level,
     thumbnailAssetId=pk+'art.IslandCard',
     properties=dict(**scene,chartAssetId=pk+'art.IslandChart',minimapAssetId=pk+'art.Navigation',
                     landing='Land',techniqueRatings=','.join(map(str, settings['techniqueRatings'])),
        minLevel='1', fareSilver='0',
        travelDescription=settings['intro']),
     data=dict(**body,fishRoster=[dict(fishKey=f['id'], weight=f['weight'], habitat=dict(
         source=kind, depthM=f['depthM'], activity=f['activity'], rainFactor=f['rainFactor']))
         for kind, rows in [('pack', settings['fish']), ('native', settings['nativeFish'])] for f in rows]))]
    isle.append(asset('IslandCard','MapThumbnail','asset'))
    isle.append(asset('IslandChart','MapThumbnail','asset'))
    isle.append(asset('Navigation','MapThumbnail','asset'))
    for key,name,lo,hi,qualify,star,blue,w in fishset:
        view = 'dorsal' if specs[key]['art']['flat'] else 'side'
        a=asset(key,'FishModel',fishRole='family',rig='legacy-swim-v1',fishView=view)
        b=asset(key+'_m','FishModel',fishRole='model',rig='legacy-swim-v1',fishView=view)
        icon=asset(key+'_mIcon','ItemIcon','asset')
        isle.extend([a,b,icon,dict(id=pk+key,kind='fish',fishKey=key,displayName=name,mapKeys=[level],
            properties=dict(previewIcon=icon['id'],description=specs[key]['description'],
                            exportFish='true',placementTags='origin:qingyu,water:sea'),
            baits=diets[key],
            weight=w,minWeightG=lo,maxWeightG=hi,trophyWeightG=qualify,trophyLineG=star,superTrophyLineG=blue,
            rarity=specs[key]['rarity'],lengthK=specs[key]['lengthK'],lengthP=.333,modelAssetIds=[a['id'],b['id']])])
    dump(files[1],{'content':isle})

    parts={p['key']:p for p in tackle['items']}
    if len(parts)!=len(tackle['items']) or 'paper' in parts:
        raise ValueError('Duplicate or reserved tackle key')
    fitted={}
    for part in parts.values():
        if 'spool' not in part:
            continue
        spool=part['spool']
        if part['category']!=6 or parts.get(spool,{}).get('category')!=8 or spool in fitted:
            raise ValueError(f"Invalid or shared installed spool: {spool}")
        fitted[spool]=part['key']

    # The order of the art declarations is stable across edits to prices and names.
    things=[]
    for p in parts.values():
        for tag in ('model','effect'):
            if tag in p: things.append(asset(p[tag]))
    for p in parts.values():
        if 'model' in p: things.append(asset(p['model']+'Icon','ItemIcon','asset'))
    things=list({entry['id']:entry for entry in things}.values())
    listings={k:[] for k in stalls}
    for key,p in parts.items():
        sid=pk+key
        shelf=p.get('store','shop')
        if shelf not in stalls: raise ValueError('Unknown counter: '+shelf)
        manufacturer=stalls[shelf]
        channel=nodes[shelf]
        if channel=='food' and p['category']!=26 or channel=='tools' and p['category'] not in (41,42):
            raise ValueError('Wrong type for shelf: '+key)
        extra={'dlmaaeecbci':1}
        if 'units' in p:
            if p['category']!=27 or not 1<=p['units']<=100:
                raise ValueError('Invalid bait pack: '+key)
            extra['ljnnpokapig']=p['units']
        if p.get('use') == 'craft.part.v1':
            if p['category'] not in (41,42) or 'portions' in p:
                raise ValueError('Invalid workshop part: '+key)
        elif 'use' in p:
            if p['category']!=26 or p['use']!='consumable.v1' or not 1<=p['portions']<=50:
                raise ValueError('Invalid portion: '+key)
            extra.update(ljnnpokapig=p['portions'],fmjcdnijhom=p['portions'])
        config={k:str(v) for k,v in extra.items()}
        if 'use' in p: extra['ofcmUse']=p['use']
        if 'spool' in p:
            extra['dlfjnokncfl']={'nhjofmmmngl':pk+p['spool'],'mgkfaekpnoj':8}
        props=dict(slot=p['slot'],manufacturer=manufacturer,description=p['description'])
        # Joining the catalogue does not add the item to any shop.
        if p['category'] in (3, 6, 26, 41, 42):
            props.update(exportItem='true',placementTags='origin:qingyu')
        if 'wearFinish' in p:
            palette=p['wearFinish'].split(';')
            if (p['category'] not in (3,6) or len(palette)>8 or
                any(not re.fullmatch(r'[a-zA-Z0-9_.-]{1,96}:#[a-fA-F0-9]{6}',slot) for slot in palette) or
                len({slot.split(':')[0] for slot in palette})!=len(palette)):
                raise ValueError(f'Invalid wearFinish for {key}')
            props['wearFinish']=p['wearFinish']
        artwork={}
        if 'model' in p:
            artwork.update(previewModel=pk+'art.'+p['model'],shopIcon=pk+'art.'+p['model']+'Icon')
            props['inventoryIcon']=artwork['shopIcon']
        if p.get('previewSource')=='standalone':
            if not artwork: raise ValueError(f'Independent preview needs a model: {key}')
            props['previewSource']='standalone'
        if 'effect' in p: artwork['previewEffect']=pk+'art.'+p['effect']
        if key in fitted: props['installedIn']=pk+fitted[key]
        things.append(dict(id=sid,kind='item',systemId=sid,displayName=p['name'],templateSystemId=p['template'],
                           itemFamilyKey=p['family'],brandKey=p['brand'],categoryId=p['category'],properties={**props,**artwork},
                           configFields=config,serverAttributes=extra,assetIds=list(artwork.values())))
        if key in fitted:
            if 'silverCents' in p: raise ValueError(f'The fitted spool is not a separate offer: {key}')
            continue
        cost=p['silverCents']
        if type(cost) is not int or cost<=0: raise ValueError(f'Invalid price for {key}')
        listings[shelf].append(dict(id=sid,itemId=sid,key=key,displayName=p['name'],silver=cost,currency='silver',description=p['description']))
    for shelf,stock in listings.items():
        if not stock: raise ValueError('Empty shelf: '+shelf)
        seller=stalls[shelf]
        things.append(dict(id=pk+shelf,kind='shop',displayName=seller,
            properties={'manufacturer':seller,'nativeStoreId':pk+shelf,'waterMapId':pk+'island'},data={'items':stock}))
    paper=pk+'paper'
    title=settings['title']+'水域图'
    desc='标注港口、等深线、车船和服务点。在'+settings['title']+'按 M 查看。'
    icon=asset('ChartIcon','ItemIcon','asset')
    folio=asset('BayFolio','ItemModel','prefab')
    things.extend([icon,folio,dict(id=paper,kind='item',systemId=paper,displayName=title,templateSystemId='papermap_komar_01',
        itemFamilyKey='',brandKey='admin_komar',categoryId=40,
        properties=dict(slot='map',manufacturer=settings['title']+'管理中心',description=desc,shopIcon=icon['id'],
                        inventoryIcon=icon['id'],previewModel=folio['id'],previewSource='standalone'),
        configFields={'dlmaaeecbci':'1','dhaenhabecc':level},
        serverAttributes={'dlmaaeecbci':1,'dhaenhabecc':level},assetIds=[icon['id'],folio['id']]),
        dict(id=pk+'office',kind='shop',displayName=settings['title']+'管理中心',
             properties=dict(manufacturer=settings['title']+'管理中心',nativeStoreId=pk+'office',waterMapId=pk+'island'),
             data=dict(items=[dict(id=paper,itemId=paper,key='paper',displayName=title,
                             silver=settings['paperSilverCents'],currency='silver',description=desc)]))])
    dump(files[0],{'content':things})

    if isle[0]['sceneAssetPath'].lower() not in cache['bundles']['bay.bundle']['paths']:
        raise ValueError('场景包缺少指定水域场景。')
    for entry in things + isle:
        if entry['kind'] == 'asset' and entry['assetPath'].lower() not in cache['bundles']['qingyu.bundle']['paths']:
            raise ValueError('资源包缺少声明的模型或图标：' + entry['assetPath'])
    return f"{owner}-{settings['version']}.zip"


def archive(target, path):
    with zipfile.ZipFile(path, 'w') as out:
        for key in ['mod.json', 'content/island.json', 'content/tackle.json', 'assets/qingyu.bundle', 'assets/bay.bundle']:
            meta = zipfile.ZipInfo(key, date_time=(2000, 1, 1, 0, 0, 0))
            meta.create_system = 3
            meta.external_attr = 0o100644 << 16
            out.writestr(meta, (target/key).read_bytes())

def main():
    cli = argparse.ArgumentParser(description=__doc__)
    cli.add_argument('unity_build', nargs='?', type=Path, help='Unity 工程 Build 目录；只调数值时省略')
    cli.add_argument('--check', action='store_true', help='仅构建、校验并与发布文件比较')
    args = cli.parse_args()
    source, cache = geometry(args.unity_build)
    with tempfile.TemporaryDirectory(dir=root, prefix='.pack-') as stage:
        target = Path(stage)
        name = compile_pack(target, source, cache)
        output = root / 'dist' / name
        archive(target, target / name)
        with zipfile.ZipFile(target / name) as zipped:
            if zipped.testzip() is not None:
                raise ValueError('压缩包校验失败。')
            files = zipped.namelist()
        if args.check:
            for key in files:
                if (target/key).read_bytes() != (root/key).read_bytes():
                    raise ValueError('发布文件与源数据不一致：' + key)
            if output.is_file() and output.read_bytes() != (target/name).read_bytes():
                raise ValueError('发布包与源数据不一致：' + name)
        else:
            if args.unity_build:
                write_json(target/'bake.json', cache)
                (target/'bake.json').replace(author/'bake.json')
            for key in files:
                (root/key).parent.mkdir(exist_ok=True)
                (target/key).replace(root/key)
            output.parent.mkdir(exist_ok=True)
            (target/name).replace(output)
        print(name, len(files), 'files', sha(((target/name) if args.check else output).read_bytes()))


if __name__ == '__main__':
    main()
