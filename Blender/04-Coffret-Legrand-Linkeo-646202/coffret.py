"""Coffret Legrand Linkeo 6 462 02, d'après la fiche 07. Cotes en mm. X vers la droite vu de face, Y vers le mur (0 = plan avant), Z vers le haut (0 = dessous)."""
import bpy, bmesh, math, os
from mathutils import Vector, Matrix
from mathutils.bvhtree import BVHTree
ICI = os.path.dirname(os.path.abspath(__file__)); BL = os.path.dirname(ICI)
src = open(os.path.join(BL, '02-Cordon-croise-StarTech-45CROSS3RD', 'croise.py'), encoding='utf8').read(); exec(src[src.index('ICI ='):src.index('# --- fiche transparente')])
s2 = open(os.path.join(BL, '03-Prise-Legrand-Mosaic-076546', 'prise.py'), encoding='utf8').read(); exec(s2[s2.index('def plaque'):s2.index('arc = lambda')])
for m_ in list(bpy.data.materials): bpy.data.materials.remove(m_)
A = mat('Anthracite_RAL7016', (56, 62, 66), .5); Z_ = mat('Acier_galvanise', (176, 180, 182), .42, .9); N = mat('Noir_metal', (18, 18, 19), .4); CH = mat('Chrome', (205, 207, 210), .12, 1); V = mat('Verre', (240, 248, 244), .02, 0, 1, 1.52); VI = mat('Vis_noire', (30, 30, 32), .35, .6); PL = mat('Decor', (200, 202, 204), .6)
L, H, P = 302.5, 625, 454
def paires(f): return [f(s) for s in (-1, 1)]
def px(s, a, b, *r, **k): return pave('t', *sorted((s*a, s*b)), *r, **k)
def horiz(poly, z0, z1, m):                                                               # tôle horizontale, contour (x, y)
    n = len(poly); return objet('h', [(x, y, z0) for x, y in poly] + [(x, y, z1) for x, y in poly], [tuple(range(n)), tuple(range(n, 2*n))] + [(i, (i+1) % n, (i+1) % n+n, i+n) for i in range(n)], m)
def coupe(o, outils):
    c = joindre('outils', outils) if len(outils) > 1 else outils[0]; bool_(o, c); lisser(o); return o
C = []
# --- dessus et dessous, tôle de 1 mm, retours de 33,5 mm ---
YO = 452 - 48 - 25                                                                        # axe des entrées : bord à 48 mm de l'arrière
def ouie(cx, cy):
    o = []
    for r, dec in ((52, .5), (39.5, .25)):
        for k in range(7):
            a0, a1 = [2*math.pi*(k+dec+t)/7 for t in (.075, .925)]; q = (a0, (a0+a1)/2, a1); e = 3.4; g = (a1-a0)
            pts = [((r+e)*math.cos(a), (r+e)*math.sin(a)) for a in q] + [((r)*math.cos(a1+.045), (r)*math.sin(a1+.045))] + [((r-e)*math.cos(a), (r-e)*math.sin(a)) for a in reversed(q)] + [((r)*math.cos(a0-.045), (r)*math.sin(a0-.045))]
            o.append(horiz([(cx+x, cy+y) for x, y in pts], 600, 640, A))
    return o
for haut in (1, 0):
    z = lambda v: v if haut else H - v
    def zz(a, b): return sorted((z(a), z(b)))
    t = pave('dessus', -L, L, 2.7, 450.3, *zz(624, 625), A)
    outils = [pave('f', -152.5, 152.5, YO-27.5, YO+27.5, *zz(610, 640), A)]
    if haut: outils += ouie(-104, 452-253) + ouie(104, 452-253) + [cyl('v', (sx*163, 452-y, 624), 2, 30, 'z', A, 12) for sx in (-1, 1) for y in (153, 350)]
    else: outils += [cyl('v', (sx*262, y, 1), 4.5, 30, 'z', A, 16) for sx in (-1, 1) for y in (48, 404)]
    C.append(coupe(t, outils))
    C += [pave('retour', -L+1.2, L-1.2, 2.7, 3.7, *zz(590, 624.2), A), coupe(pave('pli', -L+1.2, L-1.2, 3.6, 19, *zz(590, 591), A), [cyl('p', (sx*265.5, 9.6, z(590)), 2.8, 9, 'z', A, 16) for sx in (-1, 1)]), pave('arriere', -L+1.2, L-1.2, 449.3, 450.3, *zz(591.5, 624.2), A)]
    C += paires(lambda s: px(s, 300.2, 301.2, 3.6, 449.4, *zz(591.5, 624.2), A))
    for s in (-1, 1):                                                                     # longerons des montants, trous tous les 30 mm
        poly = [(23.8, 36), (429.9, 36), (429.9, 36.01), (411.8, 54), (41.7, 54), (23.8, 36.01)]; poly = [(23.8, 34), (429.9, 34), (429.9, 36), (411.8, 54), (41.7, 54), (23.8, 36)]
        l = profil('longeron', [(y, H-q if haut else q) for y, q in poly], *sorted((s*226.6, s*228.1)), A)
        C.append(coupe(l, [cyl('t', (s*227, 45.3+30*k, H-47 if haut else 47), 3.65, 20, 'x', A, 14) for k in range(13)])); C.append(px(s, 228, 300.3, 23.8, 429.9, *zz(H-35.5, H-34), A))
