"""Module SFP cuivre 1000BASE-T (Cisco GLC-T), d'après le dessin coté FS SFP-GE-T, page 6, et la photo page 1. Cotes en mm.
X largeur, Y vers l'intérieur de la cage (0 = épaulement contre la façade), Z hauteur (0 = dessous du corps, étiquette et ergot vers le haut)."""
import bpy, bmesh, math, os
from mathutils import Vector, Matrix
from mathutils.bvhtree import BVHTree
ICI = os.path.dirname(os.path.abspath(__file__)); BL = os.path.dirname(ICI)
src = open(os.path.join(BL, '02-Cordon-croise-StarTech-45CROSS3RD', 'croise.py'), encoding='utf8').read(); exec(src[src.index('ICI ='):src.index('# --- fiche transparente')]); ICI = os.path.dirname(os.path.abspath(__file__))
s2 = open(os.path.join(BL, '03-Prise-Legrand-Mosaic-076546', 'prise.py'), encoding='utf8').read(); exec(s2[s2.index('def plaque'):s2.index('arc = lambda')])
s4 = open(os.path.join(BL, '04-Coffret-Legrand-Linkeo-646202', 'coffret.py'), encoding='utf8').read(); exec(s4[s4.index('def horiz'):s4.index('C = []')])
for m_ in list(bpy.data.materials): bpy.data.materials.remove(m_)
AC = mat('Zamak', (196, 198, 200), .34, 1); DO = mat('Ressort_dore', (214, 178, 104), .3, 1); N = mat('Noir_plastique', (18, 18, 20), .5); O_ = mat('Contacts_dores', (232, 190, 105), .22, 1); PL = mat('Etiquette', (235, 236, 238), .5)
LA, HC, HT, LC, LT = 13.4, 8.5, 14.0, 47.0, 68.0; F0 = LC-LT; ZT = HC+2.7; ZB = ZT-HT          # corps, tête : 2,70 au-dessus du corps, 14 de haut
HAUT = 15.55; FB = HAUT-.115; YJ = 1.0; XJ = -7.93; ZC = 1.6                                    # plan des contacts à 1,6 : lu sur la vue de face
yf = lambda x: YJ+x-XJ+F0-YJ; zp = lambda z: ZC+HAUT-z; zf = lambda z: zp(FB-z)                 # repère du port commun, retourné : contacts en bas, ergot en haut
corps = profil('corps', [(F0, ZB), (-1.6, ZB), (0, 0), (43.2, 0), (LC, 2.0), (LC, HC-1.0), (44.6, HC), (.4, HC), (-.9, ZT), (F0, ZT)], -LA/2, LA/2, AC, .25)
def trou(x0, x1, y0, y1, z0, z1): return pave('t', x0, x1, y0, y1, *sorted((z0, z1)), AC)
def coupe(o, l):                                                                               # un outil après l'autre : ils se recouvrent
    for t in l: bool_(o, t)
fac = F0-1; coupe(corps, [trou(-5.955, 5.955, fac, yf(.2), zp(HAUT), zp(HAUT-6.83)), trou(-3.15, 3.15, fac, yf(1.6), zf(8.3), 5), trou(-3.15, 3.15, F0+1.4, yf(1.6), ZT+1, 5), trou(-2.03, 2.03, fac, F0+1.5, ZT+1, 5), trou(-4.35, 4.35, F0+.35, yf(.2), zp(HAUT-.5), zp(HAUT+1.75)),
    trou(-5.7, 5.7, 34.5, LC+1, 1.0, 7.5), trou(-5.6, 5.6, 12.2, 40.6, HC-.15, HC+1)] + [trou(s*2.4-1.3, s*2.4+1.3, 4.9, 11.4, HC-.7, HC+1) for s in (-1, 1)]); lisser(corps); P_ = [corps]
for k in range(8):                                                                              # huit fils du port RJ45
    g_ = lambda q: (yf(q), zf(.33+(q+1.7)*math.tan(math.radians(15)))); (y0, z0), (y1, z1) = g_(-6.2), g_(-.9)
    o = cyl('fil', (0, 0, 0), .23, math.hypot(y1-y0, z1-z0), 'z', O_, 6); d = Vector((0, y1-y0, z1-z0)).normalized(); o.data.transform(Matrix.Translation(Vector(((k-3.5)*1.016, (y0+y1)/2, (z0+z1)/2))*MM) @ d.to_track_quat('Z', 'Y').to_matrix().to_4x4()); P_.append(o)
