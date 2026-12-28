"""Cabine d'ascenseur de la Maison : elle cache les chargements. Repère Unity local : sol au centre, porte vers -Z. Gaine 2,20 x 2,40 m, baie palière 1,10 x 2,08 m.
Dimensions (hypothèses, dans l'ordre de la norme d'accessibilité EN 81-70 : cabine d'au moins 1,10 x 1,40 m, main courante vers 0,90 m, boutons entre 0,90 et 1,10 m) : 1,80 x 2,00 x 2,30 m."""
src = open('E:/IST_Network_Lab/Blender/24-Maison-du-reseau/equiper.py', encoding='utf8').read(); exec(src[:src.index('mb = json.load')])
L, P, HC = .90, 1.00, 2.30; o = 'Cabine'; ZP = -P
boite(o, 'Sol_cabine', (-L, -.04, -P-.10), (L, 0, P)); boite(o, 'Plafond_cabine', (-L, HC, -P), (L, HC+.04, P))
for x in (-L-.03, L): boite(o, 'Inox', (x, -.04, -P), (x+.03, HC+.04, P+.03))
boite(o, 'Inox', (-L, -.04, P), (L, HC+.04, P+.03))
for x0, x1 in ((-L, -.55), (.55, L)): boite(o, 'Inox', (x0, 0, -P-.02), (x1, HC, -P+.03))
boite(o, 'Inox', (-.55, 2.08, -P-.02), (.55, HC, -P+.03)); boite(o, 'Alu', (-.55, .0002, -P-.10), (.55, .003, -P-.03))
for k in range(3): boite(o, 'Panneau_cabine', (-L+.0005, .16+.70*k, -P+.09), (-L+.010, .16+.70*k+.69, P-.02)); boite(o, 'Panneau_cabine', (L-.010, .16+.70*k, -P+.09), (L-.0005, .16+.70*k+.69, P-.02))
for a, b in (((-L, .0, -P+.05), (-L+.014, .15, P)), ((L-.014, 0, -P+.05), (L, .15, P)), ((-L, 0, P-.014), (L, .15, P))): boite(o, 'Noir', a, b)
for k in range(3): boite(o, 'Inox_brosse', (-L+.02+.5867*k, .16, P-.010), (-L+.02+.5867*k+.5817, 2.20, P-.0005))   # fond : trois panneaux d'inox brossé
for x, s in ((-L, 1), (L, -1)):
    if s > 0 or True: tube(o, 'Inox', [V3((x+s*.065, .90, -.30 if s < 0 else -.70)), V3((x+s*.065, .90, .86))], .0175, 12); [tube(o, 'Inox', [V3((x+s*.008, .90, z)), V3((x+s*.066, .90, z))], .008, 8) for z in ((-.2 if s < 0 else -.55), .3, .78)]
tube(o, 'Inox', [V3((-.72, .90, P-.065)), V3((.72, .90, P-.065))], .0175, 12); [tube(o, 'Inox', [V3((x, .90, P-.066)), V3((x, .90, P-.006))], .008, 8) for x in (-.6, 0, .6)]
# éclairage : cadre lumineux au plafond et filet bleu
for a, b in (((-.62, HC-.012, -.72), (.62, HC-.0005, -.60)), ((-.62, HC-.012, .60), (.62, HC-.0005, .72)), ((-.62, HC-.012, -.5999), (-.50, HC-.0005, .5999)), ((.50, HC-.012, -.5999), (.62, HC-.0005, .5999))): boite('Cabine_lumiere', 'Lumiere_cabine', a, b)
for x in (-L+.002, L-.010): boite('Cabine_lumiere', 'Neon_bleu', (x, .155, -P+.1), (x+.008, .163, P-.02))
# colonne de commande, à droite de la porte quand on sort (x négatif : on regarde vers -Z)
boite(o, 'Noir', (L-.022, .82, -.86), (L-.008, 1.98, -.58)); boite(o, 'Alu', (L-.024, .80, -.872), (L-.010, .82, -.568)); boite(o, 'Alu', (L-.024, 1.98, -.872), (L-.010, 2.0, -.568))
for k in range(3): c = (L-.022, .96+.085*k, -.72); boite(f'Cabine_bouton_{k}', 'Bouton_cabine', (c[0]-.007, c[1]-.024, c[2]-.024), (c[0], c[1]+.024, c[2]+.024))
for k, z in enumerate((-.77, -.67)): boite(o, 'Inox', (L-.027, .87, z-.018), (L-.022, .906, z+.018))
# vantaux
# portes vitrées, comme la KONE Monospace Vitré : cadre d'inox et verre feuilleté, on voit la gaine défiler
for n, x0, x1 in (('Cabine_porte_G', -.552, -.0015), ('Cabine_porte_D', .0015, .552)):   # le bord haut passe 20 mm derrière la traverse et le bord extérieur 15 mm derrière le montant : sinon un filet noir clignote
    g, d = min(x0, -.565) if x0 < -.1 else x0, .565 if x1 > .1 else x1
    for q in ((g, .006, x0+.055, 2.10), (x1-.055, .006, d, 2.10), (x0+.055, .006, x1-.055, .230), (x0+.055, 1.960, x1-.055, 2.10)): boite(n, 'Inox', (q[0], q[1], -P-.052), (q[2], q[3], -P-.024))
    boite(n.replace('porte', 'vitre'), 'Verre_cabine', (x0+.055, .230, -P-.043), (x1-.055, 1.960, -P-.033))
B_ = lambda p: (-p[0], -p[2], p[1]); mats = {}; tri = ouv = 0
for (ob, m), (Q, F, S) in T.items():
    me = bpy.data.meshes.get(ob); 
