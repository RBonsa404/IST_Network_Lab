"""Panneau LCS3 : versions allégées et export FBX. Origine : plan des montants, bas du panneau, au milieu ; façade vers +Z. Une cassette, posée quatre fois dans Unity."""
import bpy, os, math
from mathutils import Vector, Matrix
ICI = os.path.dirname(bpy.data.filepath); BL = os.path.dirname(ICI); s = open(os.path.join(BL, '02-Cordon-croise-StarTech-45CROSS3RD', 'export.py'), encoding='utf8').read()
CASES = {'Noir_RAL9017': 0, 'Acier_galvanise': 1, 'Rouge': 2, 'Gris': 3, 'Bleu_cat6': 4, 'Nickel': 5, 'Contacts_dores': 6, 'Decor': 7, 'Nickel_logement': 9}
MM = .001; sc = bpy.context.scene; case = lambda n: CASES[n]; O = bpy.data.objects
for n_ in CASES: n_ in bpy.data.materials or bpy.data.materials.new(n_)
exec('import bmesh\n' + s[s.index('def preparer'):s.index('def ergot')].replace("bpy.context.view_layer.objects.active = objs[0]; bpy.ops.object.join()", "bpy.context.view_layer.objects.active = objs[0]; len(objs) > 1 and bpy.ops.object.join()").replace('me = o.data; noms', 'me = o.data; [me.uv_layers.remove(u) for u in list(me.uv_layers)]; noms'))
exec(s[s.index('def exporter'):s.index('P = {')])
OPA = bpy.data.materials.new('Panneau_opaque'); PC = bpy.data.materials['Polycarbonate']; ROT = Matrix.Translation((0, -.0025, 0))
p2 = open(os.path.join(BL, '03-Prise-Legrand-Mosaic-076546', 'export.py'), encoding='utf8').read(); exec(p2[p2.index('def pave'):p2.index('L = [')])
p4 = open(os.path.join(BL, '04-Coffret-Legrand-Linkeo-646202', 'export.py'), encoding='utf8').read(); exec(p4[p4.index('def surfaces'):p4.index('surfaces(L); exporter')])
n, H = 'Noir_RAL9017', 43.85; q = [preparer(pave(*a, m)) for a, m in [((-55, 55, 1.25, 3, .3, H-.3), n), ((-55, 55, 0, 1.3, .3, H-22.9), n), ((-55, 55, 0, 1.3, H-1.6, H-.3), n), ((-53, 53, 3, 148, 2, 4), n), ((-54, -51, 74, 163, 3, 41), n), ((51, 54, 74, 163, 3, 41), n), ((-45, 45, 121, 145, 4, 26), 'Gris'), ((-53, 53, 6, 26, 8, 25), 'Bleu_cat6'), ((-5, 5, -1.2, .2, 1.5, 4.3), 'Rouge')] + [((x-6.9, x+6.9, -.05, .5, 5, 16.6), 'Nickel') for x in [(k-2.5)*18.09 for k in range(6)]]]
c = [preparer(pave(*a, m)) for a, m in [((-221, 221, 3, 176, .8, 1.8), 'Acier_galvanise'), ((-222.7, -221, 3, 176, 1, 30), 'Acier_galvanise'), ((221, 222.7, 3, 176, 1, 30), 'Acier_galvanise')] + [((*sorted((s_*223.8, s_*241.2)), 0, 2.5, 0, H), n) for s_ in (-1, 1)] + [((*sorted((s_*225.8, s_*239)), -8, .1, 7, 37), 'Rouge') for s_ in (-1, 1)]]
L = [joindre('Chassis_LOD0', [preparer(copie(O['Chassis'], 1))]), joindre('Chassis_LOD1', [preparer(copie(O['Chassis'], 1))]), joindre('Chassis_LOD2', c), joindre('Cassette_LOD0', [preparer(copie(O['Cassette'], 1))]), joindre('Cassette_LOD1', [preparer(copie(O['Cassette'], .4))]), joindre('Cassette_LOD2', q)]
for k in range(3): o = copie(O['Etiquette'], 1); o.data.materials.clear(); o.data.materials.append(OPA); L.append(joindre(f'Etiquette_LOD{k}', [o]))
surfaces(L); exporter('Panneau_033761.fbx', L); print('EXPORT FINI')
