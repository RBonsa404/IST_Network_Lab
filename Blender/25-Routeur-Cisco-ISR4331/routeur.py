"""Routeur Cisco ISR 4331, d'après les figures 1-20 et 1-21 du guide d'installation OL-32185-02 (dessins vectoriels, mesurés). Cotes en mm.
Côté ports GE = avant du modèle : X vers la droite vu des ports (0 = milieu), Y vers le côté ventilation et alimentation, Z vers le haut (0 = dessous)."""
import bpy, bmesh, math, os, json
from mathutils import Vector, Matrix
from mathutils.bvhtree import BVHTree
ICI = os.path.dirname(os.path.abspath(__file__)); BL = os.path.dirname(ICI)
src = open(os.path.join(BL, '02-Cordon-croise-StarTech-45CROSS3RD', 'croise.py'), encoding='utf8').read(); exec(src[src.index('ICI ='):src.index('# --- fiche transparente')]); ICI = os.path.dirname(os.path.abspath(__file__))
s2 = open(os.path.join(BL, '03-Prise-Legrand-Mosaic-076546', 'prise.py'), encoding='utf8').read(); exec(s2[s2.index('def plaque'):s2.index('arc = lambda')])
s4 = open(os.path.join(BL, '04-Coffret-Legrand-Linkeo-646202', 'coffret.py'), encoding='utf8').read(); exec(s4[s4.index('def horiz'):s4.index('C = []')])
def px(s, x0, x1, *r, **k): return pave('t', *sorted((s*x0, s*x1)), *r, **k)
for m_ in list(bpy.data.materials): bpy.data.materials.remove(m_)
CA = mat('Capot_anthracite', (62, 63, 65), .55, .1); FA = mat('Facade_noire', (44, 45, 47), .55); PN = mat('Panneau_gris', (176, 180, 184), .42, .4); N = mat('Noir_plastique', (18, 18, 20), .5); NI = mat('Nickel', (200, 196, 188), .25, 1); O_ = mat('Contacts_dores', (232, 190, 105), .22, 1); GV = mat('Gris_fond', (36, 38, 41), .8); Z_ = mat('Acier_zingue', (190, 193, 196), .38, 1); VO = mat('Voyants', (90, 95, 92), .3); PL = mat('Deco', (230, 230, 230), .6)
L, H, P = 438.15, 44.45, 438.15; X = lambda a: a-L/2; XA = lambda a: L/2-a; T = lambda t: H-t
def rond(x0, x1, z0, z1, r, n=5): return [(cx+r*math.cos(math.radians(a0+90*i/n)), cz+r*math.sin(math.radians(a0+90*i/n))) for cx, cz, a0 in ((x1-r, z1-r, 0), (x0+r, z1-r, 90), (x0+r, z0+r, 180), (x1-r, z0+r, 270)) for i in range(n+1)]
# mesures lues sur les dessins : avant (ports GE) 9,583 px/mm ; arrière (ventilation) 5,68 px/mm
io = lambda x0, y0, x1, y1: ((x0-73)/9.583, (x1-73)/9.583, (y0-27)/9.583, (y1-27)/9.583); bz = lambda x0, y0, x1, y1: ((x0-37)/5.68, (x1-37)/5.68, (y0-54)/5.68, (y1-54)/5.68)
def tav(a0, a1, t0, t1, r=.4): return plaque('t', rond(X(a0), X(a1), T(t1), T(t0), r, 3), -5, 6, FA)
def tar(a0, a1, t0, t1, r=.4): return plaque('t', rond(XA(a1), XA(a0), T(t1), T(t0), r, 3), P-6, P+5, FA)
C = []
# ---------------------------------------------------------------- avant : plaque des ports, puis emplacements NIM 1, NIM 2 et SM-X fermés par leurs caches
xs = lambda a: a
f = pave('avant', -L/2, L/2, 0, 1.2, 0, H, PN)
RJ = io(130, 112, 302, 365); SF = io(328, 112, 477, 362); FENTES = [io(x, 403, x+44, 427) for x in (122, 181, 240, 299, 358, 417)]
NIM = [(45.6, 134.0), (134.6, 223.0)]; SMX = (223.8, 429.8)                                # 88,9 mm par NIM, 206 mm pour un SM-X : la somme retombe sur la largeur du châssis
coupe(f, [tav(*RJ), tav(*SF)] + [tav(*q, r=1.2) for q in FENTES] + [tav(a0-.1, a1+.1, 5.4, 39.4, .3) for a0, a1 in NIM+[SMX]]); C.append(f)
for (a0, a1), rang in zip(NIM+[SMX], (0, 0, 1)):
    q = pave('cache', X(a0), X(a1), -.6, .7, T(39.3), T(5.5), PN, .2); g = []; n = int((a1-a0-30)/8.2); d0 = (a0+a1)/2-(n-1)*4.1
    for k in range(n):
        for t in (9.6, 14.2): g.append(tav(d0+8.2*k-2.6, d0+8.2*k+2.6, t-.9, t+.9, .85))
    coupe(q, g); C.append(q); C.append(pave('fondcache', X(a0)+4, X(a1)-4, 3, 4, T(18), T(6.5), GV))
    for a in (a0+5.2, a1-5.2): C += [cyl('vis', (X(a), -4.4, T(26)), 3.6, 7.6, 'y', Z_, 24, 3.3), cyl('col', (X(a), -.9, T(26)), 4.3, .8, 'y', NI, 24), pave('fente', X(a)-2.6, X(a)+2.6, -8.35, -8.15, T(26)-.35, T(26)+.35, GV)]
