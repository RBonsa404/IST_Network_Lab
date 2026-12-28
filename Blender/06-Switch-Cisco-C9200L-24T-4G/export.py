"""Switch 9200L : versions allégées et export FBX. Origine : plan des montants (arrière des oreilles, 5 mm derrière la façade), dessous du switch, au milieu ; façade vers +Z."""
import bpy, os, math
from mathutils import Vector, Matrix
ICI = os.path.dirname(bpy.data.filepath); BL = os.path.dirname(ICI); s = open(os.path.join(BL, '02-Cordon-croise-StarTech-45CROSS3RD', 'export.py'), encoding='utf8').read()
CASES = {'Gris_facade': 0, 'Gris_capot': 1, 'Noir_plastique': 2, 'Nickel': 3, 'Contacts_dores': 4, 'Gris_fond': 5, 'Acier_zingue': 6, 'Gris_bouton': 7}
MM = .001; sc = bpy.context.scene; case = lambda n: CASES[n]; O = bpy.data.objects
for n_ in CASES: n_ in bpy.data.materials or bpy.data.materials.new(n_)
exec('import bmesh\n' + s[s.index('def preparer'):s.index('def ergot')].replace("bpy.context.view_layer.objects.active = objs[0]; bpy.ops.object.join()", "bpy.context.view_layer.objects.active = objs[0]; len(objs) > 1 and bpy.ops.object.join()").replace('me = o.data; noms', 'me = o.data; [me.uv_layers.remove(u) for u in list(me.uv_layers)]; noms'))
exec(s[s.index('def exporter'):s.index('P = {')])
OPA = bpy.data.materials.new('Switch_opaque'); PC = bpy.data.materials.new('Inutile'); ROT = Matrix.Translation((0, -.005, 0))
p2 = open(os.path.join(BL, '03-Prise-Legrand-Mosaic-076546', 'export.py'), encoding='utf8').read(); exec(p2[p2.index('def pave'):p2.index('L = [')])
p4 = open(os.path.join(BL, '04-Coffret-Legrand-Linkeo-646202', 'export.py'), encoding='utf8').read(); exec(p4[p4.index('def surfaces'):p4.index('surfaces(L); exporter')])
AX = [195.1+14.04*i-222.5 for i in range(6)] + [285.3+14.04*i-222.5 for i in range(6)]; n = 'Noir_plastique'
q = [preparer(pave(*a, m)) for a, m in [((-222.5, 222.5, 0, 3, 0, 44), 'Gris_facade'), ((-222.5, 222.5, 3, 288, 0, 44), 'Gris_capot'), ((154, 211.5, -.05, .5, 7.4, 18.2), n), ((-98, -3, 287.5, 288.3, 1.6, 42), 'Acier_zingue'), ((-95, 1, 287, 329, 2.2, 4), 'Gris_capot'), ((-36.5, -6.5, 288, 289.6, 11.4, 33.6), n)] + [((a-222.5, b-222.5, -.05, .5, 36.3, 42.3), n) for a, b in ((111, 183.8), (187, 273.9), (276.5, 328), (372, 437.5))] + [((x-6, x+6, -.05, .5, z0, z0+9.6), n) for x in AX for z0 in (8, 23.6)] + [((a-222.5, b-222.5, -.03, .5, 8.2, 34.5), 'Nickel') for a, b in ((186.2, 274), (276.4, 364.2))]]
e = [preparer(pave(*sorted((s_*222.6, s_*241.3)), 3, 5, 1.2, 42.8, 'Gris_capot')) for s_ in (-1, 1)]; v = [preparer(pave(s_*232.5-4.5, s_*232.5+4.5, -.4, 3, z-4.5, z+4.5, 'Acier_zingue')) for s_ in (-1, 1) for z in (6.1, 37.95)]
L = [joindre('Switch_LOD0', [preparer(copie(O['Switch'], 1))]), joindre('Switch_LOD1', [preparer(copie(O['Switch'], .5))]), joindre('Switch_LOD2', q), joindre('Equerres_LOD0', [preparer(copie(O['Equerres'], 1))]), joindre('Equerres_LOD1', [preparer(copie(O['Equerres'], .5))]), joindre('Equerres_LOD2', e), joindre('Vis_fixation_LOD0', [preparer(copie(O['Vis_fixation'], 1))]), joindre('Vis_fixation_LOD1', [preparer(copie(O['Vis_fixation'], .5))]), joindre('Vis_fixation_LOD2', v)]
for nom in ('Voyants', 'Deco_face', 'Deco_capot', 'Deco_arriere'):
    for k in range(3): o = copie(O[nom], 1); o.data.materials.clear(); o.data.materials.append(OPA); L.append(joindre(f'{nom}_LOD{k}', [o]))
surfaces(L); exporter('Switch_C9200L-24T-4G.fbx', L); print('EXPORT FINI')
