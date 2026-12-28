"""Testeur Fluke Networks MicroScanner2 MS2-100 et son adaptateur distant (fiche 10), lus sur les photos officielles et la figure 4 du manuel. Cotes en mm.
X vers la droite vu de face (0 = milieu), Y vers l'arrière (0 = face), Z vers le haut (0 = bas). Hors tout avec adaptateur : 76 x 163 x 36."""
import bpy, bmesh, math, os, json
from mathutils import Vector, Matrix
from mathutils.bvhtree import BVHTree
ICI = os.path.dirname(os.path.abspath(__file__)); BL = os.path.dirname(ICI)
src = open(os.path.join(BL, '02-Cordon-croise-StarTech-45CROSS3RD', 'croise.py'), encoding='utf8').read(); exec(src[src.index('ICI ='):src.index('# --- fiche transparente')])
s2 = open(os.path.join(BL, '03-Prise-Legrand-Mosaic-076546', 'prise.py'), encoding='utf8').read(); exec(s2[s2.index('def plaque'):s2.index('arc = lambda')])
for m_ in list(bpy.data.materials): bpy.data.materials.remove(m_)
JA = mat('Jaune', (250, 172, 26), .5); BU = mat('Bleu', (58, 78, 122), .5); BT = mat('Bleu_touche', (50, 68, 108), .55); VI = mat('Vitre', (20, 24, 38), .08); NI = mat('Nickel', (200, 196, 188), .25, 1); O_ = mat('Contacts_dores', (232, 190, 105), .22, 1); N = mat('Noir_plastique', (18, 18, 20), .5); VE = mat('Vert_touche', (52, 142, 104), .45); PT = mat('PTFE', (225, 232, 226), .4); PL = mat('Deco', (200, 200, 200), .5); LC = mat('Ecran', (205, 222, 226), .15)
# --- contours : arc du haut, coins arrondis, flancs lissés, arc du bas ---
def arrondir(p, r, n=6):
    out = []; q = len(p)
    for i in range(q):
        a, b, c = (Vector(p[j % q]) for j in (i-1, i, i+1)); u, v = (a-b).normalized(), (c-b).normalized(); th = u.angle(v); R = r.get(i, 0)
        if R == 0: out.append(tuple(b)); continue
        d = R/math.tan(th/2); o = b+(u+v).normalized()*R/math.sin(th/2); s, e = b+u*d-o, b+v*d-o; w = s.angle_signed(e); out += [tuple(o+Matrix.Rotation(-w*k/n, 2) @ s) for k in range(n+1)]
    return out
def spline(pts, n=5):                                                                     # Catmull-Rom sur les points donnés
    P_ = [Vector(p) for p in pts]; P_ = [2*P_[0]-P_[1]] + P_ + [2*P_[-1]-P_[-2]]; r = []
    for i in range(1, len(P_)-2):
        a, b, c, d = P_[i-1:i+3]; r += [tuple(.5*((2*b)+(c-a)*t+(2*a-5*b+4*c-d)*t*t+(3*b-a-3*c+d)*t**3)) for t in (k/n for k in range(n))]
    return r + [tuple(P_[-2])]
def arcz(x0, x1, z, fl, n=12): return [(x0+(x1-x0)*k/n, z+fl*(1-(2*k/n-1)**2)) for k in range(n+1)]   # arc bombé de fl, extrémités à z
def contour(dr, zh, fh, zb, fb, rh, rb):                                                  # dr : bord droit de haut en bas ; coins aux deux bouts
    d = spline(dr, 5); g = [(-x, z) for x, z in reversed(d)]; h = arcz(d[0][0], -d[0][0], zh, fh)[1:-1]; b = arcz(-d[-1][0], d[-1][0], zb, fb)[1:-1]
    p = d + [(x, z) for x, z in reversed(b)] + g + [(x, z) for x, z in reversed(h)]; k = len(d); q = len(p)
    r = {0: rh, k-1: rb, k+len(b): rb, k+len(b)+len(g)-1: rh}; return arrondir(p, r)
