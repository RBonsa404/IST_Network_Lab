"""Prise Mosaic : versions allégées, coordonnées de texture et export FBX (façade vers +Z, haut +Y, face des clips à l'origine)."""
import bpy, os, math
from mathutils import Vector, Matrix
ICI = os.path.dirname(bpy.data.filepath); BL = os.path.dirname(ICI); s = open(os.path.join(BL, '02-Cordon-croise-StarTech-45CROSS3RD', 'export.py'), encoding='utf8').read()
CASES = {'Blanc_RAL9003': 0, 'Noir': 1, 'Contacts_dores': 2, 'Bleu_cat6': 3, 'Gris_clair': 4, 'Orange': 5, 'Vert': 6, 'Marron': 7}
for n_ in CASES: n_ in bpy.data.materials or bpy.data.materials.new(n_)
MM = .001; sc = bpy.context.scene; case = lambda n: CASES[n]
exec('import bmesh\n' + s[s.index('def preparer'):s.index('def ergot')].replace('me = o.data; noms', 'me = o.data; [me.uv_layers.remove(u) for u in list(me.uv_layers)]; noms') .replace("bpy.context.view_layer.objects.active = objs[0]; bpy.ops.object.join()", "bpy.context.view_layer.objects.active = objs[0]; len(objs) > 1 and bpy.ops.object.join()"))
exec(s[s.index('def exporter'):s.index('P = {')])
OPA = bpy.data.materials.new('Prise_opaque'); PC = bpy.data.materials['Polycarbonate']; ROT = Matrix.Identity(4); O = bpy.data.objects
def pave(x0, x1, y0, y1, z0, z1, m):
    v = [Vector(p)*MM for p in ((x0,y0,z0),(x1,y0,z0),(x1,y1,z0),(x0,y1,z0),(x0,y0,z1),(x1,y0,z1),(x1,y1,z1),(x0,y1,z1))]
    me = bpy.data.meshes.new('t'); me.from_pydata(v, [], [(3,2,1,0),(4,5,6,7),(0,1,5,4),(1,2,6,5),(2,3,7,6),(3,0,4,7)]); b = bmesh.new(); b.from_mesh(me); bmesh.ops.recalc_face_normals(b, faces=b.faces); bmesh.ops.triangulate(b, faces=b.faces); b.to_mesh(me); b.free()
    me.materials.append(bpy.data.materials[m]); o = bpy.data.objects.new('t', me); sc.collection.objects.link(o); return o
L = [joindre('Prise_LOD0', [preparer(copie(O[n], 1)) for n in ('Facade', 'Embases', 'Contacts', 'Couvercles')]),
     joindre('Prise_LOD1', [preparer(copie(O[n], r)) for n, r in (('Facade', .35), ('Embases', .35), ('Couvercles', .5))]),
     joindre('Prise_LOD2', [preparer(p) for p in [pave(-53.15, 53.15, 0, 11, -22.5, 22.5, 'Blanc_RAL9003')] + [pave(x-6.95, x+6.95, -.1, .5, -16, -2, 'Noir') for x in (-17.6, 17.6)] + [pave(x-11.5, x+11.5, -1.5, .5, .8, 21.5, 'Gris_clair') for x in (-17.6, 17.6)]])]
for c in 'GD':
    x = -17.6 if c == 'G' else 17.6
    for k, r in enumerate((1, .3)):
        v = joindre(f'Volet_{c}_LOD{k}', [preparer(copie(O['Volet_'+c], r))]); L.append(v)
    e = copie(O['Etiquette_'+c], 1); e.name = e.data.name = 'Etiquette_'+c+'_LOD0'; e.data.materials.clear(); e.data.materials.append(OPA); L.append(e)
exporter('Prise_076546.fbx', L); print('EXPORT FINI')
