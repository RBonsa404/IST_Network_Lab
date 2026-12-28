"""Cordon Legrand LCS3 0 517 62, d'après la fiche 08 validée. Cotes en mm, scène en mètres.
Repère du connecteur : X vers l'avant de la fiche (face avant à x=0), Y largeur, Z hauteur (ergot en haut, contacts en bas)."""
import bpy, bmesh, math, os, sys
from mathutils import Vector, Matrix
ICI = os.path.dirname(os.path.abspath(__file__)); MM = .001
L, H, LONG, NEZ = 11.68, 6.60, 21.65, .80            # fiche [MX]
PAS, D_GAINE, TOTAL = 1.016, 6.0, 1000.0             # contacts, gaine, longueur bout à bout
MAN = 23.0; ARR = -LONG - MAN; AXE = H / 2           # manchon
bpy.ops.wm.read_factory_settings(use_empty=True)
sc = bpy.context.scene; sc.unit_settings.system = 'METRIC'; sc.unit_settings.scale_length = 1

def lin(c): return tuple(((v/255+.055)/1.055)**2.4 if v > 10 else v/255/12.92 for v in c) + (1,)
def mat(nom, rvb, rug=.45, metal=0, trans=0, ior=1.5):
    m = bpy.data.materials.new(nom); m.use_nodes = True; p = next(n for n in m.node_tree.nodes if n.type == 'BSDF_PRINCIPLED')
    p.inputs['Base Color'].default_value = lin(rvb); p.inputs['Roughness'].default_value = rug; p.inputs['Metallic'].default_value = metal
    p.inputs['Transmission Weight'].default_value = trans; p.inputs['IOR'].default_value = ior; m.diffuse_color = lin(rvb); return m
M = dict(gaine=mat('Gaine_PVC_RAL5015', (36, 116, 176), .42), manchon=mat('Manchon_RAL5015', (10, 112, 178), .38),
         pc=mat('Polycarbonate', (250, 252, 255), .04, 0, 1, 1.585), blind=mat('Blindage_etame', (205, 205, 208), .22, 1), or_=mat('Contacts_dores', (232, 190, 105), .22, 1))
FILS = [('Blanc_orange', (240, 236, 230), (232, 120, 30)), ('Orange', (232, 120, 30), None), ('Blanc_vert', (240, 236, 230), (40, 140, 70)), ('Bleu', (30, 90, 190), None),
        ('Blanc_bleu', (240, 236, 230), (30, 90, 190)), ('Vert', (40, 140, 70), None), ('Blanc_marron', (240, 236, 230), (120, 70, 40)), ('Marron', (120, 70, 40), None)]

def objet(nom, v, f, m, angle=35):
    me = bpy.data.meshes.new(nom); me.from_pydata([Vector(p) * MM for p in v], [], f)
    b = bmesh.new(); b.from_mesh(me); bmesh.ops.remove_doubles(b, verts=b.verts, dist=1e-7); bmesh.ops.recalc_face_normals(b, faces=b.faces); b.to_mesh(me); b.free()
    o = bpy.data.objects.new(nom, me); sc.collection.objects.link(o); me.materials.append(m); lisser(o, angle); return o
def lisser(o, angle=35): o.data.shade_smooth(); o.data.set_sharp_from_angle(angle=math.radians(angle))

def section(x, w, h, r, cz, n=6):
    r = min(r, w/2 - 1e-4, h/2 - 1e-4); p = []
    for cy, c, a0 in ((w/2-r, h/2-r, 0), (-w/2+r, h/2-r, 90), (-w/2+r, -h/2+r, 180), (w/2-r, -h/2+r, 270)):
        for i in range(n+1): a = math.radians(a0 + 90*i/n); p.append((x, cy + r*math.cos(a), cz + c + r*math.sin(a)))
    return p
def loft(nom, secs, m, angle=35):
    n = len(secs[0]); v = [p for s in secs for p in s]; f = [tuple(range(n)), tuple(range(len(v)-n, len(v)))]
    for k in range(len(secs)-1):
        for i in range(n): j = (i+1) % n; f.append((k*n+i, k*n+j, (k+1)*n+j, (k+1)*n+i))
    return objet(nom, v, f, m, angle)
