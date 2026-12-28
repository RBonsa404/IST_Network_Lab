"""Cordon croisé StarTech 45CROSS3RD, d'après la fiche 15 validée. Cotes en mm, scène en mètres.
Repère du connecteur : X vers l'avant de la fiche (face avant à x=0), Y largeur, Z hauteur (ergot en haut, contacts en bas).
Manchon et languette : cotes calculées depuis la photo officielle, prise de vue retrouvée d'après les cotes de la fiche RJ45."""
import bpy, bmesh, math, os, sys
from mathutils import Vector, Matrix
from mathutils.bvhtree import BVHTree
ICI = os.path.dirname(os.path.abspath(__file__)); MM = .001
L, H, LONG, NEZ = 11.68, 6.60, 21.65, .80            # fiche [MX]
PAS, D_GAINE, TOTAL = 1.016, 5.5, 914.0             # contacts, gaine, longueur bout à bout
AV, ARR = -20.9, -32.2; AXE = H / 2                    # manchon, de l'avant à l'arrière
bpy.ops.wm.read_factory_settings(use_empty=True)
sc = bpy.context.scene; sc.unit_settings.system = 'METRIC'; sc.unit_settings.scale_length = 1

def lin(c): return tuple(((v/255+.055)/1.055)**2.4 if v > 10 else v/255/12.92 for v in c) + (1,)
def mat(nom, rvb, rug=.45, metal=0, trans=0, ior=1.5):
    m = bpy.data.materials.new(nom); m.use_nodes = True; p = next(n for n in m.node_tree.nodes if n.type == 'BSDF_PRINCIPLED')
    p.inputs['Base Color'].default_value = lin(rvb); p.inputs['Roughness'].default_value = rug; p.inputs['Metallic'].default_value = metal
    p.inputs['Transmission Weight'].default_value = trans; p.inputs['IOR'].default_value = ior; m.diffuse_color = lin(rvb); return m
M = dict(gaine=mat('Gaine_PVC_rouge', (226, 34, 28), .40), manchon=mat('Manchon_rouge', (224, 28, 24), .42),
         pc=mat('Polycarbonate', (250, 252, 255), .04, 0, 1, 1.585), or_=mat('Contacts_dores', (232, 190, 105), .22, 1))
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
bool_(corps, bloc('cn', -.8, 1, 14, 3, 14, 3, .05, 5.16+1.5, M['pc'], .02))              # nez abaissé à 5,16 mm, lu sur la photo
bool_(corps, bloc('c1', -LONG-1, -7.6, 10.5, 5.3, 10.5, 5.3, .5, AXE, M['pc'], .1))      # logement du câble
bool_(corps, bloc('c2', -7.9, -1.2, 8.3, 1.25, 8.3, 1.25, .3, 3.0, M['pc'], .1))        # logement des huit fils
for i in range(8):                                                                        # fentes des contacts
    y = (i-3.5)*PAS; bool_(corps, objet('f', [(x, y+d, z) for x in (-5.7, .5) for d in (-.24, .24) for z in (-.5, 2.2)], [(0,1,3,2),(4,6,7,5),(0,4,5,1),(2,3,7,6),(0,2,6,4),(1,5,7,3)], M['pc']))
lisser(corps)
P = lambda x, y: ((x-880)/14.13, H + (y-552)/14.13)                                       # points relevés sur le plan Molex, 14,13 px/mm
ergot = joindre('Ergot', [
    lame('e1', [P(*q) for q in ((875, 535), (891.3, 535), (891.3, 561), (884, 568), (815, 579), (797, 591.1), (792, 591.1), (792, 571), (842, 563), (848, 557), (843, 550), (875, 550))], 6.10, M['pc']),
    lame('e2', [P(*q) for q in ((798, 590), (783, 592), (718, 609), (666, 624), (655.3, 626), (655.3, 613), (668, 610), (709, 591), (780, 573), (798, 570))], 3.25, M['pc'])])
contacts = []
for i in range(8):
    y = (i-3.5)*PAS
    c = lame(f'k{i}', [(-5.2, .75), (-5.0, .58), (-1.9, .58), (-1.7, .75), (-1.7, 2.9), (-2.6, 2.6), (-3.4, 2.9), (-4.2, 2.6), (-5.2, 2.9)], .30, M['or_'], .05)
    for v in c.data.vertices: v.co.y += y*MM
    contacts.append(c)
