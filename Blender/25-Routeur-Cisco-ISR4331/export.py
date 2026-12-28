"""Routeur ISR 4331 : versions allégées et export FBX. Origine : plan des montants (5 mm derrière la face des ports), dessous, au milieu ; ports GE vers +Z."""
import bpy, os, math
from mathutils import Vector, Matrix
ICI = os.path.dirname(bpy.data.filepath); BL = os.path.dirname(ICI); s = open(os.path.join(BL, '02-Cordon-croise-StarTech-45CROSS3RD', 'export.py'), encoding='utf8').read()
CASES = {'Capot_anthracite': 0, 'Facade_noire': 1, 'Panneau_gris': 2, 'Noir_plastique': 3, 'Nickel': 4, 'Contacts_dores': 5, 'Gris_fond': 6, 'Acier_zingue': 7}
MM = .001; sc = bpy.context.scene; case = lambda n: CASES[n]; O = bpy.data.objects
for n_ in CASES: n_ in bpy.data.materials or bpy.data.materials.new(n_)
exec('import bmesh\n' + s[s.index('def preparer'):s.index('def ergot')].replace("bpy.context.view_layer.objects.active = objs[0]; bpy.ops.object.join()", "bpy.context.view_layer.objects.active = objs[0]; len(objs) > 1 and bpy.ops.object.join()").replace('me = o.data; noms', 'me = o.data; [me.uv_layers.remove(u) for u in list(me.uv_layers)]; noms'))
exec(s[s.index('def exporter'):s.index('P = {')])
OPA = bpy.data.materials.new('Routeur_opaque'); PC = bpy.data.materials.new('Inutile'); ROT = Matrix.Translation((0, -.005, 0))
p2 = open(os.path.join(BL, '03-Prise-Legrand-Mosaic-076546', 'export.py'), encoding='utf8').read(); exec(p2[p2.index('def pave'):p2.index('L = [')])
p4 = open(os.path.join(BL, '04-Coffret-Legrand-Linkeo-646202', 'export.py'), encoding='utf8').read(); exec(p4[p4.index('def surfaces'):p4.index('surfaces(L); exporter')])
LL, H, P = 219.075, 44.45, 438.15; X = lambda a: a-LL; XA = lambda a: LL-a; n = 'Noir_plastique'
B = [((-LL, LL, 0, 1.2, 0, H), 'Panneau_gris'), ((-LL, LL, 1.2, P-1.2, 0, H), 'Capot_anthracite'), ((-LL, LL, P-1.2, P, 0, H), 'Facade_noire'), ((X(6), X(23.9), -.02, .5, 9.2, 35.5), 'Nickel'), ((X(26.7), X(42.1), -.02, .5, 9.5, 35.5), n), ((XA(222), XA(83), P-.5, P+.02, 5.5, 37), 'Gris_fond'), ((XA(368), XA(290), P-.5, P+.02, 5.5, 37), 'Gris_fond'), ((XA(410.6), XA(378.6), P-.5, P+1.2, 6.9, 37.4), n), ((XA(50.2), XA(32), P-.5, P+.02, 13.5, 39.7), 'Nickel'), ((XA(70.4), XA(53.5), P-.5, P+.02, 14, 35.3), 'Nickel')]
B += [((X(14.98)-6, X(14.98)+6, -.05, .5, z, z+9), n) for z in (11.4, 24.2)] + [((XA(a)-6, XA(a)+6, P-.5, P+.05, z, z+9), n) for a, z in ((41.2, 15.3), (41.2, 29.1), (61.8, 24.8))] + [((X(a)-3.5, X(a)+3.5, -8, 0, 15, 22), 'Acier_zingue') for a in (50.8, 128.8, 139.8, 217.8, 229, 424.6)]
q = [preparer(pave(*a, m)) for a, m in B]; e = [preparer(pave(*sorted((s_*(LL+.12), s_*241.3)), 3, 5, 1.2, 43.2, 'Capot_anthracite')) for s_ in (-1, 1)]; v = [preparer(pave(s_*232.5-4.5, s_*232.5+4.5, -.4, 3, z-4.5, z+4.5, 'Acier_zingue')) for s_ in (-1, 1) for z in (6.35, 38.1)]
L = [joindre('Routeur_LOD0', [preparer(copie(O['Routeur'], 1))]), joindre('Routeur_LOD1', [preparer(copie(O['Routeur'], .65))]), joindre('Routeur_LOD2', q)]
for nom, x in (('Equerres', e), ('Vis_fixation', v)): L += [joindre(nom+'_LOD0', [preparer(copie(O[nom], 1))]), joindre(nom+'_LOD1', [preparer(copie(O[nom], .5))]), joindre(nom+'_LOD2', x)]
L += [joindre(f'Interrupteur_LOD{k}', [preparer(copie(O['Interrupteur'], 1))]) for k in range(3)]
for nom in ('Voyants', 'Deco_avant', 'Deco_caches', 'Deco_capot', 'Deco_arriere'):
    for k in range(3): o = copie(O[nom], 1); o.data.materials.clear(); o.data.materials.append(OPA); L.append(joindre(f'{nom}_LOD{k}', [o]))
surfaces(L); exporter('Routeur_ISR4331.fbx', L); print('EXPORT FINI')
