"""Switch Cisco Catalyst 9200L-24T-4G, d'après la fiche 05, la figure 1 du guide et la photo redressée. Cotes en mm. X vers la droite vu de face (0 = milieu), Y vers l'arrière (0 = façade), Z vers le haut (0 = dessous)."""
import bpy, bmesh, math, os
from mathutils import Vector, Matrix
from mathutils.bvhtree import BVHTree
ICI = os.path.dirname(os.path.abspath(__file__)); BL = os.path.dirname(ICI)
src = open(os.path.join(BL, '02-Cordon-croise-StarTech-45CROSS3RD', 'croise.py'), encoding='utf8').read(); exec(src[src.index('ICI ='):src.index('# --- fiche transparente')])
s2 = open(os.path.join(BL, '03-Prise-Legrand-Mosaic-076546', 'prise.py'), encoding='utf8').read(); exec(s2[s2.index('def plaque'):s2.index('arc = lambda')])
s4 = open(os.path.join(BL, '04-Coffret-Legrand-Linkeo-646202', 'coffret.py'), encoding='utf8').read(); exec(s4[s4.index('def horiz'):s4.index('C = []')])
def px(s, x0, x1, *r, **k): return pave('t', *sorted((s*x0, s*x1)), *r, **k)
for m_ in list(bpy.data.materials): bpy.data.materials.remove(m_)
GF = mat('Gris_facade', (163, 172, 180), .5); GC = mat('Gris_capot', (184, 194, 202), .42, .35); N = mat('Noir_plastique', (18, 18, 20), .5); NI = mat('Nickel', (200, 196, 188), .25, 1); O_ = mat('Contacts_dores', (232, 190, 105), .22, 1); GV = mat('Gris_fond', (36, 38, 41), .7); Z_ = mat('Acier_zingue', (190, 193, 196), .35, .95); VO = mat('Voyants', (120, 128, 134), .4); PL = mat('Decor', (240, 240, 238), .6); GB = mat('Gris_bouton', (120, 130, 135), .45)
L, H, P = 445, 44, 288; X = lambda a: a-222.5; T = lambda t: H-t                          # a : depuis le bord gauche ; t : depuis le dessus
def rond(x0, x1, z0, z1, r, n=5): return [(cx+r*math.cos(math.radians(a0+90*i/n)), cz+r*math.sin(math.radians(a0+90*i/n))) for cx, cz, a0 in ((x1-r, z1-r, 0), (x0+r, z1-r, 90), (x0+r, z0+r, 180), (x1-r, z0+r, 270)) for i in range(n+1)]
def trou(a0, a1, t0, t1, r=.8, y0=-1, y1=9): return plaque('t', rond(X(a0), X(a1), T(t1), T(t0), r, 3), y0, y1, GF)
C = []
# --- façade ---
f = plaque('facade', rond(-L/2, L/2, 0, H, 3), 0, 3, GF)
FEN = [(186.2, 274, 9.2, 37.2), (276.4, 364.2, 9.2, 37.2)]; OUIES = [(111, 183.8, (126, 154.2)), (187, 273.9, (216, 244)), (276.5, 328, (306,)), (372, 437.5, (391, 419))]
for a in FEN: bool_(f, trou(*a, 1))
for a0, a1, cl in OUIES:
    b = [a0, *[q for c in cl for q in (c-.5, c+.5)], a1]
    for i in range(0, len(b), 2): bool_(f, trou(b[i], b[i+1], 1.6, 7.8, 1))
