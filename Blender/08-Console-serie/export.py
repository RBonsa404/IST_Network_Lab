"""Chaîne de console : versions allégées et export FBX (avant = +Z, haut = +Y)."""
import bpy, os, math
from mathutils import Vector, Matrix
ICI = os.path.dirname(bpy.data.filepath); BL = os.path.dirname(ICI); s = open(os.path.join(BL, '02-Cordon-croise-StarTech-45CROSS3RD', 'export.py'), encoding='utf8').read()
CASES = {'Bleu_clair': 0, 'Bleu_isolant': 1, 'Fil_Bleu': 1, 'Nickel': 2, 'Fil_Violet': 3, 'Bleu_translucide': 4, 'Turquoise': 5, 'Blanc': 6, 'Gris_isolant': 7, 'Contacts_dores': 9, 'Fil_Noir': 10, 'Fil_Marron': 11, 'Fil_Rouge': 12, 'Fil_Orange': 13, 'Fil_Jaune': 14, 'Fil_Vert': 15}
MM = .001; sc = bpy.context.scene; case = lambda n: CASES[n]; O = bpy.data.objects
for n_ in CASES: n_ in bpy.data.materials or bpy.data.materials.new(n_)
exec('import bmesh\n' + s[s.index('def preparer'):s.index('P = {')].replace("bpy.context.view_layer.objects.active = objs[0]; bpy.ops.object.join()", "bpy.context.view_layer.objects.active = objs[0]; len(objs) > 1 and bpy.ops.object.join()").replace('me = o.data; noms', 'me = o.data; [me.uv_layers.remove(u) for u in list(me.uv_layers)]; noms'))
OPA = bpy.data.materials.new('Connecteur_opaque'); PC = bpy.data.materials['Polycarbonate']; ROT = Matrix.Rotation(-math.pi/2, 4, 'Z'); P = O; B = bpy.data.materials
p4 = open(os.path.join(BL, '04-Coffret-Legrand-Linkeo-646202', 'export.py'), encoding='utf8').read(); exec(p4[p4.index('def surfaces'):p4.index('surfaces(L); exporter')])
N = 'RJ45_console'; lod = lambda k, r: joindre(f'{N}_LOD{k}', [preparer(copie(O[n], q)) for n, q in r.items()])
c2 = [preparer(tronc(-21.6, -10.2, 8.1, 2.3, 8.1, 2.3, 3.3, B['Bleu_clair'])), preparer(tronc(-10.2, 0, 11.68, 6.6, 11.68, 6.6, 3.3, PC)), preparer(tronc(-15.9, .8, 3.25, 1, 6.1, 1.4, 8.4, PC))]
for o in c2[1:]: o.data.materials[1] = OPA
L = [lod(0, {'insert': 1, 'Contacts': 1, 'Fils_Plat': .4, 'Fiche': 1}), lod(1, {'insert': 1, 'Contacts': .10, 'Fils_Plat': .10, 'Fiche': .5}), joindre(N+'_LOD2', c2), ergot('Ergot_LOD0', 1), ergot('Ergot_LOD1', .4)]; exporter(N+'.fbx', L); [O.remove(o) for o in L]
for nom, src, b in (('DB9_console', 'DB9_femelle', [(-6.2, .35, 34, 15.8, 'Bleu_clair'), (0, 6.1, 15, 7.6, 'Nickel'), (-34, -6, 18.6, 13.4, 'Bleu_clair'), (-33, -6.1, 33, 7.4, 'Bleu_clair'), (-45.5, -34, 11, 7.5, 'Bleu_clair')]), ('DB9_adaptateur', 'DB9_male', [(-5, .35, 35, 20, 'Bleu_translucide'), (0, 5.9, 16, 8.6, 'Nickel'), (-36, -5, 25, 14.4, 'Bleu_translucide'), (-51, -36, 14, 11, 'Bleu_translucide'), (-61.4, -51, 8, 8, 'Turquoise')]), ('USB_adaptateur', 'USB_A', [(-18.8, 0, 12, 4.5, 'Nickel'), (-35, -18.75, 16, 8.4, 'Bleu_translucide'), (-45, -35, 13, 7.4, 'Bleu_translucide'), (-53.6, -45, 6.2, 6.2, 'Turquoise')])):
    L = [joindre(nom+'_LOD0', [preparer(copie(O[src], 1))]), joindre(nom+'_LOD1', [preparer(copie(O[src], .3))]), joindre(nom+'_LOD2', [preparer(tronc(x0, x1, w, h, w, h, 0, B[m])) for x0, x1, w, h, m in b])]; surfaces(L); exporter(nom+'.fbx', L)
print('EXPORT FINI')