CJ = contour([(36.6, 133.8), (37.1, 125), (37.6, 112), (37.4, 98), (36.3, 80), (34.9, 62), (33.1, 42), (31.4, 25), (30.0, 9.4)], 133.8, 2.2, 9.4, -9.4, 3.2, 5)
CB = contour([(31.6, 125.2), (31.8, 110), (31.2, 90), (29.9, 65), (28.0, 42), (26.4, 26), (25.2, 14.6)], 125.2, 2.6, 14.6, -6.6, 4, 6)
CV = contour([(27.9, 122.4), (28.0, 110), (27.6, 90), (27.0, 61.6)], 122.4, 1.4, 61.6, -.7, 1.8, 1.2)
def couches(nom, c, cx, cz, hx, hz, l, m, ang=30): return loft(nom, [[(cx+(x-cx)*(1-ix/hx), y, cz+(z-cz)*(1-iz/hz)) for x, z in c] for y, ix, iz in l], m, ang)
PROF = [(0, 3, 3), (.25, 2.1, 2.1), (.9, 1.1, 1.1), (2, .4, .4), (3.6, 0, 0), (10, 0, 0), (15, .2, .1), (22, 1.4, .5), (29, 3.5, 1.3), (33, 6, 2.6), (35, 8.5, 4.4), (35.7, 10.2, 6), (36, 12, 7.8)]
corps = couches('corps', CJ, 0, 68, 37.6, 68, PROF, JA)
def dilate(c, d):
    q = len(c); s = sum(c[i][0]*c[(i+1) % q][1]-c[(i+1) % q][0]*c[i][1] for i in range(q)); r = []
    for i in range(q): t = Vector(c[(i+1) % q])-Vector(c[i-1]); t.normalize(); nn = Vector((t.y, -t.x))*(1 if s > 0 else -1); r.append(tuple(Vector(c[i])+nn*d))
    return r
bool_(corps, plaque('t', dilate(CB, .25), -2, 6, JA))
# --- dessus : tablette bleue, prise F et prise RJ45 ---
XF, YF, XR, YR, ZT = -15.7, 20, 14.5, 18.5, 137.2
def tablette(e, z0, z1, m): return loft('tab', [[(x, y, z) for x, y in arrondir([(-31.2+e, 4+e), (31.2-e, 4+e), (31.2-e, 17), (25.5-e, 31.4-e), (-25.5+e, 31.4-e), (-31.2+e, 17)], {0: 4, 1: 4, 2: 6, 3: 5, 4: 5, 5: 6}, 4)] for z in (z0, z1)], m)
HAUT = 15.55; FB = HAUT-.115; YJ = 1.0; XJ = -7.93; yf = lambda x: YJ+x-XJ; zf = lambda z: FB-z
s6 = open(os.path.join(BL, '06-Switch-Cisco-C9200L-24T-4G', 'switch.py'), encoding='utf8').read(); exec(s6[s6.index('def port():'):s6.index('modele = port()')].replace('YJ, 19, 4.5', 'YJ, 11, 4.5'))
def axes(x, y, z, bas): v = (Vector((-1, 0, 0)), Vector((0, 0, -1 if bas else 1)), Vector((0, -1 if bas else 1, 0))); R = Matrix(v).transposed().to_4x4(); return Matrix.Translation(Vector((x, y, z))*MM) @ R @ Matrix.Translation(Vector((0, -.95, -10.4))*MM)
MT = axes(XR, YR, ZT, True)
def logement(M, prof=12): o = pave('t', -7.05, 7.05, -1, prof, 4.4, HAUT+2.2, N); o.data.transform(M); return o
def blindage(M):                                                                          # cadre nickelé autour de l'ouverture
    q = pave('nickel', -7.6, 7.6, .55, .94, 3.9, HAUT+2.6, NI); zc = HAUT; bool_(q, plaque('t', [(u, zc-v) for u, v in ((-6.15, -.15), (6.15, -.15), (6.15, 6.95), (4.3, 6.95), (4.3, 8.4), (3.3, 8.4), (3.3, 10.55), (-3.3, 10.55), (-3.3, 8.4), (-4.3, 8.4), (-4.3, 6.95), (-6.15, 6.95))], -1, 3, NI)); q.data.transform(M); return q
