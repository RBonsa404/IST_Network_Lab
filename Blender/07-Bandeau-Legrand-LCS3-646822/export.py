"""Bandeau 6 468 22 : versions allégées et export FBX. Origine : plan des montants (4 mm derrière la façade), dessous, au milieu ; façade vers +Z. La fiche : face d'appui à 0, broches vers +Z."""
import bpy, os, math, json
from mathutils import Vector, Matrix
ICI = os.path.dirname(bpy.data.filepath); BL = os.path.dirname(ICI); s = open(os.path.join(BL, '02-Cordon-croise-StarTech-45CROSS3RD', 'export.py'), encoding='utf8').read()
CASES = {'Noir_RAL9017': 0, 'Noir_joint': 1, 'Aluminium': 2, 'Laiton_nickele': 3, 'Acier_zingue': 4, 'Fond_noir': 5, 'Legrand_relief': 6, 'Touche': 7}
MM = .001; sc = bpy.context.scene; case = lambda n: CASES[n]; O = bpy.data.objects; J = json.load(open(os.path.join(ICI, 'export', 'poses.json')))
for n_ in CASES: n_ in bpy.data.materials or bpy.data.materials.new(n_)
exec('import bmesh\n' + s[s.index('def preparer'):s.index('def ergot')].replace("bpy.context.view_layer.objects.active = objs[0]; bpy.ops.object.join()", "bpy.context.view_layer.objects.active = objs[0]; len(objs) > 1 and bpy.ops.object.join()").replace('me = o.data; noms', 'me = o.data; [me.uv_layers.remove(u) for u in list(me.uv_layers)]; noms'))
exec(s[s.index('def exporter'):s.index('P = {')])
OPA = bpy.data.materials.new('Bandeau_opaque'); PC = bpy.data.materials.new('Inutile'); ROT = Matrix.Translation((0, -.004, 0))
p2 = open(os.path.join(BL, '03-Prise-Legrand-Mosaic-076546', 'export.py'), encoding='utf8').read(); exec(p2[p2.index('def pave'):p2.index('L = [')])
p4 = open(os.path.join(BL, '04-Coffret-Legrand-Linkeo-646202', 'export.py'), encoding='utf8').read(); exec(p4[p4.index('def surfaces'):p4.index('surfaces(L); exporter')])
n = 'Noir_RAL9017'; CX = [103.25+41.7*i-221 for i in range(8)]
def disque(x, r, y, m, k=16): v = [(x+r*math.cos(2*math.pi*i/k)*MM/MM, y, 22.15+r*math.sin(2*math.pi*i/k)) for i in range(k)]; me = bpy.data.meshes.new('d'); me.from_pydata([Vector(p)*MM for p in v], [], [tuple(range(k))]); me.materials.append(bpy.data.materials[m]); o = bpy.data.objects.new('d', me); sc.collection.objects.link(o); return o
q = [preparer(pave(*a, m)) for a, m in [((-221, 221, 0, 3.2, .15, 44.15), n), ((-204, 211.5, 3.2, 52.5, 0, 44.3), 'Aluminium'), ((-221, -204, 3.2, 52.5, .2, 44.1), n), ((211.5, 221, 3.2, 52.5, .2, 44.1), n), ((-186, -153.5, -.05, .5, 5.2, 39.1), 'Fond_noir')]] + [preparer(disque(x, 19.4, -.06, 'Fond_noir')) for x in CX]
e = [preparer(pave(*sorted((s_*221.6, s_*241.3)), 2, 4, .9, 43.4, 'Acier_zingue')) for s_ in (-1, 1)]; v = [preparer(pave(s_*232.5-6, s_*232.5+6, -5, 2, 16, 28, n)) for s_ in (-1, 1)]
T = O['Touche']; T.data.transform(Matrix.Translation(-Vector(J['pivot'])))                # la touche tourne autour de son axe : origine sur le pivot, sans décalage
def lods(nom, src, r1, r2=None, rot=ROT):
    global ROT; g = ROT; ROT = rot; l = [joindre(f'{nom}_LOD0', [preparer(copie(O[src], 1))]), joindre(f'{nom}_LOD1', [preparer(copie(O[src], r1))])] + ([joindre(f'{nom}_LOD2', [preparer(copie(O[src], r2))])] if r2 else []); ROT = g; return l
L = lods('Bandeau_corps', 'Bandeau', .45) + [joindre('Bandeau_corps_LOD2', q)] + lods('Equerres', 'Equerres', .5) + [joindre('Equerres_LOD2', e)] + lods('Attaches', 'Attaches', .5) + [joindre('Attaches_LOD2', v)] + lods('Eclipses', 'Eclipses', 1) + lods('Touche', 'Touche', 1, 1, Matrix.Identity(4))
for o in L:
    if o.name.startswith('Touche'): o.location = Vector(J['pivot'])+Vector((0, -.004, 0))
surfaces(L); exporter('Bandeau_646822.fbx', L)
F = lods('Fiche', 'Fiche_CEE77', .5, .18, Matrix.Rotation(-math.pi/2, 4, 'Z')); surfaces(F); exporter('Fiche_CEE77.fbx', F); print('EXPORT FINI')
