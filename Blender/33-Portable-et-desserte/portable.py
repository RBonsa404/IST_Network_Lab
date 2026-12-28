"""Portable du technicien, d'après le HP ProBook 450 G9 (359,4 x 233,9 x 19,9 mm, 1,74 kg ; écran 15,6 pouces 16:9 = 345 x 194 mm), et desserte à roulettes.
Hypothèses : place des prises sur les flancs, épaisseurs capot/base, touches, cotes de la desserte (600 x 450 mm, plateau à 0,95 m).
Repère Unity local : origine sous la charnière au milieu ; l'utilisateur est vers -Z et regarde vers +Z ; x positif à sa droite."""
src = open('E:/IST_Network_Lab/Blender/24-Maison-du-reseau/equiper.py', encoding='utf8').read(); exec(src[:src.index('mb = json.load')])
import sys
SORT = 'E:/IST_Network_Lab/Blender/33-Portable-et-desserte'
def arrondie(o, m, x0, x1, z0, z1, y0, y1, r, n=6, ch=.0008):                               # dalle à coins ronds et arêtes adoucies
    c = [(x1-r, z1-r, 0), (x0+r, z1-r, 90), (x0+r, z0+r, 180), (x1-r, z0+r, 270)]; P = [(a+math.cos(math.radians(d+90*i/n)), b+math.sin(math.radians(d+90*i/n)), a, b) for a, b, d in c for i in range(n+1)]
    V, F = [], []; R = [(r-ch, y0), (r, y0+ch), (r, y1-ch), (r-ch, y1)]
    for rr, y in R: V += [(a+(px-a)*rr, y, b+(pz-b)*rr) for px, pz, a, b in P]
    k = len(P); F += [(j*k+i, j*k+(i+1) % k, (j+1)*k+(i+1) % k, (j+1)*k+i) for j in range(3) for i in range(k)]; F += [tuple(range(k-1, -1, -1)), tuple(3*k+i for i in range(k))]; ajoute(o, m, V, F, True)
def ajoute(o, m, V, F, doux=False):
    Q, f, s = T.setdefault((o, m), ([], [], [])); k = len(Q); Q += [Vector(p) for p in V]; f += [tuple(k+i for i in q) for q in F]; s += [doux]*len(F)
L, D = .3594, .2339; hb = .0125; o = 'Base'
arrondie(o, 'Alu_portable', -L/2, L/2, -D, 0, .0025, hb+.0025, .012); y = hb+.0025
for x in (-.13, .13):
    for z in (-.21, -.03): arrondie(o, 'Noir_mat', x-.018, x+.018, z-.004, z+.004, 0, .003, .003, 3, .0004)
boite(o, 'Noir_mat', (-.165, y-.0004, -.1235), (.165, y+.0002, -.0245))                       # cuvette du clavier
def touche(x0, x1, z0, z1): e = .0007; V = [(x0, y, z0), (x1, y, z0), (x1, y, z1), (x0, y, z1), (x0+e, y+.0016, z0+e), (x1-e, y+.0016, z0+e), (x1-e, y+.0016, z1-e), (x0+e, y+.0016, z1-e)]; ajoute(o, 'Touche', V, [(3, 2, 1, 0), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)])
RG = [[1]*16+[1]*4, [1]*13+[2]+[1]*4, [1.5]+[1]*12+[1.5]+[1]*4, [1.75]+[1]*11+[2.25]+[1]*4, [1.25]+[1]*11+[2.75]+[1]*4, [1.25, 1, 1, 1.25, 5.5, 1, 1, 1, 2]+[1]*4]
for j, rg in enumerate(RG):
    pz, hz = (-.0262-.0106 if j == 0 else -.0262-.0106-.0171*j, .0098 if j == 0 else .0160); x = -.1625; tot = sum(rg[:-4]); u = .2505/tot
    for i, w in enumerate(rg):
        if i == len(rg)-4: x = -.1625+.2565; u = .0171
        touche(x+.0006, x+w*u-.0006, pz-hz+.0106-.0004, pz+.0100); x += w*u