objs = {}
for (ob, m), v in T.items(): objs.setdefault(ob, []).append((m, *v))
for ob, LL in objs.items():
    V, F, S, I, ms = [], [], [], [], []
    for m, Q, f, s in LL: k = len(V); V += [B_(p) for p in Q]; F += [tuple(k+i for i in q) for q in f]; S += s; I += [len(ms)]*len(f); ms.append(m)
    me = bpy.data.meshes.new(ob); me.from_pydata(V, [], F); me.update(); [me.materials.append(mats.setdefault(m, bpy.data.materials.get(m) or bpy.data.materials.new(m))) for m in ms]
    me.polygons.foreach_set('material_index', I); me.polygons.foreach_set('use_smooth', S); bm = bmesh.new(); bm.from_mesh(me); bmesh.ops.recalc_face_normals(bm, faces=bm.faces); ouv += sum(len(e.link_faces) != 2 for e in bm.edges); [setattr(e, 'smooth', len(e.link_faces) == 2 and e.calc_face_angle(0) < .7) for e in bm.edges]; bm.to_mesh(me); bm.free()
    u = me.uv_layers.new(name='UVMap'); tri += sum(len(p.vertices)-2 for p in me.polygons)
    for p in me.polygons:                                                                        # mètres, projetés selon la face
        n = p.normal; ax = max(range(3), key=lambda i: abs(n[i]))
        for l in p.loop_indices: c = me.vertices[me.loops[l].vertex_index].co; u.data[l].uv = (c[1], c[2]) if ax == 0 else (c[0], c[2]) if ax == 1 else (c[0], c[1])
    bpy.context.scene.collection.objects.link(bpy.data.objects.new(ob, me))
# écran : face vers -X, au-dessus des boutons, uv 0-1
e = L-.0235; pts = [(e, 1.32, -.60), (e, 1.32, -.84), (e, 1.94, -.84), (e, 1.94, -.60)]; me = bpy.data.meshes.new('Cabine_ecran'); me.from_pydata([B_(p) for p in pts], [], [(0, 1, 2, 3)]); me.update(); u = me.uv_layers.new(name='UVMap'); [setattr(u.data[i], 'uv', q) for i, q in enumerate(((0, 0), (1, 0), (1, 1), (0, 1)))]
if me.polygons[0].normal.x < 0: me.polygons[0].flip()
me.materials.append(bpy.data.materials.new('Ecran_cabine')); bpy.context.scene.collection.objects.link(bpy.data.objects.new('Cabine_ecran', me))
print('CABINE', len(objs)+1, 'objets', tri, 'triangles, arêtes ouvertes', ouv, sorted(m.name for m in bpy.data.materials)); print('CONTROLE cabine', 'OK' if ouv == 0 and tri < 6000 else 'ECART')
bpy.ops.wm.save_as_mainfile(filepath=ICI+'/cabine.blend'); bpy.ops.object.select_all(action='SELECT'); bpy.ops.export_scene.fbx(filepath=ICI+'/export/Cabine.fbx', use_selection=True, apply_unit_scale=True, apply_scale_options='FBX_SCALE_UNITS', axis_forward='-Z', axis_up='Y', bake_space_transform=True, object_types={'MESH'}, bake_anim=False, mesh_smooth_type='FACE')
# aperçu
import sys
if '--sans-vues' in sys.argv: sys.exit()
C = dict(Inox=((.55, .56, .58), .35, 1), Panneau_cabine=((.10, .17, .30), .45, 0), Sol_cabine=((.05, .05, .06), .5, 0), Plafond_cabine=((.7, .7, .7), .6, 0), Inox_brosse=((.50, .51, .53), .30, 1), Verre_cabine=((.7, .8, .8), .05, 0), Noir=((.02, .02, .02), .4, 0), Alu=((.7, .7, .7), .35, 1), Bouton_cabine=((.8, .8, .8), .3, 1), Ecran_cabine=((.01, .02, .05), .2, 0))
for m in bpy.data.materials:
    m.use_nodes = True; b = m.node_tree.nodes['Principled BSDF']; c, r, k = C.get(m.name, ((.5, .5, .5), .5, 0)); b.inputs['Base Color'].default_value = (*c, 1); b.inputs['Roughness'].default_value = r; b.inputs['Metallic'].default_value = k
    if m.name in ('Lumiere_cabine', 'Neon_bleu', 'Ecran_cabine'): b.inputs['Emission Color'].default_value = {'Lumiere_cabine': (1, .96, .9, 1), 'Neon_bleu': (.05, .3, 1, 1), 'Ecran_cabine': (.05, .2, .6, 1)}[m.name]; b.inputs['Emission Strength'].default_value = {'Lumiere_cabine': 7, 'Neon_bleu': 9, 'Ecran_cabine': 1}[m.name]
s = bpy.context.scene; s.render.engine = 'CYCLES'; s.cycles.samples = 48; s.cycles.use_denoising = True; s.render.threads_mode = 'FIXED'; s.render.threads = 4; s.render.resolution_x, s.render.resolution_y = 900, 506; s.view_settings.view_transform = 'AgX'
cd = bpy.data.cameras.new('c'); c = bpy.data.objects.new('c', cd); s.collection.objects.link(c); s.camera = c; cd.lens_unit = 'FOV'; cd.angle = math.radians(78); cd.clip_start = .02; b = lambda p: Vector(B_(p))
for n, p, q in (('porte', (-.25, 1.62, .72), (.15, 1.35, -1)), ('fond', (.3, 1.62, -.75), (-.05, 1.3, 1))): c.location = b(p); c.rotation_euler = (b(q)-b(p)).to_track_quat('-Z', 'Y').to_euler(); s.render.filepath = f'E:/IST_Network_Lab/Rendus/24-Maison-du-reseau/cabine-{n}.png'; bpy.ops.render.render(write_still=True)
