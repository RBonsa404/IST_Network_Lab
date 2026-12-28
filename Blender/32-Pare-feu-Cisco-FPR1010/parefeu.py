"""Pare-feu Cisco Firepower 1010, d'après les figures 6 à 9 du guide d'installation (8,2 px/mm) et le tableau 2 : 46,2 × 199,4 × 205 mm, 1,36 kg.
Côté des ports = avant du modèle (-Y, plan Y = 0) ; X à droite vu des ports ; Z = 0 sous les pieds."""
import bpy, bmesh, math, os, json
from mathutils import Vector, Matrix
from mathutils.bvhtree import BVHTree
ICI = os.path.dirname(os.path.abspath(__file__)); BL = os.path.dirname(ICI)
src = open(os.path.join(BL, '02-Cordon-croise-StarTech-45CROSS3RD', 'croise.py'), encoding='utf8').read(); exec(src[src.index('ICI ='):src.index('# --- fiche transparente')]); ICI = os.path.dirname(os.path.abspath(__file__))
s2 = open(os.path.join(BL, '03-Prise-Legrand-Mosaic-076546', 'prise.py'), encoding='utf8').read(); exec(s2[s2.index('def plaque'):s2.index('arc = lambda')])
for m_ in list(bpy.data.materials): bpy.data.materials.remove(m_)
AC = mat('Coque', (196, 199, 202), .5); PN = mat('Panneau', (208, 210, 212), .5); N = mat('Noir_plastique', (18, 18, 20), .5); GF = mat('Gris_fonce', (58, 60, 64), .6); O_ = mat('Contacts_dores', (232, 190, 105), .22, 1); NI = mat('Nickel', (200, 196, 188), .3, 1); FA = mat('Face', (120, 125, 130), .4); VO = mat('Voyants', (90, 95, 92), .3); PL = mat('Decor', (60, 62, 66), .5)
U = lambda x: (x-850)/8.2; W = lambda y: (559-y)/8.27; C = []; P = 205.0
def B(x0, x1, y0, y1, z0, z1, m, b=0): o = pave('b', x0, x1, y0, y1, z0, z1, m, b); C.append(o); return o
def F(px, m, y0=-.25, y1=.3, b=.1): return B(U(px[0]), U(px[1]), y0, y1, W(px[3]), W(px[2]), m, b)
zb, zh = W(536), 46.2
co = pave('coque', -99.7, 99.7, 0, P-9, zb, zh, AC, 1.4); bool_(co, pave('t', U(50), U(1650), -3, 1.6, W(516), W(196), AC)); C.append(co)
pa = pave('panneau', U(49.5), U(1650.5), 1.5, 2.7, W(516.5), W(195.5), PN)
def percer(px, d=30, marge=0): c = pave('t', U(px[0])-marge, U(px[1])+marge, -5, d, W(px[3])-marge, W(px[2])+marge, N); return c
bl, mg = (403, 900, 240, 461), (1199, 1349, 240, 461)
for q, m in ((bl, .05), (mg, .05)): bool_(co, percer(q, 30, m)); bool_(pa, percer(q, 30, m))
for q in ((131, 219, 366, 456), (158, 192, 328, 368), (1369, 1441, 417, 459), (1462, 1515, 338, 450), (1559, 1587, 234, 292)): bool_(pa, percer(q)); F(q, GF, 1.55, 1.8, 0)
C.append(pa)
# façade opposée : plaque lisse légèrement bombée, socle rentrant
B(-99.7, 99.7, P-9.4, P-1.6, zb+4, zh, FA, 1.4); B(-98, 98, P-9.4, P-3, zb, zb+4.6, GF, .6); C.append(plaque('bombe', [(-97, zb+6), (97, zb+6), (97, zh-2), (-97, zh-2)], P-2.4, P, FA, 1.1))
for x in (332, 1370):
    for y in (22, P-34): B(U(x)-6, U(x)+6, y-6, y+6, 0, zb+.5, N, .8)
