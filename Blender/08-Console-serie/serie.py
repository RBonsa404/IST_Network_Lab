"""Chaîne de console : câble CAB-CONSOLE-RJ45 (fiche 09, forme lue sur l'équivalent DB9CONCABL6) et adaptateur StarTech ICUSB232V2 (fiche 14). Cotes en mm.
Repère de chaque connecteur : avant = +X, largeur = Y, haut = +Z. Origine : nez de la fiche RJ45 et de la fiche USB, face de la bride pour les DE-9."""
import bpy, bmesh, math, os
from mathutils import Vector, Matrix
from mathutils.bvhtree import BVHTree
ICI = os.path.dirname(os.path.abspath(__file__)); BL = os.path.dirname(ICI)
src = open(os.path.join(BL, '02-Cordon-croise-StarTech-45CROSS3RD', 'croise.py'), encoding='utf8').read(); exec(src[src.index('ICI ='):src.index('# --- fiche transparente')])
FILS = [(n, c, None) for n, c in (('Noir', (32, 30, 32)), ('Marron', (112, 66, 38)), ('Rouge', (206, 40, 34)), ('Orange', (238, 118, 30)), ('Jaune', (238, 206, 40)), ('Vert', (40, 150, 74)), ('Bleu', (30, 84, 180)), ('Violet', (112, 62, 150)))]   # ordre lu sur la photo
exec(src[src.index('# --- fiche transparente'):src.index("fils = faisceau('T568A'")]); fils = faisceau('Plat', range(8))
s2 = open(os.path.join(BL, '03-Prise-Legrand-Mosaic-076546', 'prise.py'), encoding='utf8').read(); exec(s2[s2.index('def plaque'):s2.index('arc = lambda')])
BC = mat('Bleu_clair', (152, 190, 226), .42); BI = mat('Bleu_isolant', (18, 104, 184), .45); NI = mat('Nickel', (200, 194, 180), .26, 1); BF = mat('Bleu_translucide', (12, 74, 124), .22); TQ = mat('Turquoise', (0, 140, 152), .2); BL_ = mat('Blanc', (240, 240, 238), .5); GI = mat('Gris_isolant', (172, 172, 166), .5); OR = M['or_']
LC, EC = 8.2, 2.4                                                                         # câble plat, lu sur la photo (largeur / fiche de 11,68)
insert = bloc('insert', -LONG+.02, -10.2, LC-.1, EC-.1, LC-.1, EC-.1, .9, AXE, BC, .1)
# --- outils ---
def arrondi(poly, r, n=4):                                                                # polygone convexe (y, z) aux coins arrondis
    out = []; N_ = len(poly)
    for i in range(N_):
        p0, p, p1 = (Vector(poly[j % N_]) for j in (i-1, i, i+1)); a = (p0-p).normalized(); b = (p1-p).normalized(); th = a.angle(b); d = r/math.tan(th/2); c = p+(a+b).normalized()*r/math.sin(th/2); s_, e_ = p+a*d-c, p+b*d-c; w = s_.angle_signed(e_)
        out += [tuple(c+Matrix.Rotation(-w*k/n, 2) @ s_) for k in range(n+1)]
    return out
def dsub(W, H_, r): h = H_/2; q = W/2; k = H_*math.tan(math.radians(10)); return arrondi([(-q, -h), (q, -h), (q-k, h), (-q+k, h)], r)      # DE-9 : grand côté en bas, flancs à 10°
def prisme(nom, sec, x0, x1, m, b=0, ang=35):
    n = len(sec); o = objet(nom, [(x0, y, z) for y, z in sec] + [(x1, y, z) for y, z in sec], [tuple(range(n)), tuple(range(n, 2*n))] + [(i, (i+1) % n, (i+1) % n+n, i+n) for i in range(n)], m, ang)
    if b: k = o.modifiers.new('b', 'BEVEL'); k.width = b*MM; k.segments = 2; k.limit_method = 'ANGLE'; k.angle_limit = math.radians(50); figer(o); lisser(o)
    return o
def tour(nom, prof, y, m, n=20):                                                          # solide de révolution autour de X : (x, rayon)
    v = [(x, y+r*math.cos(2*math.pi*k/n), r*math.sin(2*math.pi*k/n)) for x, r in prof for k in range(n)]; q = len(prof)
    return objet(nom, v, [tuple(range(n)), tuple(range((q-1)*n, q*n))] + [(j*n+k, j*n+(k+1) % n, (j+1)*n+(k+1) % n, (j+1)*n+k) for j in range(q-1) for k in range(n)], m)
