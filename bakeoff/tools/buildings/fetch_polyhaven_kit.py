import json,urllib.request,os,sys
# Downloads the Poly Haven (CC0) Hidden Alley pieces the truck_city scene uses, glTF 2k, into bakeoff/shared/kit/<id>/.
# Usage: python3 bakeoff/tools/buildings/fetch_polyhaven_kit.py   (defaults to the three ids below)
op=urllib.request.build_opener();op.addheaders=[("User-Agent","forklift-bakeoff/1.0 (hobby)")];urllib.request.install_opener(op)
OUT=os.path.join(os.path.dirname(os.path.abspath(__file__)),"..","..","shared","kit")
IDS=sys.argv[1:] or ["modular_factory_facade","exterior_aircon_unit","modular_metal_gutter"]
for aid in IDS:
    f=json.load(urllib.request.urlopen(f"https://api.polyhaven.com/files/{aid}"))
    g=f['gltf']['2k']['gltf']
    d=os.path.join(OUT, aid); os.makedirs(d,exist_ok=True)
    urllib.request.urlretrieve(g['url'], f"{d}/{os.path.basename(g['url'])}")
    for rel,inc in g.get('include',{}).items():
        p=os.path.join(d,rel); os.makedirs(os.path.dirname(p),exist_ok=True)
        urllib.request.urlretrieve(inc['url'],p)
    print(aid, os.path.basename(g['url']), len(g.get('include',{})))