arrondie(o, 'Pave', -.0575, .0575, -.2055, -.1345, y-.0006, y+.0002, .004, 4, .0002)
boite(o, 'Led_blanche', (-.1705, y, -.018), (-.1665, y+.0003, -.0165))
for x0, x1 in ((-.150, -.02), (.02, .150)): [boite(o, 'Noir_mat', (x0+(x1-x0)*i/26, y, -.0165), (x0+(x1-x0)*i/26+.0028, y+.0002, -.0095)) for i in range(26)]
def prise(s, z, l, h, m='Noir_mat', dy=.0082): xx = s*L/2; boite(o, m, (min(xx, xx+s*.0002), dy-h/2, z-l/2), (max(xx, xx+s*.0002), dy+h/2, z+l/2))
for s, z, l, h in ((1, -.055, .0135, .0056), (1, -.080, .0135, .0056), (1, -.028, .0155, .0100), (-1, -.03, .0092, .0032), (-1, -.055, .0150, .0055), (-1, -.082, .0135, .0056), (1, -.110, .0040, .0040)): prise(s, z, l, h); 
for z in (-.055, -.080): boite(o, 'Bleu_usb', (L/2+.0001, .0075, z-.0055), (L/2+.0003, .0091, z+.0055))
for x in (-.12, .12): tube(o, 'Noir_mat', [V3((x-.022, y+.0006, -.0015)), V3((x+.022, y+.0006, -.0015))], .0042, 12)
# écran, ouvert à 110° : objet à part, dans le repère de la charnière
a = math.radians(110-90); u = V3((0, math.cos(a), math.sin(a))); n = V3((0, math.sin(a), -math.cos(a))); O = V3((0, y+.0015, .0012)); H = .2300
def pl(x, h, e): return O+V3((x, 0, 0))+u*h+n*e
def dalle(ob, m, x0, x1, h0, h1, e0, e1): ajoute(ob, m, [pl(x, h, e) for e in (e0, e1) for x, h in ((x0, h0), (x1, h0), (x1, h1), (x0, h1))], [(3, 2, 1, 0), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)])
dalle('Ecran', 'Alu_portable', -L/2, L/2, .004, H, -.0052, 0); dalle('Ecran', 'Noir_mat', -L/2+.002, L/2-.002, .006, H-.002, 0, .0006); dalle('Ecran', 'Noir_brillant', -.004, .004, H-.0075, H-.0035, .0006, .0008); dalle('Ecran', 'Inox', -.012, .012, .0105, .0135, .0006, .0008)
# desserte
o = 'Desserte'; 
def pied(x, z): dur_(o, 'Gris_desserte', (x-.0125, .085, z-.0125), (x+.0125, .925, z+.0125)); tube(o, 'Noir_mat', [V3((x, .070, z)), V3((x, .086, z))], .009, 10); tube(o, 'Noir_mat', [V3((x-.012, .0375, z+.012)), V3((x+.012, .0375, z+.012))], .0375, 20); [boite(o, 'Galva', (x+k-.0012, .030, z-.010), (x+k+.0012, .074, z+.024)) for k in (-.0155, .0155)]
def dur_(ob, m, a, b): boite(ob, m, a, b)
for x in (-.27, .27):
    for z in (-.195, .195): pied(x, z)
arrondie(o, 'Plateau_desserte', -.30, .30, -.225, .225, .925, .950, .012, 5, .002); arrondie(o, 'Plateau_desserte', -.285, .285, -.21, .21, .30, .318, .010, 5, .002)
for z in (-.195, .195): boite(o, 'Gris_desserte', (-.2575, .880, z-.0125), (.2575, .905, z+.0125))
for x in (-.27, .27): boite(o, 'Gris_desserte', (x-.0125, .880, -.1825), (x+.0125, .905, .1825))
tube(o, 'Inox', arrondi([(-.30, .90, -.12), (-.345, .90, -.12), (-.345, .90, .12), (-.30, .90, .12)], .02, 5), .008, 10)
B_ = lambda p: (-p[0], -p[2], p[1]); mats = {}; tri = ouv = 0; objs = {}
for (ob, m), v in T.items(): objs.setdefault(ob, []).append((m, *v))
for ob, LL in objs.items():
    V, F, S, I, ms = [], [], [], [], []
    for m, Q, f, s in LL: k = len(V); V += [B_(p) for p in Q]; F += [tuple(k+i for i in q) for q in f]; S += s; I += [len(ms)]*len(f); ms.append(m)
    me = bpy.data.meshes.new(ob); me.from_pydata(V, [], F); me.update(); [me.materials.append(mats.setdefault(m, bpy.data.materials.get(m) or bpy.data.materials.new(m))) for m in ms]
    me.polygons.foreach_set('material_index', I); me.polygons.foreach_set('use_smooth', S); bm = bmesh.new(); bm.from_mesh(me); bmesh.ops.recalc_face_normals(bm, faces=bm.faces); ouv += sum(len(e.link_faces) != 2 for e in bm.edges); [setattr(e, 'smooth', len(e.link_faces) == 2 and e.calc_face_angle(0) < .7) for e in bm.edges]; bm.to_mesh(me); bm.free(); me.uv_layers.new(name='UVMap'); tri += sum(len(p.vertices)-2 for p in me.polygons)
    bpy.context.scene.collection.objects.link(bpy.data.objects.new(ob, me))