HX = [373.6+3.62*i for i in range(18)]
for a in HX: bool_(f, plaque('t', [(X(a)+1.55*math.cos(math.radians(60*k)), T(12.8)+1.75*math.sin(math.radians(60*k))) for k in range(6)], -1, 9, GF))
bool_(f, trou(376.4, 434, 25.8, 36.6, .4)); bool_(f, trou(59.9, 68, 2.2, 6.1, .6))
for a in (73.5, 93.5): bool_(f, trou(a, a+13.1, 1.9, 7.6, .4))
for a in (6, 23.9): bool_(f, trou(a-2, a+2, 1.5, 5.5, .6))
bool_(f, plaque('t', [(X(1.2), T(38.75)), (X(443.8), T(38.75)), (X(443.8), T(38.45)), (X(1.2), T(38.45))], -1, .25, GF)); lisser(f); C.append(f)
C += [pave('fondouies', X(110.5), X(438), 7.5, 8, T(8.6), T(.9), GV), pave('fondhex', X(371), X(438.5), 7.5, 8, T(16), T(9), GV)]
C += [pave('balise', X(4.2), X(7.8), .6, 3.5, T(5.3), T(1.7), GB, .4), pave('mode', X(22.1), X(25.7), -.5, 3.5, T(5.3), T(1.7), GB, .4)]
usb = []
for a in (73.5, 93.5): usb += [pave('coque', X(a)+.1, X(a)+13, 13, 14, T(7.5), T(2), GV), pave('langue', X(a)+1.2, X(a)+11.9, 1.4, 12, T(4.0), T(2.7), N)] + [pave('p', X(a)+u, X(a)+v, .5, 14, T(q), T(r), NI) for u, v, q, r in ((.1, 13, 2.25, 2.0), (.1, 13, 7.5, 7.25), (.1, .4, 7.5, 2), (12.7, 13, 7.5, 2))]
C += usb + [pave('mini', X(60.1), X(67.8), 7, 8, T(6), T(2.3), GV), pave('minil', X(61.5), X(66.4), 1.5, 7.2, T(3.9), T(3.1), N)] + [pave('p', X(u), X(v), .4, 7.5, T(q), T(r), NI) for u, v, q, r in ((60, 67.9, 2.5, 2.3), (60, 67.9, 6, 5.8), (60, 60.25, 6, 2.3), (67.65, 67.9, 6, 2.3))]
for k in range(4):                                                                        # cages SFP : 14,3 mm de pas, languette de retenue
    a = 376.6+14.3*k; C += [pave('sfp', X(a)+u, X(a)+v, .6, 45, T(q), T(r), NI) for u, v, q, r in ((.05, .3, 36.4, 26), (14, 14.25, 36.4, 26), (.05, 14.25, 26.25, 26), (.05, 14.25, 36.4, 36.15))] + [pave('sfpf', X(a)+.1, X(a)+14.2, 44, 45, T(36.4), T(26), GV), pave('sfpi', X(a)+.35, X(a)+13.95, 9, 9.3, T(35.9), T(26.4), GV), pave('sfpl', X(a)+4.9, X(a)+9.4, -.6, 6, T(36.1), T(35.7), NI)]
# --- ports : repère du logement, contacts du côté de HAUT ; rang du haut retourné, ergot vers le haut ---
HAUT = 15.55; FB = HAUT-.115; YJ = 1.0; XJ = -7.93; yf = lambda x: YJ+x-XJ; zf = lambda z: FB-z
def port():
    x = 0; J = []; c = pave('embase', -6.95, 6.95, YJ, 19, 4.5, HAUT+2.1, N); bool_(c, pave('cav', -11.91/2, 11.91/2, YJ-1, yf(.2), HAUT-6.83, HAUT, N)); bool_(c, pave('d1', -3.15, 3.15, YJ-1, yf(1.6), zf(8.3), HAUT-5, N)); bool_(c, pave('d3', -3.15, 3.15, YJ+1.4, yf(1.6), zf(10.4), HAUT-5, N)); bool_(c, pave('d2', -2.03, 2.03, YJ-1, YJ+1.5, zf(10.4), HAUT-6, N)); bool_(c, pave('gr', -4.35, 4.35, YJ+.35, yf(.2), HAUT-.5, HAUT+1.75, N)); lisser(c); J.append(c)
    for k in range(8):
        X_ = (k-3.5)*1.016; g_ = lambda q: (yf(q), zf(.33+(q+1.7)*math.tan(math.radians(15)))); (y0, z0), (y1, z1) = g_(-6.2), g_(-.9)
        o = cyl('fil', (0, 0, 0), .23, math.hypot(y1-y0, z1-z0), 'z', O_, 6); d = Vector((0, y1-y0, z1-z0)).normalized(); o.data.transform(Matrix.Translation(Vector((X_, (y0+y1)/2, (z0+z1)/2))*MM) @ d.to_track_quat('Z', 'Y').to_matrix().to_4x4()); J.append(o)
    return joindre('port', J)
