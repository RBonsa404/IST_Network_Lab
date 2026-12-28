"""Double prise Legrand Mosaic 0 765 46, d'après la fiche 11. Cotes en mm, scène en mètres.
Repère : X vers la droite et Z vers le haut, vus de face ; Y vers le mur. Face des clips à y=0, plan de pose à y=11, fond à y=36."""
import bpy, bmesh, math, os, sys
from mathutils import Vector, Matrix
from mathutils.bvhtree import BVHTree
ICI = os.path.dirname(os.path.abspath(__file__)); BL = os.path.dirname(ICI)
src = open(os.path.join(BL, '02-Cordon-croise-StarTech-45CROSS3RD', 'croise.py'), encoding='utf8').read()
exec(src[src.index('ICI ='):src.index('# --- fiche transparente')])                       # outils communs aux objets
for m_ in list(bpy.data.materials): bpy.data.materials.remove(m_)
M = dict(blanc=mat('Blanc_RAL9003', (236, 236, 231), .28), noir=mat('Noir', (22, 22, 24), .45), bleu=mat('Bleu_cat6', (0, 104, 178), .42), or_=mat('Contacts_dores', (232, 190, 105), .22, 1), gris=mat('Gris_clair', (200, 201, 200), .45),
         pc=mat('Polycarbonate', (246, 252, 250), .04, 0, 1, 1.585), papier=mat('Etiquette', (245, 246, 250), .7), o=mat('Orange', (232, 120, 30), .5), v=mat('Vert', (40, 140, 70), .5), marron=mat('Marron', (120, 70, 40), .5))
XP = (-17.6, 17.6); LP = 13.9                                                             # ports : entraxe 35,2, ouverture 13,9
zt = lambda t: 22.5 - t                                                                   # cote depuis le haut de la face
HAUT = zt(27.6); FB = HAUT - .115; YJ = 4.0; XJ = -7.93                                    # logement ; face de l'embase
yf = lambda x: YJ + x - XJ; zf = lambda z: FB - z                                         # repère de la fiche branchée -> prise

def plaque(nom, poly, y0, y1, m, b=0, seg=2, ang=40):
    n = len(poly); o = objet(nom, [(x, y0, z) for x, z in poly] + [(x, y1, z) for x, z in poly], [tuple(range(n)), tuple(range(n, 2*n))] + [(i, (i+1) % n, (i+1) % n+n, i+n) for i in range(n)], m, ang)
    if b: k = o.modifiers.new('b', 'BEVEL'); k.width = b*MM; k.segments = seg; k.limit_method = 'ANGLE'; k.angle_limit = math.radians(50); figer(o); lisser(o, ang)
    return o
def pave(nom, x0, x1, y0, y1, z0, z1, m, b=0): return plaque(nom, [(x0, z0), (x1, z0), (x1, z1), (x0, z1)], y0, y1, m, b)
def profil(nom, yz, x0, x1, m, b=0):
    n = len(yz); o = objet(nom, [(x0, y, z) for y, z in yz] + [(x1, y, z) for y, z in yz], [tuple(range(n)), tuple(range(n, 2*n))] + [(i, (i+1) % n, (i+1) % n+n, i+n) for i in range(n)], m)
    if b: k = o.modifiers.new('b', 'BEVEL'); k.width = b*MM; k.segments = 2; k.limit_method = 'ANGLE'; figer(o); lisser(o)
    return o
def cyl(nom, c, r, l, axe, m, n=24, r2=None):
    bpy.ops.mesh.primitive_cone_add(vertices=n, radius1=r*MM, radius2=(r if r2 is None else r2)*MM, depth=l*MM, location=Vector(c)*MM, rotation={'x': (0, math.pi/2, 0), 'y': (-math.pi/2, 0, 0), 'z': (0, 0, 0)}[axe])
    o = bpy.context.object; o.name = nom; bpy.ops.object.transform_apply(location=False, rotation=True, scale=True); o.data.transform(Matrix.Translation(o.location)); o.location = (0, 0, 0); o.data.materials.append(m); lisser(o); return o
arc = lambda x0, x1, zc, fl, n=16: [(x0 + (x1-x0)*k/n, zc - fl*(1-(2*k/n-1)**2)) for k in range(n+1)]   # arc de flèche fl vers le bas

