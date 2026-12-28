"""Poste HP : versions allégées et export FBX, un fichier .blend à la fois. Origine : tour et écran au milieu, sur la table, plan de façade ; clavier et souris au bord avant (façade du poste = +Z dans Unity)."""
import bpy, os, math
from mathutils import Vector, Matrix
ICI = os.path.dirname(bpy.data.filepath); BL = os.path.dirname(ICI); s = open(os.path.join(BL, '02-Cordon-croise-StarTech-45CROSS3RD', 'export.py'), encoding='utf8').read(); quoi = os.path.basename(bpy.data.filepath)[:-6]
CASES = {n: i for i, n in enumerate(('Noir_lamelles', 'Noir_capot', 'Gris_bandeau', 'Noir_fond', 'Acier', 'Chrome', 'Noir_plastique', 'Contacts_dores', 'Touches', 'Nickel', 'Caoutchouc', 'Voyant_vert', 'Voyant_orange'))}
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
D = {'tour': ('Tour_HP', [('Tour', (1, .4, .1)), ('Bouton_marche', (1, .5, .2)), ('Voyant_marche', (1, .5, .3))], ['Deco_face', 'Deco_arriere']), 'ecran': ('Ecran_HP', [('Ecran_corps', (1, .5, .2)), ('Pied', (1, .5, .2))], ['Ecran_image', 'Deco_logo_ecran']), 'clavier': ('Clavier_HP', [('Clavier', (1, .5, .25))], ['Deco_clavier', 'Deco_logo_clavier']), 'souris': ('Souris_HP', [('Souris', (1, .45, .15)), ('Molette', (1, .5, .2))], ['Deco_logo_souris'])}
f, c, d = D[quoi]; L = [o for n, r in c for o in lods(n, r)] + decos(*d); surfaces(L); exporter(f + '.fbx', L)
print('TRIANGLES', quoi, [sum(sum(len(p.vertices)-2 for p in o.data.polygons) for o in L if o.name.endswith(f'LOD{k}')) for k in range(3)]); print('EXPORT FINI', quoi)