P_ += [pave('carte', -4.6, 4.6, 34.4, 46.2, 3.75, 4.75, N)] + [pave('piste', x-.3, x+.3, 40, 46.0, z, z+.03, O_) for x in [(i-4.5)*.8 for i in range(10)] for z in (3.72, 4.75)]
P_ += [pave('griffe', *sorted((s*(LA/2-.1), s*(LA/2+.55))), 3.2, 9.8, 3.2, 6.6, DO, .3) for s in (-1, 1)] + [pave('lame', s*2.4-1.0, s*2.4+1.0, 5.2, 11.1, HC-.75, HC+.3, DO, .25) for s in (-1, 1)]
P_ += [profil('ergot', [(1.2, .1), (3.8, .1), (2.5, -.4)], -1.2, 1.2, AC)]                      # ergot de la cage : 0,4 mm, pour une cage sans trou
cad = plaque('cadre', [(-6.6, ZB+.25), (6.6, ZB+.25), (6.6, ZT-.25), (-6.6, ZT-.25)], F0-.3, F0+.02, DO); coupe(cad, [trou(-5.955, 5.955, F0-2, F0+2, zp(HAUT), zp(HAUT-6.83)), trou(-3.15, 3.15, F0-2, F0+2, zf(8.3), 5), trou(-2.03, 2.03, F0-2, F0+2, ZT+1, 5)]); P_.append(cad)
P_ += [cyl('anse', (0, F0-1.1, -.9), .5, 11.4, 'x', DO, 14)] + [cyl('bras', (s*5.6, F0+.6, -.9), .5, 3.4, 'y', DO, 14) for s in (-1, 1)]       # anse d'extraction, repliée sous le port
for o in P_[1:]: lisser(o)
mod = joindre('Module_GLC_T', P_)
et = objet('Deco_etiquette', [(-5.5, 12.4, HC-.12), (5.5, 12.4, HC-.12), (5.5, 40.4, HC-.12), (-5.5, 40.4, HC-.12)], [(0, 1, 2, 3)], PL); u = et.data.uv_layers.new(name='palette')
for l in et.data.loops: u.data[l.index].uv = [(0, 1), (0, 0), (1, 0), (1, 1)][l.vertex_index]
for p in et.data.polygons:
    if p.normal.z < 0: p.flip()
# ---------------------------------------------------------------- contrôles
ok = True
def verif(nom, lu, voulu, tol=.05):
    global ok; b = abs(lu-voulu) <= tol; ok &= b; print(f"COTE {nom}: {lu:.2f} pour {voulu:.2f} {'OK' if b else 'ECART'}")
q = [v.co/MM for v in mod.data.vertices]; verif('hauteur tête', max(p.z for p in q)-min(p.z for p in q), 14); verif('longueur sans anse', max(p.y for p in q)-F0, 68); verif('largeur aux griffes', max(p.x for p in q)*2, 14.5)
bm = bmesh.new(); bm.from_mesh(mod.data); n = sum(1 for e in bm.edges if len(e.link_faces) != 2); bm.free(); print('ARETES ouvertes', n); ok &= n == 0
arbre = lambda o, M=Matrix.Identity(4): BVHTree.FromPolygons([M @ v.co for v in o.data.vertices], [tuple(p.vertices) for p in o.data.polygons])
def plier(o, ang): c = Vector((0, 0, 7.6))*MM; n = o.copy(); n.data = o.data.copy(); n.data.transform(Matrix.Translation(c) @ Matrix.Rotation(ang, 4, 'Y') @ Matrix.Translation(-c)); return n
FI = Matrix(((0, 1, 0), (1, 0, 0), (0, 0, -1))).to_4x4(); PORT = Matrix.Translation(Vector((0, F0-YJ, ZC+HAUT))*MM) @ Matrix.Rotation(math.pi, 4, 'Y'); TS = arbre(mod); COR = []
for fic, col in (('01-Cordon-Legrand-051762/cordon.blend', 'Connecteur'), ('02-Cordon-croise-StarTech-45CROSS3RD/croise.blend', 'Connecteur_A')):
    with bpy.data.libraries.load(os.path.join(BL, fic)) as (a, b): b.collections = [col]
    co = [o for o in b.collections[0].objects if not o.name.startswith(('Lettres', 'Fils'))]; COR.append(co)
    for recul, ang in ((0, 0), (.3, 0), (1, 11), (2, 11), (3, 11), (5, 0), (8, 0), (12, 0)):
        M_ = PORT @ Matrix.Translation(Vector((0, YJ-XJ-recul, FB))*MM) @ FI
        for o in co:
            c_ = len(arbre(plier(o, -math.radians(ang)) if o.name.startswith('Ergot') else o, M_).overlap(TS))
            if c_ and not o.name.startswith('Contacts'): print('CROISEMENT', col, 'recul', recul, o.name, c_); ok = False
    erg = next(o for o in co if o.name.startswith('Ergot')); r_ = len(arbre(erg, PORT @ Matrix.Translation(Vector((0, YJ-XJ-.6, FB))*MM) @ FI).overlap(TS)); print('ERGOT retenu', col, r_); ok &= r_ > 0