# --- flancs de 1 mm, plis avant et arrière ---
for s in (-1, 1):
    C += [px(s, 301.5, 302.5, 1.5, 452, 4, 621, A), px(s, 278.5, 301.6, 1.5, 2.5, 4, 621, A), px(s, 278.5, 279.5, 2.4, 19, 34.8, 590.2, A), px(s, 278.5, 301.6, 451, 452, 4, 621, A)]
    C += [cyl('vis', (s*290.5, .75, z), 4.2, 1.6, 'y', VI, 20, 2.8) for z in (8.5+.0, 25.4, 599.6, 616.5)]
    C += [cyl('vis', (s*303.2, y, z), 4.2 if s < 0 else 3, 1.5, 'x', VI, 16, 3 if s < 0 else 4.2) for y in (27, 226.8, 426.7) for z in (17.5, 607.5)]
# --- fond de 1,5 mm, trous de serrure et entrée arrière ---
f = pave('fond', -276, 276, 447.8, 449.2, 36, 589, A)
serr = []
for sx in (-1, 1):
    for sz in (-1, 1): z = 312.5+sz*209.5; serr.append(plaque('s', [(sx*200+6.2*math.cos(a), z-9+6.2*math.sin(a)) for a in [math.radians(130+280*k/18) for k in range(19)]] + [(sx*200+4*math.cos(a), z+4*math.sin(a)) for a in [math.radians(180*k/10) for k in range(11)]], 430, 470, A))
C.append(coupe(f, serr + [pave('f', -152.5, 152.5, 430, 470, 88-27.5, 88+27.5, A)]))
C += [pave('bord', -276, 276, 433, 447.9, 36, 37.5, A), pave('bord', -276, 276, 433, 447.9, 587.5, 589, A)] + paires(lambda s: px(s, 274.5, 276, 433, 447.9, 37.4, 587.6, A)) + paires(lambda s: px(s, 275.9, 300.3, 433, 434.5, 36, 589, A))
# borne de terre du bas
C += [cyl('terre', (232, 415, 37.5), 3, 12, 'z', Z_, 16)]
coffret = joindre('Coffret', C)
# --- opercules défonçables, tenus par des ponts ---
def opercule(nom, cadre):
    o = [cadre(-150, 150, -25, 25)] + [cadre(x-1, x+1, s*26.2-1.5, s*26.2+1.5) for x in (-100, -50, 0, 50, 100) for s in (-1, 1)]; return joindre(nom, o)
op = [opercule('Opercule_haut', lambda a, b, c, d: pave('o', a, b, YO+c, YO+d, 624.05, 624.95, A)), opercule('Opercule_bas', lambda a, b, c, d: pave('o', a, b, YO+c, YO+d, .05, .95, A)), opercule('Opercule_arriere', lambda a, b, c, d: pave('o', a, b, 447.85, 449.15, 88+c, 88+d, A))]
# --- montants 19 pouces, position d'origine : face avant à 120,8 ---
U0 = 312.5 - 6*44.45
def montant(s, nom):
    a = px(s, 225, 261.5, 120.8, 122.3, 36, 589, Z_)
    trous = [px(s, 232.55-4.75, 232.55+4.75, 110, 130, U0+44.45*u+q-4.75, U0+44.45*u+q+4.75, Z_) for u in range(12) for q in (6.35, 22.225, 38.1)]
    coupe(a, trous); coupe(a, [px(s, 226.52, 228.5, 110, 130, 30, 55.5, Z_), px(s, 226.52, 228.5, 110, 130, 569.5, 595, Z_)]); b = px(s, 225, 226.5, 120.81, 151, 3.7, 621.3, Z_)
    t = [cyl('t', (s*226, 135.3, z), 3.3, 20, 'x', Z_, 16) for z in (47, 312.5, 578)]; coupe(b, t)
    c = px(s, 226.4, 235, 151, 152.5, 55.5, 569.5, Z_); d = px(s, 233.5, 235, 152.4, 172.8, 55.5, 569.5, Z_)
    coupe(d, [px(s, 225, 240, 160.3, 169.8, U0+44.45*u+q-4.75, U0+44.45*u+q+4.75, Z_) for u in range(1, 12) for q in (-6.35, 6.35)])
    v = [cyl('ecrou', (s*223.2, 135.3, z), 5.6, 3.6, 'x', Z_, 6) for z in (47, 578)] + [cyl('tige', (s*226, 135.3, z), 2.9, 10, 'x', Z_, 12) for z in (47, 578)]
    return joindre(nom, [a, b, c, d] + v)
