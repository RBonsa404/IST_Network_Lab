"""Export commun aux petits objets : reglages.json du dossier donne les cases de palette et, par .blend, les FBX avec leurs pièces et taux de réduction."""
import bpy, os, math
from mathutils import Vector, Matrix
ICI = os.path.dirname(bpy.data.filepath); BL = os.path.dirname(ICI); s = open(os.path.join(BL, '02-Cordon-croise-StarTech-45CROSS3RD', 'export.py'), encoding='utf8').read(); quoi = os.path.basename(bpy.data.filepath)[:-6]
import json; RG = json.load(open(ICI+'/reglages.json', encoding='utf8')); CASES = {p[0]: i for i, p in enumerate(RG['palette'])}
MM = .001; sc = bpy.context.scene; case = lambda n: CASES[n]; O = bpy.data.objects
exec('import bmesh\n' + s[s.index('def preparer'):s.index('def ergot')].replace("bpy.context.view_layer.objects.active = objs[0]; bpy.ops.object.join()", "bpy.context.view_layer.objects.active = objs[0]; len(objs) > 1 and bpy.ops.object.join()").replace('me = o.data; noms', 'me = o.data; [me.uv_layers.remove(u) for u in list(me.uv_layers)]; noms'))
exec(s[s.index('def exporter'):s.index('P = {')])
OPA = bpy.data.materials.new('Poste_opaque'); PC = bpy.data.materials.new('Inutile'); ROT = Matrix.Identity(4)
p4 = open(os.path.join(BL, '04-Coffret-Legrand-Linkeo-646202', 'export.py'), encoding='utf8').read(); exec(p4[p4.index('def surfaces'):p4.index('surfaces(L); exporter')])
def lods(n, r): return [joindre(f'{n}_LOD{k}', [preparer(copie(O[n], q))]) for k, q in enumerate(r)]
def decos(*ns):
    l = []
    for n in ns:
        for k in range(3): o = copie(O[n], 1); o.data.materials.clear(); o.data.materials.append(OPA); l.append(joindre(f'{n}_LOD{k}', [o]))
    return l
for f, r in RG['fbx'][quoi].items():
    if r.get('connecteur'):                                                                # avant du connecteur en +X dans Blender : tourné vers -Y, donc +Z dans Unity
        for n in r['pieces']: O[n].data.transform(Matrix.Rotation(-math.pi/2, 4, 'Z'))
    L = [o for n, q in r['pieces'].items() for o in lods(n, q)] + decos(*r.get('decors', [])); surfaces(L); exporter(f + '.fbx', L)
    print('TRIANGLES', f, [sum(sum(len(p.vertices)-2 for p in o.data.polygons) for o in L if o.name.endswith(f'LOD{k}')) for k in range(3)])
print('EXPORT FINI', quoi)