tab = tablette(0, 128, ZT, BU); bool_(corps, tablette(-.05, 127.5, 140, JA)); bool_(tab, logement(MT)); p_ = port(); p_.data.transform(MT)
def fconn(x, y, z0, z1, s=1):                                                             # connecteur F : filetage 3/8-32 (Ø 9,4, pas 0,79), âme isolante, contact
    d = z1-z0; pr = [(0, 5.6), (1.6, 5.6), (1.6, 4.3)]; h = 2.0
    while h < d-.9: pr += [(h, 4.3), (h+.4, 4.68)]; h += .794
    pr += [(d-.4, 4.3), (d, 4.0), (d, 3.3), (d-.7, 3.2)]; n = 20; v = [(x+r*math.cos(2*math.pi*k/n), y+r*math.sin(2*math.pi*k/n), z0+s*q) for q, r in pr for k in range(n)]; q = len(pr)
    o = objet('F', v, [tuple(range(n)), tuple(range((q-1)*n, q*n))] + [(j*n+k, j*n+(k+1) % n, (j+1)*n+(k+1) % n, (j+1)*n+k) for j in range(q-1) for k in range(n)], NI, 25)
    i = cyl('iso', (x, y, z0+s*(d-.55)), 3.1, .5, 'z', PT, 16); c = cyl('trou', (x, y, z0+s*(d-.28)), .55, .06, 'z', N, 10); return joindre('F', [o, i, c])
f_ = fconn(XF, YF, ZT-.5, 144.2)
# --- face bleue, vitre, écran, touches ---
face = couches('face', CB, 0, 68, 31.8, 60, [(.35, .75, .75), (.42, .42, .42), (.62, .15, .15), (.95, 0, 0), (5.5, 0, 0)], BU); bool_(face, couches('t', CV, 0, 92, 28, 31, [(-1, -.3, -.3), (2.2, -.3, -.3)], BU)); vit = couches('vitre', CV, 0, 92, 28, 31, [(.75, .15, .15), (.85, 0, 0), (2.1, 0, 0)], VI)
XB = [-18.25, -6.05, 6.2, 18.4]; ZB = [53.7, 52.9, 52.9, 53.7]; TO = []
def touche(i, e=0):
    x, z = XB[i], ZB[i]; s = {0: -1, 3: 1}.get(i, 0); w = 4.75+e; h = 4.55+e; g = [(w, h), (w-.35*(s != 1)-.7*(s == 1), -h), (-w+.35*(s != -1)+.7*(s == -1), -h), (-w, h)]; a = math.radians(-2.5*s)
    return arrondir([(x+u*math.cos(a)-v*math.sin(a), z+u*math.sin(a)+v*math.cos(a)) for u, v in g], {0: 1.5, 1: 1.7, 2: 1.7, 3: 1.5}, 4)
for i, nom in enumerate(('Touche_PORT', 'Touche_Haut', 'Touche_Bas', 'Touche_MODE')):
    bool_(face, plaque('t', touche(i, .22), -1, 4.3, BU)); TO.append(plaque(nom, touche(i), -.55, 3.2, BT, .45, 3)); TO[-1].name = nom
rnd = lambda r, k=28: [(16.3+r*math.cos(2*math.pi*i/k), 23.5+r*math.sin(2*math.pi*i/k)) for i in range(k)]
bool_(face, plaque('t', rnd(4.1), -1, 4.3, BU)); TO.append(plaque('Touche_Marche', rnd(3.85), -.35, 3.2, VE, .4, 3)); TO[-1].name = 'Touche_Marche'
lisser(face, 30)
# --- flancs : cinq reliefs de prise par côté ; dos : trappe des piles (hypothèse, aucune vue de dos publiée) ---
FL = []; D = spline([(37.6, 112), (37.4, 98), (36.3, 80), (34.9, 62), (33.1, 42), (31.4, 25)], 40)
for zc in (112, 92, 72, 52, 32):
    x = min(D, key=lambda p: abs(p[1]-zc))[0]; i = min(range(1, len(D)-1), key=lambda k: abs(D[k][1]-zc)); t = Vector(D[i+1])-Vector(D[i-1]); a = math.atan2(t.x, -t.y)
    for s in (-1, 1):
        o = bloc('relief', -5.5, 5.5, 13, 1.6, 13, 1.6, .7, 0, JA, .35); o.data.transform(Matrix.Translation(Vector((s*(x-.42), 11.5, zc))*MM) @ Matrix.Rotation(-s*a, 4, 'Y') @ Matrix(((0, 0, 1), (0, 1, 0), (1, 0, 0))).to_4x4()); b_ = bmesh.new(); b_.from_mesh(o.data); bmesh.ops.recalc_face_normals(b_, faces=b_.faces); b_.to_mesh(o.data); b_.free(); FL.append(o)