# ports
s6 = open(os.path.join(BL, '06-Switch-Cisco-C9200L-24T-4G', 'switch.py'), encoding='utf8').read(); exec(s6[s6.index('HAUT = 15.55'):s6.index('modele = port()')]); modele = port()
XS = (480, 594.5, 709.5, 825); ZB_, ZT = W(371), W(327); PORTS = {}
for i, x in enumerate(XS): PORTS[f'Gi1_{2*i+1}'] = (U(x), ZT, 1); PORTS[f'Gi1_{2*i+2}'] = (U(x), ZB_, 0)
PORTS['Mgmt'] = (U(1274), 27.55, 1); PORTS['Console'] = (U(1274), 23.2, 0)
POSES = {n: Matrix.Translation(Vector((x, 1.0, z))*MM) @ (Matrix.Rotation(math.pi, 4, 'Y') if h else Matrix.Identity(4)) @ Matrix.Translation(Vector((0, 0, -HAUT))*MM) for n, (x, z, h) in PORTS.items()}
def arbre(o, M=Matrix.Identity(4)): return BVHTree.FromPolygons([M @ v.co for v in o.data.vertices], [tuple(p.vertices) for p in o.data.polygons])
cadre = []
for q in (bl, mg):                                                                         # cadre noir percé à l'ouverture des fiches
    c = pave('cadre', U(q[0]), U(q[1]), 1.2, 2.0, W(q[3]), W(q[2]), N); cadre.append((q, c))
for n, (x, z, h) in PORTS.items():
    c = cadre[0][1] if n.startswith('Gi') else cadre[1][1]; s = 1 if h else -1
    for w, a, b in ((5.98, -.05, 6.85), (3.2, 6.5, 8.35), (2.1, 8, 10.45)): bool_(c, pave('t', x-w, x+w, 0, 4, min(z+s*a, z+s*b), max(z+s*a, z+s*b), N))
C += [c for _, c in cadre]
for n, M_ in POSES.items(): o = modele.copy(); o.data = modele.data.copy(); o.data.transform(M_); bpy.context.collection.objects.link(o); C.append(o)
bpy.data.objects.remove(modele)
# alimentation 4 broches, mini-USB, USB, verrou, bouton
B(U(134), U(216), 1.7, 3, W(453), W(369), N, .2); [B(U(x)-1.5, U(x)+1.5, 1.45, 1.75, W(y)-1.5, W(y)+1.5, GF) for x in (158, 192) for y in (392, 428)]; [C.append(cyl('br', (U(x), 1.4, W(y)), .55, .3, 'y', NI, 10)) for x in (158, 192) for y in (392, 428)]
B(U(1372), U(1438), 1.5, 3, W(456), W(420), NI, .3); B(U(1382), U(1428), 1.3, 1.6, W(448), W(430), N); B(U(1465), U(1512), 1.5, 3, W(447), W(341), NI, .2); B(U(1471), U(1506), 1.3, 1.6, W(441), W(347), N); B(U(1478), U(1486), 1.2, 1.4, W(438), W(350), GF)
C += [cyl('bouton', (U(1579), 1.4, W(421)), 1.5, .5, 'y', GF, 20)]
pf = joindre('Pare_feu_FPR1010', C)
# voyants, UV = case (64) : alimentation, état, actif, puis deux par port
VX, VF = [], []
def led(x0, x1, z0, z1, y): i = len(VX); VX.extend([(x0, y, z0), (x1, y, z0), (x1, y, z1), (x0, y, z1)]); VF.append((i, i+1, i+2, i+3))
for x in (97, 138, 180): led(U(x)-1.1, U(x)+1.1, W(222)-1.1, W(222)+1.1, 1.44)
for n, (x, z, h) in PORTS.items():
    if n == 'Console': continue
    for s in (-1, 1): a = z+(8.0 if h else -9.6); led(x+s*5.35-1.3, x+s*5.35+1.3, a, a+1.6, 1.14)
vo = objet('Voyants', VX, VF, VO, 0); u = vo.data.uv_layers.new(name='palette')
for p in vo.data.polygons:
    for l in p.loop_indices: u.data[l].uv = ((p.index+.5)/64, .5)