C += [cyl('terre', (X(434), -.9, T(t)), 2.4, 1.8, 'y', Z_, 18, 2.1) for t in (16, 32)]          # borne de terre, à droite de l'emplacement SM-X
# logements RJ-45 : même pièce que sur le switch
s6 = open(os.path.join(BL, '06-Switch-Cisco-C9200L-24T-4G', 'switch.py'), encoding='utf8').read(); exec(s6[s6.index('HAUT = 15.55'):s6.index('modele = port()')]); modele = port()
def pose(a, t, haut): return Matrix.Translation(Vector((X(a), 0, T(t)))*MM) @ (Matrix.Rotation(math.pi, 4, 'Y') if haut else Matrix.Identity(4)) @ Matrix.Translation(Vector((0, 0, -HAUT))*MM)
def pose_ar(a, t, haut): return Matrix.Translation(Vector((XA(a), P, T(t)))*MM) @ Matrix.Rotation(math.pi, 4, 'Z') @ (Matrix.Rotation(math.pi, 4, 'Y') if haut else Matrix.Identity(4)) @ Matrix.Translation(Vector((0, 0, -HAUT))*MM)
AR, AB, AM = 14.98, 41.2, 61.8; PORTS = [(AR, 20.0, 1, 0), (AR, 24.25, 0, 0), (AM, 19.5, 1, 1), (AB, 20.4, 0, 1), (AB, 15.1, 1, 1)]   # GE 0/0/0, GE 0/0/1, MGMT, console, AUX
POSES = [(pose_ar if d else pose)(a, t, h) for a, t, h, d in PORTS]
for M_ in POSES: o = modele.copy(); o.data = modele.data.copy(); o.data.transform(M_); bpy.context.collection.objects.link(o); C.append(o)
GAB = [(-6.15, -.15), (6.15, -.15), (6.15, 6.95), (4.3, 6.95), (4.3, 8.4), (3.3, 8.4), (3.3, 10.55), (-3.3, 10.55), (-3.3, 8.4), (-4.3, 8.4), (-4.3, 6.95), (-6.15, 6.95)]
def cadre(cotes, dos, ports):
    a0, a1, t0, t1 = cotes; x = sorted((XA(a0), XA(a1))) if dos else (X(a0), X(a1)); y = (P-.99, P-.75) if dos else (.75, .99); q = pave('nickel', x[0]+.1, x[1]-.1, *y, T(t1)+.1, T(t0)-.1, NI)
    for a, t, haut, d in ports: s = 1 if haut else -1; bool_(q, plaque('t', [((XA(a) if d else X(a))+u, T(t)+s*v) for u, v in GAB], y[0]-3, y[1]+3, NI))
    C.append(q)
cadre(RJ, 0, PORTS[:2])
a0, a1, t0, t1 = SF
for u0, u1, haut in ((t0, t0+10.0, 1), (t1-10.0, t1, 0)):                                       # cages SFP l'une sur l'autre, bloc de voyants entre les deux
    C += [pave('sfp', X(p), X(q), .4, 48, T(v), T(u), NI) for p, q, u, v in ((a0+.1, a0+.4, u0, u1), (a1-.4, a1-.1, u0, u1), (a0+.1, a1-.1, u0, u0+.3), (a0+.1, a1-.1, u1-.3, u1))]
    C += [pave('sfpf', X(a0)+.4, X(a1)-.4, 47, 48, T(u1), T(u0), GV), pave('conn', X(a0)+3.2, X(a1)-3.2, 38, 47, T(u1-3.2), T(u0+3.2), N)]