rr = lambda w, z0, z1, r: arrondir([(-w, z0), (w, z0), (w, z1), (-w, z1)], {i: r for i in range(4)}, 4)
rai = plaque('t', rr(21, 24, 82, 4), 35.2, 38, JA); bool_(rai, plaque('t', rr(20.6, 24.4, 81.6, 3.6), 34, 39, JA)); bool_(corps, rai); bool_(corps, plaque('t', rr(6, 74, 78.5, 2), 35.3, 38, JA)); lisser(corps, 30)
def deco(nom, x0, x1, y, z0, z1, u0=0, u1=1, w0=0, w1=1, dos=False, m=PL):
    v = [(x0, y, z0), (x1, y, z0), (x1, y, z1), (x0, y, z1)]; o = objet(nom, v, [(0, 1, 2, 3)], m); uv = [(u0, w0), (u1, w0), (u1, w1), (u0, w1)]; q = o.data.uv_layers.new(name='palette')
    for l in o.data.loops: c = o.data.vertices[l.vertex_index].co/MM; i = min(range(4), key=lambda k: (Vector(v[k])-c).length); q.data[l.index].uv = uv[i]
    for p in o.data.polygons:
        if (p.normal.y > 0) != dos: p.flip()
    return o
UV = lambda x0, x1, z0, z1: dict(u0=(x0+32)/64, u1=(x1+32)/64, w0=z0/128, w1=z1/128)      # planche de sérigraphie : 64 x 128 mm, face entière
DV = [deco('d', x0, x1, .72, z0, z1, **UV(x0, x1, z0, z1)) for x0, x1, z0, z1 in ((-24.5, 25.5, 117.2, 122.4), (-20, -3, 61.9, 68.6))]
dv = joindre('Deco_face', DV); dt = [deco('Deco_'+t.name, x-4, x+4, y, z-3.4, z+3.4, **UV(x-4, x+4, z-3.4, z+3.4)) for t, x, y, z in zip(TO, XB+[16.3], [-.58]*4+[-.38], ZB+[23.5])]
ecr = deco('Ecran', -22.85, 23.45, .70, 69.4, 116.6, m=LC); dd = deco('Deco_dos', 18, -18, 36.03, 88, 118, dos=True)
testeur = joindre('Testeur', [corps, tab, p_, blindage(MT), f_, face, vit] + FL)
# --- adaptateur distant : jupe qui coiffe la tablette, trois trous, languette à l'avant ---
CA = contour([(33.8, 134.25), (32.5, 141), (30.9, 150), (28.8, 160.4)][::-1], 160.4, 2.6, 134.25, 1.9, 3, .6)
PA = [(1.2, 1.2, .5), (1.6, .5, .2), (2.6, 0, 0), (15, .2, 0), (22, 1.4, .3), (28, 3.6, .8), (32, 6.4, 1.7), (33.8, 9, 3), (34.5, 11, 4.4)]
ad = loft('adapt', [[(x*(1-ix/33.8), y, z-iz*max(0, (z-136.2)/27)) for x, z in CA] for y, ix, iz in PA], BU, 30)
bool_(ad, loft('t', [[(x, y, z) for x, y in arrondir([(-31.2+e, 4+e), (31.2-e, 4+e), (31.2-e, 17), (25.5-e, 31.4-e), (-25.5+e, 31.4-e), (-31.2+e, 17)], {0: 4, 1: 4, 2: 6, 3: 5, 4: 5, 5: 6}, 4)] for z, e in ((120, -.45), (138, -.45), (145.6, 1.7))], BU)); MA = axes(16, 18.5, 145.6, False); bool_(ad, logement(MA)); bool_(ad, cyl('t', (XF, YF, 148), 5.9, 12, 'z', BU, 24))
for s in (-1, 1): bool_(ad, pave('t', *sorted((s*7.9, s*8.35)), -1, 6, 130, 150.4, BU))
sc_ = loft('t', [[(-7.2, .4, 135.8), (7.2, .4, 135.8), (6.2, .4, 150.2), (-6.2, .4, 150.2)], [(-6.2, 2.0, 136.8), (6.2, 2.0, 136.8), (5.2, 1.3, 149.4), (-5.2, 1.3, 149.4)]], BU); bool_(ad, sc_); lisser(ad, 30)
pa = port(); pa.data.transform(MA); fa = fconn(0, 18.5, 145.8, 138.6, -1) if False else None
def fbas(x, y, z0, z1): o = fconn(x, y, 0, z0-z1); o.data.transform(Matrix.Translation(Vector((0, 0, z0))*MM) @ Matrix.Diagonal((1, 1, -1, 1))); o.data.flip_normals(); return o
fa = fbas(0, 18.5, 146.0, 139.2); adaptateur = joindre('Adaptateur', [ad, pa, blindage(MA), fa]); da = deco('Deco_adaptateur', -14, 14, 1.17, 151.4, 160.4)
# --- contrôles ---
ok = True
def boite(o): q = [v.co/MM for v in o.data.vertices]; return [(min(p[i] for p in q), max(p[i] for p in q)) for i in range(3)]
def verif(nom, lu, voulu, tol=.15):
    global ok; b = abs(lu-voulu) <= tol; ok &= b; print(f"COTE {nom}: {lu:.2f} pour {voulu:.2f} {'OK' if b else 'ECART'}")