# --- façade : bloc central et deux clips Soluclip ---
W = M['blanc']; F = []
face = pave('centre', -34.85, 34.85, .5, 11, -22.5, 22.5, W, .4)
bool_(face, pave('c', -33.4, 33.4, 1.5, 12, -21, 21, W))
for x in XP:
    h = LP/2; bool_(face, plaque('ouv', arc(x-h, x+h, -1.7, 2.8) + [(x+h, zt(42)), (x-h, zt(42))], -1, 2, W))
    for x0, x1 in ((x-9.5, x-4), (x+4, x+9.5)): pass
    bool_(face, pave('enc', x-6, x+6, 3.6, 8.4, 20.5, 23, W))                               # encoche d'agrafe, en haut
    bool_(face, pave('enc', x-6, x+6, 3.6, 8.4, -23, -20.5, W))
lisser(face); F.append(face)
for x in XP:
    for s in (-1, 1): F.append(pave('joue', x+s*(LP/2+.5)-.5, x+s*(LP/2+.5)+.5, 1.4, 4.3, -21.2, -.8, W))
    F.append(profil('rampe', [(1.0, zt(42)-.35), (.55, zt(42)-.02), (4, -16.5), (4.4, -16.5), (4.4, -21.2), (1.0, -21.2)], x-LP/2-.02, x+LP/2+.02, W))
    for s in (1, -1):                                                                     # agrafes souples dans l'encoche
        F.append(profil('agrafe', [(10.4, s*20.6), (16.5, s*20.6), (16.5, s*22.2), (14.6, s*24.1), (13.6, s*24.1), (13.2, s*22.0), (10.4, s*22.0)], x-7, x+7, W, .15))
for s in (-1, 1):
    a, b_ = sorted((s*34.95, s*53.15)); c = pave('clip', a, b_, 0, 11, -22.5, 22.5, W, .45)
    a2, b2 = sorted((s*34.0, s*51.9)); bool_(c, pave('c', a2, b2, 1.6, 12, -21, 21, W)); lisser(c); F.append(c)
    e = pave('oreille', *sorted((s*51.5, s*58.0)), 12.8, 15.4, zt(32.5), zt(10.2), W, .4)     # languette anti-arrachement, ajourée ; elle passe SOUS le couvercle (face interne à y=12,4)
    bool_(e, pave('t', *sorted((s*54.0, s*56.6)), 12, 17, zt(31), zt(11.7), W)); lisser(e); F.append(e)
    F.append(pave('attache', *sorted((s*51.6, s*52.95)), 10.6, 15.2, zt(32.3), zt(10.4), W, .2))
    for z in (1, -1): F.append(profil('crochet', [(10.4, z*17.5), (17.5, z*17.5), (17.5, z*20.8), (15.2, z*23.4), (14.2, z*23.4), (13.6, z*20.8), (10.4, z*20.8)], *sorted((s*38, s*49)), W, .15))
# --- porte-étiquettes ---
T = []; papiers = []
for i, x in enumerate(XP):
    poly = [(x-11.5, .8), (x+11.5, .8), (x+11.5, 21.0), (x+10.5, 22.0), (x+7.6, 22.0), (x+6.4, 21.2), (x-6.4, 21.2), (x-7.6, 22.0), (x-10.5, 22.0), (x-11.5, 21.0)]
    c = plaque('couvercle', poly, -1.5, .49, M['pc'], .22); bool_(c, pave('cr', x-10.6, x+10.6, -.55, 1.5, 3.3, 20.4, M['pc'], .1))
    bool_(c, pave('ch', x-12, x-7.6, -2, 1, -.5, 2.75, M['pc'])); bool_(c, pave('ch', x+7.6, x+12, -2, 1, -.5, 2.75, M['pc'])); lisser(c); T.append(c)
    F += [cyl('charniere', (x+s*9.6, -.45, 1.65), 1.0, 3.7, 'x', W) for s in (-1, 1)]
    F.append(plaque('levre', arc(x-LP/2, x+LP/2, -1.0, 3.45) + [(x+LP/2, .5), (x-LP/2, .5)], .1, 1.45, W, .12))   # lèvre en demi-lune sous l'étiquette
    p = objet(f'Etiquette_{"GD"[i]}', [(x-10.3, .3, 3.5), (x+10.3, .3, 3.5), (x+10.3, .3, 20.2), (x-10.3, .3, 20.2)], [(0, 1, 2, 3)], M['papier'])
    u = p.data.uv_layers.new(name='palette'); [setattr(u.data[l], 'uv', ((p.data.vertices[p.data.loops[l].vertex_index].co.x/MM-x+10.3)/20.6, (p.data.vertices[p.data.loops[l].vertex_index].co.z/MM-3.5)/16.7)) for l in range(4)]
    if p.data.polygons[0].normal.y > 0: p.data.flip_normals()
    papiers.append(p)
