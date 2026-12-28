"""Pièces d'étalonnage : cube de 1 m, règle de 1 m graduée, mire de gris. Unités : mètres."""
import bpy, os, sys
ICI = os.path.dirname(os.path.abspath(__file__))
bpy.ops.wm.read_factory_settings(use_empty=True)
s = bpy.context.scene
s.unit_settings.system = 'METRIC'; s.unit_settings.scale_length = 1.0

def mat(nom, v):
    m = bpy.data.materials.get(nom) or bpy.data.materials.new(nom)
    m.use_nodes = True
    p = next(n for n in m.node_tree.nodes if n.type == 'BSDF_PRINCIPLED')
    p.inputs['Base Color'].default_value = (v, v, v, 1); p.inputs['Roughness'].default_value = 1.0
    m.diffuse_color = (v, v, v, 1)
    return m

def boite(nom, x0, x1, y0, y1, z0, z1, m):
    v = [(x, y, z) for z in (z0, z1) for x, y in ((x0, y0), (x1, y0), (x1, y1), (x0, y1))]
    f = [(3, 2, 1, 0), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)]
    me = bpy.data.meshes.new(nom); me.from_pydata(v, [], f); me.update()
    o = bpy.data.objects.new(nom, me); me.materials.append(m); s.collection.objects.link(o)
    return o

def joindre(nom, objs):
    bpy.ops.object.select_all(action='DESELECT')
    for o in objs: o.select_set(True)
    bpy.context.view_layer.objects.active = objs[0]; bpy.ops.object.join()
    objs[0].name = nom; objs[0].data.name = nom
    return objs[0]

blanc, noir = mat('Gris_80', .80), mat('Gris_03', .03)
cube = boite('Cube_1m', -.5, .5, -.5, .5, 0, 1, mat('Gris_18', .18))
regle = [boite('r', 0, 1, 0, .04, 0, .005, blanc)]
for c in range(1, 100):                       # un trait par cm, plus long tous les 5 et 10 cm
    l = .030 if c % 10 == 0 else .020 if c % 5 == 0 else .012
    regle.append(boite('t', c/100 - .0005, c/100 + .0005, 0, l, .005, .0052, noir))
regle = joindre('Regle_1m', regle)
mire = joindre('Mire_gris', [boite('g', i*.1, i*.1 + .1, 0, .1, 0, .005, mat(f'Gris_{round(v*100):02d}', v))
                             for i, v in enumerate((.03, .09, .18, .36, .58, .80))])
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(ICI, 'etalonnage.blend'))

ATTENDU = {'Cube_1m': (1, 1, 1), 'Regle_1m': (1, .04, .0052), 'Mire_gris': (.6, .1, .005)}
for o in (cube, regle, mire):
    bpy.ops.object.select_all(action='DESELECT'); o.select_set(True)
    bpy.ops.export_scene.fbx(filepath=os.path.join(ICI, 'export', o.name + '.fbx'), use_selection=True,
        apply_unit_scale=True, apply_scale_options='FBX_SCALE_UNITS', axis_forward='-Z', axis_up='Y',
        bake_space_transform=True, object_types={'MESH'}, bake_anim=False)
ok = True
for nom, d in ATTENDU.items():                # relecture du fichier exporté
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=os.path.join(ICI, 'export', nom + '.fbx'))
    o = bpy.context.selected_objects[0]; bpy.context.view_layer.update()
    pts = [o.matrix_world @ v.co for v in o.data.vertices]
    r = [max(p[i] for p in pts) - min(p[i] for p in pts) for i in range(3)]
    bon = all(abs(a - b) < 1e-5 for a, b in zip(r, d)); ok &= bon
    print('MESURE', nom, [round(x, 6) for x in r], 'OK' if bon else f'ECART attendu {d}')
sys.exit(0 if ok else 1)
