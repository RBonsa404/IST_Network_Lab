"""Bandeau de prises Legrand LCS3 6 468 22 et sa fiche CEE 7/7, d'après la fiche 13, le plan coté S000093176FR-15 et la photo redressée. Cotes en mm. X vers la droite vu de face (0 = milieu), Y vers l'arrière (0 = façade), Z vers le haut."""
import bpy, bmesh, math, os, json
from mathutils import Vector, Matrix
from mathutils.bvhtree import BVHTree
ICI = os.path.dirname(os.path.abspath(__file__)); BL = os.path.dirname(ICI)
src = open(os.path.join(BL, '02-Cordon-croise-StarTech-45CROSS3RD', 'croise.py'), encoding='utf8').read(); exec(src[src.index('ICI ='):src.index('# --- fiche transparente')])
s2 = open(os.path.join(BL, '03-Prise-Legrand-Mosaic-076546', 'prise.py'), encoding='utf8').read(); exec(s2[s2.index('def plaque'):s2.index('arc = lambda')])
s4 = open(os.path.join(BL, '04-Coffret-Legrand-Linkeo-646202', 'coffret.py'), encoding='utf8').read(); exec(s4[s4.index('def horiz'):s4.index('C = []')])
for m_ in list(bpy.data.materials): bpy.data.materials.remove(m_)
N = mat('Noir_RAL9017', (30, 30, 31), .45); NC = mat('Noir_joint', (12, 12, 13), .6); AL = mat('Aluminium', (150, 150, 148), .42, .9); NI = mat('Laiton_nickele', (206, 198, 180), .22, 1); ZI = mat('Acier_zingue', (190, 196, 196), .32, 1); GV = mat('Fond_noir', (8, 8, 9), .8); LE = mat('Legrand_relief', (46, 46, 48), .4); TO = mat('Touche', (238, 240, 242), .3)
L, H, P = 442, 44.3, 52.5; X = lambda a: a-221; ZC = H/2
def rond(x0, x1, z0, z1, r, n=5): return [(cx+r*math.cos(math.radians(a0+90*i/n)), cz+r*math.sin(math.radians(a0+90*i/n))) for cx, cz, a0 in ((x1-r, z1-r, 0), (x0+r, z1-r, 90), (x0+r, z0+r, 180), (x1-r, z0+r, 270)) for i in range(n+1)]
C = []
# --- embouts : crochets arrière où s'enroule le cordon, deux fentes par bout pour l'équerre ---
AG, AD = 17.0, 432.5                                                                      # joints lus sur la photo redressée
def fentes(o, s):
    for z in (9, H-9): bool_(o, pave('t', *sorted((s*222, s*210)), 5.8, 8.2, z-2.6, z+2.6, NC))
    return o
for s, larg in ((-1, AG), (1, L-AD)):                                                     # trois étages soudés en un seul volume
    xu = lambda u: s*(221-u); b_ = pave('embout', *sorted((xu(0), xu(larg))), 0, P, .15, H-.15, N)
    for z0, z1 in ((-1, 12), (H-12, H+1)): bool_(b_, horiz([(xu(u), y) for u, y in [(-1, 36.5)] + [(7 if larg < 14 else 8.5, 36.5)] + ([(8.5+5*math.sin(math.radians(t)), 41.5-5*math.cos(math.radians(t))) for t in range(15, 180, 15)] if larg > 14 else []) + [(7 if larg < 14 else 8.5, 46.5), (-1, 46.5)]], z0, z1, N))
    bool_(b_, pave('t', *sorted((xu(-1), xu(min(13.5, larg-1.2)))), 36, P+1, 12.001, H-12.001, N)); C.append(fentes(lisser(b_) or b_, s))