def plan(nom, pts, m): o = objet(nom, pts, [(0, 1, 2, 3)], m); u = o.data.uv_layers.new(name='palette'); [setattr(u.data[l.index], 'uv', [(0, 0), (1, 0), (1, 1), (0, 1)][l.vertex_index]) for l in o.data.loops]; return o
d1 = plan('Deco_ports', [(U(50), 1.47, W(516)), (U(1650), 1.47, W(516)), (U(1650), 1.47, W(196)), (U(50), 1.47, W(196))], PL)
d2 = plan('Deco_dessus', [(-88, 14, zh+.02), (88, 14, zh+.02), (88, 184, zh+.02), (-88, 184, zh+.02)], PL); d3 = plan('Deco_face', [(93, P+.02, zb+7), (-93, P+.02, zb+7), (-93, P+.02, zh-3), (93, P+.02, zh-3)], PL)
for o, ax, sg in ((vo, 1, -1), (d1, 1, -1), (d2, 2, 1), (d3, 1, 1)):
    for p in o.data.polygons:
        if p.normal[ax]*sg < 0: p.flip()
ok = True
def verif(nom, lu, voulu, tol=.1):
    global ok; b = abs(lu-voulu) <= tol; ok &= b; print(f"COTE {nom}: {lu:.2f} pour {voulu:.2f} {'OK' if b else 'ECART'}")
v = [p.co/MM for p in pf.data.vertices]; [verif(n, max(p[i] for p in v)-min(p[i] for p in v), q) for i, n, q in ((0, 'largeur', 199.4), (1, 'profondeur', 205), (2, 'hauteur', 46.2))]
bm = bmesh.new(); bm.from_mesh(pf.data); n = sum(1 for e in bm.edges if len(e.link_faces) != 2); bm.free(); print('ARETES ouvertes', n); ok &= n == 0
TS = arbre(pf); FI = Matrix(((0, 1, 0), (1, 0, 0), (0, 0, -1))).to_4x4()
def plier(o, ang): c = Vector((0, 0, 7.6))*MM; n = o.copy(); n.data = o.data.copy(); n.data.transform(Matrix.Translation(c) @ Matrix.Rotation(ang, 4, 'Y') @ Matrix.Translation(-c)); return n
with bpy.data.libraries.load(os.path.join(BL, '01-Cordon-Legrand-051762/cordon.blend')) as (a, b): b.collections = ['Connecteur']
fi = [o for o in b.collections[0].objects if not o.name.startswith(('Lettres', 'Fils'))]
for nom, M_ in POSES.items():
    for recul, ang in ((0, 0), (1, 11), (3, 11), (6, 0), (12, 0)):
        for o in fi:
            k = len(arbre(plier(o, -math.radians(ang)) if o.name.startswith('Ergot') else o, M_ @ Matrix.Translation(Vector((0, YJ-XJ-recul, FB))*MM) @ FI).overlap(TS))
            if k and not o.name.startswith('Contacts'): print('CROISEMENT', nom, recul, o.name, k); ok = False
en = [[arbre(o, M_ @ Matrix.Translation(Vector((0, YJ-XJ, FB))*MM) @ FI) for o in fi] for M_ in POSES.values()]; k = sum(len(a.overlap(b)) for i in range(len(en)) for j in range(i) for a in en[i] for b in en[j]); print('FICHES voisines', k); ok &= k == 0
k = pf.modifiers.new('n', 'WEIGHTED_NORMAL'); k.keep_sharp = True; figer(pf); print('MAILLAGE', sum(len(p.vertices)-2 for p in pf.data.polygons))
json.dump({n: [[*(M_ @ (Vector((0, YJ-XJ, FB))*MM))], [0, 1, 0], [*(M_.to_3x3() @ Vector((0, 0, -1)))]] for n, M_ in POSES.items()}, open(os.path.join(ICI, 'export', 'ports.json'), 'w'))
for c in list(bpy.data.collections): bpy.data.collections.remove(c)
for o in list(bpy.data.objects):
    if o.name not in {'Pare_feu_FPR1010', 'Voyants', 'Deco_ports', 'Deco_dessus', 'Deco_face'}: bpy.data.objects.remove(o)
for o in bpy.data.objects:
    if o.name not in bpy.context.scene.collection.all_objects: bpy.context.scene.collection.objects.link(o)
bpy.ops.outliner.orphans_purge(do_recursive=True); bpy.ops.wm.save_as_mainfile(filepath=os.path.join(ICI, 'parefeu.blend')); print('CONTROLE', 'OK' if ok else 'ECART')