modele = port(); AX = [195.1+14.04*i for i in range(6)] + [285.3+14.04*i for i in range(6)]; ZB, ZH = T(25.75), T(21.0)     # plans de contact des deux rangs
def pose(a, haut): return Matrix.Translation(Vector((X(a), 0, ZH if haut else ZB))*MM) @ (Matrix.Rotation(math.pi, 4, 'Y') if haut else Matrix.Identity(4)) @ Matrix.Translation(Vector((0, 0, -HAUT))*MM)
def pose_ar(ar, haut): return Matrix.Translation(Vector((222.5-ar, P, T(22.0 if haut else 25.9)))*MM) @ Matrix.Rotation(math.pi, 4, 'Z') @ (Matrix.Rotation(math.pi, 4, 'Y') if haut else Matrix.Identity(4)) @ Matrix.Translation(Vector((0, 0, -HAUT))*MM)
POSES = [pose(AX[i//2], i % 2 == 0) for i in range(24)] + [pose_ar(28.5, True), pose_ar(28.5, False)]       # port 1 en haut, port 2 dessous (figure 36) ; console puis MGMT
for M in POSES: o = modele.copy(); o.data = modele.data.copy(); o.data.transform(M); bpy.context.collection.objects.link(o); C.append(o)
for a0, a1, t0, t1 in FEN:                                                                # plaque nickelée percée au droit des ports
    q = pave('nickel', X(a0)+.1, X(a1)-.1, .75, .99, T(t1)+.1, T(t0)-.1, NI)
    for a in AX:
        if a0 < a < a1:
            for zc, s in ((ZH, 1), (ZB, -1)): bool_(q, plaque('t', [(X(a)+u, zc+s*v) for u, v in ((-6.15, -.15), (6.15, -.15), (6.15, 6.95), (4.3, 6.95), (4.3, 8.4), (3.3, 8.4), (3.3, 10.55), (-3.3, 10.55), (-3.3, 8.4), (-4.3, 8.4), (-4.3, 6.95), (-6.15, 6.95))], -1, 3, NI))
    C.append(q)
# --- carrosserie ---
for z0, z1 in ((0, 1), (H-1, H)): C.append(pave('tole', -L/2+.8, L/2-.8, 3.02, P, z0, z1, GC))
for s in (-1, 1): C.append(pave('flanc', *sorted((s*(L/2-1), s*(L/2-.02))), 3.02, P, .8, H-.8, GC))
ar = pave('arriere', -L/2+1, L/2-1, P-1.2, P, .8, H-.8, GC); XA = lambda a: 222.5-a
def tar(a0, a1, t0, t1): return pave('t', XA(a1), XA(a0), P-9, P+9, T(t1), T(t0), GC)
for b in ((21.4, 35.6, 9.6, 38.3), (219, 320.6, 1.9, 42.4), (332, 433.6, 1.9, 42.4), (73.2, 112.2, 2.6, 42.2), (142.4, 182.2, 2.6, 42.2)): bool_(ar, tar(*b))
lisser(ar); C.append(ar)
cr = pave('contour', XA(35.55), XA(21.45), P-.3, P-.01, T(38.2), T(9.7), NI)
for zc, s in ((T(22.0), 1), (T(25.9), -1)): bool_(cr, plaque('t', [(XA(28.5)+u, zc+s*v) for u, v in ((-6.15, -.15), (6.15, -.15), (6.15, 6.95), (3.3, 6.95), (3.3, 10.55), (-3.3, 10.55), (-3.3, 6.95), (-6.15, 6.95))], P-3, P+3, NI))
C.append(cr)
C += [pave('ventil', XA(b), XA(a), P-3, P-.6, T(42.1), T(2.7), GV) for a, b in ((73.3, 112.1), (142.5, 182.1))]
for a in (57.5, 127): C += [pave('pile', XA(a+13.2), XA(a-13.2), P-.1, P+1, T(42), T(23.6), GC, .3), cyl('cap', (XA(a), P+3, T(32.8)), 6.6, 5, 'y', N, 24, 5.6), cyl('vis', (XA(a), P+.7, T(17.2)), 3.4, 1.6, 'y', Z_, 20, 2.8)] + [cyl('vis', (XA(a+dx), P+1.4, T(t)), 2.3, 1, 'y', Z_, 16) for dx, t in ((-9.8, 27), (9.8, 39))]
# alimentation PWR-C5-125WAC dans l'emplacement de gauche vu de l'arrière, cache dans l'autre
C += [pave('alim', XA(320.2), XA(219.4), 100, P-.8, T(42), T(2.3), Z_)]
ie = pave('iec', XA(259), XA(229), P-1, P+1.6, T(32.6), T(10.4), N, .6); cav = [(XA(256.6), 29.8), (XA(246.1), 29.8), (XA(246.1), 26.2), (XA(241.9), 26.2), (XA(241.9), 29.8), (XA(231.4), 29.8), (XA(231.4), 17.6), (XA(236), 13.2), (XA(252), 13.2), (XA(256.6), 17.6)]; bool_(ie, plaque('t', [(x, T(t)) for x, t in cav], P-14, P+5, N))
ie2 = pave('iecf', XA(258), XA(230), P-19, P-.79, T(31.8), T(11.2), N); bool_(ie2, plaque('t', [(x, T(t)) for x, t in cav], P-17.4, P+5, N)); bool_(C[-1], pave('t', XA(258.2), XA(229.8), P-19.2, P+5, T(32), T(11), Z_)); C += [ie, ie2] + [pave('broche', XA(a)-1, XA(a)+1, P-18, P-3, T(t+2), T(t-2), NI, .3) for a, t in ((237, 23.5), (244, 19.5), (251, 23.5))]
C += [pave('levier', XA(224.6), XA(223.4), P-1, P+13, T(27), T(17), Z_, .3), pave('levier2', XA(225.2), XA(222.6), P+9, P+21, T(28.5), T(15.5), N, .8)]
po = horiz([(XA(318), P-1), (XA(318), P+30), (XA(308), P+41), (XA(230), P+41), (XA(221), P+30), (XA(221), P-1)], T(41.9), T(39.9), GC); bool_(po, cyl('t', (XA(262), P+21, T(41)), 10, 9, 'z', GC, 28)); lisser(po); C.append(po)
C += [pave('cache', XA(433.3), XA(332.3), P-2, P-.4, T(42.1), T(2.2), Z_, .2)] + [cyl('vis', (XA(a), P-.1, T(8)), 2, .8, 'y', Z_, 14) for a in (338, 427)]
C += [cyl('visc', (x, y, H-.05), 2.9, .5, 'z', Z_, 16) for x, y in ((-212, 24), (-160, 24), (212, 24), (150, 60), (-60, 278), (60, 278), (212, 200), (150, 270), (212, 278))]
corps = joindre('Switch', C); bpy.data.objects.remove(modele)
# --- équerres 19 pouces, posées sur les flancs ; plan d'appui à 5 mm derrière la façade (hypothèse) ---
E_ = []
for s in (-1, 1):
    e = plaque('oreille', rond(*sorted((s*222.62, s*241.3)), 1.2, 42.8, 1.5), 3, 5, GC)
    for z in (6.1, 37.95): bool_(e, plaque('t', rond(s*232.5-5, s*232.5+5, z-3.4, z+3.4, 3.35), 0, 9, GC))
    q = px(s, 222.6, 224.3, 4.9, 80, 2, 42, GC)
    for i in range(7):
        for j in range(4): bool_(q, cyl('t', (s*223, 20+7.2*i+(3.6 if j % 2 else 0), 12+6.6*j), 2.7, 9, 'x', GC, 6))
    lisser(q); E_ += [e, q] + [cyl('v', (s*224.4, 74, z), 3, .7, 'x', Z_, 14) for z in (10, 34)]
equerres = joindre('Equerres', E_)
vis = joindre('Vis_fixation', [cyl('v', (s*232.5, 1.3, z), 5.3, 3.4, 'y', Z_, 24, 4) for s in (-1, 1) for z in (6.1, 37.95)] + [cyl('v', (s*232.5, 9, z), 2.95, 14, 'y', Z_, 14) for s in (-1, 1) for z in (6.1, 37.95)])
# --- voyants : un seul objet, UV = case du voyant (64 cases) ---
VX, VF, VU = [], [], []
def led(i, pts, yq=-.06, dos=False):                                                      # polygones convexes (a, t) vus de face ; dos : vus de l'arrière
    for p in pts:
        k = len(VX); VX.extend([((XA(a), P+.06, T(t)) if dos else (X(a), yq, T(t))) for a, t in p]); VF.append(tuple(range(k, k+len(p)))); VU.append(i)
R_ = lambda a, t, w, h: [(a-w/2, t-h/2), (a+w/2, t-h/2), (a+w/2, t+h/2), (a-w/2, t+h/2)]
cercle = lambda a, t, r, n=10: [(a+r*math.cos(2*math.pi*i/n), t+r*math.sin(2*math.pi*i/n)) for i in range(n)]
anneau = lambda a, t, r, e, n=10, d0=0, d1=360: [[(a+q*math.cos(math.radians(g)), t+q*math.sin(math.radians(g))) for q, g in ((r, d0+(d1-d0)*i/n), (r, d0+(d1-d0)*(i+1)/n), (r-e, d0+(d1-d0)*(i+1)/n), (r-e, d0+(d1-d0)*i/n))] for i in range(n)]
def trait(a0, t0, a1, t1, e=.28): d = Vector((a1-a0, t1-t0)).normalized(); n = Vector((-d.y, d.x))*e/2; return [(a0+n.x, t0+n.y), (a1+n.x, t1+n.y), (a1-n.x, t1-n.y), (a0-n.x, t0-n.y)]
for i, a in enumerate(AX): led(2*i, [[(a-3.9, 41.9), (a-2.65, 40.5), (a-1.4, 41.9)]]); led(2*i+1, [[(a+1.4, 40.5), (a+3.9, 40.5), (a+2.65, 41.9)]])
for k in range(4): led(24+k, [R_(376.6+14.3*k+7.15, 41.2, 2.8, 1.3)])
led(28, anneau(32.4, 2.75, .75, .28, 7, 90, 330) + anneau(32.4, 3.95, .75, .28, 7, -90, 150)); led(29, [trait(38, 2.9, 41, 2.9), trait(40.1, 2.1, 41, 2.9), trait(38, 3.9, 41, 3.9), trait(38, 3.9, 38.9, 4.7)]); led(30, anneau(46.6, 3.7, 1.3, .3, 9, 160, 380) + [trait(46.6, 3.7, 47.2, 2.9)])
led(31, anneau(32.1, 7.4, .85, .4, 8) + anneau(33.6, 6.4, .5, .25, 7)); led(32, [trait(38.5, 7.1, 39.3, 7.9, .35), trait(39.3, 7.9, 41, 6.1, .35)]); led(33, [trait(45.3, t, 47.9, t, .4) for t in (6.2, 7.05, 7.9)]); led(34, [trait(51.6, 6.1, 54.3, 6.1), trait(51.6, 8, 54.3, 8), trait(51.6, 6.1, 51.6, 8), trait(54.3, 6.1, 54.3, 8), trait(52.1, 6.5, 52.7, 7.05), trait(52.7, 7.05, 52.1, 7.6), trait(52.9, 7.6, 53.8, 7.6)])
led(35, anneau(6, 7.35, .8, .3, 8)); led(36, [cercle(17, 41, .9)], dos=True); led(37, [cercle(25, 41, .8)], dos=True); led(38, [cercle(33, 41, .8)], dos=True); led(39, [cercle(271, 9.8, 1.7, 12)], dos=True); led(40, [cercle(294, 9.8, 1.7, 12)], dos=True)
me = bpy.data.meshes.new('Voyants'); me.from_pydata([Vector(v)*MM for v in VX], [], VF); me.materials.append(VO); voy = bpy.data.objects.new('Voyants', me); bpy.context.collection.objects.link(voy); u = me.uv_layers.new(name='palette')
for p in me.polygons:
    if (p.normal.y > 0) != (VU[p.index] in (36, 37, 38, 39, 40)): p.flip()
for p in me.polygons:
    for l in p.loop_indices: u.data[l].uv = ((VU[p.index]+.5)/64, .5)
def deco(nom, v, uv):
    o = objet(nom, v, [(0, 1, 2, 3)], PL); q = o.data.uv_layers.new(name='palette'); d = {i: c for i, c in enumerate(uv)}
    for l in o.data.loops: q.data[l.index].uv = d[l.vertex_index]
    return o
def deco_face(nom, a0, a1, t0, t1, y=-.03): return deco(nom, [(X(a0), y, T(t1)), (X(a1), y, T(t1)), (X(a1), y, T(t0)), (X(a0), y, T(t0))], [(a0/L, 1-t1/H), (a1/L, 1-t1/H), (a1/L, 1-t0/H), (a0/L, 1-t0/H)])
DE = [deco_face('d1', .8, 109, .8, 8.9), deco_face('d2', 180, 444, 39, 43), deco_face('d3', 328.2, 362.2, 1.8, 7.8)]; d = joindre('Deco_face', DE)
c = deco('Deco_capot', [(-L/2+1, 4, H+.03), (L/2-1, 4, H+.03), (L/2-1, P-1, H+.03), (-L/2+1, P-1, H+.03)], [(0, 0), (1, 0), (1, 1), (0, 1)])
r = deco('Deco_arriere', [(L/2-1, P+.03, 1), (-L/2+1, P+.03, 1), (-L/2+1, P+.03, H-1), (L/2-1, P+.03, H-1)], [(0, 0), (1, 0), (1, 1), (0, 1)])
for o, ax, si in ((d, 1, -1), (c, 2, 1), (r, 1, 1)):
    for p in o.data.polygons:
        if p.normal[ax]*si < 0: p.flip()
# --- contrôles ---
ok = True
def verif(nom, lu, voulu, tol=.05):
    global ok; b = abs(lu-voulu) <= tol; ok &= b; print(f"COTE {nom}: {lu:.2f} pour {voulu:.2f} {'OK' if b else 'ECART'}")
def boite(o): q = [v.co/MM for v in o.data.vertices]; return [(min(p[i] for p in q), max(p[i] for p in q)) for i in range(3)]
b1 = boite(corps); verif('largeur', b1[0][1]-b1[0][0], 445); verif('hauteur', b1[2][1]-b1[2][0], 44, .25); verif('profondeur poignée comprise', b1[1][1], 329); be = boite(equerres); verif('19 pouces', be[0][1]-be[0][0], 482.6)
bm = bmesh.new(); bm.from_mesh(corps.data); n = sum(1 for e in bm.edges if len(e.link_faces) != 2); bm.free(); print('ARETES ouvertes', n); ok = ok and n == 0
arbre = lambda o, M=Matrix.Identity(4): BVHTree.FromPolygons([M @ v.co for v in o.data.vertices], [tuple(p.vertices) for p in o.data.polygons])
TS = arbre(corps); print('EQUERRES/corps', len(arbre(equerres).overlap(TS))); ok = ok and not arbre(equerres).overlap(TS)
def plier(o, ang): c = Vector((0, 0, 7.6))*MM; n = o.copy(); n.data = o.data.copy(); n.data.transform(Matrix.Translation(c) @ Matrix.Rotation(ang, 4, 'Y') @ Matrix.Translation(-c)); return n
FI = Matrix(((0, 1, 0), (1, 0, 0), (0, 0, -1))).to_4x4(); CO = []
for fic, col in (('01-Cordon-Legrand-051762/cordon.blend', 'Connecteur'), ('02-Cordon-croise-StarTech-45CROSS3RD/croise.blend', 'Connecteur_A')):
    with bpy.data.libraries.load(os.path.join(BL, fic)) as (a, b): b.collections = [col]
    CO.append([o for o in b.collections[0].objects if not o.name.startswith(('Lettres', 'Fils'))])
    for ip in (0, 1, 22, 23, 24, 25):
        for recul, ang in ((0, 0), (.3, 0), (1, 11), (2, 11), (3, 11), (5, 0), (8, 0), (12, 0)):
            M = POSES[ip] @ Matrix.Translation(Vector((0, YJ-XJ-recul, FB))*MM) @ FI
            for o in CO[-1]:
                c_ = len(arbre(plier(o, -math.radians(ang)) if o.name.startswith('Ergot') else o, M).overlap(TS))
                if c_ and not o.name.startswith('Contacts'): print('CROISEMENT', col, 'port', ip+1, 'recul', recul, o.name, c_); ok = False
        erg = next(o for o in CO[-1] if o.name.startswith('Ergot')); r_ = len(arbre(erg, POSES[ip] @ Matrix.Translation(Vector((0, YJ-XJ-.6, FB))*MM) @ FI).overlap(TS)); ok = ok and r_ > 0
        if not r_: print('ERGOT LIBRE port', ip+1)
ent = [[arbre(o, POSES[i] @ Matrix.Translation(Vector((0, YJ-XJ, FB))*MM) @ FI) for o in CO[0]] for i in range(4)]; n = sum(len(a.overlap(b)) for i in range(4) for j in range(i) for a in ent[i] for b in ent[j]); print('FICHES voisines, 4 ports pleins', n); ok = ok and n == 0
with bpy.data.libraries.load(os.path.join(BL, '04-Coffret-Legrand-Linkeo-646202/coffret.blend')) as (a, b): b.objects = ['Montant_G', 'Montant_D', 'Coffret', 'Porte_verre', 'Porte_ferrures']
for av in (0, 30):
    M = Matrix.Translation(Vector((0, 120.8-av-5.03, 312.5-6*44.45+44.45*8+.2))*MM)
    for o in b.objects:
        for q in (corps, equerres):
            MO = Matrix.Translation(Vector((0, -av, 0))*MM) if o.name.startswith('Montant') else Matrix.Identity(4); c_ = len(arbre(q, M).overlap(arbre(o, MO)))
            if c_: print('CROISEMENT coffret, montants avancés de', av, o.name, q.name, c_); ok = False
print('PLACE derrière la poignée : montants standard', round(447.8-(120.8-5+329), 1), 'mm ; avancés de 30 mm', round(447.8-(90.8-5+329), 1), 'mm')
for o in (corps, equerres, vis): k = o.modifiers.new('n', 'WEIGHTED_NORMAL'); k.keep_sharp = True; figer(o); print('MAILLAGE', o.name, sum(len(p.vertices)-2 for p in o.data.polygons))
GA = ('Switch', 'Equerres', 'Vis_fixation', 'Voyants', 'Deco_face', 'Deco_capot', 'Deco_arriere')
for c in list(bpy.data.collections): bpy.data.collections.remove(c)
for o in list(bpy.data.objects):
    if o.name not in GA: bpy.data.objects.remove(o)
for o in GA:
    if bpy.data.objects[o].name not in bpy.context.scene.collection.all_objects: bpy.context.scene.collection.objects.link(bpy.data.objects[o])
import json; json.dump([[list(M @ (Vector((0, YJ-XJ, FB))*MM)), [*(M.to_3x3() @ Vector((0, 1, 0)))], [*(M.to_3x3() @ Vector((0, 0, -1)))]] for M in POSES], open(os.path.join(ICI, 'export', 'ports.json'), 'w'))
bpy.ops.outliner.orphans_purge(do_recursive=True); bpy.ops.wm.save_as_mainfile(filepath=os.path.join(ICI, 'switch.blend')); print('CONTROLE', 'OK' if ok else 'ECART')
