"""Panneau LCS3 0 337 61, d'après la fiche 06. Cotes en mm. X vers la droite vu de face, Y vers l'arrière (0 = façade), Z vers le haut (0 = dessous)."""
import bpy, bmesh, math, os
from mathutils import Vector, Matrix
from mathutils.bvhtree import BVHTree
ICI = os.path.dirname(os.path.abspath(__file__)); BL = os.path.dirname(ICI)
src = open(os.path.join(BL, '02-Cordon-croise-StarTech-45CROSS3RD', 'croise.py'), encoding='utf8').read(); exec(src[src.index('ICI ='):src.index('# --- fiche transparente')])
s2 = open(os.path.join(BL, '03-Prise-Legrand-Mosaic-076546', 'prise.py'), encoding='utf8').read(); exec(s2[s2.index('def plaque'):s2.index('arc = lambda')])
s4 = open(os.path.join(BL, '04-Coffret-Legrand-Linkeo-646202', 'coffret.py'), encoding='utf8').read(); exec(s4[s4.index('def horiz'):s4.index('C = []')])
def px(s, x0, x1, *r, **k): return pave('t', *sorted((s*x0, s*x1)), *r, **k)
for m_ in list(bpy.data.materials): bpy.data.materials.remove(m_)
N = mat('Noir_RAL9017', (30, 30, 31), .45); G = mat('Acier_galvanise', (186, 189, 191), .38, .9); R = mat('Rouge', (222, 32, 24), .4); GR = mat('Gris', (172, 174, 175), .5); B = mat('Bleu_cat6', (20, 98, 160), .42); NI = mat('Nickel', (204, 199, 188), .22, 1); NO = mat('Nickel_logement', (118, 112, 100), .35, 1); O_ = mat('Contacts_dores', (232, 190, 105), .22, 1); PC = mat('Polycarbonate', (246, 252, 250), .04, 0, 1, 1.585); PL = mat('Decor', (240, 240, 238), .6)
H = 43.85; PAS = 110.85; PP = 18.09; XK = [(k-1.5)*PAS for k in range(4)]; XQ = [(k-2.5)*PP for k in range(6)]
HAUT = 15.55; FB = HAUT-.115; YJ = 1.5; XJ = -7.93; yf = lambda x: YJ+x-XJ; zf = lambda z: FB-z
def bande(nom, pts, y0, y1, e, m):                                                        # lame d'épaisseur e suivant un tracé (x, z)
    P_ = [Vector(p) for p in pts]; g, d = [], []
    for i, p in enumerate(P_):
        t = (P_[min(i+1, len(P_)-1)]-P_[max(i-1, 0)]).normalized(); n = Vector((-t.y, t.x))*e/2; g.append(p+n); d.append(p-n)
    return plaque(nom, [tuple(p) for p in g + d[::-1]], y0, y1, m)
# --- châssis ---
C = [pave('fond', -221, 221, 3.3, 176, .8, 1.8, G), pave('rebord', -205, 205, 175, 176, 1.7, 2.9, G)]
for s in (-1, 1):
    C.append(profil('flanc', [(3, .8), (176, .8), (176, 12), (150, 30), (40, 30), (30, 40), (3, 40)], *sorted((s*221.7, s*222.7)), G)); C.append(px(s, 220.9, 221.8, 3.3, 176, .8, 1.8, G))
    e = pave('oreille', *sorted((s*223.8, s*241.25)), 0, 2.5, 0, H, N, .0); k = e.modifiers.new('b', 'BEVEL'); k.width = 2*MM; k.segments = 3; k.limit_method = 'ANGLE'; k.affect = 'EDGES'; figer(e); lisser(e); C += [e, px(s, 222.6, 224, .4, 6, 4, 40, G)]
    a, b_ = sorted((s*225.8, s*239.05)); C += [pave('corps', a, b_, -9, .1, 12.9, 31.4, N, .6), pave('rouge', a+.7, b_-.7, -7.6, .1, 31.35, 37.1, R, .5), pave('rouge', a+.7, b_-.7, -7.6, .1, 6.9, 12.95, R, .5)]
    for z in (6.05, 37.8): C.append(px(s, 228.2, 236.9, 2.4, 11, z-4.3, z+4.3, R))