contacts = joindre('Contacts', contacts)
teinte = lambda n, c: bpy.data.materials.get(n) or mat(n, c, .4)
def faisceau(norme, ordre):
    fils = []
    for i, k in enumerate(ordre):
        nom, c1, c2 = FILS[k]; y = (i-3.5)*PAS
        v = []; f = []; n = 12; xs = [-10.5 + 9.2*k/24 for k in range(25)]                     # fil droit, liseré en hélice pour les fils blancs
        for x in xs: v += [(x, y + .46*math.cos(2*math.pi*a/n + .7*(x+10.5)), 3.0 + .46*math.sin(2*math.pi*a/n + .7*(x+10.5))) for a in range(n)]
        f = [(k*n+a, k*n+(a+1) % n, (k+1)*n+(a+1) % n, (k+1)*n+a) for k in range(24) for a in range(n)] + [tuple(range(n)), tuple(range(24*n, 25*n))]
        o = objet('Fil_'+nom+norme, v, f, teinte('Fil_'+nom, c1), 60)
        if c2:
            o.data.materials.append(teinte('Lisere_'+nom, c2))
            for p in o.data.polygons:
                if len(p.vertices) == 4: q = p.center/MM; a = math.atan2(q.z-3.0, q.y-y) - .7*(q.x+10.5); p.material_index = int(a % (2*math.pi) < math.pi/2)
        fils.append(o)
    return joindre('Fils_'+norme, fils)
fils = faisceau('T568A', (2, 5, 0, 3, 4, 1, 6, 7)); filsB = faisceau('T568B', range(8))   # croisé : 1-3 et 2-6 échangés
def ouvertes(o):
    b = bmesh.new(); b.from_mesh(o.data); n = sum(1 for e in b.edges if len(e.link_faces) != 2); b.free(); return n
# --- manchon : collier, quatre nervures, bande de flanc, languette percée ---
m = M['manchon']
def larg(x): return 12.1 if x > -23.9 else 11.6
def haut_(x): t = (x-ARR)/(AV-ARR); return 8.2 + .9*t, 3.35 + .5*t                        # hauteur et centre
def tranche(nom, x0, x1, d=0, b=.2, r=2.3):
    (h0, c0), (h1, c1) = haut_(x0), haut_(x1); return bloc(nom, x0, x1, larg(x0)-2*d, h0-2*d, larg(x1)-2*d, h1-2*d, r-d*.6, (c0+c1)/2, m, b)
collier = tranche('collier', -23.8, AV, 0, .25)
bool_(collier, bloc('v', -22.6, -19, 9.6, 2.6, 9.6, 2.6, .5, 6.62+1.3, m, .1))             # creux sous la languette
bool_(collier, bloc('v', -LONG-.05, -19, L+.04, H+.04, L+.04, H+.04, .7, AXE, m, .02)); lisser(collier)   # la fiche s'y loge
P0 = [collier, tranche('ame', -31.8, -23.3, 1.4, .1)]
for a, b in ((-25.7, -24.8), (-27.6, -26.7), (-29.5, -28.6), (ARR, -30.5)): P0.append(tranche('nervure', a, b, 0, .22))
for c_ in (-5.43, 5.43):                                                                  # joues de l'arche, de chaque côté
    j_ = lame('joue', [(AV, 6.68), (AV, 9.45), (-22.6, 7.7), (-23.5, 6.9), (-23.5, 5.5), (-21.75, 5.5), (-21.75, 6.68)], 1.2, m, .15)
    for q_ in j_.data.vertices: q_.co.y += c_*MM
    P0.append(j_)
P0.append(bloc('bande', -31.6, -23.4, 11.3, 1.0, 11.3, 1.0, .1, 3.8, m, .08))
P0.append(bloc('insert', -LONG-.6, -10.2, 10.35, 5.15, 10.35, 4.6, 1.0, AXE, M['gaine'], .4))    # gaine aplatie visible dans la fiche
# languette : part du collier en arche, monte au-dessus de l'ergot, bout rond percé
def interp(t, x):
    for (a, p), (b, q) in zip(t, t[1:]):
        if a <= x <= b: k = (x-a)/(b-a); k = k*k*(3-2*k); return p + (q-p)*k
    return t[0][1] if x < t[0][0] else t[-1][1]
BOUT = -13.2; RB = 3.3
def demi(x):
    d = BOUT - x
    return math.sqrt(max(RB**2-(RB-d)**2, .02)) if d < RB else interp([(-23.6, 5.6), (-20.9, 6.03), (-20.2, 5.5), (-18.7, 4.35), (-17.3, 3.3), (BOUT, 3.3)], x)
AXEZ = [(-23.6, 8.35), (-22.6, 9.0), (-21.2, 10.9), (-19.9, 12.7), (-18.7, 13.75), (-17.0, 14.25), (BOUT, 14.5)]
def spl(x):                                                                               # courbe lisse passant par les points
    t = AXEZ; x = min(max(x, t[0][0]), t[-1][0]); i = next(k for k in range(len(t)-1) if x <= t[k+1][0]); g = lambda k: (t[min(k+1, len(t)-1)][1]-t[max(k-1, 0)][1])/(t[min(k+1, len(t)-1)][0]-t[max(k-1, 0)][0])
    h = t[i+1][0]-t[i][0]; u = (x-t[i][0])/h; return (2*u**3-3*u*u+1)*t[i][1] + (u**3-2*u*u+u)*h*g(i) + (-2*u**3+3*u*u)*t[i+1][1] + (u**3-u*u)*h*g(i+1)