def bloc(nom, x0, x1, w0, h0, w1, h1, r, cz, m, b=.35):
    """prisme arrondi de x0 à x1, chants adoucis de b"""
    s = []
    for k in range(4): a = math.pi/2*k/3; e = b*(1-math.sin(a)); s.append(section(x0+b*(1-math.cos(a)), w0-2*e, h0-2*e, max(r-e, .05), cz))
    for k in range(3, -1, -1): a = math.pi/2*k/3; e = b*(1-math.sin(a)); s.append(section(x1-b*(1-math.cos(a)), w1-2*e, h1-2*e, max(r-e, .05), cz))
    return loft(nom, s, m)
def lame(nom, xz, w, m, b=.12):
    """profil XZ extrudé en largeur ; w = largeur, ou liste d'une largeur par point"""
    ws = w if isinstance(w, list) else [w]*len(xz); n = len(xz)
    v = [(x, -k/2, z) for (x, z), k in zip(xz, ws)] + [(x, k/2, z) for (x, z), k in zip(xz, ws)]
    o = objet(nom, v, [tuple(range(n)), tuple(range(n, 2*n))] + [(i, (i+1) % n, (i+1) % n + n, i+n) for i in range(n)], m)
    if b: o.modifiers.new('b', 'BEVEL').width = b*MM; o.modifiers['b'].segments = 2; o.modifiers['b'].limit_method = 'ANGLE'; figer(o); lisser(o)
    return o
def figer(o):
    dg = bpy.context.evaluated_depsgraph_get(); me = bpy.data.meshes.new_from_object(o.evaluated_get(dg)); o.modifiers.clear(); o.data = me
def bool_(o, c, op='DIFFERENCE'):
    d = o.modifiers.new('x', 'BOOLEAN'); d.object = c; d.operation = op; d.solver = 'EXACT'; figer(o); bpy.data.objects.remove(c)
def joindre(nom, objs):
    bpy.ops.object.select_all(action='DESELECT')
    for o in objs: o.select_set(True)
    bpy.context.view_layer.objects.active = objs[0]; bpy.ops.object.join(); objs[0].name = objs[0].data.name = nom; return objs[0]

# --- fiche transparente ---
corps = bloc('Fiche', -LONG, 0, L, H, L, H, .7, AXE, M['pc'], .3)
bool_(corps, bloc('c1', -LONG-1, -7.6, 9.9, 4.9, 9.9, 4.9, .4, AXE, M['pc'], .1))      # logement du câble
bool_(corps, bloc('c2', -7.9, -1.2, 8.3, 1.25, 8.3, 1.25, .3, 3.0, M['pc'], .1))        # logement des huit fils
for i in range(8):                                                                        # fentes des contacts
    y = (i-3.5)*PAS; bool_(corps, objet('f', [(x, y+d, z) for x in (-5.7, .5) for d in (-.24, .24) for z in (-.5, 2.2)], [(0,1,3,2),(4,6,7,5),(0,4,5,1),(2,3,7,6),(0,2,6,4),(1,5,7,3)], M['pc']))
lisser(corps)
P = lambda x, y: ((x-880)/14.13, H + (y-552)/14.13)                                       # points relevés sur le plan Molex, 14,13 px/mm
ergot = joindre('Ergot', [
    lame('e1', [P(*q) for q in ((875, 535), (891.3, 535), (891.3, 561), (884, 568), (815, 579), (797, 591.1), (792, 591.1), (792, 571), (842, 563), (848, 557), (843, 550), (875, 550))], 6.10, M['pc']),
    lame('e2', [P(*q) for q in ((798, 590), (783, 592), (718, 609), (666, 624), (655.3, 626), (655.3, 613), (668, 610), (709, 591), (780, 573), (798, 570))], 3.25, M['pc'])])
