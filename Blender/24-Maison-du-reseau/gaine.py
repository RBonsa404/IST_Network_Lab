"""La gaine d'ascenseur vue à travers la porte vitrée de la cabine. Deux modules empilables, repère de la cabine (sol en y = 0, gaine vers -Z) :
palier (2,40 m : dos de la porte palière, chambranle, opérateur, seuil et tablier) et voile (1,20 m : béton coffré, hublot). Les numéros d'étage sont peints au pochoir, comme pour les techniciens.
Hypothèses : profils du dos de porte et du tablier, pas de 1,20 m du coffrage, un hublot par étage."""
import sys, math
src = open('E:/IST_Network_Lab/Blender/24-Maison-du-reseau/equiper.py', encoding='utf8').read(); exec(src[:src.index('mb = json.load')])
import numpy as np
F_ = -1.10; X = 1.15; D = 'E:/IST_Network_Lab/Blender/24-Maison-du-reseau'
def palier(o0, y):
    o = o0
    for q in ((-X, y, -.61, y+2.4), (.61, y, X, y+2.4), (-.61, y+2.14, .61, y+2.4)): boite(o, 'Beton', (q[0], q[1], F_-.15), (q[2], q[3], F_))
    for q in ((-.61, y, -.55, y+2.14), (.55, y, .61, y+2.14), (-.55, y+2.08, .55, y+2.14)): boite(o, 'Metal_noir', (q[0], q[1], F_-.14), (q[2], q[3], F_-.02))
    for x0, x1 in ((-.56, 0), (0, .56)):                                                                                   # les vantaux sont à part : à l'arrivée, ils s'ouvrent avec ceux de la cabine
        o = o0.replace('palier', 'vantail_' + 'GD'[x0 > -.1]); boite(o, 'Galva', (x0, y+.01, F_-.12), (x1, y+2.11, F_-.10))
        for k in (.16, .36): boite(o, 'Galva', (x0+k, y+.05, F_-.0999), (x0+k+.05, y+2.0, F_-.078))                                # raidisseurs au dos du vantail
        for k in (.08, .40): boite(o, 'Noir', (x0+k, y+2.005, F_-.0999), (x0+k+.07, y+2.075, F_-.07))                             # galets de suspension
    o = o0; boite(o, 'Galva', (-.72, y+2.10, F_+.0005), (.72, y+2.25, F_+.034)); boite(o, 'Noir', (-.10, y+2.12, F_+.0341), (.10, y+2.23, F_+.0355))
    boite(o, 'Alu', (-.60, y-.03, F_-.12), (.60, y+.004, F_+.030)); boite(o, 'Galva', (-.60, y-.33, F_+.0005), (.60, y-.031, F_+.006))
def voile(o, y):
    boite(o, 'Beton', (-X, y+.004, F_-.15), (X, y+1.196, F_)); boite(o, 'Noir', (-X, y, F_-.15), (X, y+.0039, F_-.006)); boite(o, 'Noir', (-X, y+1.1961, F_-.15), (X, y+1.2, F_-.006))
    for x in (-.9, -.3, .3, .9):
        for z in (.3, .9): tube(o, 'Noir', [V3((x, y+z, F_-.004)), V3((x, y+z, F_+.0008))], .011, 10)                              # trous de banche
    tube(o, 'Hublot', [V3((.0, y+.62, F_+.0005)), V3((.0, y+.62, F_+.030))], .085, 24); tube(o, 'Galva', [V3((-X+.35, y, F_+.012)), V3((-X+.35, y+1.2, F_+.012))], .010, 10)   # hublot et tube des fils
for k in range(3): palier('Gaine_palier' if k == 1 else f'x_palier{k}', 3.6*k-3.6); voile('Gaine_voile' if k == 1 else f'x_v{k}', 3.6*k-1.2)
B_ = lambda p: (-p[0], -p[2], p[1]); objs = {}
for (ob, m), v in T.items(): objs.setdefault(ob, []).append((m, *v))
for ob, LL in objs.items():
    V, F, S, I, ms = [], [], [], [], []
    for m, Q, f, s in LL: k = len(V); V += [B_(p) for p in Q]; F += [tuple(k+i for i in q) for q in f]; S += s; I += [len(ms)]*len(f); ms.append(m)
    me = bpy.data.meshes.new(ob); me.from_pydata(V, [], F); me.update(); [me.materials.append(bpy.data.materials.get(m) or bpy.data.materials.new(m)) for m in ms]; me.polygons.foreach_set('material_index', I); me.polygons.foreach_set('use_smooth', S)
    bm = bmesh.new(); bm.from_mesh(me); bmesh.ops.recalc_face_normals(bm, faces=bm.faces); [setattr(e, 'smooth', len(e.link_faces) == 2 and e.calc_face_angle(0) < .7) for e in bm.edges]; bm.to_mesh(me); bm.free(); bpy.context.scene.collection.objects.link(bpy.data.objects.new(ob, me))
