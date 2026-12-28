"""Borne Wi-Fi Cisco Catalyst 9115AXI, d'après les figures 1 et 2 du guide de démarrage Cisco. 203 × 203 × 38 mm. Cotes en mm.
Face vers -Y, haut (côté des ports) vers +Z, plan de pose (bout des pieds) à Y = 0."""
import bpy, bmesh, math, os, json
from mathutils import Vector, Matrix
from mathutils.bvhtree import BVHTree
ICI = os.path.dirname(os.path.abspath(__file__)); BL = os.path.dirname(ICI)
src = open(os.path.join(BL, '02-Cordon-croise-StarTech-45CROSS3RD', 'croise.py'), encoding='utf8').read(); exec(src[src.index('ICI ='):src.index('# --- fiche transparente')]); ICI = os.path.dirname(os.path.abspath(__file__))
s2 = open(os.path.join(BL, '03-Prise-Legrand-Mosaic-076546', 'prise.py'), encoding='utf8').read(); exec(s2[s2.index('def plaque'):s2.index('arc = lambda')])
for m_ in list(bpy.data.materials): bpy.data.materials.remove(m_)
BC = mat('Blanc_borne', (236, 237, 238), .42); GB = mat('Gris_borne', (188, 191, 195), .5); N = mat('Noir_plastique', (18, 18, 20), .5); O_ = mat('Contacts_dores', (232, 190, 105), .22, 1); NI = mat('Nickel', (200, 196, 188), .25, 1); VO = mat('Voyant', (90, 95, 92), .4); PL = mat('Decor', (190, 193, 197), .5)
C_, E_ = 203.0, 38.0
def carre(a, y, n=4.6, k=96): return [(a*math.copysign(abs(math.cos(t))**(2/n), math.cos(t)), y, a*math.copysign(abs(math.sin(t))**(2/n), math.sin(t))) for t in ((i+.5)*2*math.pi/k for i in range(k))]
corps = loft('corps', [carre(a, y) for a, y in ((80, -4), (83, -4.6), (86.5, -7), (93, -14), (98, -21), (100.4, -26), (101.1, -28.4))], GB, 50)
face = loft('face', [carre(a, y) for a, y in ((100.6, -28.2), (101.5, -28.8), (101.5, -31), (100.6, -33.4), (98, -35.6), (93.5, -36.9), (86, -37.4), (60, -37.8), (25, -38), (4, -38))], BC, 40)
def t(x0, x1, y0, y1, z0, z1): return pave('t', x0, x1, y0, y1, z0, z1, GB)
bool_(corps, t(-46, 30, -24, 0, 55, 120)); bool_(corps, t(84, 96, -21.6, -12.4, -8.2, 8.2)); [bool_(corps, x) for x in (t(-57, -47, -14, 0, 60, 74),)]
P_ = [face]
# deux ports RJ45 ouverts vers le haut : 2,5 Gb/s près du moraillon, console près du bouton
s6 = open(os.path.join(BL, '06-Switch-Cisco-C9200L-24T-4G', 'switch.py'), encoding='utf8').read(); exec(s6[s6.index('HAUT = 15.55'):s6.index('modele = port()')]); modele = port()
HA = {'Eth0': -12.0, 'Console': 8.0}; POSES = {}
def pose_port(M_): o = modele.copy(); o.data = modele.data.copy(); o.data.transform(M_); bpy.context.collection.objects.link(o); return o
# orientation cherchée : axe d'enfoncement (+Y du port) vers -Z, hauteur (+Z du port) vers +Y
R_ = Matrix(((-1, 0, 0), (0, 0, 1), (0, -1, 0))) ; R_ = Matrix(((1, 0, 0), (0, 0, 1), (0, -1, 0))) if R_.determinant() < 0 else R_
R4_ = R_.to_4x4(); PO = []
for nom, x in HA.items():
    M_ = Matrix.Translation(Vector((x, -23.4, 55.4))*MM) @ R4_; POSES[nom] = M_; bool_(corps, t(x-7.05, x+7.05, -23.4+4.4, -23.4+17.75, 35.5, 56)); PO.append(pose_port(M_))