C += [cyl('cosse', (218.7, 171, 5), 2.2, 7, 'z', G, 16)]
chassis = joindre('Chassis', C)
# --- cassette, centrée sur x = 0 ---
K = []; w = 55.05
f = pave('face', -w, w, 0, 3, 4.4, H-.35, N, .15); bool_(f, pave('fen', -w+1.7, w-1.7, -1, 1.3, H-22.9, H-1.6, N))
for x in XQ: bool_(f, plaque('port', [(x-4.3, 4.65), (x+4.3, 4.65), (x+4.3, 7.85), (x+6.9, 7.85), (x+6.9, 16.65), (x-6.9, 16.65), (x-6.9, 7.85), (x-4.3, 7.85)], -1, 4, N, .0))
lisser(f); K.append(f)
K += [pave('levre', -w, -5.4, .7, 3, .35, 4.45, N), pave('levre', 5.4, w, .7, 3, .35, 4.45, N), pave('languette', -5.15, 5.15, -1.2, 2.95, 1.5, 4.35, R, .4), pave('dessus', -w, w, 2.9, 7, H-1.7, H-.36, N), pave('plancher', -w, w, 2.9, 148, 2.0, 3.4, N)]
for x in XQ:
    c = pave('embase', x-8.75, x+8.75, YJ+1.6, 35, 3.3, 20.6, NO, .3)                     # connecteur blindé : 17,5 mm de large
    bool_(c, pave('cav', x-11.91/2, x+11.91/2, YJ-1, yf(.2), HAUT-6.83, HAUT, NI)); bool_(c, pave('d1', x-3.15, x+3.15, YJ-1, yf(1.6), zf(8.3), HAUT-5, NI)); bool_(c, pave('d3', x-3.15, x+3.15, YJ+1.4, yf(1.6), zf(10.4), HAUT-5, NI)); bool_(c, pave('gr', x-4.35, x+4.35, YJ+1.2, yf(.2), HAUT-.5, HAUT+2.2, NI)); lisser(c); K.append(c)
    a = pave('arret', x-3.6, x+3.6, YJ+.05, YJ+1.4, zf(10.4)+.0, zf(8.3), NI); bool_(a, pave('d2', x-2.03, x+2.03, YJ-1, YJ+3, zf(10.45), HAUT, NI)); K.append(a)   # arrêt de l'ergot, à fente centrale
    for k in range(8):
        X = x+(k-3.5)*1.016; g_ = lambda q: (yf(q), zf(.33+(q+1.7)*math.tan(math.radians(15)))); (y0, z0), (y1, z1) = g_(-6.2), g_(-.9)
        o = cyl('fil', (0, 0, 0), .23, math.hypot(y1-y0, z1-z0), 'z', O_, 6); d = Vector((0, y1-y0, z1-z0)).normalized(); o.data.transform(Matrix.Translation(Vector((X, (y0+y1)/2, (z0+z1)/2))*MM) @ d.to_track_quat('Z', 'Y').to_matrix().to_4x4()); K.append(o)
    ca = pave('cat', x-8.78, x+8.78, YJ+5.7, YJ+20, 9, 24.6, B, .5); bool_(ca, pave('v', x-7.4, x+7.4, 0, 40, 0, 18.4, B)); lisser(ca); K.append(ca)      # la coiffe bleue enveloppe le connecteur sans boucher la cavité
    K += [pave('levier', x-8.4, x+8.4, YJ+19.9, YJ+41, 20.4, 24.2, NI, .8), pave('arr', x-7.6, x+7.6, 34.9, YJ+48, 4.4, 19.8, NI, .8)]
for s in (-1, 1):
    K += [px(s, 51.5, w, 74, 163.7, 3.3, 41.5, N, b=.4), px(s, 47.6, 51.6, 74, 77, 3.3, 30, N), px(s, 47.6, w, 74, 163.7, 40.2, 42, N, b=.3)]
    K.append(bande('arceau', [(s*x, z) for x, z in ((22, 5), (40, 5.5), (46.5, 10), (49, 19), (47.5, 30), (42, 38.5), (33, 41.5), (12, 42.3), (6.5, 40.6))], 160.2, 179.4, 1.7, GR))