for n in '012':                                                                                    # numéro peint, sur le béton à gauche de la porte vue de la cabine
    c = bpy.data.curves.new('Gaine_num_'+n, 'FONT'); c.body = n; c.size = .40; c.align_x = 'CENTER'; c.align_y = 'CENTER'; t = bpy.data.objects.new('t'+n, c); bpy.context.scene.collection.objects.link(t); bpy.context.view_layer.update()
    me = bpy.data.meshes.new_from_object(t); bpy.data.objects.remove(t); w = [v.co.copy() for v in me.vertices]
    if n == '1':                                                                                  # pochoir : fût, drapeau et pied, séparés par les ponts du pochoir
        P = [(-.03, -.10), (.03, -.10), (.03, .16), (-.03, .16), (-.10, .06), (-.045, .11), (-.045, .16), (-.12, .10), (-.10, -.16), (.10, -.16), (.10, -.115), (-.10, -.115)]
        me = bpy.data.meshes.new('Gaine_num_1'); me.from_pydata([(x, y, 0) for x, y in P], [], [(0, 1, 2, 3), (4, 5, 6, 7), (8, 9, 10, 11)]); me.update(); w = [v.co.copy() for v in me.vertices]
    for v, q in zip(me.vertices, w): v.co = Vector(B_((-q.x+.30, q.y+.55+2.4, F_+.0015)))                                     # sur le voile du dessous de l'étage : repris par le code
    me.update()
    if me.polygons[0].normal.y > 0: [p.flip() for p in me.polygons]; me.update()
    ob = bpy.data.objects.new('Gaine_num_'+n, me); ob.visible_shadow = ob.visible_diffuse = ob.visible_glossy = False; bpy.context.scene.collection.objects.link(ob); me.materials.clear(); me.materials.append(bpy.data.materials.get('Peinture') or bpy.data.materials.new('Peinture')); ob.location.x = .0; ob.hide_render = n != '1'
s = bpy.context.scene; s.render.engine = 'CYCLES'; s.cycles.samples = 64; s.cycles.use_denoising = True; s.cycles.max_bounces = 5; s.render.threads_mode = 'FIXED'; s.render.threads = 8
try: p = bpy.context.preferences.addons['cycles'].preferences; p.compute_device_type = 'OPTIX'; p.get_devices(); [setattr(d, 'use', d.type != 'CPU') for d in p.devices]; s.cycles.device = 'GPU'
except Exception as x: print('GAINE processeur', x)
C = dict(Beton=((.36, .35, .33), .85, 0), Metal_noir=((.03, .03, .03), .5, 0), Galva=((.46, .47, .48), .55, 0), Noir=((.02, .02, .02), .6, 0), Alu=((.6, .6, .6), .5, 0), Hublot=((1, 1, 1), .5, 0), Peinture=((.75, .45, .03), .7, 0))
for m in bpy.data.materials:
    m.use_nodes = True; nt = m.node_tree; b = nt.nodes['Principled BSDF']; c, r, k = C.get(m.name, ((.4, .4, .4), .6, 0)); b.inputs['Base Color'].default_value = (*c, 1); b.inputs['Roughness'].default_value = r
    if m.name == 'Beton':                                                                         # nuages et coulures du béton brut
        co = nt.nodes.new('ShaderNodeNewGeometry'); mp = nt.nodes.new('ShaderNodeMapping'); mp.inputs['Scale'].default_value = (3.2, 3.2, .8); a = nt.nodes.new('ShaderNodeTexNoise'); a.inputs['Scale'].default_value = 1.6; a.inputs['Detail'].default_value = 9; rp = nt.nodes.new('ShaderNodeValToRGB')
        rp.color_ramp.elements[0].position = .30; rp.color_ramp.elements[0].color = (.20, .19, .18, 1); rp.color_ramp.elements[1].position = .72; rp.color_ramp.elements[1].color = (.46, .45, .42, 1); nt.links.new(co.outputs['Position'], mp.inputs['Vector']); nt.links.new(mp.outputs[0], a.inputs['Vector']); nt.links.new(a.outputs[0], rp.inputs[0]); nt.links.new(rp.outputs[0], b.inputs['Base Color'])
    if m.name == 'Hublot': b.inputs['Emission Color'].default_value = (1, .93, .80, 1); b.inputs['Emission Strength'].default_value = 14