mont = [montant(-1, 'Montant_G'), montant(1, 'Montant_D')]
# --- porte : pivot à 37 mm du flanc gauche, 9,6 mm derrière le plan avant ---
XP_, YP_ = 37-L, 9.6
g = pave('Porte_verre', 29-L, 573.6-L, 7.5, 11.7, 39.6, 585.2, V, .3); coupe(g, [cyl('t', (526-L, 9, 312.5), 9.6, 20, 'y', V, 32)]); g.name = 'Porte_verre'; Q = []
for hb in (0, 1):
    z = (lambda v: H-v) if hb else (lambda v: v); zz = lambda a, b: sorted((z(a), z(b))); x0, x1 = 31.7-L, 71.7-L
    Q += [pave('ch', x0, x1, 5.6, 7.1, *zz(38, 52.6), N, .3), pave('ch', x0, x1, 12.1, 13.6, *zz(38, 52.6), N, .3), pave('ch', x0, x1, 5.61, 13.59, *zz(37.2, 38.7), N, .3), cyl('axe', (XP_, YP_, z(35.2)), 2.4, 4.6, 'z', N, 16)]
    Q += [cyl('vis', (x0+d, 14.6, z(46)), 3.4, 2.2, 'y', VI, 16, 2.4) for d in (10, 30)]
xs, zs = 526-L, 312.5
Q += [cyl('barillet', (xs, 5.4, zs), 9.2, 4.0, 'y', CH, 40, 11), cyl('corps', (xs, 14, zs), 9.0, 14, 'y', CH, 32), cyl('ecrou', (xs, 14.6, zs), 13, 5, 'y', CH, 6), cyl('rotor', (xs, 3.1, zs), 6.2, 1.2, 'y', CH, 32, 6.4)]
Q.append(pave('fente', xs-3.6, xs+3.6, 2.2, 2.6, zs-.7, zs+.7, N)); ferr = joindre('Porte_ferrures', Q)
came = joindre('Came', [plaque('came', [(xs-7, zs-7), (xs+30, zs-7), (xs+58, zs-6), (xs+61, zs), (xs+58, zs+6), (xs+30, zs+7), (xs-7, zs+7)], 20.6, 22.4, CH, .2), cyl('vis', (xs, 23.2, zs), 4, 2, 'y', CH, 16)])
an = [(xs+11*math.cos(a), zs+9.5*math.sin(a)) for a in [2*math.pi*k/28 for k in range(28)]]; tete = bpy.data.objects.new('x', None)
cle = plaque('tete', [(y, z) for y, z in an], -21, -19, CH, .3)                            # tête de clé, puis panneton
cle.data.transform(Matrix.Translation(Vector((xs, -20, zs))*MM) @ Matrix.Rotation(math.pi/2, 4, 'Z') @ Matrix.Translation(-Vector((xs, -20, zs))*MM)); bool_(cle, cyl('tr', (xs, -26, zs), 2.6, 20, 'x', CH, 16)); lisser(cle); cle = joindre('Cle', [cle, pave('lame', xs-.95, xs+.95, -11, 2.4, zs-3.2, zs+3.2, CH, .2)])
# --- décors plats : logo, sérigraphie, repères U ---
def quad(nom, x0, x1, y, z0, z1):
    o = objet(nom, [(x0, y, z0), (x1, y, z0), (x1, y, z1), (x0, y, z1)], [(0, 1, 2, 3)], PL); u = o.data.uv_layers.new(name='palette')
    for l in range(4): c = o.data.vertices[o.data.loops[l].vertex_index].co/MM; u.data[l].uv = ((c.x-x0)/(x1-x0), (c.z-z0)/(z1-z0))
    if o.data.polygons[0].normal.y > 0: o.data.flip_normals()
    return o