C += [pave('blocv', X(a0)+.5, X(a1)-.5, .4, 20, T(t1-10.1), T(t0+10.1), N)]
# ---------------------------------------------------------------- arrière : ventilation, voyants, console, alimentation
f = pave('arriere', -L/2, L/2, P-1.2, P, 0, H, FA)
STACK = bz(219, 81, 322, 230); MG = bz(341, 106, 437, 167); US = bz(341, 183, 437, 228); MI = bz(118, 205, 163, 231); IE = bz(2187, 94, 2369, 267); IN = bz(2441, 119, 2496, 237)
def hexa(a, t, r=2.35): return plaque('t', [(XA(a)+r*math.cos(math.radians(60*k)), T(t)+r*math.sin(math.radians(60*k))) for k in range(6)], P-6, P+5, FA)
HX = [((520+24.6*c-37)/5.68, ((107 if c % 2 else 121)+28.4*r-54)/5.68) for c in range(32) for r in range(6)] + [((1695+24.55*c-37)/5.68, ((107 if c % 2 else 121)+28.4*r-54)/5.68) for c in range(18) for r in range(6)]
trous = [tar(*bz(x, y, x+34, y+13), r=.3) for x in (69, 876, 1528, 2465) for y in (68, 275)] + [tar(*bz(59, 135, 88, 163)), tar(*bz(1535, 207, 1565, 236)), tar(*bz(1609, 197, 1646, 245)), tar(*bz(2389, 156, 2427, 205)), cyl('t', (XA((1317-37)/5.68), P, T((221-54)/5.68)), 2.45, 12, 'y', FA, 20)] + [tar(*q) for q in (STACK, MG, US, MI, IE, IN)]
coupe(f, trous+[hexa(a, t) for a, t in HX]); C.append(f)
cadre(STACK, 1, PORTS[3:]); cadre(MG, 1, PORTS[2:3])
def par(nom, cotes, y0, y1, m, b=0, e=0): a0, a1, t0, t1 = cotes; return pave(nom, XA(a1)+e, XA(a0)-e, y0, y1, T(t1)+e, T(t0)-e, m, b)
def usb(cotes, la, ha, d):                                                                   # coque creuse et languette
    a = (cotes[0]+cotes[1])/2; t = (cotes[2]+cotes[3])/2; c = pave('coque', XA(a)-la/2, XA(a)+la/2, P-d, P-.6, T(t)-ha/2, T(t)+ha/2, NI); bool_(c, pave('t', XA(a)-la/2+.3, XA(a)+la/2-.3, P-d+1, P+3, T(t)-ha/2+.3, T(t)+ha/2-.3, NI)); return [c, pave('langue', XA(a)-la/2+1.1, XA(a)+la/2-1.1, P-d+.5, P-1.6, T(t)-.2+ha*.02, T(t)+ha*.2, N)]