# --- volets transparents, mobiles vers le haut ---
volets = []
for i, x in enumerate(XP):
    h = LP/2-.2; v = plaque('v', arc(x-h, x+h, -15.1, 1.8) + [(x+h, -2.4), (x-h, -2.4)], 2.0, 3.0, M['pc'], .1)
    l_ = arc(x-h, x+h, -15.1, 1.8); lv = plaque('l', l_ + [(a, z+1.6) for a, z in reversed(l_)], 1.55, 3.2, M['pc'], .25); volets.append(joindre(f'Volet_{"GD"[i]}', [v, lv]))
# --- embases : logement aux cotes de la norme, contacts, connecteur arrière ---
N = M['noir']; J = []; K = []
for x in XP:
    c = pave('embase', x-8.2, x+8.2, YJ, 20, -17.4, 2.0, N, .2)
    bool_(c, pave('cav', x-11.91/2, x+11.91/2, YJ-1, yf(.2), HAUT-6.83, HAUT, N))
    bool_(c, pave('d1', x-3.15, x+3.15, YJ-1, yf(1.6), zf(8.3), HAUT-5.0, N)); bool_(c, pave('d2', x-2.03, x+2.03, YJ-1, YJ+1.4, zf(10.4), HAUT-6, N))
    bool_(c, pave('d3', x-3.15, x+3.15, YJ+1.4, yf(1.6), zf(10.4), HAUT-5.0, N))             # derrière l'arrêt, l'ergot se relève
    bool_(c, pave('gr', x-4.35, x+4.35, YJ+.35, yf(.2), HAUT-.5, HAUT+2.2, N)); lisser(c); J.append(c)
    for k in range(9): J.append(pave('peigne', x+(k-4)*1.016-.18, x+(k-4)*1.016+.18, YJ+.3, yf(-2), HAUT+.25, HAUT+2.3, N))
    for k in range(8):
        X = x + (k-3.5)*1.016; f_ = lambda q: (yf(q), zf(.33 + (q+1.7)*math.tan(math.radians(15)))); (y0, z0), (y1, z1) = f_(-7.2), f_(-.9)
        o = cyl('fil', (0, 0, 0), .23, math.hypot(y1-y0, z1-z0), 'z', M['or_'], 8); d = Vector((0, y1-y0, z1-z0)).normalized(); o.data.transform(Matrix.Translation(Vector((X, (y0+y1)/2, (z0+z1)/2))*MM) @ d.to_track_quat('Z', 'Y').to_matrix().to_4x4()); K.append(o)
    zc = -4.0
    J += [pave('socle', x-9.6, x+9.6, 19.5, 26, zc-10.5, zc+10.5, M['bleu'], .3), pave('capot', x-9.2, x+9.2, 26.05, 31.5, zc-10.0, zc+10.0, W, .5)]
    a = cyl('ecrou', (x, 33.5, zc), 8.2, 5, 'y', W, 40, 7.4); bool_(a, cyl('t', (x, 34, zc), 4.7, 8, 'y', W, 32)); lisser(a); J.append(a)
    J += [pave('ailette', x+s*7.0-1.3, x+s*7.0+1.3, 31.0, 35.9, zc-3.2, zc+3.2, W, .4) for s in (-1, 1)]
    for s in (-1, 1):                                                                     # repères de couleur T568 A et B
        for k, c_ in enumerate((M['marron'], M['o'] if s < 0 else M['v'], M['bleu'])): J.append(pave('repere', *sorted((x+s*9.15, x+s*9.35)), 27, 30.5, zc-7.5+k*5.2, zc-3.1+k*5.2, c_))
def ouvertes(o):
    b = bmesh.new(); b.from_mesh(o.data); n = sum(1 for e in b.edges if len(e.link_faces) != 2); b.free(); return n
ok = True
for o in F+J+K+T+volets:
    if ouvertes(o): print('ARETES OUVERTES', o.name, ouvertes(o)); ok = False