chute = lambda x: interp([(-23.6, 1.8), (-20.9, 1.7), (-18.5, .15), (BOUT, 0)], x)
bombe = lambda x: interp([(-23.6, 5), (-20.9, 5), (-18.7, 2.5), (BOUT, 2.5)], x)
xs = [-23.6 + (BOUT-RB+23.6)*k/26 for k in range(26)] + [BOUT-RB*(1-math.sin(math.pi/2*k/14)) for k in range(15)]; nv = 32; v = []; f = []; EP = 1.45
for x in xs:
    w = demi(x); pt = (spl(x+.01)-spl(x-.01))/.02; c = 1/math.sqrt(1+pt*pt)
    for cote in (0, 1):
        for k in range(nv+1):
            q = math.sin(math.pi/2*(-1 + 2*k/nv)); z = spl(x) - chute(x)*abs(q)**bombe(x); v.append((x + (pt*c*EP if cote else 0), w*q, z - (c*EP if cote else 0)))
n = 2*(nv+1); A = lambda i, cote, k: i*n + cote*(nv+1) + k
for i in range(len(xs)-1):
    for k in range(nv): f += [(A(i,0,k), A(i,0,k+1), A(i+1,0,k+1), A(i+1,0,k)), (A(i,1,k), A(i+1,1,k), A(i+1,1,k+1), A(i,1,k+1))]
    for k in (0, nv): f.append((A(i,0,k), A(i+1,0,k), A(i+1,1,k), A(i,1,k)))
for i in (0, len(xs)-1):
    for k in range(nv): f.append((A(i,0,k), A(i,0,k+1), A(i,1,k+1), A(i,1,k)))
lang = objet('languette', v, f, m, 50)
g_ = [(-16.45 + .85*math.cos(math.radians(t)), .85*math.sin(math.radians(t))) for t in range(-110, 111, 20)] + [(-18.1, 0)]; n = len(g_)   # trou en goutte
bool_(lang, objet('t', [(x, y, z) for z in (10, 17) for x, y in g_], [tuple(range(n)), tuple(range(n, 2*n))] + [(k, (k+1) % n, (k+1) % n + n, k+n) for k in range(n)], m))
bool_(lang, bloc('v', -LONG-.05, -8, L+.04, H+.04, L+.04, H+.04, .7, AXE, m, .02))       # rien ne traverse la fiche
lang.modifiers.new('b', 'BEVEL').width = .14*MM; lang.modifiers['b'].segments = 2; lang.modifiers['b'].limit_method = 'ANGLE'; lang.modifiers['b'].angle_limit = math.radians(50); figer(lang); lisser(lang, 50); P0.append(lang)
for o_ in P0: print('TOUCHE', o_.name, len(BVHTree.FromObject(o_, bpy.context.evaluated_depsgraph_get()).overlap(BVHTree.FromObject(corps, bpy.context.evaluated_depsgraph_get()))))
print('MANCHON aretes ouvertes', [(o.name, ouvertes(o)) for o in P0 if ouvertes(o)]); manchon = joindre('Manchon', P0)
# lettres « BON » en relief sur l'ergot
t = bpy.data.curves.new('BON', 'FONT'); t.body = 'BON'; t.size = 2.3*MM; t.extrude = .06*MM; t.align_x = 'CENTER'; t.align_y = 'CENTER'; t.resolution_u = 3
o = bpy.data.objects.new('BON', t); sc.collection.objects.link(o); (xa, za), (xb, zb) = P(718, 609), P(783, 592); p_ = Vector((xa-xb, 0, za-zb)).normalized(); hy = Vector((0, -1, 0)); k = .62
o.matrix_world = Matrix.Translation(Vector((xb+(xa-xb)*k, 0, zb+(za-zb)*k))*MM) @ Matrix((p_, hy, p_.cross(hy))).transposed().to_4x4(); bpy.context.view_layer.update()
dg = bpy.context.evaluated_depsgraph_get(); me = bpy.data.meshes.new_from_object(o.evaluated_get(dg)); me.transform(o.matrix_world); bpy.data.objects.remove(o); lettres = bpy.data.objects.new('Lettres_BON', me); sc.collection.objects.link(lettres); b = bmesh.new(); b.from_mesh(me); bmesh.ops.remove_doubles(b, verts=b.verts, dist=1e-7); bmesh.ops.recalc_face_normals(b, faces=b.faces); b.to_mesh(me); b.free(); me.materials.clear(); me.materials.append(M['pc'])
PIECES = [corps, ergot, lettres, contacts, fils, filsB, manchon]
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
b = boite([manchon]); verif('manchon arrière', b[0][0], ARR); verif('manchon longueur', AV-ARR, 11.3); verif('manchon largeur', b[1][1]-b[1][0], 12.1, .05)
print('INFO manchon z', round(b[2][0], 2), round(b[2][1], 2), '; ergot haut', round(boite([ergot])[2][1], 2))
# la languette doit passer au-dessus de l'ergot au repos
dg = bpy.context.evaluated_depsgraph_get(); from mathutils.bvhtree import BVHTree
bv = lambda o: BVHTree.FromObject(o, dg)
print('CROISEMENT languette/ergot:', len(bv(manchon).overlap(bv(ergot)))); ok &= not bv(manchon).overlap(bv(ergot))
ok &= not bv(manchon).overlap(bv(corps)) and not bv(fils).overlap(bv(corps))
print('CROISEMENT contacts/fiche:', len(bv(contacts).overlap(bv(corps))), '| fils/fiche:', len(bv(fils).overlap(bv(corps))), '| manchon/fiche:', len(bv(manchon).overlap(bv(corps))))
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
    for i, p in enumerate(pts): p.z = 4.6 + 7.4*math.exp(-((i-j0)*h/62)**2)
    return pts