C += usb(US, 13.2, 5.7, 14) + usb(MI, 7.6, 3.7, 7) + [par('contourusb', US, P-15, P-14.1, GV), par('contourmini', MI, P-8, P-7.1, GV)]
for u in (US,): C += [par('jeu', (u[0], u[1], u[2], u[2]+.9), P-1.1, P-.4, NI), par('jeu', (u[0], u[1], u[3]-.9, u[3]), P-1.1, P-.4, NI)]
C += [pave('volume', XA(230), XA(86), P-34, P-33, 3, H-3, GV), pave('volume2', XA(372), XA(286), P-60, P-59, 3, H-3, GV)]
for k in range(4): c_ = XA(103+36*k); C += [cyl('ventilo', (c_, P-20, H/2), 7.5, 12, 'y', N, 20)] + [objet('pale', [(c_+r*math.cos(g)*1, P-20+e, H/2+r*math.sin(g)) for e, dg in ((-4, 0), (4, .45), (4.6, .45), (-3.4, 0)) for r, g in ((7, 2*math.pi*q/7+dg), (17, 2*math.pi*q/7+dg+.1))], [(0, 1, 3, 2), (6, 7, 5, 4), (0, 2, 4, 6), (1, 7, 5, 3), (0, 6, 7, 1), (2, 3, 5, 4)], N) for q in range(7)]
C += [cyl('visf', (XA((x-37)/5.68), P+.5, T((174-54)/5.68)), 2.9, 1.2, 'y', Z_, 20, 2.5) for x in (487, 1316)]
# prise d'alimentation CEI 60320 C14, broches relevées sur la figure
ie = par('iec', IE, P-1.3, P+1.2, N, 1.2, .15); a_, t_ = (IE[0]+IE[1])/2, (bz(0, 117, 0, 214)[2]+bz(0, 117, 0, 214)[3])/2; cx = XA(a_); cz = T(t_); cav = [(-12.4, -6.2), (-12.4, 8.2), (12.4, 8.2), (12.4, -6.2)]
cav = [(-12.4, 8.0), (-12.4, -4.0), (-8.2, -8.2), (8.2, -8.2), (12.4, -4.0), (12.4, 8.0)] ; cav = [(u, -v) for u, v in cav][::-1]; bool_(ie, plaque('t', [(cx+u, cz+v) for u, v in cav], P-8, P+5, N))
pu = plaque('puits', [(cx+u*1.08, cz+v*1.08) for u, v in cav], P-19, P-1.29, N); bool_(pu, plaque('t', [(cx+u, cz+v) for u, v in cav], P-17.5, P+5, N)); C += [ie, pu] + [pave('broche', cx+u-1, cx+u+1, P-18, P-3, cz+v-2, cz+v+2, NI, .3) for u, v in ((-7, -2), (0, 2), (7, -2))]
C += [par('cadreint', IN, P-1.4, P+.8, N, .3, .1)]; bool_(C[-1], par('t', bz(2456, 134, 2482, 222), P-9, P+5, N)); INT = par('Interrupteur', bz(2456, 134, 2482, 222), P-4, P+1.6, N, .6, .15)
# ---------------------------------------------------------------- carrosserie
C += [pave('dessous', -L/2, L/2, 1.21, P-1.21, 0, 1, CA), pave('fondint', -L/2+1.1, L/2-1.1, 80, 82, 1.05, H-1.4, GV)] + [px(s, L/2-1, L/2, 1.21, P-1.21, 1.01, H-1.21, CA) for s in (-1, 1)]
dessus = pave('dessus', -L/2, L/2, 1.21, P-1.21, H-1.2, H, CA); bool_(dessus, pave('t', -L/2+22, L/2-22, P-46, P-43, H-.35, H+2, CA)); C.append(dessus)
C += [cyl('visc', (x, y, H+.12), 2.6, .3, 'z', Z_, 16) for x in (-205, -70, 70, 205) for y in (10,)] + [cyl('visl', (s*(L/2+.12), y, z), 2.6, .3, 'x', Z_, 14) for s in (-1, 1) for y in (120, 300, 420) for z in (12, 33)]
C += [cyl('pied', (s*190, y, -.0), 7, .02, 'z', N, 20) for s in (-1, 1) for y in (30, 405)]
corps = joindre('Routeur', C); bpy.data.objects.remove(modele)
# ---------------------------------------------------------------- équerres 19 pouces côté ports, plan d'appui à 5 mm derrière la face
E_ = []
for s in (-1, 1):
    e = plaque('oreille', rond(*sorted((s*(L/2+.12), s*241.3)), 1.2, 43.2, 1.5), 3, 5, CA)
    for z in (6.35, 38.1): bool_(e, plaque('t', rond(s*232.5-5, s*232.5+5, z-3.4, z+3.4, 3.35), 0, 9, CA))
    q = px(s, L/2+.12, L/2+1.9, 4.9, 90, 2, 42.4, CA); lisser(q); E_ += [e, q] + [cyl('v', (s*(L/2+2), y, z), 3, .7, 'x', Z_, 14) for y in (30, 74) for z in (10, 34)]