facade = joindre('Facade', F); embase = joindre('Embases', J); fils = joindre('Contacts', K); trans = joindre('Couvercles', T)
PIECES = [facade, embase, fils, trans] + papiers + volets
for o in PIECES:
    if o not in papiers: k = o.modifiers.new('n', 'WEIGHTED_NORMAL'); k.keep_sharp = True; figer(o)
# --- contrôles ---
def boite(o): q = [v.co/MM for v in o.data.vertices]; return [(min(p[i] for p in q), max(p[i] for p in q)) for i in range(3)]
def verif(nom, lu, voulu, tol=.02):
    global ok; b = abs(lu-voulu) <= tol; ok &= b; print(f"COTE {nom}: {lu:.3f} pour {voulu:.3f} {'OK' if b else 'ECART'}")
q = [v.co/MM for v in facade.data.vertices if v.co.y < .012]; fr = [p for p in q if p.y < 6]
verif('largeur de la face', max(p.x for p in fr)-min(p.x for p in fr), 106.3); verif('hauteur', max(p.z for p in fr)-min(p.z for p in fr), 45); verif('encastrement', boite(embase)[1][1]-11, 25, .15)
verif('entraxe des ports', XP[1]-XP[0], 35.2); verif('étiquette', boite(trans)[0][1]-boite(trans)[0][0]-35.2, 23)
dg = bpy.context.evaluated_depsgraph_get()
bv = lambda o: BVHTree.FromPolygons([o.matrix_world @ v.co for v in o.data.vertices], [tuple(p.vertices) for p in o.data.polygons])
SOC = {o.name: bv(o) for o in (facade, embase, fils, trans)}
def branche(x, recul): return Matrix.Translation(Vector((x, YJ-XJ-recul, FB))*MM) @ Matrix(((0, 1, 0), (1, 0, 0), (0, 0, -1))).to_4x4()
def plier(o, ang):                                                                        # ergot enfoncé : rotation autour du nez
    c = Vector((0, 0, 7.6))*MM; R = Matrix.Translation(c) @ Matrix.Rotation(ang, 4, 'Y') @ Matrix.Translation(-c); n = o.copy(); n.data = o.data.copy(); n.data.transform(R); return n
for fic, col in (('01-Cordon-Legrand-051762/cordon.blend', 'Connecteur'), ('02-Cordon-croise-StarTech-45CROSS3RD/croise.blend', 'Connecteur_A')):
    with bpy.data.libraries.load(os.path.join(BL, fic)) as (a, b): b.collections = [col]
    pcs = list(b.collections[0].objects); print('---', fic, [o.name for o in pcs])
    for x, cote in ((XP[0], 'G'), (XP[1], 'D')):
        for recul in (0, 1, 2, 3, 4, 6, 8, 11):
            for o in pcs:
                if o.name.startswith('Lettres') or o.name.startswith('Fils'): continue
                erg = o.name.startswith('Ergot'); n = plier(o, math.radians(-12)) if erg and recul else o
                t = BVHTree.FromPolygons([branche(x, recul) @ v.co for v in n.data.vertices], [tuple(p.vertices) for p in n.data.polygons])
                for s, k in SOC.items():
                    c = len(t.overlap(k))
                    if c: print('CROISEMENT', cote, 'recul', recul, o.name, '/', s, c); ok = ok and s == 'Contacts'
                for v in volets:                                                          # volet levé de 12,2 mm
                    k = BVHTree.FromPolygons([w.co + Vector((0, 0, 12.2))*MM for w in v.data.vertices], [tuple(p.vertices) for p in v.data.polygons]); c = len(t.overlap(k))
                    if c: print('CROISEMENT volet levé', cote, recul, o.name, c); ok = False
for v in volets:
    for dz in (0, 4, 8, 12.2):
        k = BVHTree.FromPolygons([w.co + Vector((0, 0, dz))*MM for w in v.data.vertices], [tuple(p.vertices) for p in v.data.polygons])
        for s, q in SOC.items():
            c = len(k.overlap(q))
            if c: print('VOLET', v.name, dz, '/', s, c); ok = False
for o in PIECES: print('MAILLAGE', o.name, sum(len(p.vertices)-2 for p in o.data.polygons))
for c in list(bpy.data.collections): bpy.data.collections.remove(c)
bpy.ops.outliner.orphans_purge(do_recursive=True)
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(ICI, 'prise.blend')); print('CONTROLE', 'OK' if ok else 'ECART')