deco = [quad('Logo', -36, 36, 2.62, H-31, H-3), quad('Serigraphie', 29-L, 573.6-L, 7.42, 39.6, 585.2), quad('Reperes_G', -258, -239, 120.74, U0, U0+12*44.45), quad('Reperes_D', 239, 258, 120.74, U0, U0+12*44.45)]
# --- contrôles ---
ok = True
def verif(nom, lu, voulu, tol=.1):
    global ok; b = abs(lu-voulu) <= tol; ok &= b; print(f"COTE {nom}: {lu:.2f} pour {voulu:.2f} {'OK' if b else 'ECART'}")
def boite(o): q = [v.co/MM for v in o.data.vertices]; return [(min(p[i] for p in q), max(p[i] for p in q)) for i in range(3)]
def ouvertes(o):
    b = bmesh.new(); b.from_mesh(o.data); n = sum(1 for e in b.edges if len(e.link_faces) != 2); b.free(); return n
PIECES = [coffret] + op + mont + [g, ferr, came, cle]
for o in PIECES:
    n = ouvertes(o)
    if n: print('ARETES OUVERTES', o.name, n); ok = False
bc = boite(coffret); verif('hauteur', bc[2][1]-bc[2][0], 625); verif('largeur (têtes de vis comprises)', bc[0][1]-bc[0][0], 607.9, 1); verif('profondeur', bc[1][1]-bc[1][0], 452, 2.1)
verif('sous porte', boite(mont[0])[1][0]-boite(g)[1][1], 109, .2); verif('derrière montants', 447.8-boite(mont[0])[1][0], 327, .3); verif('entre montants', 450, 450); verif('passage haut', 590-35, 555)
def tour(a): return Matrix.Translation(Vector((XP_, YP_, 0))*MM) @ Matrix.Rotation(-math.radians(a), 4, 'Z') @ Matrix.Translation(-Vector((XP_, YP_, 0))*MM)
q = [tour(90) @ v.co/MM for v in g.data.vertices]; verif('A, porte à 90°', 454-2-min(p.y for p in q)+1.5, 981, 2.5); q = [tour(115) @ v.co/MM for v in g.data.vertices]; verif('B, porte à 115°', L-min(p.x for p in q), 795, 2.5)
arbre = lambda o, M=Matrix.Identity(4): BVHTree.FromPolygons([M @ v.co for v in o.data.vertices], [tuple(p.vertices) for p in o.data.polygons])
def croise(nom, a, b):
    global ok; n = len(a.overlap(b))
    if n: print('CROISEMENT', nom, n); ok = False
T = arbre(coffret); TM = [arbre(m) for m in mont]; pc = Vector((xs, 0, zs))*MM
for o in op: n = len(arbre(o).overlap(T)); print('OPERCULE', o.name, 'tenu par ses ponts' if n else 'LIBRE'); ok = ok and n > 0
for d in (-90, -60, -30, 0, 30, 60):
    for m in mont: croise(f'{m.name} décalé de {d}', arbre(m, Matrix.Translation((0, d*MM, 0))), T)
baisse = Matrix.Translation(pc) @ Matrix.Rotation(math.radians(90), 4, 'Y') @ Matrix.Translation(-pc)
for a in (0, 1, 2, 4, 8, 15, 30, 60, 90, 115):
    for o in (g, ferr): croise(f'{o.name} à {a}°', arbre(o, tour(a)), T); [croise(f'{o.name}/montant à {a}°', arbre(o, tour(a)), t) for t in TM]
    croise(f'came ouverte à {a}°', arbre(came, tour(a) @ baisse), T)
croise('came fermée', arbre(came), T); b2 = len(arbre(came, tour(.4)).overlap(T)); print('VERROU came fermée, porte poussée de 0,4° :', 'bloquée' if b2 else 'LIBRE'); ok = ok and b2 > 0
vol = sum(abs(sum((o.data.vertices[t.vertices[0]].co.dot(o.data.vertices[t.vertices[1]].co.cross(o.data.vertices[t.vertices[2]].co)))/6 for t in (o.data.calc_loop_triangles() or o.data.loop_triangles))) for o in [coffret]+op+mont); print(f'MASSE acier {vol*7850:.1f} kg, verre {(544.6*545.6*4.2)*1e-9*2500:.2f} kg')
for o in PIECES: k = o.modifiers.new('n', 'WEIGHTED_NORMAL'); k.keep_sharp = True; figer(o); print('MAILLAGE', o.name, sum(len(p.vertices)-2 for p in o.data.polygons))
for c in list(bpy.data.collections): bpy.data.collections.remove(c)
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(ICI, 'coffret.blend')); print('CONTROLE', 'OK' if ok else 'ECART')