equerres = joindre('Equerres', E_); vis = joindre('Vis_fixation', [cyl('v', (s*232.5, 1.3, z), 5.3, 3.4, 'y', Z_, 24, 4) for s in (-1, 1) for z in (6.35, 38.1)] + [cyl('v', (s*232.5, 9, z), 2.95, 14, 'y', Z_, 14) for s in (-1, 1) for z in (6.35, 38.1)])
# ---------------------------------------------------------------- voyants, UV = case (64)
VX, VF, VU = [], [], []
def led(i, pts, y=-.06, dos=False):
    for p in pts: k = len(VX); VX.extend([((XA(a), P+.06 if y == -.06 else y, T(t)) if dos else (X(a), y, T(t))) for a, t in p]); VF.append(tuple(range(k, k+len(p)))); VU.append(i)
R4 = lambda a0, a1, t0, t1: [(a0, t0), (a1, t0), (a1, t1), (a0, t1)]; cercle = lambda a, t, r, n=12: [(a+r*math.cos(2*math.pi*i/n), t+r*math.sin(2*math.pi*i/n)) for i in range(n)]
for i, q in enumerate(((148, 118, 173, 133), (259, 118, 284, 133), (148, 343, 173, 360), (259, 343, 284, 360))): led(i, [R4(*io(*q))], .7)
for i, x in enumerate((363, 389, 416, 441)): a, _, t, _ = io(x, 237, 0, 0); s = -1 if i % 2 else 1; led(4+i, [[(a-1.05, t-1.1*s), (a+1.05, t-1.1*s), (a, t+1.1*s)]], .34)
for i, (x, y) in enumerate([(x, y) for y in (110, 152) for x in (1363, 1406, 1449, 1492, 1536)]): a, _, t, _ = bz(x, y, 0, 0); led(8+i, [cercle(a, t, 1.25)], dos=True)
led(18, [R4(*bz(352, 115, 364, 123))], P-.7, True); led(19, [R4(*bz(412, 115, 424, 123))], P-.7, True); led(20, [R4(*bz(176, 219, 200, 228))], dos=True); led(21, [R4(*bz(262, 240, 278, 249))], dos=True)
me = bpy.data.meshes.new('Voyants'); me.from_pydata([Vector(v)*MM for v in VX], [], VF); me.materials.append(VO); voy = bpy.data.objects.new('Voyants', me); bpy.context.collection.objects.link(voy); u = me.uv_layers.new(name='palette')
for p in me.polygons:
    if (p.normal.y > 0) != (VU[p.index] >= 8): p.flip()
for p in me.polygons:
    for l in p.loop_indices: u.data[l].uv = ((VU[p.index]+.5)/64, .5)
def deco(nom, v, uv):
    o = objet(nom, v, [(0, 1, 2, 3)], PL); q = o.data.uv_layers.new(name='palette'); d = {i: c for i, c in enumerate(uv)}
    for l in o.data.loops: q.data[l.index].uv = d[l.vertex_index]
    return o
UV = [(0, 0), (1, 0), (1, 1), (0, 1)]
de = [deco('Deco_avant', [(-L/2, -.03, 0), (X(45.4), -.03, 0), (X(45.4), -.03, H), (-L/2, -.03, H)], UV), deco('Deco_caches', [(X(45.6), -.64, T(39.3)), (X(429.8), -.64, T(39.3)), (X(429.8), -.64, T(5.5)), (X(45.6), -.64, T(5.5))], UV), deco('Deco_arriere', [(L/2, P+.03, 0), (-L/2, P+.03, 0), (-L/2, P+.03, H), (L/2, P+.03, H)], UV), deco('Deco_capot', [(-L/2, 2, H+.03), (L/2, 2, H+.03), (L/2, P-2, H+.03), (-L/2, P-2, H+.03)], UV)]
for o, ax, si in zip(de, (1, 1, 1, 2), (-1, -1, 1, 1)):
    for p in o.data.polygons:
        if p.normal[ax]*si < 0: p.flip()
# ---------------------------------------------------------------- contrôles
ok = True
def verif(nom, lu, voulu, tol=.05):
    global ok; b = abs(lu-voulu) <= tol; ok &= b; print(f"COTE {nom}: {lu:.2f} pour {voulu:.2f} {'OK' if b else 'ECART'}")