ENT = 12.495; TROUS = [((i-1.5)*2.77, 1.42) for i in range(4)] + [((i-2)*2.77, -1.42) for i in range(5)]     # entraxe des vis 24,99 ; pas 2,77 ; rangs à 2,84
def bride(m=NI):
    b = prisme('bride', arrondi([(-15.4, -6.25), (15.4, -6.25), (15.4, 6.25), (-15.4, 6.25)], 1.2), -.5, 0, m)
    return b
# --- DE-9 femelle, câble console ---
rim = bloc('rim', -6.2, .35, 34, 15.8, 34, 15.8, 1.6, 0, BC, .5); bool_(rim, prisme('t', arrondi([(-15.45, -6.3), (15.45, -6.3), (15.45, 6.3), (-15.45, 6.3)], 1.2), -.52, 2, BC)); lisser(rim)
F = [rim, bride(), bloc('capot', -34, -5.8, 18.6, 13.2, 18.6, 13.6, 2.2, 0, BC, .8)]
co = prisme('coque', dsub(16.33, 7.9, 2.2), -.2, 6.1, NI); bool_(co, prisme('t', dsub(15.6, 7.17, 1.85), .2, 9, NI)); lisser(co); iso = prisme('isolant', dsub(15.56, 7.13, 1.83), .15, 5.9, BI)
al = [tour('t', [(.55, .62), (5.43, .62), (5.95, 1.0), (7, 1.0)], 0, BI, 14) for _ in TROUS]
for o, (y, z) in zip(al, TROUS): o.data.transform(Matrix.Translation(Vector((0, y, z))*MM))
bool_(iso, joindre('t', al))
lisser(iso); F += [co, iso]
for s in (-1, 1):
    F.append(bloc('fut', -18.5, -5.9, 8.4, 9.6, 8.6, 10, 3.6, 0, BC, .4)); F[-1].data.transform(Matrix.Translation(Vector((0, s*12.6, 0))*MM))
    n = 26; sec = [(s*ENT+r*math.cos(math.pi*k/n), r*math.sin(math.pi*k/n)) for k in range(2*n) for r in ((4.15 if k % 2 else 3.75),)]
    b_ = prisme('bouton', sec, -33, -18.7, BC, 0, 20); bool_(b_, bloc('t', -34, -31.8, 12, 1.1, 12, 1.1, .1, 0, BC, .02)); [setattr(q, 'co', q.co) for q in b_.data.vertices]; F.append(b_)
    pas = .635; f_ = [(-.6, 1.05), (-.3, 1.05)]; x = -.2
    while x < 4.2: f_ += [(x, 1.08), (x+pas/2, 1.40)]; x += pas
    F.append(tour('vis', f_ + [(4.6, 1.05), (4.9, .5)], s*ENT, NI, 14))