longueur = lambda p: sum((a-b).length for a, b in zip(p, p[1:]))
cible = TOTAL + 2*ARR; a, c = 40., 400.
for _ in range(22):
    d = (a+c)/2; (a, c) = (d, c) if longueur(chemin(d)) < cible else (a, d)
pts = chemin((a+c)/2); verif('longueur bout à bout', longueur(pts) - 2*ARR, TOTAL, .1)
loin = min((pts[i]-pts[j]).length for i in range(len(pts)) for j in range(i+20, len(pts))); print('CABLE distance mini entre brins', round(loin, 2), 'mm (5,7 au moins)'); ok &= loin >= 5.7
def rayon(a, b, c): s = (b-a).cross(c-a).length; return 1e9 if s < 1e-9 else (a-b).length*(b-c).length*(c-a).length/(2*s)
rm = min(rayon(pts[i-4], pts[i], pts[i+4]) for i in range(4, len(pts)-4)); print('CABLE rayon mini', round(rm, 1), 'mm (24 au moins)'); ok &= rm >= 24
u0 = (pts[0]-pts[1]).normalized(); u1 = (pts[-1]-pts[-2]).normalized(); tot = [pts[0]+u0*3] + pts + [pts[-1]+u1*3]; v = []; f = []; n = 24
rg = lambda i, a: D_GAINE/2 + .07*math.cos(2*(2*math.pi*a/n) + 2*math.pi*i*2/38) + .05*math.cos(3*(2*math.pi*a/n) - 2*math.pi*i*2/55)   # gaine un peu bosselée par les paires
for i, p in enumerate(tot):
    t_ = (tot[min(i+1, len(tot)-1)] - tot[max(i-1, 0)]).normalized(); lat = Vector((0, 0, 1)).cross(t_).normalized(); up = t_.cross(lat)
    v += [tuple(p + lat*rg(i, a)*math.cos(2*math.pi*a/n) + up*rg(i, a)*math.sin(2*math.pi*a/n)) for a in range(n)]
for k in range(len(tot)-1): f += [(k*n+a, k*n+(a+1) % n, (k+1)*n+(a+1) % n, (k+1)*n+a) for a in range(n)]
cable = objet('Gaine', v, f + [tuple(range(n)), tuple(range(len(v)-n, len(v)))], M['gaine'], 60)
cable['axe'] = [c for p in tot for c in p]
for lettre, autre in (('A', filsB), ('B', fils)):
    c = bpy.data.collections.new('Connecteur_'+lettre); sc.collection.children.link(c)
    for o in PIECES:
        if o is not autre: c.objects.link(o)
for o in PIECES: sc.collection.objects.unlink(o)
for l in 'AB': bpy.context.view_layer.layer_collection.children['Connecteur_'+l].exclude = True   # originaux à l'origine, hors rendu
for l, p, u in (('A', pts[0], u0), ('B', pts[-1], u1)):
    e = bpy.data.objects.new('Bout_'+l, None); e.instance_type = 'COLLECTION'; e.instance_collection = bpy.data.collections['Connecteur_'+l]; sc.collection.objects.link(e)
    up = (Vector((0, 0, 1)) - u*u.z).normalized(); r = Matrix((u, up.cross(u), up)).transposed().to_4x4(); e.matrix_world = Matrix.Translation(p*MM) @ r @ Matrix.Translation(Vector((-ARR, 0, -AXE))*MM)
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(ICI, 'croise.blend')); print('CONTROLE', 'OK' if ok else 'ECART')