def boite(o): q = [v.co/MM for v in o.data.vertices]; return [(min(p[i] for p in q), max(p[i] for p in q)) for i in range(3)]
b1 = boite(corps); verif('largeur', b1[0][1]-b1[0][0], 438.15, .6); verif('hauteur', b1[2][1]-b1[2][0], 44.45, .35); verif('profondeur sans vis', P, 438.15); be = boite(equerres); verif('19 pouces', be[0][1]-be[0][0], 482.6)
bm = bmesh.new(); bm.from_mesh(corps.data); n = sum(1 for e in bm.edges if len(e.link_faces) != 2); bm.free(); print('ARETES ouvertes', n); ok = ok and n == 0
arbre = lambda o, M=Matrix.Identity(4): BVHTree.FromPolygons([M @ v.co for v in o.data.vertices], [tuple(p.vertices) for p in o.data.polygons]); TS = arbre(corps); print('EQUERRES/corps', len(arbre(equerres).overlap(TS)), 'INTERRUPTEUR/corps', len(arbre(INT).overlap(TS)))
def plier(o, ang): c = Vector((0, 0, 7.6))*MM; n = o.copy(); n.data = o.data.copy(); n.data.transform(Matrix.Translation(c) @ Matrix.Rotation(ang, 4, 'Y') @ Matrix.Translation(-c)); return n
FI = Matrix(((0, 1, 0), (1, 0, 0), (0, 0, -1))).to_4x4(); CO = []
for fic, col in (('01-Cordon-Legrand-051762/cordon.blend', 'Connecteur'), ('02-Cordon-croise-StarTech-45CROSS3RD/croise.blend', 'Connecteur_A')):
    with bpy.data.libraries.load(os.path.join(BL, fic)) as (a, b): b.collections = [col]
    CO.append([o for o in b.collections[0].objects if not o.name.startswith(('Lettres', 'Fils'))])
    for ip in range(5):
        for recul, ang in ((0, 0), (.3, 0), (1, 11), (2, 11), (3, 11), (5, 0), (8, 0), (12, 0)):
            M = POSES[ip] @ Matrix.Translation(Vector((0, YJ-XJ-recul, FB))*MM) @ FI
            for o in CO[-1]:
                c_ = len(arbre(plier(o, -math.radians(ang)) if o.name.startswith('Ergot') else o, M).overlap(TS))
                if c_ and not o.name.startswith('Contacts'): print('CROISEMENT', col, 'port', ip, 'recul', recul, o.name, c_); ok = False
        erg = next(o for o in CO[-1] if o.name.startswith('Ergot')); r_ = len(arbre(erg, POSES[ip] @ Matrix.Translation(Vector((0, YJ-XJ-.6, FB))*MM) @ FI).overlap(TS)); ok = ok and r_ > 0
        if not r_: print('ERGOT LIBRE port', ip)
    ent = [[arbre(o, M_ @ Matrix.Translation(Vector((0, YJ-XJ, FB))*MM) @ FI) for o in CO[-1]] for M_ in POSES]; n = sum(len(a.overlap(b)) for i in range(5) for j in range(i) for a in ent[i] for b in ent[j]); print('FICHES voisines', n); ok = ok and n == 0
for o in (corps, equerres, vis, INT): k = o.modifiers.new('n', 'WEIGHTED_NORMAL'); k.keep_sharp = True; figer(o); print('MAILLAGE', o.name, sum(len(p.vertices)-2 for p in o.data.polygons))
GA = ('Routeur', 'Interrupteur', 'Equerres', 'Vis_fixation', 'Voyants', 'Deco_avant', 'Deco_caches', 'Deco_arriere', 'Deco_capot')
for c in list(bpy.data.collections): bpy.data.collections.remove(c)
for o in list(bpy.data.objects):
    if o.name not in GA: bpy.data.objects.remove(o)
for o in GA:
    if o not in bpy.context.scene.collection.all_objects: bpy.context.scene.collection.objects.link(bpy.data.objects[o])
json.dump(dict(noms=['GigabitEthernet0/0/0', 'GigabitEthernet0/0/1', 'GigabitEthernet0', 'Console', 'AUX'], ports=[[list(M_ @ (Vector((0, YJ-XJ, FB))*MM)), [*(M_.to_3x3() @ Vector((0, 1, 0)))], [*(M_.to_3x3() @ Vector((0, 0, -1)))]] for M_ in POSES], secteur=[cx*MM, P*MM, cz*MM]), open(os.path.join(ICI, 'export', 'ports.json'), 'w'))
bpy.ops.outliner.orphans_purge(do_recursive=True); bpy.ops.wm.save_as_mainfile(filepath=os.path.join(ICI, 'routeur.blend')); print('CONTROLE', 'OK' if ok else 'ECART')