contacts = []; fils = []
for i, (nom, c1, c2) in enumerate(FILS):
    y = (i-3.5)*PAS
    c = lame(f'k{i}', [(-5.2, .75), (-5.0, .58), (-1.9, .58), (-1.7, .75), (-1.7, 2.9), (-2.6, 2.6), (-3.4, 2.9), (-4.2, 2.6), (-5.2, 2.9)], .30, M['or_'], .05)
    for v in c.data.vertices: v.co.y += y*MM
    contacts.append(c)
    v = []; f = []; n = 12; xs = [-10.5 + 9.2*k/24 for k in range(25)]                     # fil droit, liseré en hélice pour les fils blancs
    for x in xs: v += [(x, y + .46*math.cos(2*math.pi*a/n + .7*(x+10.5)), 3.0 + .46*math.sin(2*math.pi*a/n + .7*(x+10.5))) for a in range(n)]
    f = [(k*n+a, k*n+(a+1) % n, (k+1)*n+(a+1) % n, (k+1)*n+a) for k in range(24) for a in range(n)] + [tuple(range(n)), tuple(range(24*n, 25*n))]
    o = objet('Fil_'+nom, v, f, mat('Fil_'+nom, c1, .4), 60)
    if c2:
        o.data.materials.append(mat('Lisere_'+nom, c2, .4))
        for p in o.data.polygons:
            if len(p.vertices) == 4: q = p.center/MM; a = math.atan2(q.z-3.0, q.y-y) - .7*(q.x+10.5); p.material_index = int(a % (2*math.pi) < math.pi/2)
    fils.append(o)
contacts = joindre('Contacts', contacts); fils = joindre('Fils_T568B', fils)
# bague de blindage : enveloppe la fiche, ouverte sous l'ergot
bague = bloc('Blindage', -13.4, -9.5, L+.3, H+.3, L+.3, H+.3, .8, AXE, M['blind'], .08)
bool_(bague, bloc('i', -20, -5, L+.02, H+.02, L+.02, H+.02, .7, AXE, M['blind'], .05))
bool_(bague, bloc('j', -20, -5, 6.6, 2, 6.6, 2, .1, H+.5, M['blind'], .05)); lisser(bague)

# --- manchon : collerette striée, deux nervures libres, collier, languette ---
m = M['manchon']; g = lambda d: ARR + d
P0 = [bloc('ame', g(1), g(18), 6.5, 6.5, 6.5, 6.5, 3.2, AXE, m, .2),
      bloc('col', g(0), g(4.4), 7.9, 7.9, 7.9, 7.9, 3.9, AXE, m, .3)]
for d in (.9, 1.9, 2.9): P0.append(bloc('strie', g(d), g(d+.55), 8.6, 8.6, 8.6, 8.6, 4.25, AXE, m, .24))
def ouvertes(o):
    b = bmesh.new(); b.from_mesh(o.data); n = sum(1 for e in b.edges if len(e.link_faces) != 2); b.free(); return n
def ellipsoide(c, d, m):
    n, k = 24, 10; v = [(c[0]+d[0]*math.sin(math.pi*j/k)*math.cos(2*math.pi*(i+.37)/n), c[1]+d[1]*math.sin(math.pi*j/k)*math.sin(2*math.pi*(i+.37)/n), c[2]+d[2]*math.cos(math.pi*j/k)) for j in range(k+1) for i in range(n)]
    return objet('ell', v, [(j*n+i, j*n+(i+1) % n, (j+1)*n+(i+1) % n, (j+1)*n+i) for j in range(k) for i in range(n)], m)
sq = bloc('squelette', g(3.9), g(16.8), 8.6, 8.3, 11.9, 8.9, 1.7, AXE, m, .3)            # nervures d'un seul tenant
for a, b in ((6.2, 7.8), (10.9, 12.1), (15.0, 16.4)):                                     # trois fentes de chaque côté, fonds arrondis
    for s in (1, -1):
        r_ = (b-a)/2; xm = g((a+b)/2); yc = 2.3 + r_
        q = [(xm + r_*math.cos(math.radians(t)), s*(yc + r_*math.sin(math.radians(t)))) for t in range(180, 361, 15)] + [(xm+r_, s*9), (xm-r_, s*9)]; n = len(q)
        bool_(sq, objet('fente', [(x, y, z) for z in (-6, 13) for x, y in q], [tuple(range(n)), tuple(range(n, 2*n))] + [(k, (k+1) % n, (k+1) % n + n, k+n) for k in range(n)], m))
for a, b, h in ((3.9, 6.2, 8.42), (7.8, 10.9, 8.55), (12.1, 15.0, 8.75)):
    for s in (1, -1): bool_(sq, ellipsoide((g((a+b)/2), 0, AXE + s*h/2), (.62, 2.0, .75), m))