F += [bloc('ame', -45.5, -33.6, 9.4, 4.4, 9.8, 6.4, 1.8, 0, BC, .2)] + [bloc('anneau', x-1.0, x+1.0, w, h, w, h, h/2-.1, 0, BC, .55) for x, w, h in ((-36.1, 12.2, 9.4), (-39.4, 11.6, 8.6), (-42.7, 11, 7.8))]
F += [bloc('cadre', -17.5, -9.5, 9.5, .3, 9.5, .3, .1, 6.82, BC, .1)] + [bloc('trait', x-.35, x+.35, w, .3, w, .3, .1, 6.72, BC, .1) for x, w in ((-21, 7.5), (-24, 9), (-27, 5.5))]
cad = F[-4]; bool_(cad, bloc('t', -17.1, -9.9, 8.7, 2, 8.7, 2, .1, 6.82, BC, .02)); lisser(cad)
db9f = joindre('DB9_femelle', F)
# --- DE-9 mâle, adaptateur ---
rim = bloc('rim', -5, .35, 35, 20, 35, 20, 2.4, 0, BF, .8); bool_(rim, prisme('t', arrondi([(-15.45, -6.3), (15.45, -6.3), (15.45, 6.3), (-15.45, 6.3)], 1.2), -.52, 2, BF)); lisser(rim)
G = [rim, bride()]
co = prisme('coque', dsub(17.72, 9.16, 2.9), -.2, 5.9, NI); bool_(co, prisme('t', dsub(16.92, 8.36, 2.5), -3, 9, NI))
for y in (-4.2, 0, 4.2): bool_(co, bloc('t', 2.6, 4.0, 2.2, 3, 2.2, 3, .3, 4.6, NI, .02))
lisser(co); G += [co, prisme('fond', dsub(16.88, 8.32, 2.5), -.45, .05, GI)] + [tour('broche', [(.0, .5), (4.9, .5), (5.3, .32), (5.45, .1)], 0, NI, 10) for _ in TROUS]
for o, (y, z) in zip(G[-9:], TROUS): o.data.transform(Matrix.Translation(Vector((0, y, z))*MM))
for s in (-1, 1):
    h_ = prisme('entretoise', [(s*ENT+2.77*math.cos(math.radians(60*k)), 2.77*math.sin(math.radians(60*k))) for k in range(6)], 0, 6.1, NI, .12); bool_(h_, cyl('t', (6, s*ENT, 0), 1.45, 10.5, 'x', NI, 16)); bool_(h_, cyl('t', (5.9, s*ENT, 0), 1.45, .8, 'x', NI, 16, 2.0)); lisser(h_); G.append(h_)
G += [loft('corps', [section(x, w, h, r, 0, 8) for x, w, h, r in ((-4.6, 27, 14, 5), (-8, 26.6, 14.4, 6), (-20, 26, 15, 6.8), (-30, 24.5, 14.6, 6.9), (-36, 21.5, 13.6, 6.5), (-41, 17.5, 12.2, 5.9), (-46, 14, 11, 5.4), (-50, 12.2, 10.2, 5), (-51.5, 11, 9.4, 4.6))], BF)]
for s in (-1, 1):
    for x in (-8.5, -12, -15.5): q = bloc('nerv', x-1, x+1, 5.4, 11.5, 5.4, 11.5, 2.4, 0, BF, .7); q.data.transform(Matrix.Translation(Vector((0, s*12.4, 0))*MM)); G.append(q)
G += [bloc('fleche', -17, -11, 3.4, 1.7, 1.2, 1.7, .5, 7.5, BF, .5)] + [bloc('collet', x-1.55, x+1.55, d, d, d-.35, d-.35, d/2-.1, 0, TQ, .35) for x, d in ((-52.7, 9.6), (-56, 9.0), (-59.3, 8.4))] + [bloc('ame', -61.4, -50, 7.2, 7.2, 7.6, 7.6, 3.5, 0, TQ, .1)]
db9m = joindre('DB9_male', G)
# --- USB-A mâle : coque 12 x 4,5, 18,75 mm hors du surmoulage ---
co = bloc('usb', -20, 0, 12, 4.5, 12, 4.5, .55, 0, NI, .02); bool_(co, bloc('t', -18.5, 1, 11.4, 3.9, 11.4, 3.9, .3, 0, NI, .02))
tr = [bloc('t', -8, -5.5, 2.1, 6, 2.1, 6, .1, 0, NI, .02) for _ in (0, 1)]
for o, y in zip(tr, (-3, 3)): o.data.transform(Matrix.Translation(Vector((0, y, 0))*MM))
bool_(co, joindre('t', tr))
lisser(co); la = bloc('langue', -18.6, -.35, 11.36, 1.9, 11.36, 1.9, .1, -1.0, BL_, .08); U = [co, la]
for y, x1 in ((-3.5, -1.5), (-1, -2.5), (1, -2.5), (3.5, -1.5)): q = bloc('k', -9.5, x1, 1.1, .16, 1.1, .16, .02, -.03, OR, .02); q.data.transform(Matrix.Translation(Vector((0, y, 0))*MM)); U.append(q)
U += [loft('surm', [section(x, w, h, r, 0, 6) for x, w, h, r in ((-18.75, 15, 7.4, 1.2), (-19.3, 16, 8.4, 1.6), (-31, 16, 8.4, 1.8), (-35, 13.6, 8.0, 2), (-39, 9.6, 7.4, 2.4), (-41.6, 9.2, 7.2, 2.6))], BF), bloc('garde', -44.6, -41, 15.4, 7.6, 14.6, 7.4, 1.4, 0, BF, .7), bloc('plage', -31.5, -21.5, 11.4, .3, 11.4, .3, .1, 4.2, TQ, .1), bloc('plageb', -31.5, -21.5, 11.4, .3, 11.4, .3, .1, -4.2, TQ, .1)]
U += [bloc('col', x-1.35, x+1.35, d, d, d-.3, d-.3, d/2-.1, 0, TQ, .3) for x, d in ((-46.4, 7.2), (-49.2, 6.8), (-52, 6.4))] + [bloc('ame', -53.6, -44, 5.8, 5.8, 6, 6, 2.8, 0, TQ, .1)]
# trident USB en relief
for a in (((-30, 0), (-23.5, 0)), ((-28.4, 0), (-26.8, 2)), ((-26.8, 2), (-25.4, 2)), ((-27.4, 0), (-25.8, -2)), ((-25.8, -2), (-24.8, -2))):
    (x0, y0), (x1, y1) = a; d_ = Vector((x1-x0, y1-y0)); n_ = Vector((-d_.y, d_.x)).normalized()*.18; U.append(objet('tri', [(x+s*n_.x, y+s*n_.y, z) for z in (4.3, 4.45) for x, y in a for s in (-1, 1)], [(0, 1, 3, 2), (4, 6, 7, 5), (0, 4, 5, 1), (2, 3, 7, 6), (0, 2, 6, 4), (1, 5, 7, 3)], BF))