P_ += PO
P_ += [cyl('pied', (sx*56, -2.4, sz*56), 7.5, 4.8, 'y', GB, 28, 6.2) for sx in (-1, 1) for sz in (-1, 1)] + [cyl('vis', (sx*56, -.05, sz*56), 3.2, .3, 'y', N, 18) for sx in (-1, 1) for sz in (-1, 1)]
P_ += [cyl('mode', (24.5, -10, 55.3), 1.6, 1.2, 'z', N, 16), pave('moraillon', -45, -42, -20, -5, 55, 71, NI, .4), pave('plaque', -46, 46, -4.05, -3.85, -44, 44, GB, 0)]
P_ += [pave('usb_f', 84, 85, -21.6, -12.4, -8.2, 8.2, N), pave('usb', 85, 95.4, -18.2, -15.8, -5.6, 5.6, N), pave('usb_l', 86, 95, -17.2, -16.7, -4.2, 4.2, NI)]
bn = joindre('Borne_C9115AXI', [corps]+P_)
vo = objet('Voyant', [(-.8, -38.06, -53), (.8, -38.06, -53), (.8, -38.06, -47), (-.8, -38.06, -47)], [(0, 1, 2, 3)], VO); u = vo.data.uv_layers.new(name='palette')
for l in vo.data.loops: u.data[l.index].uv = (.5/64, .5)
de = objet('Deco_face', [(-20, -38.05, -13), (20, -38.05, -13), (20, -38.05, 13), (-20, -38.05, 13)], [(0, 1, 2, 3)], PL); u = de.data.uv_layers.new(name='palette')
for l in de.data.loops: u.data[l.index].uv = [(0, 0), (1, 0), (1, 1), (0, 1)][l.vertex_index]
for o in (vo, de):
    for p in o.data.polygons:
        if p.normal.y > 0: p.flip()
# ---------------------------------------------------------------- contrôles
ok = True
def verif(nom, lu, voulu, tol=.05):
    global ok; b = abs(lu-voulu) <= tol; ok &= b; print(f"COTE {nom}: {lu:.2f} pour {voulu:.2f} {'OK' if b else 'ECART'}")
q = [v.co/MM for v in bn.data.vertices]; verif('largeur', max(p.x for p in q)-min(p.x for p in q), 203, .1); verif('hauteur', max(p.z for p in q)-min(p.z for p in q), 203, .1); verif('épaisseur', max(p.y for p in q)-min(p.y for p in q), 38, .15)
bm = bmesh.new(); bm.from_mesh(bn.data); n = sum(1 for e in bm.edges if len(e.link_faces) != 2); bm.free(); print('ARETES ouvertes', n); ok &= n == 0
arbre = lambda o, M=Matrix.Identity(4): BVHTree.FromPolygons([M @ v.co for v in o.data.vertices], [tuple(p.vertices) for p in o.data.polygons]); TS = arbre(bn); FI = Matrix(((0, 1, 0), (1, 0, 0), (0, 0, -1))).to_4x4()
def plier(o, ang): c = Vector((0, 0, 7.6))*MM; n = o.copy(); n.data = o.data.copy(); n.data.transform(Matrix.Translation(c) @ Matrix.Rotation(ang, 4, 'Y') @ Matrix.Translation(-c)); return n
with bpy.data.libraries.load(os.path.join(BL, '01-Cordon-Legrand-051762/cordon.blend')) as (a, b): b.collections = ['Connecteur']
co = [o for o in b.collections[0].objects if not o.name.startswith(('Lettres', 'Fils'))]
for nom, M_ in POSES.items():
    for recul, ang in ((0, 0), (1, 11), (3, 11), (6, 0), (12, 0)):
        for o in co:
            k = len(arbre(plier(o, -math.radians(ang)) if o.name.startswith('Ergot') else o, M_ @ Matrix.Translation(Vector((0, YJ-XJ-recul, FB))*MM) @ FI).overlap(TS))
            if k and not o.name.startswith('Contacts'): print('CROISEMENT', nom, recul, o.name, k); ok = False
ent = [[arbre(o, M_ @ Matrix.Translation(Vector((0, YJ-XJ, FB))*MM) @ FI) for o in co] for M_ in POSES.values()]; k = sum(len(a.overlap(b)) for a in ent[0] for b in ent[1]); print('FICHES voisines', k); ok &= k == 0
k = bn.modifiers.new('n', 'WEIGHTED_NORMAL'); k.keep_sharp = True; figer(bn); print('MAILLAGE', sum(len(p.vertices)-2 for p in bn.data.polygons))
json.dump({nom: [[*(M_ @ (Vector((0, YJ-XJ, FB))*MM))], [*(M_.to_3x3() @ Vector((0, 1, 0)))], [*(M_.to_3x3() @ Vector((0, 0, -1)))]] for nom, M_ in POSES.items()}, open(os.path.join(ICI, 'export', 'ports.json'), 'w'))
for c in list(bpy.data.collections): bpy.data.collections.remove(c)
for o in list(bpy.data.objects):
    if o.name not in ('Borne_C9115AXI', 'Voyant', 'Deco_face'): bpy.data.objects.remove(o)
for o in bpy.data.objects:
    if o.name not in bpy.context.scene.collection.all_objects: bpy.context.scene.collection.objects.link(o)
bpy.ops.outliner.orphans_purge(do_recursive=True); bpy.ops.wm.save_as_mainfile(filepath=os.path.join(ICI, 'borne.blend')); print('CONTROLE', 'OK' if ok else 'ECART')