# la lumière que la cabine envoie dans la gaine : une nappe faible, partout pareille
li = bpy.data.lights.new('n', 'AREA'); li.energy = 26; li.shape = 'RECTANGLE'; li.size = 2; li.size_y = 9; lo = bpy.data.objects.new('n', li); s.collection.objects.link(lo); lo.location = B_((0, 1.8, .4)); lo.rotation_euler = (Vector(B_((0, 1.8, -1)))-lo.location).to_track_quat('-Z', 'Z').to_euler()
O = [o for o in s.objects if o.name.startswith('Gaine_')]
for o in O: u = o.data.uv_layers.get('Cuit') or o.data.uv_layers.new(name='Cuit'); o.data.uv_layers.active = u; u.active_render = True
bpy.ops.object.select_all(action='DESELECT'); [o.select_set(True) for o in O]; bpy.context.view_layer.objects.active = O[0]
bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT'); bpy.ops.uv.smart_project(angle_limit=math.radians(60), island_margin=.003, area_weight=0); bpy.ops.object.mode_set(mode='OBJECT')
for o in O:
    if 'num' in o.name: o.hide_render = False
im = bpy.data.images.new('gaine', 2048, 2048, float_buffer=True)
for m in bpy.data.materials: n = m.node_tree.nodes.new('ShaderNodeTexImage'); n.image = im; m.node_tree.nodes.active = n
s.render.bake.margin = 6; bpy.ops.object.bake(type='COMBINED', use_clear=True); px = np.empty(2048*2048*4, np.float32); im.pixels.foreach_get(px); a = px.reshape(2048, 2048, 4)[::-1, :, :3]; l = np.clip(a, 0, 1); np.save('rendus/gai.npy', (np.where(l <= .0031308, l*12.92, 1.055*np.power(np.maximum(l, 1e-6), 1/2.4)-.055)*255+.5).astype(np.uint8)); np.save('E:/IST_Network_Lab/Textures/24-Maison-du-reseau/gaine.npy', (np.where(l <= .0031308, l*12.92, 1.055*np.power(np.maximum(l, 1e-6), 1/2.4)-.055)*255+.5).astype(np.uint8)); print('GAINE cuite, moyenne %.3f, saturé %.2f %%' % (a.mean(), 100*(a.max(2) > 1).mean()))
# aperçu : trois étages vus de la cabine
cd = bpy.data.cameras.new('c'); c = bpy.data.objects.new('c', cd); s.collection.objects.link(c); s.camera = c; cd.lens_unit = 'FOV'; cd.angle = math.radians(60); s.render.resolution_x, s.render.resolution_y = 500, 900; s.view_settings.view_transform = 'AgX'; c.location = B_((0, 1.8, 2.6)); c.rotation_euler = (Vector(B_((0, 1.8, -1)))-c.location).to_track_quat('-Z', 'Z').to_euler(); s.render.filepath = 'E:/IST_Network_Lab/Rendus/24-Maison-du-reseau/gaine.png'; bpy.ops.render.render(write_still=True)
for o in [o for o in s.objects if o not in O]: bpy.data.objects.remove(o)
mt = bpy.data.materials.new('Gaine_cuite'); tri = 0
for o in O:
    if 'num' in o.name:
        for v in o.data.vertices: v.co.z -= 2.4                                                   # ramené au bas de son module
    if o.name == 'Gaine_voile':
        for v in o.data.vertices: v.co.z -= 2.4
    o.data.materials.clear(); o.data.materials.append(mt); o.data.polygons.foreach_set('material_index', [0]*len(o.data.polygons)); tri += sum(len(p.vertices)-2 for p in o.data.polygons)
bpy.ops.object.select_all(action='SELECT'); bpy.ops.export_scene.fbx(filepath=D+'/export/Gaine.fbx', use_selection=True, apply_unit_scale=True, apply_scale_options='FBX_SCALE_UNITS', axis_forward='-Z', axis_up='Y', bake_space_transform=True, object_types={'MESH'}, bake_anim=False, mesh_smooth_type='FACE')
print('CONTROLE gaine', 'OK' if len(O) == 7 and tri < 6000 else 'ECART', len(O), 'objets', tri, 'triangles')

print(sorted(o.name for o in O))