# dans les cages du routeur, et à côté de cordons branchés en GE 0/0/0 et GE 0/0/1
with bpy.data.libraries.load(os.path.join(BL, '25-Routeur-Cisco-ISR4331', 'routeur.blend')) as (a, b): b.objects = ['Routeur']
R = arbre(b.objects[0]); # la carte entre dans le connecteur de la cage : contact voulu, caché
S_M = [v.co.copy() for v in mod.data.vertices]; S_F = [tuple(f.vertices) for f in mod.data.polygons if not (f.center.y/MM > 34.39 and abs(f.center.z/MM-4.25) < .6 and abs(f.center.x/MM) < 4.65)]
XS = (328+477)/2; XS = (XS-73)/9.583-438.15/2; tc = lambda t: 44.45-t; t0, t1 = (112-27)/9.583, (362-27)/9.583; CAGES = {}
for nom, zc, retourne in (('GE0_SFP', tc(t0+5), 0), ('GE2', tc(t1-5), 1)):
    M_ = Matrix.Translation(Vector((XS, -.05, zc))*MM) @ (Matrix.Rotation(math.pi, 4, 'Y') if retourne else Matrix.Identity(4)) @ Matrix.Translation(Vector((0, 0, -HC/2))*MM); CAGES[nom] = M_
    c_ = len(BVHTree.FromPolygons([M_ @ v for v in S_M], S_F).overlap(R)); print('CAGE', nom, 'contacts', c_, 'origine', [round(v/MM, 3) for v in M_.translation]); ok &= c_ == 0
A_, B_ = (arbre(mod, M_) for M_ in CAGES.values()); c_ = len(A_.overlap(B_)); print('MODULES voisins', c_); ok &= c_ == 0
import json; pr = json.load(open(os.path.join(BL, '25-Routeur-Cisco-ISR4331', 'export', 'ports.json')))
for i in (0, 1):
    p, av, ha = (Vector(v) for v in pr['ports'][i]); s = 1 if ha.z > 0 else -1; MP = Matrix.Translation(p) @ (Matrix.Rotation(math.pi, 4, 'Y') if s > 0 else Matrix.Identity(4)) @ FI
    for co in COR:
        for nom, M_ in CAGES.items():
            T_ = arbre(mod, M_); S_ = [arbre(o, M_ @ PORT @ Matrix.Translation(Vector((0, YJ-XJ, FB))*MM) @ FI) for o in co]; k = sum(len(arbre(o, MP).overlap(T_)) + sum(len(arbre(o, MP).overlap(x)) for x in S_) for o in co)
            if k: print('GENE', nom, 'port', i, k); ok = False
k = mod.modifiers.new('n', 'WEIGHTED_NORMAL'); k.keep_sharp = True; figer(mod); print('MAILLAGE', sum(len(p.vertices)-2 for p in mod.data.polygons))
json.dump(dict(port=[*(PORT @ (Vector((0, YJ-XJ, FB))*MM))], cages={n: [[*M_.translation], bool(i)] for i, (n, M_) in enumerate(CAGES.items())}), open(os.path.join(ICI, 'export', 'port.json'), 'w'))
for c in list(bpy.data.collections): bpy.data.collections.remove(c)
for o in list(bpy.data.objects):
    if o.name not in ('Module_GLC_T', 'Deco_etiquette'): bpy.data.objects.remove(o)
for o in bpy.data.objects:
    if o.name not in bpy.context.scene.collection.all_objects: bpy.context.scene.collection.objects.link(o)
bpy.ops.outliner.orphans_purge(do_recursive=True); bpy.ops.wm.save_as_mainfile(filepath=os.path.join(ICI, 'sfp.blend')); print('CONTROLE', 'OK' if ok else 'ECART')