C += [cyl('vis', (s*220.7, 33, z), 2.4, 1, 'x', ZI, 14) for s in (-1, 1) for z in (5.4, H-5.4)]
# --- cuve en aluminium : U ouvert devant, plus fermeture arrière ---
C += [pave('dessus', X(AG)+.02, X(AD)-.02, 3.2, P, H-1.4, H, AL), pave('dessous', X(AG)+.02, X(AD)-.02, 3.2, P, 0, 1.4, AL), pave('dos', X(AG)+.02, X(AD)-.02, P-1.4, P-.01, 1.41, H-1.41, AL)]
# --- façades des modules ---
MOD = [(17.0, 28.9), (28.9, 73.6), (73.6, 82.4), (82.4, 207.5), (207.5, 332.6), (332.6, 416.0), (416.0, 432.5)]; CX = [103.25+41.7*i for i in range(8)]; RB = 19.4
def facade(a0, a1): return plaque('mod', rond(X(a0)+.12, X(a1)-.12, .15, H-.15, .3, 2), 0, 3.15, N)
AXE = math.radians(35); d_ = Vector((math.cos(AXE), -math.sin(AXE))); e_ = Vector((math.sin(AXE), math.cos(AXE)))     # ligne des broches, côté terre
FD = 15.0; faces = [facade(*m) for m in MOD]
for i, a in enumerate(CX):
    f = faces[3+i//3]; bool_(f, cyl('t', (X(a), 1.5, ZC), RB, 9, 'y', N, 64))
for f in faces[3:6]: lisser(f)
CA = (35.1, 67.4); ZR = (5.2, 39.1); fi = faces[1]; bool_(fi, plaque('t', rond(X(CA[0]), X(CA[1]), *ZR, 3), -2, 9, N)); lisser(fi); C += faces
def anneau_(c, ys, m, n=64):                                                              # tube fermé : rayons et profondeurs successifs, retour par l'extérieur
    v = [(c[0]+r*math.cos(2*math.pi*k/n), y, c[1]+r*math.sin(2*math.pi*k/n)) for r, y in ys for k in range(n)]; q = len(ys)
    return objet('puits', v, [(j*n+k, j*n+(k+1) % n, ((j+1) % q)*n+(k+1) % n, ((j+1) % q)*n+k) for j in range(q) for k in range(n)], m)
prises = []
for a in CX:
    x = X(a); C.append(anneau_((x, ZC), [(RB, .05), (19.25, .6), (19.05, FD), (19.05, FD+1.6), (20.4, FD+1.6), (20.4, 3.2), (RB, 3.2)], N))
    fond = cyl('fond', (x, FD+1.0, ZC), 19.04, 2.0, 'y', N, 64); T_ = [Vector((x, ZC))+d_*s*9.5 for s in (-1, 1)]; te = Vector((x, ZC))+e_*10
    for q in T_: bool_(fond, cyl('t', (q.x, FD+1, q.y), 2.75, 6, 'y', N, 20))
    lisser(fond); C += [fond]
    if a == CX[0]: ecl = joindre('Eclipses', [cyl('eclipse', (q.x, FD+2.6, q.y), 3.4, .8, 'y', NC, 20) for q in T_])   # effacées par les broches ; un exemplaire, posé huit fois dans Unity
    C += [cyl('terre', (te.x, FD-5.4, te.y), 2.4, 11.2, 'y', NI, 20), cyl('terreb', (te.x, FD-11.7, te.y), 1.35, 1.4, 'y', NI, 20, 2.4)]; prises.append((x, T_, te))
# --- cadre et touche de l'interrupteur ---
xc = X(51.25); cu = plaque('cuvette', rond(X(CA[0])-.9, X(CA[1])+.9, ZR[0]-.9, ZR[1]+.9, 3.6), 3.16, 7.5, N); bool_(cu, plaque('t', rond(X(CA[0]), X(CA[1]), *ZR, 3), 2, 5.6, N)); bool_(cu, plaque('t', rond(xc-11.4, xc+11.4, ZC-14.6, ZC+14.6, .8), 0, 9, N)); lisser(cu)
C += [cu, pave('fondinter', xc-12, xc+12, 21, 21.6, ZC-15.2, ZC+15.2, NC)] + [pave('parinter', *b, NC) for b in ((xc-12, xc-11.45, 7.55, 21, ZC-15, ZC+15), (xc+11.45, xc+12, 7.55, 21, ZC-15, ZC+15), (xc-11.4, xc+11.4, 7.55, 21, ZC-15.2, ZC-14.65), (xc-11.4, xc+11.4, 7.55, 21, ZC+14.65, ZC+15.2))]
PIV = (9.5,)                                                                              # axe horizontal, à 9,5 mm derrière la façade ; bascule de ±6° (hypothèse)
prof = [(13.9, 12), (13.9, 3.2), (12.9, 2.4), (0, 4.2), (-12.9, 2.4), (-13.9, 3.2), (-13.9, 12)]
touche = objet('Touche', [(xc+s*11, y, ZC+z) for s in (-1, 1) for z, y in prof], [tuple(range(7)), tuple(range(7, 14))] + [(i, (i+1) % 7, (i+1) % 7+7, i+7) for i in range(7)], TO, 50); k = touche.modifiers.new('b', 'BEVEL'); k.width = .5*MM; k.segments = 2; k.limit_method = 'ANGLE'; figer(touche); lisser(touche, 20)
# --- mot « legrand » en relief sur l'embout gauche ---
t = bpy.data.curves.new('l', 'FONT'); t.body = 'legrand'; t.font = bpy.data.fonts.load('C:/Windows/Fonts/arialbd.ttf'); t.size = 9*MM; t.extrude = .06*MM; t.align_x = 'CENTER'; t.align_y = 'CENTER'; t.resolution_u = 2
o = bpy.data.objects.new('l', t); sc.collection.objects.link(o); bpy.context.view_layer.update(); me = bpy.data.meshes.new_from_object(o.evaluated_get(bpy.context.evaluated_depsgraph_get())); bpy.data.objects.remove(o)
me.transform(Matrix.Translation(Vector((X(8.6), -.02, ZC))*MM) @ Matrix(((0, -1, 0), (0, 0, -1), (1, 0, 0))).to_4x4()); b = bmesh.new(); b.from_mesh(me); bmesh.ops.remove_doubles(b, verts=b.verts, dist=1e-7); bmesh.ops.recalc_face_normals(b, faces=b.faces); b.to_mesh(me); b.free(); me.materials.clear(); me.materials.append(LE); let = bpy.data.objects.new('lettres', me); sc.collection.objects.link(let); C.append(let)
# --- départ du cordon : passe-fil dans le creux de l'embout gauche ---
C += [cyl('passefil', (-221+13.45-2.5, 44.2, ZC), 5.6, 5, 'x', N, 28, 6.6)]
corps = joindre('Bandeau', C)
# --- équerres (plan coté : 32 entre lumières, carré 9,3, lumières de 7) et attaches quart de tour ; appui à 4 mm derrière la façade (hypothèse) ---
YA = 4.0; E_, F_ = [], []
for s in (-1, 1):
    e = plaque('eq', rond(*sorted((s*223.4, s*241.3)), .9, 43.4, 2), YA-2, YA, ZI)
    for z in (ZC-16, ZC+16): bool_(e, plaque('t', rond(s*232.5-5.25, s*232.5+5.25, z-3.5, z+3.5, 3.45), -1, 9, ZI))
    bool_(e, pave('t', s*232.5-4.8, s*232.5+4.8, -1, 9, ZC-4.65, ZC+4.65, ZI)); lisser(e)
    E_ += [e, pave('pli', *sorted((s*221.6, s*223.6)), YA-1.99, 8, 5.5, H-5.5, ZI)] + [pave('ergot', *sorted((s*211.5, s*222)), 6, 7.99, z-2.4, z+2.4, ZI) for z in (9, H-9)]
    b_ = [cyl('t', (s*232.5, 1.0, ZC), 7.4, 1.8, 'y', N, 32), plaque('ail', rond(s*232.5-1.7, s*232.5+1.7, ZC-7, ZC+7, 1.6), -7.5, .2, N, .4), cyl('corps', (s*232.5, 7.2, ZC), 4.4, 10.5, 'y', N, 8), cyl('bout', (s*232.5, 14.2, ZC), 4.4, 3.6, 'y', N, 8, 2.8)]; F_ += b_
equerres = joindre('Equerres', E_); fix = joindre('Attaches', F_)
# --- fiche CEE 7/7 coudée : avant = +X, face d'appui à 0, broches à ±9,5 en Y, terre à +10 en Z, cordon vers +Y ---
def sec(x, w, h, r, dy=0, n=8): return [(px_, py+dy, pz) for px_, py, pz in section(x, w, h, r, 0, n)]
D = 18.45; fc = loft('corps', [sec(-.0, 35.9, 35.9, 17.9), sec(-.6, 2*D, 2*D, D-.05), sec(-16, 2*D, 2*D, D-.05), sec(-17.5, 36.5, 36, 17), sec(-27, 35, 27, 11), sec(-38, 33.5, 21, 7), sec(-44, 33.5, 22.5, 6), sec(-45, 32.5, 21.5, 5.5)], N)
for s in (-1, 1): bool_(fc, pave('t', -15.5, 1, -2.7, 2.7, *sorted((s*16.6, s*20)), N)); bool_(fc, pave('t', -12, 1, *sorted((s*16.2, s*20)), -2.6, 2.6, N))
bool_(fc, cyl('t', (-7, 0, 10), 2.9, 16, 'x', N, 24)); lisser(fc)
F = [fc] + [cyl('broche', (8.6, y, 0), 2.4, 17.4, 'x', NI, 20) for y in (-9.5, 9.5)] + [cyl('bout', (18.15, y, 0), 2.4, 1.7, 'x', NI, 20, 1.3) for y in (-9.5, 9.5)] + [pave('lame', -15.3, -.6, -2, 2, *sorted((s*16.7, s*17.5)), NI) for s in (-1, 1)]
F += [cyl('alv', (-14.4, 0, 10), 2.85, 1, 'x', NI, 20)]
di = Vector((-.42, .907, 0)); ma = cyl('manchon', (0, 0, 0), 6.4, 26, 'z', N, 24, 4.9); ma.data.transform(Matrix.Translation(Vector((-29, 11, 0))*MM + di*13*MM) @ di.to_track_quat('Z', 'Y').to_matrix().to_4x4()); F.append(ma); SOR = Vector((-29, 11, 0))+di*26
fiche = joindre('Fiche_CEE77', F)
# --- contrôles ---
ok = True
def verif(nom, lu, voulu, tol=.05):
    global ok; b = abs(lu-voulu) <= tol; ok &= b; print(f"COTE {nom}: {lu:.2f} pour {voulu:.2f} {'OK' if b else 'ECART'}")
def boite(o): q = [v.co/MM for v in o.data.vertices]; return [(min(p[i] for p in q), max(p[i] for p in q)) for i in range(3)]
b1 = boite(corps); verif('longueur', b1[0][1]-b1[0][0], 442, .6); verif('hauteur', b1[2][1]-b1[2][0], 44.3); verif('profondeur', b1[1][1]-b1[1][0], 52.5, .15); be = boite(equerres); verif('19 pouces', be[0][1]-be[0][0], 482.6)
for o in (corps, equerres, fix, touche, fiche): bm = bmesh.new(); bm.from_mesh(o.data); n = sum(1 for e in bm.edges if len(e.link_faces) != 2); bm.free(); print('ARETES ouvertes', o.name, n); ok = ok and n == 0
arbre = lambda o, M=Matrix.Identity(4): BVHTree.FromPolygons([M @ v.co for v in o.data.vertices], [tuple(p.vertices) for p in o.data.polygons]); TB = arbre(corps)
def croise(nom, a, b, attendu=0):
    global ok; n = len(a.overlap(b)); ok = ok and n == attendu; print('CROISEMENT', nom, n, 'OK' if n == attendu else 'ECART')
croise('équerres/bandeau', arbre(equerres), TB); croise('éclipses/bandeau', arbre(ecl), TB); croise('attaches/équerres', arbre(fix), arbre(equerres)); croise('attaches/bandeau', arbre(fix), TB)
def bascule(g): c = Vector((0, 9.5, ZC))*MM; return Matrix.Translation(c) @ Matrix.Rotation(math.radians(g), 4, 'X') @ Matrix.Translation(-c)
for g in (-6, -3, 0, 3, 6): croise(f'touche à {g}°', arbre(touche, bascule(g)), TB)
def pose(i, y=FD): x = X(CX[i]); zl = Vector((e_.x, 0, e_.y)); xl = Vector((0, 1, 0)); yl = zl.cross(xl); return Matrix.Translation(Vector((x, y, ZC))*MM) @ Matrix((xl, yl, zl)).transposed().to_4x4()
for i in (0, 3, 7):
    for r in (.02, 1, 4, 8, 12, 16): croise(f'fiche prise {i+1}, recul {r}', arbre(fiche, pose(i, FD-r)), TB)
for i in range(1, 4): croise(f'fiches voisines {i}/{i+1}', arbre(fiche, pose(i-1)), arbre(fiche, pose(i)))
croise('fiche 1/touche', arbre(fiche, pose(0)), arbre(touche, bascule(6))); croise('fiche 8/équerres', arbre(fiche, pose(7)), arbre(equerres))
with bpy.data.libraries.load(os.path.join(BL, '04-Coffret-Legrand-Linkeo-646202/coffret.blend')) as (a, b): b.objects = ['Montant_G', 'Montant_D', 'Coffret']
for av in (0, 30):
    M = Matrix.Translation(Vector((0, 120.8-av-YA-.03, 312.5-6*44.45+44.45+.07))*MM)
    for o in b.objects:
        MO = Matrix.Translation(Vector((0, -av, 0))*MM) if o.name.startswith('Montant') else Matrix.Identity(4)
        for q in (corps, equerres, fix): croise(f'{o.name}/{q.name}, montants avancés de {av}', arbre(q, M), arbre(o, MO))
for o in (corps, equerres, fix, fiche): k = o.modifiers.new('n', 'WEIGHTED_NORMAL'); k.keep_sharp = True; figer(o); print('MAILLAGE', o.name, sum(len(p.vertices)-2 for p in o.data.polygons))
GA = ('Bandeau', 'Eclipses', 'Equerres', 'Attaches', 'Touche', 'Fiche_CEE77')
for o in list(bpy.data.objects):
    if o.name not in GA: bpy.data.objects.remove(o)
json.dump(dict(prises=[[list(pose(i).translation), [0, 1, 0], [e_.x, 0, e_.y]] for i in range(8)], pivot=[xc*MM, 9.5*MM, ZC*MM], cordon=[(-221+8.5)*MM, 44.2*MM, ZC*MM], sortie=list(SOR*MM), dir=list(di)), open(os.path.join(ICI, 'export', 'poses.json'), 'w'))
bpy.ops.outliner.orphans_purge(do_recursive=True); bpy.ops.wm.save_as_mainfile(filepath=os.path.join(ICI, 'bandeau.blend')); print('CONTROLE', 'OK' if ok else 'ECART')