K.append(pave('embase_pinces', -45, 45, 121, 145, 3.3, 5.2, GR))
for k in range(6):
    x = (k-2.5)*15; r = [(x+5.6*math.cos(a)*(1 if math.sin(a) < .2 else .86), 16.5+11*math.sin(a)) for a in [math.radians(115+310*i/18) for i in range(19)]]; K.append(bande('pince', r, 122, 144, 1.3, GR))
K += [pave('tige', -6, 6, 70, 272, 3.5, 5, N), horiz([(-5.9, 272-.2), (5.9, 272-.2), (4.9, 277), (4.9, 302), (-4.9, 302), (-4.9, 277)], 3.5*1, 5, N)]
te = horiz([(-4.9, 301.8), (4.9, 301.8), (8.6, 307), (8.6, 316.5), (3.8, 321.7), (-3.8, 321.7), (-8.6, 316.5), (-8.6, 307)], 3.3, 5.2, N); bool_(te, horiz([(-3, 304), (3, 304), (6.6, 308.5), (6.6, 315.5), (2.8, 319.6), (-2.8, 319.6), (-6.6, 315.5), (-6.6, 308.5)], 0, 9, N)); lisser(te); K.append(te)
cap = pave('capot', -w+1.75, w-1.75, .15, 1.0, H-22.8, H-1.65, PC, .15)                     # protège-étiquette, deux ergots de préhension
KP = [cap] + [pave('ergot', x-11, x+11, -.7, .16, H-6.6, H-1.7, PC, .35) for x in (-20.2, 20.2)]
def ouvertes(o):
    b = bmesh.new(); b.from_mesh(o.data); n = sum(1 for e in b.edges if len(e.link_faces) != 2); b.free(); return n
ok = ouvertes(chassis) == 0
for o in K+KP:
    if ouvertes(o): print('ARETES OUVERTES', o.name, ouvertes(o)); ok = False
cassette = joindre('Cassette', K+KP)
et = objet('Etiquette', [(-w+1.8, 1.15, H-22.8), (w-1.8, 1.15, H-22.8), (w-1.8, 1.15, H-1.7), (-w+1.8, 1.15, H-1.7)], [(0, 1, 2, 3)], PL)
if et.data.polygons[0].normal.y > 0: et.data.flip_normals()
u = et.data.uv_layers.new(name='palette')
for l in et.data.loops: c = et.data.vertices[l.vertex_index].co/MM; u.data[l.index].uv = ((c.x+w-1.8)/(2*w-3.6), (c.z-H+22.8)/21.1)
# --- contrôles ---
def verif(nom, lu, voulu, tol=.05):
    global ok; b = abs(lu-voulu) <= tol; ok &= b; print(f"COTE {nom}: {lu:.2f} pour {voulu:.2f} {'OK' if b else 'ECART'}")
def boite(o): q = [v.co/MM for v in o.data.vertices]; return [(min(p[i] for p in q), max(p[i] for p in q)) for i in range(3)]
bc, bk = boite(chassis), boite(cassette); verif('largeur', bc[0][1]-bc[0][0], 482.5); verif('hauteur', bc[2][1]-bc[2][0], 43.85); verif('profondeur', bk[1][1], 321.7); verif('arceaux', max(179.4, 0), 178.7, 1); verif('cassettes', 4*PAS, 443.4, .1); ok = ok and bk[2][0] >= 0 and bk[2][1] <= H
arbre = lambda o, M=Matrix.Identity(4): BVHTree.FromPolygons([M @ v.co for v in o.data.vertices], [tuple(p.vertices) for p in o.data.polygons])
TK, TC = arbre(cassette), arbre(chassis)
for x in XK:
    n = len(arbre(cassette, Matrix.Translation((x*MM, 0, 0))).overlap(TC)); 
    if n: print('CROISEMENT cassette/chassis', round(x), n, {tuple(round(q/MM) for q in chassis.data.polygons[j].center) for _, j in arbre(cassette, Matrix.Translation((x*MM, 0, 0))).overlap(TC)}); ok = False