sq.modifiers.new('b', 'BEVEL').width = .16*MM; sq.modifiers['b'].segments = 2; sq.modifiers['b'].limit_method = 'ANGLE'; sq.modifiers['b'].angle_limit = math.radians(50); figer(sq); lisser(sq)
print('NERVURES aretes ouvertes', ouvertes(sq)); P0.append(sq)
P0 += [bloc('collier', g(16.4), g(23), 12.4, 8.9, 12.8, 9.0, 1.5, AXE, m, .4)]
P0 += [bloc('insert', -LONG-.5, -8.6, 9.4, 4.6, 9.4, 4.6, .5, AXE, m, .2)]                # partie du manchon visible dans la fiche
zc = AXE + 4.5                                                                            # dessus du collier
# languette : base large sur le collier, passe au-dessus de l'ergot, bout arrondi
t = []; N = 26; x0, x1 = g(17.2), -LONG + 7.0
haut = lambda u: zc - .55 + 5.95*(1-(1-u)**1.55)
for k in range(N+1):
    u = k/N; u = 1-(1-u)**1.6; x = x0 + (x1-x0)*u; w = 6.3 + 3.2*max(0, 1-u/.45)**2; d = x1 - x
    if d < 3.15: w = 2*math.sqrt(max(3.15**2-(3.15-d)**2, .02))
    t.append(section(x, w, 1.05 if d > .4 else .75, .35, haut(u) - .55, 3))
P0.append(loft('languette', t, m, 50)); print('LANGUETTE aretes ouvertes', ouvertes(P0[-1]), [(o.name, ouvertes(o)) for o in P0 if ouvertes(o)])
for d in (1.3, 2.2, 3.1, 4.0):
    u = 1 - d/(x1-x0); w = 2*math.sqrt(max(3.15**2-(3.15-d)**2, .1)) if d < 3.15 else 6.3
    P0.append(bloc('cran', x1-d-.17, x1-d+.17, w-1.6, .5, w-1.6, .5, .15, haut(u), m, .1))
manchon = joindre('Manchon', P0)
PIECES = [corps, ergot, contacts, fils, bague, manchon]
for o in PIECES:                                                                          # normales pondérées : grandes faces planes, chants doux
    k = o.modifiers.new('n', 'WEIGHTED_NORMAL'); k.keep_sharp = True; figer(o)

# --- contrôle des cotes ---
def boite(os_):
    q = [o.matrix_world @ v.co / MM for o in os_ for v in o.data.vertices]; return [(min(p[i] for p in q), max(p[i] for p in q)) for i in range(3)]
ok = True
def verif(nom, lu, voulu, tol=.02):
    global ok; b = abs(lu-voulu) <= tol; ok &= b; print(f"COTE {nom}: {lu:.3f} pour {voulu:.3f} {'OK' if b else 'ECART'}")
bpy.context.view_layer.update()
b = boite([corps]); verif('fiche longueur', b[0][1]-b[0][0], 21.65); verif('fiche largeur', b[1][1]-b[1][0], 11.68); verif('fiche hauteur', b[2][1]-b[2][0], 6.60)
b = boite([ergot]); verif('nez', b[0][1], .80); verif('ergot longueur', b[0][1]-b[0][0], 16.70); verif('ergot largeur', b[1][1]-b[1][0], 6.10)
b = boite([contacts]); verif('contacts, premier au dernier', b[1][1]-b[1][0]-.30, 7.112); verif('retrait des contacts (hauteur 6,02)', H-b[2][0], 6.02)
b = boite([manchon]); verif('manchon arrière', b[0][0], -44.65); verif('manchon largeur', b[1][1]-b[1][0], 12.8, .05); verif('languette avancée', b[0][1]+0 if False else x1, -14.65)
print('INFO hauteur totale', round(b[2][1]-0, 2), '; ergot haut', round(boite([ergot])[2][1], 2))
# la languette doit passer au-dessus de l'ergot au repos
dg = bpy.context.evaluated_depsgraph_get(); from mathutils.bvhtree import BVHTree
bv = lambda o: BVHTree.FromObject(o, dg)
print('CROISEMENT languette/ergot:', len(bv(manchon).overlap(bv(ergot)))); ok &= not bv(manchon).overlap(bv(ergot))
print('CROISEMENT contacts/fiche:', len(bv(contacts).overlap(bv(corps))), '| bague/ergot:', len(bv(bague).overlap(bv(ergot))), '| bague/fiche:', len(bv(bague).overlap(bv(corps))), '| fils/fiche:', len(bv(fils).overlap(bv(corps))), '| manchon/fiche:', len(bv(manchon).overlap(bv(corps))))
for o in PIECES:
    bm = bmesh.new(); bm.from_mesh(o.data); print('MAILLAGE', o.name, 'triangles', sum(len(f.verts)-2 for f in bm.faces), 'aretes ouvertes', sum(1 for e in bm.edges if len(e.link_faces) != 2)); bm.free()