usb = joindre('USB_A', U)
# --- contrôles ---
ok = True
def boite(o): q = [v.co/MM for v in o.data.vertices]; return [(min(p[i] for p in q), max(p[i] for p in q)) for i in range(3)]
def verif(nom, lu, voulu, tol=.05):
    global ok; b = abs(lu-voulu) <= tol; ok &= b; print(f"COTE {nom}: {lu:.2f} pour {voulu:.2f} {'OK' if b else 'ECART'}")
b = boite(corps); verif('fiche RJ45 largeur', b[1][1]-b[1][0], 11.68); b = boite(db9m); verif('adaptateur largeur', b[1][1]-b[1][0], 35); verif('adaptateur hauteur', b[2][1]-b[2][0], 20); lm = b[0][1]-b[0][0]; b = boite(usb); lu_ = b[0][1]-b[0][0]; print(f'LONGUEUR de câble libre pour 430 mm hors tout : {430-lm-lu_:.1f}'); print('BOITE DB9 femelle', [tuple(round(x, 1) for x in q) for q in boite(db9f)])
for o in (corps, ergot, contacts, fils, insert, db9f, db9m, usb): bm = bmesh.new(); bm.from_mesh(o.data); n = sum(1 for e in bm.edges if len(e.link_faces) != 2); bm.free(); print('ARETES ouvertes', o.name, n); ok = ok and n == 0
arbre = lambda o, M_=Matrix.Identity(4): BVHTree.FromPolygons([M_ @ v.co for v in o.data.vertices], [tuple(p.vertices) for p in o.data.polygons])
n = len(arbre(insert).overlap(arbre(corps))) + len(arbre(insert).overlap(arbre(fils))); print('GAINE/fiche', n)
TF = arbre(db9f)
for d in (6.2, 7, 8, 10, 12.2, 14):                                                       # face à face ; à fond, les entretoises touchent la bride à 0,1 mm près
    n = len(arbre(db9m, Matrix.Translation(Vector((d, 0, 0))*MM) @ Matrix.Rotation(math.pi, 4, 'Z')).overlap(TF)); print('DE-9 accouplés, écart des brides', d, 'croisements', n); ok = ok and n == 0
MA = Matrix.Rotation(math.pi, 4, 'Z')
for o in (corps, ergot, contacts, fils, insert, db9f, db9m, usb): k = o.modifiers.new('n', 'WEIGHTED_NORMAL'); k.keep_sharp = True; figer(o); print('MAILLAGE', o.name, sum(len(p.vertices)-2 for p in o.data.polygons))
GA = {o.name for o in (corps, ergot, contacts, fils, insert, db9f, db9m, usb)}; corps.name = 'Fiche'; print(GA)
bpy.ops.outliner.orphans_purge(do_recursive=True); bpy.ops.wm.save_as_mainfile(filepath=os.path.join(ICI, 'serie.blend')); print('CONTROLE', 'OK' if ok else 'ECART')