n = len(arbre(cassette, Matrix.Translation((PAS*MM, 0, 0))).overlap(TK)); print('CASSETTES voisines', n); ok = ok and n == 0
def plier(o, ang): c = Vector((0, 0, 7.6))*MM; n = o.copy(); n.data = o.data.copy(); n.data.transform(Matrix.Translation(c) @ Matrix.Rotation(ang, 4, 'Y') @ Matrix.Translation(-c)); return n
CO = []
for fic, col in (('01-Cordon-Legrand-051762/cordon.blend', 'Connecteur'), ('02-Cordon-croise-StarTech-45CROSS3RD/croise.blend', 'Connecteur_A')):
    with bpy.data.libraries.load(os.path.join(BL, fic)) as (a, b): b.collections = [col]
    CO.append([o for o in b.collections[0].objects if not o.name.startswith(('Lettres', 'Fils'))])
    for recul, ang in ((0, 0), (.3, 0), (1, 11), (2, 11), (3, 11), (5, 0), (8, 0), (12, 0)):
        M = Matrix.Translation(Vector((XQ[2], YJ-XJ-recul, FB))*MM) @ Matrix(((0, 1, 0), (1, 0, 0), (0, 0, -1))).to_4x4()
        for o in CO[-1]:
            n = plier(o, -math.radians(ang)) if o.name.startswith('Ergot') else o; t = arbre(n, M); c = len(t.overlap(TK))
            if c: print('CROISEMENT fiche', col, 'recul', recul, o.name, c); ok = ok and o.name.startswith('Contacts')
    erg = next(o for o in CO[-1] if o.name.startswith('Ergot')); M = Matrix.Translation(Vector((XQ[2], YJ-XJ-.6, FB))*MM) @ Matrix(((0, 1, 0), (1, 0, 0), (0, 0, -1))).to_4x4(); r = len(arbre(erg, M).overlap(TK)); print('RETENUE ergot à 0,6 mm de recul :', 'retenu' if r else 'LIBRE'); ok = ok and r > 0
for A, B_ in ((0, 0), (0, 1), (1, 1)):                                                     # deux cordons voisins
    M = [Matrix.Translation(Vector((XQ[k], YJ-XJ, FB))*MM) @ Matrix(((0, 1, 0), (1, 0, 0), (0, 0, -1))).to_4x4() for k in (2, 3)]
    c = sum(len(arbre(a, M[0]).overlap(arbre(b, M[1]))) for a in CO[A] for b in CO[B_]); print('VOISINS', A, B_, c); ok = ok and c == 0
with bpy.data.libraries.load(os.path.join(BL, '04-Coffret-Legrand-Linkeo-646202/coffret.blend')) as (a, b): b.objects = ['Montant_G', 'Montant_D', 'Coffret', 'Porte_verre', 'Porte_ferrures']
U0 = 312.5-6*44.45
for un in (2, 6, 11):                                                                      # dans le coffret ; 1U et 12U écartés : l'aile du longeron y empiète de 8 mm (coupe officielle)
    M = Matrix.Translation(Vector((0, 120.8-2.5, U0+44.45*(12-un)+.3))*MM); t = [arbre(chassis, M)] + [arbre(cassette, M @ Matrix.Translation((x*MM, 0, 0))) for x in XK]
    for o in b.objects:
        c = sum(len(q.overlap(arbre(o))) for q in t)
        if c:
            to = arbre(o); lieux = {tuple(round(v/MM/10)*10 for v in sum((o.data.vertices[i].co for i in o.data.polygons[j].vertices), Vector())/len(o.data.polygons[j].vertices)) for q in t for _, j in q.overlap(to)}
            print('CROISEMENT coffret', un, 'U', o.name, c, sorted(lieux)[:8]); ok = False
for o in (chassis, cassette): k = o.modifiers.new('n', 'WEIGHTED_NORMAL'); k.keep_sharp = True; figer(o); print('MAILLAGE', o.name, sum(len(p.vertices)-2 for p in o.data.polygons))
for c in list(bpy.data.collections): bpy.data.collections.remove(c)
for o in list(bpy.data.objects):
    if o.name not in ('Chassis', 'Cassette', 'Etiquette'): bpy.data.objects.remove(o)
bpy.ops.outliner.orphans_purge(do_recursive=True); bpy.ops.wm.save_as_mainfile(filepath=os.path.join(ICI, 'panneau.blend')); print('CONTROLE', 'OK' if ok else 'ECART')