B, A = boite(testeur), boite(adaptateur); verif('largeur', B[0][1]-B[0][0], 76); verif('hauteur avec adaptateur', A[2][1]-B[2][0], 163); verif('épaisseur', B[1][1], 36); print('adaptateur', [f'{b-a:.1f}' for a, b in A])
for o in [testeur, adaptateur] + TO:
    b = bmesh.new(); b.from_mesh(o.data); n = sum(1 for e in b.edges if len(e.link_faces) != 2); vol = b.calc_volume(signed=True)*1e6; [print('  arete', [round(q/MM, 2) for v in e.verts for q in v.co], len(e.link_faces)) for e in b.edges if len(e.link_faces) != 2]; b.free(); print('ARETES ouvertes', o.name, n, f'volume {vol:.1f} cm3'); ok &= n == 0 and vol > 0
def arbre(o, M=Matrix.Identity(4)): return BVHTree.FromPolygons([M @ v.co for v in o.data.vertices], [p.vertices for p in o.data.polygons])
def coupe_(nom, a, b, attendu=0):
    global ok; n = len(a.overlap(b)); ok &= n == attendu; print('CROISEMENT', nom, n, 'OK' if n == attendu else 'ECART')
T_ = arbre(testeur)
for d in (0, 1, 3, 6, 9, 14): coupe_(f'adaptateur retiré de {d} mm', T_, arbre(adaptateur, Matrix.Translation((0, 0, d*MM))))
for t in TO:
    for e in (0, .5): coupe_(f'{t.name} enfoncée {e}', T_, arbre(t, Matrix.Translation((0, e*MM, 0))))
def fiche(M):
    with bpy.data.libraries.load(os.path.join(BL, '08-Console-serie/serie.blend')) as (a, b): b.objects = ['Fiche']
    o = b.objects[0]; return arbre(o, M @ Matrix.Translation(Vector((0, YJ-XJ, FB))*MM) @ Matrix(((0, 1, 0, 0), (1, 0, 0, 0), (0, 0, -1, 0), (0, 0, 0, 1))))
coupe_('fiche RJ45 dans le testeur', T_, fiche(MT)); coupe_('fiche RJ45 dans l\'adaptateur', arbre(adaptateur), fiche(MA))
def po(M): return [[*(M @ (Vector((0, YJ-XJ, FB))*MM))], [*(M.to_3x3() @ Vector((0, 1, 0)))], [*(M.to_3x3() @ Vector((0, 0, -1)))]]
json.dump({'testeur': po(MT), 'adaptateur': po(MA)}, open(os.path.join(ICI, 'export', 'ports.json'), 'w'))
print('CONTROLE', 'OK' if ok else 'ECART'); bpy.ops.wm.save_as_mainfile(filepath=os.path.join(ICI, 'testeur.blend'))
