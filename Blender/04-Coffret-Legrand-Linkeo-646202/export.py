"""Coffret Linkeo : versions allégées et export FBX. Origine : bas du coffret, au mur, au milieu ; façade vers +Z."""
import bpy, os, math
from mathutils import Vector, Matrix
ICI = os.path.dirname(bpy.data.filepath); BL = os.path.dirname(ICI); s = open(os.path.join(BL, '02-Cordon-croise-StarTech-45CROSS3RD', 'export.py'), encoding='utf8').read()
CASES = {'Anthracite_RAL7016': 0, 'Noir_metal': 1, 'Chrome': 2, 'Vis_noire': 3, 'Acier_galvanise': 4}
MM = .001; sc = bpy.context.scene; case = lambda n: CASES[n]; O = bpy.data.objects
exec('import bmesh\n' + s[s.index('def preparer'):s.index('def ergot')].replace("bpy.context.view_layer.objects.active = objs[0]; bpy.ops.object.join()", "bpy.context.view_layer.objects.active = objs[0]; len(objs) > 1 and bpy.ops.object.join()").replace('me = o.data; noms', 'me = o.data; [me.uv_layers.remove(u) for u in list(me.uv_layers)]; noms').replace("'Polycarbonate'", "'Verre'").replace('co/MM/4', 'co/MM/16'))
exec(s[s.index('def exporter'):s.index('P = {')])
OPA = bpy.data.materials.new('Coffret_opaque'); PC = bpy.data.materials['Verre']; ROT = Matrix.Translation((0, -.452, 0))
p2 = open(os.path.join(BL, '03-Prise-Legrand-Mosaic-076546', 'export.py'), encoding='utf8').read(); exec(p2[p2.index('def pave'):p2.index('L = [')])
L = []
for n, r1 in (('Coffret', 1), ('Opercule_haut', 1), ('Opercule_bas', 1), ('Opercule_arriere', 1), ('Montant_G', 1), ('Montant_D', 1), ('Porte_verre', .3), ('Porte_ferrures', .3), ('Came', .3), ('Cle', .3)):
    L += [joindre(f'{n}_LOD0', [preparer(copie(O[n], 1))]), joindre(f'{n}_LOD1', [preparer(copie(O[n], r1))])]
an, ga = 'Anthracite_RAL7016', 'Acier_galvanise'
L.append(joindre('Coffret_LOD2', [preparer(pave(*q, an)) for q in ((-302.5, 302.5, 2, 452, 624, 625), (-302.5, 302.5, 2, 452, 0, 1), (-302.5, -301.5, 2, 452, 1, 624), (301.5, 302.5, 2, 452, 1, 624), (-301, 301, 447, 449, 1, 624), (-301, 301, 1.5, 3.5, 590, 624), (-301, 301, 1.5, 3.5, 1, 35), (-301, -278.5, 1.5, 3.5, 35, 590), (278.5, 301, 1.5, 3.5, 35, 590))]))
for c, a in (('G', -1), ('D', 1)): L.append(joindre(f'Montant_{c}_LOD2', [preparer(pave(*sorted((a*225, a*261)), 120.8, 122.5, 36, 589, ga))]))
v2 = copie(O['Porte_verre'], .3); L.append(joindre('Porte_verre_LOD2', [preparer(v2)]))
for n in ('Logo', 'Serigraphie', 'Reperes_G', 'Reperes_D'):
    for k in range(3 if n in ('Logo', 'Serigraphie') else 2): o = copie(O[n], 1); o.data.materials.clear(); o.data.materials.append(OPA); L.append(joindre(f'{n}_LOD{k}', [o]))
def surfaces(L):                                                                          # une version allégée ne doit pas perdre de paroi
    S = {o.name: sum(p.area for p in o.data.polygons)*1e6 for o in L}
    for n, a in S.items():
        if n.endswith('LOD1') and n[:-1]+'0' in S: r = a/S[n[:-1]+'0']; print('SURFACE', n, f'{r:.3f}'); assert .88 < r < 1.08, n
surfaces(L); exporter('Coffret_646202.fbx', L); print('EXPORT FINI')