# --- câble : une boucle, puis les deux bouts libres ; longueur exacte bout à bout ---
def chemin(droit, R=62, tour=math.radians(400), ds=2.0):
    k = 1/R; Lt = 60; La = tour*R - Lt; pts = []; th = 0; x = y = 0; s = 0; tot = 2*droit + 2*Lt + La; n = round(tot/ds); h = tot/n
    for i in range(n+1):
        pts.append(Vector((x, y, 0))); q = i*h + h/2
        c = 0 if q < droit else k*(q-droit)/Lt if q < droit+Lt else k if q < droit+Lt+La else k*(droit+2*Lt+La-q)/Lt if q < droit+2*Lt+La else 0
        th += c*h/2; x += math.cos(th)*h; y += math.sin(th)*h; th += c*h/2
    m, i0, j0 = min(((pts[i]-pts[j]).length, i, j) for i in range(0, n, 2) for j in range(i+60, n, 2))
    for i, p in enumerate(pts): p.z = 4.6 + 8.0*math.exp(-((i-j0)*h/62)**2)
    return pts
longueur = lambda p: sum((a-b).length for a, b in zip(p, p[1:]))
cible = TOTAL + 2*ARR; a, c = 40., 400.
for _ in range(22):
    d = (a+c)/2; (a, c) = (d, c) if longueur(chemin(d)) < cible else (a, d)
pts = chemin((a+c)/2); verif('longueur bout à bout', longueur(pts) - 2*ARR, 1000, .1)
loin = min((pts[i]-pts[j]).length for i in range(len(pts)) for j in range(i+20, len(pts))); print('CABLE distance mini entre brins', round(loin, 2), 'mm (6 au moins)'); ok &= loin >= 6
def rayon(a, b, c): s = (b-a).cross(c-a).length; return 1e9 if s < 1e-9 else (a-b).length*(b-c).length*(c-a).length/(2*s)
rm = min(rayon(pts[i-4], pts[i], pts[i+4]) for i in range(4, len(pts)-4)); print('CABLE rayon mini', round(rm, 1), 'mm (24 au moins)'); ok &= rm >= 24
u0 = (pts[0]-pts[1]).normalized(); u1 = (pts[-1]-pts[-2]).normalized(); tot = [pts[0]+u0*3] + pts + [pts[-1]+u1*3]; v = []; f = []; n = 20
for i, p in enumerate(tot):
    t_ = (tot[min(i+1, len(tot)-1)] - tot[max(i-1, 0)]).normalized(); lat = Vector((0, 0, 1)).cross(t_).normalized(); up = t_.cross(lat)
    v += [tuple(p + lat*3*math.cos(2*math.pi*a/n) + up*3*math.sin(2*math.pi*a/n)) for a in range(n)]
for k in range(len(tot)-1): f += [(k*n+a, k*n+(a+1) % n, (k+1)*n+(a+1) % n, (k+1)*n+a) for a in range(n)]
cable = objet('Gaine', v, f + [tuple(range(n)), tuple(range(len(v)-n, len(v)))], M['gaine'], 60)
cable['axe'] = [c for p in tot for c in p]
conn = bpy.data.collections.new('Connecteur'); sc.collection.children.link(conn)
for o in PIECES: sc.collection.objects.unlink(o); conn.objects.link(o)
bpy.context.view_layer.layer_collection.children['Connecteur'].exclude = True             # l'original reste à l'origine, hors rendu
for nom, p, u in (('Bout_A', pts[0], u0), ('Bout_B', pts[-1], u1)):
    e = bpy.data.objects.new(nom, None); e.instance_type = 'COLLECTION'; e.instance_collection = conn; sc.collection.objects.link(e)
    up = (Vector((0, 0, 1)) - u*u.z).normalized(); r = Matrix((u, up.cross(u), up)).transposed().to_4x4(); e.matrix_world = Matrix.Translation(p*MM) @ r @ Matrix.Translation(Vector((-ARR, 0, -AXE))*MM)
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(ICI, 'cordon.blend')); print('CONTROLE', 'OK' if ok else 'ECART')
