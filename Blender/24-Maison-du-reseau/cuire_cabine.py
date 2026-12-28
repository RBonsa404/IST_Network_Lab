"""Cuit la lumière de la cabine dans ses images : aucune lampe à calculer dans le jeu, même rendu dans les deux versions. Les vitres des portes sont mises de côté."""
import bpy, math
from mathutils import Vector
D = 'E:/IST_Network_Lab/Blender/24-Maison-du-reseau'; T = 'E:/IST_Network_Lab/Textures/24-Maison-du-reseau'
bpy.ops.wm.open_mainfile(filepath=D+'/cabine.blend')
C = dict(Inox=((.55, .56, .58), .35, 1), Panneau_cabine=((.10, .17, .30), .45, 0), Sol_cabine=((.05, .05, .06), .5, 0), Plafond_cabine=((.7, .7, .7), .6, 0), Inox_brosse=((.50, .51, .53), .30, 1), Noir=((.02, .02, .02), .4, 0), Alu=((.7, .7, .7), .35, 1), Bouton_cabine=((.8, .8, .8), .3, 1), Ecran_cabine=((.01, .02, .05), .2, 0))
for m in bpy.data.materials:
    m.use_nodes = True; b = m.node_tree.nodes['Principled BSDF']; c, r, k = C.get(m.name, ((.5, .5, .5), .5, 0)); b.inputs['Base Color'].default_value = (*c, 1); b.inputs['Roughness'].default_value = r; b.inputs['Metallic'].default_value = k
    e = {'Lumiere_cabine': ((1, .96, .9, 1), 7), 'Neon_bleu': ((.05, .3, 1, 1), 9), 'Ecran_cabine': ((.05, .2, .6, 1), 1)}.get(m.name)
    if e: b.inputs['Emission Color'].default_value, b.inputs['Emission Strength'].default_value = e
s = bpy.context.scene; s.render.engine = 'CYCLES'; s.cycles.samples = 64; s.cycles.use_denoising = True; s.cycles.max_bounces = 6; s.render.threads_mode = 'FIXED'; s.render.threads = 8
try:
    p = bpy.context.preferences.addons['cycles'].preferences; p.compute_device_type = 'OPTIX'; p.get_devices(); [setattr(d, 'use', d.type != 'CPU') for d in p.devices]; s.cycles.device = 'GPU'
except Exception as x: print('CABINE processeur', x)
for o in s.objects: o.hide_render = 'vitre' in o.name
O = [o for o in s.objects if o.type == 'MESH' and o.name != 'Cabine_ecran' and 'vitre' not in o.name]
for o in O:
    u = o.data.uv_layers.get('Cuit') or o.data.uv_layers.new(name='Cuit'); o.data.uv_layers.active = u; u.active_render = True
bpy.ops.object.select_all(action='DESELECT'); [o.select_set(True) for o in O]; bpy.context.view_layer.objects.active = O[0]
bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT'); bpy.ops.uv.smart_project(angle_limit=math.radians(60), island_margin=.003, area_weight=0); bpy.ops.object.mode_set(mode='OBJECT')
im = bpy.data.images.new('cabine', 2048, 2048, float_buffer=True)
for m in bpy.data.materials:
    if m.node_tree: n = m.node_tree.nodes.new('ShaderNodeTexImage'); n.image = im; m.node_tree.nodes.active = n
s.render.bake.margin = 6; bpy.ops.object.bake(type='COMBINED', use_clear=True)
px = [0.0]*(2048*2048*4); im.pixels.foreach_get(px)
import numpy as np
a = np.array(px, np.float32).reshape(2048, 2048, 4)[::-1, :, :3]; k = 1.0; lin = np.clip(a*k, 0, 1); srgb = np.where(lin <= .0031308, lin*12.92, 1.055*np.power(np.maximum(lin, 1e-6), 1/2.4)-.055); np.save('rendus/cab.npy', (srgb*255+.5).astype(np.uint8)); print('CABINE cuite, moyenne', a.mean(), 'au plus', a.max(), 'saturé %.1f %%' % (100*(a.max(2) > 1).mean()))
for o in O:                                                                                  # une seule matière, une seule uv
    while len(o.data.uv_layers) > 1: o.data.uv_layers.remove([u for u in o.data.uv_layers if u.name != 'Cuit'][0])
    o.data.materials.clear(); o.data.materials.append(bpy.data.materials.get('Cabine_cuite') or bpy.data.materials.new('Cabine_cuite')); o.data.polygons.foreach_set('material_index', [0]*len(o.data.polygons))
bpy.ops.object.select_all(action='SELECT'); bpy.ops.export_scene.fbx(filepath=D+'/export/Cabine.fbx', use_selection=True, apply_unit_scale=True, apply_scale_options='FBX_SCALE_UNITS', axis_forward='-Z', axis_up='Y', bake_space_transform=True, object_types={'MESH'}, bake_anim=False, mesh_smooth_type='FACE'); print('CONTROLE cuisson OK')
