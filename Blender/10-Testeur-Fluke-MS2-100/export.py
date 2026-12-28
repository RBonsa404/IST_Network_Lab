"""Testeur et adaptateur : versions allégées et export FBX. Testeur : origine en bas, au milieu, dans le plan de la face ; face vers +Z. Adaptateur : même repère, posé sur le testeur."""
import bpy, os, math
from mathutils import Vector, Matrix
ICI = os.path.dirname(bpy.data.filepath); BL = os.path.dirname(ICI); s = open(os.path.join(BL, '02-Cordon-croise-StarTech-45CROSS3RD', 'export.py'), encoding='utf8').read()
CASES = {'Jaune': 0, 'Bleu': 1, 'Bleu_touche': 2, 'Vitre': 3, 'Nickel': 4, 'Contacts_dores': 5, 'Noir_plastique': 6, 'Vert_touche': 7, 'PTFE': 8}
MM = .001; sc = bpy.context.scene; case = lambda n: CASES[n]; O = bpy.data.objects
exec('import bmesh\n' + s[s.index('def preparer'):s.index('def ergot')].replace("bpy.context.view_layer.objects.active = objs[0]; bpy.ops.object.join()", "bpy.context.view_layer.objects.active = objs[0]; len(objs) > 1 and bpy.ops.object.join()").replace('me = o.data; noms', 'me = o.data; [me.uv_layers.remove(u) for u in list(me.uv_layers)]; noms'))
exec(s[s.index('def exporter'):s.index('P = {')])
OPA = bpy.data.materials.new('Testeur_opaque'); PC = bpy.data.materials.new('Inutile'); ROT = Matrix.Identity(4)
p4 = open(os.path.join(BL, '04-Coffret-Legrand-Linkeo-646202', 'export.py'), encoding='utf8').read(); exec(p4[p4.index('def surfaces'):p4.index('surfaces(L); exporter')])
def lods(n, r): return [joindre(f'{n}_LOD{k}', [preparer(copie(O[n], q))]) for k, q in enumerate(r)]
def decos(*ns):
    l = []
    for n in ns:
        for k in range(3): o = copie(O[n], 1); o.data.materials.clear(); o.data.materials.append(OPA); l.append(joindre(f'{n}_LOD{k}', [o]))
    return l
L = lods('Testeur', (1, .4, .07))
for n in ('Touche_PORT', 'Touche_Haut', 'Touche_Bas', 'Touche_MODE', 'Touche_Marche'): L += lods(n, (1, .4, .12))
L += decos('Deco_face', 'Deco_dos', 'Ecran', *[o.name for o in O if o.name.startswith('Deco_Touche') and 'LOD' not in o.name]); surfaces(L); exporter('Testeur_MS2-100.fbx', L)
A = lods('Adaptateur', (1, .4, .08)) + decos('Deco_adaptateur'); surfaces(A); exporter('Adaptateur_MS2.fbx', A); print('EXPORT FINI')