# dalle affichée : 345 x 194 mm, uv 0-1
pts = [pl(x, h, .0009) for x, h in ((-.1725, .0205), (.1725, .0205), (.1725, .2145), (-.1725, .2145))]; me = bpy.data.meshes.new('Dalle'); me.from_pydata([B_(p) for p in pts], [], [(0, 1, 2, 3)]); me.update(); w = me.uv_layers.new(name='UVMap'); [setattr(w.data[i], 'uv', q) for i, q in enumerate(((0, 0), (1, 0), (1, 1), (0, 1)))]
if Vector(me.polygons[0].normal).dot(Vector(B_(n))) < 0: me.polygons[0].flip()
me.materials.append(bpy.data.materials.new('Dalle_portable')); bpy.context.scene.collection.objects.link(bpy.data.objects.new('Dalle', me))
def bornes(noms): P = [v.co for k in noms for v in bpy.data.objects[k].data.vertices]; return [max(p[i] for p in P)-min(p[i] for p in P) for i in range(3)]
b = bornes(['Base']); okc = abs(b[0]-L) < .001 and abs(b[1]-D) < .006 and ouv == 0 and tri < 30000
print('PORTABLE base %.1f x %.1f mm, %d triangles, %d arêtes ouvertes' % (b[0]*1000, b[1]*1000, tri, ouv)); print('CONTROLE portable', 'OK' if okc else 'ECART')
bpy.ops.wm.save_as_mainfile(filepath=SORT+'/portable.blend')
for f, noms in (('Portable', ('Base', 'Ecran', 'Dalle')), ('Desserte', ('Desserte',))):
    bpy.ops.object.select_all(action='DESELECT'); [bpy.data.objects[k].select_set(True) for k in noms]
    bpy.ops.export_scene.fbx(filepath=f'{SORT}/export/{f}.fbx', use_selection=True, apply_unit_scale=True, apply_scale_options='FBX_SCALE_UNITS', axis_forward='-Z', axis_up='Y', bake_space_transform=True, object_types={'MESH'}, bake_anim=False, mesh_smooth_type='FACE')
for k in ('Base', 'Ecran', 'Dalle'): bpy.data.objects[k].location = B_((0, .95, .10))
C = dict(Alu_portable=((.60, .61, .63), .38, 1), Noir_mat=((.02, .02, .022), .6, 0), Touche=((.035, .035, .04), .5, 0), Pave=((.52, .53, .55), .35, 1), Noir_brillant=((.01, .01, .01), .1, 0), Inox=((.7, .7, .72), .3, 1), Bleu_usb=((.02, .15, .6), .4, 0), Gris_desserte=((.32, .34, .36), .45, 0), Plateau_desserte=((.62, .63, .62), .5, 0), Galva=((.6, .6, .62), .4, 1))
for m in bpy.data.materials:
    m.use_nodes = True; q = m.node_tree.nodes['Principled BSDF']; c, r, k = C.get(m.name, ((.02, .05, .12), .2, 0)); q.inputs['Base Color'].default_value = (*c, 1); q.inputs['Roughness'].default_value = r; q.inputs['Metallic'].default_value = k
    if m.name in ('Dalle_portable', 'Led_blanche'): q.inputs['Emission Color'].default_value = (.05, .12, .3, 1); q.inputs['Emission Strength'].default_value = 1.2
s = bpy.context.scene; wd = bpy.data.worlds.new('w'); s.world = wd; wd.use_nodes = True; wd.node_tree.nodes['Background'].inputs[0].default_value = (.75, .8, .88, 1); wd.node_tree.nodes['Background'].inputs[1].default_value = .5
lu = bpy.data.lights.new('l', 'AREA'); lu.energy = 30; lu.size = 1.2; ol = bpy.data.objects.new('l', lu); s.collection.objects.link(ol); ol.location = B_((.8, 2.6, -1)); ol.rotation_euler = (Vector(B_((0, .9, 0)))-ol.location).to_track_quat('-Z', 'Y').to_euler()
s.render.engine = 'CYCLES'; s.cycles.samples = 24; s.cycles.use_denoising = True; s.render.threads_mode = 'FIXED'; s.render.threads = 4; s.render.resolution_x, s.render.resolution_y = 640, 480; s.view_settings.view_transform = 'AgX'
cd = bpy.data.cameras.new('c'); c = bpy.data.objects.new('c', cd); s.collection.objects.link(c); s.camera = c; cd.lens_unit = 'FOV'; cd.clip_start = .02
for nn, p, q, f in (('ensemble', (.9, 1.55, -1.25), (0, .68, 0), 50), ('clavier', (.16, 1.42, -.42), (0, 1.0, .02), 48)): c.location = B_(p); c.rotation_euler = (Vector(B_(q))-Vector(B_(p))).to_track_quat('-Z', 'Y').to_euler(); cd.angle = math.radians(f); s.render.filepath = f'E:/IST_Network_Lab/Rendus/33-Portable-et-desserte/{nn}.png'; bpy.ops.render.render(write_still=True)
