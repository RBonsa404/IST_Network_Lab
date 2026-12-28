"""Bâtiment du prologue d'après le plan 04 v1.0 : murs, sols, plafonds et plinthes. Mètres ; plan (x est, y sud) -> Blender (13 - x, y - 5), donc Unity (x - 13, z, 5 - y).
Hauteurs (hypothèses) : faux plafond 2,80 ; murs 3,20 ; soubassement 1,00 ; allège 1,00 ; portes 2,08 ; plinthe 80 x 8 mm."""
import bpy, json, os, itertools
ICI = 'E:/IST_Network_Lab/Blender/18-Batiment'; bpy.ops.wm.read_factory_settings(use_empty=True); sc = bpy.context.scene
P = dict(salle=(7, 1, 19, 9), hall=(0, 6, 4.8, 13), couloir=(5, 9.2, 24, 11.2), rangement=(19.2, 6, 20.8, 9), local=(21, 6, 24, 9), classe_a=(5, 11.4, 14.2, 17.2), classe_b=(14.4, 11.4, 24, 17.2)); HP, HM, HS, HD = 2.8, 3.2, 1.0, 2.08
# ouverture : x0 y0 x1 y1 z0 z1, pièce qui reçoit les tableaux, genre
OUV = [(7.3, 9, 8.7, 9.2, 0, HD, 'salle', 'porte'), (21.4, 9, 22.3, 9.2, 0, HD, 'local', 'porte'), (19.5, 9, 20.4, 9.2, 0, HD, 'rangement', 'porte'), (6, 11.2, 6.9, 11.4, 0, HD, 'couloir', 'porte'), (14.6, 11.2, 15.5, 11.4, 0, HD, 'couloir', 'porte'),
       (-.2, 9.5, 0, 10.9, 0, HD, 'hall', 'porte'), (4.8, 9.5, 5, 10.9, 0, 2.4, 'couloir', 'passage')] + [(x, .8, x+1.6, 1, HS, 2.2, 'salle', 'fenetre') for x in (8, 11, 14, 17)] + [(-.2, 6.5, 0, 8.1, HS, 2.2, 'hall', 'fenetre')] + [(x, 17.2, x+1.6, 17.4, HS, 2.2, 'classe_a' if x < 14 else 'classe_b', 'fenetre') for x in (6.2, 9, 11.8, 15.6, 18.4, 21.2)]
LUM = dict(salle=((7, 1.4), 20, 12, [(i, j) for i in (2, 7, 12, 17) for j in (1, 4, 7, 10)]), couloir=((5.2, 9.3), 31, 3, [(i, 1) for i in (2, 7, 12, 18, 23, 28)]), hall=((0, 6.2), 8, 11, [(i, j) for i in (1, 6) for j in (2, 8)]), rangement=((19.4, 6), 2, 5, [(0, 2)]), local=((21, 6), 5, 5, [(2, 2)]), classe_a=((5.1, 11.6), 15, 9, [(i, j) for i in (2, 7, 12) for j in (1, 4, 7)]), classe_b=((14.4, 11.6), 16, 9, [(i, j) for i in (2, 7, 12) for j in (1, 4, 7)]))
r = lambda v: round(v, 4); XS = set(); YS = set(); ZS = {0, HS, HP, HM}
for a, b, c, d in P.values(): XS |= {r(a), r(c), r(a-.2), r(c+.2)}; YS |= {r(b), r(d), r(b-.2), r(d+.2)}
for o in OUV: XS |= {r(o[0]), r(o[2])}; YS |= {r(o[1]), r(o[3])}; ZS |= {o[4], o[5]}
XS, YS, ZS = sorted(XS), sorted(YS), sorted(ZS); nx, ny, nz = len(XS)-1, len(YS)-1, len(ZS)-1; mi = lambda L, i: (L[i]+L[i+1])/2
def genre(i, j, k):
    if not (0 <= i < nx and 0 <= j < ny): return 'dehors'
    if k < 0: return 'sol'
    if k >= nz: return 'dessus'
    x, y, z = mi(XS, i), mi(YS, j), mi(ZS, k)
    for n, (a, b, c, d) in P.items():
        if a < x < c and b < y < d: return n
    for o in OUV:
        if o[0] < x < o[2] and o[1] < y < o[3] and o[4] < z < o[5]: return 'ouv:'+o[6]
    return 'mur' if any(a-.2 < x < c+.2 and b-.2 < y < d+.2 for a, b, c, d in P.values()) else 'dehors'
G = {(i, j, k): genre(i, j, k) for i in range(-1, nx+1) for j in range(-1, ny+1) for k in range(-1, nz+1)}
MATS = ('Peinture_haute', 'Peinture_basse', 'Carrelage', 'Faux_plafond', 'Facade', 'Plinthe'); M = {n: bpy.data.materials.new(n) for n in MATS}; T = {}   # objet -> quadrilatères (points, uv, matière)
def quad(obj, pts, n, m, uv):                                                               # points dans le repère du plan, retournés si besoin selon la normale voulue
    q = [(13-x, y-5, z) for x, y, z in pts]; nb = (-n[0], n[1], n[2]); a, b, c = q[0], q[1], q[2]; u = [b[i]-a[i] for i in range(3)]; v = [c[i]-b[i] for i in range(3)]; s = sum((u[(i+1) % 3]*v[(i+2) % 3]-u[(i+2) % 3]*v[(i+1) % 3])*nb[i] for i in range(3))
    if s < 0: q = q[::-1]; uv = uv[::-1]
    T.setdefault(obj, []).append((q, uv, m))
def paroi(obj, axe, c, a0, a1, z0, z1, s, m, e=2.0):                                        # plan vertical perpendiculaire à l'axe, normale s
    p = [(c, a, z) if axe == 0 else (a, c, z) for a, z in ((a0, z0), (a1, z0), (a1, z1), (a0, z1))]; quad(obj, p, (s, 0, 0) if axe == 0 else (0, s, 0), m, [(a/e, z/e) for a, z in ((a0, z0), (a1, z0), (a1, z1), (a0, z1))])
BAS = {}
for (i, j, k), g in G.items():
    if g != 'mur': continue
    x0, x1, y0, y1, z0, z1 = XS[i], XS[i+1], YS[j], YS[j+1], ZS[k], ZS[k+1]
    for axe, s in ((0, -1), (0, 1), (1, -1), (1, 1)):
        v = G[(i+s, j, k) if axe == 0 else (i, j+s, k)]
        if v in ('mur', 'sol', 'dessus'): continue
        w = v.split(':')[-1]; m = 'Facade' if w == 'dehors' else 'Peinture_basse' if z1 <= HS else 'Peinture_haute'; obj = 'Facade' if w == 'dehors' else 'Murs_'+w; c = (x1 if s > 0 else x0) if axe == 0 else (y1 if s > 0 else y0); a = (y0, y1) if axe == 0 else (x0, x1)
        if w != 'dehors' and z0 >= HP: continue                                             # caché par le faux plafond
        paroi(obj, axe, c, *a, z0, z1, s, m)
        if z0 == 0 and v in P: BAS.setdefault((v, axe, c, s), []).append(a)
    for s in (-1, 1):
        v = G[(i, j, k+s)]
        if v.startswith('ouv') or (v == 'dessus'):
            z = z1 if s > 0 else z0; obj = 'Facade' if v == 'dessus' else 'Murs_'+v[4:]; quad(obj, [(x0, y0, z), (x1, y0, z), (x1, y1, z), (x0, y1, z)], (0, 0, s), 'Facade' if v == 'dessus' else 'Peinture_haute', [(x/2, y/2) for x, y in ((x0, y0), (x1, y0), (x1, y1), (x0, y1))])
def boite(obj, x0, x1, y0, y1, z0, z1, m, sauf=()):
    for axe, s in ((0, -1), (0, 1), (1, -1), (1, 1)):
        if (axe, s) not in sauf: paroi(obj, axe, ((x0, x1) if axe == 0 else (y0, y1))[s > 0], *((y0, y1) if axe == 0 else (x0, x1)), z0, z1, s, m, .6)
    quad(obj, [(x0, y0, z1), (x1, y0, z1), (x1, y1, z1), (x0, y1, z1)], (0, 0, 1), m, [(x/.6, y/.6) for x, y in ((x0, y0), (x1, y0), (x1, y1), (x0, y1))])
for (i, j, k), g in G.items():                                                              # toit : dalle vue de dessus et de dessous
    if k == nz-1 and g != 'mur' and g != 'dehors':
        x0, x1, y0, y1 = XS[i], XS[i+1], YS[j], YS[j+1]
        for z, s in ((HM, 1), (HM-.15, -1)): quad('Facade', [(x0, y0, z), (x1, y0, z), (x1, y1, z), (x0, y1, z)], (0, 0, s), 'Facade', [(x/2, y/2) for x, y in ((x0, y0), (x1, y0), (x1, y1), (x0, y1))])
COL = []; PL = 0
for (p, axe, c, s), L in BAS.items():                                                       # plinthes : longueurs réunies, arrêtées au chambranle
    L = sorted(L); R = []
    for a, b in L:
        if R and abs(R[-1][1]-a) < 1e-6: R[-1][1] = b
        else: R.append([a, b])
    for a, b in R:
        for o in OUV:
            if o[7] == 'porte' and (o[0]-.01 <= c <= o[2]+.01 if axe == 0 else o[1]-.01 <= c <= o[3]+.01): u = (o[1], o[3]) if axe == 0 else (o[0], o[2]); a = a+.026 if abs(a-u[1]) < 1e-6 else a; b = b-.026 if abs(b-u[0]) < 1e-6 else b
        q = sorted((c, c+s*.008)); boite('Murs_'+p, *(q+[a, b] if axe == 0 else [a, b]+q), 0, .08, 'Plinthe', ((axe, -s),)); PL += b-a
for n, (a, b, c, d) in P.items():                                                           # sols : joints calés sur l'angle nord-ouest
    quad('Sol_'+n, [(a, b, 0), (c, b, 0), (c, d, 0), (a, d, 0)], (0, 0, 1), 'Carrelage', [((x-a)/1.2, (y-b)/1.2) for x, y in ((a, b), (c, b), (c, d), (a, d))])
for o in OUV:
    if o[4] == 0: p = P[o[6]]; quad('Sol_'+o[6], [(o[0], o[1], 0), (o[2], o[1], 0), (o[2], o[3], 0), (o[0], o[3], 0)], (0, 0, 1), 'Carrelage', [((x-p[0])/1.2, (y-p[1])/1.2) for x, y in ((o[0], o[1]), (o[2], o[1]), (o[2], o[3]), (o[0], o[3]))])
poses = []
for n, ((ox, oy), ni, nj, L) in LUM.items():                                                # plafonds : trame de 0,60, trou de 576 mm sous chaque luminaire
    a, b, c, d = P[n]; X = sorted({a, c} | {r(ox+.6*i) for i in range(ni+1)}); Y = sorted({b, d} | {r(oy+.6*j) for j in range(nj+1)}); trous = [(r(ox+.6*i), r(oy+.6*j)) for i, j in L]; UV = lambda x, y: ((x-ox)/1.2, (y-oy)/1.2)
    def dalle(x0, y0, x1, y1): quad('Plafond_'+n, [(x0, y0, HP), (x1, y0, HP), (x1, y1, HP), (x0, y1, HP)], (0, 0, -1), 'Faux_plafond', [UV(x, y) for x, y in ((x0, y0), (x1, y0), (x1, y1), (x0, y1))])
    for x0, x1 in zip(X, X[1:]):
        for y0, y1 in zip(Y, Y[1:]):
            if (r(x0), r(y0)) in trous: e = .012; dalle(x0, y0, x1, y0+e); dalle(x0, y1-e, x1, y1); dalle(x0, y0+e, x0+e, y1-e); dalle(x1-e, y0+e, x1, y1-e); poses.append(dict(piece=n, x=r((x0+x1)/2-13), z=r(5-(y0+y1)/2)))
            else: dalle(x0, y0, x1, y1)
tot = 0
for n, Q in T.items():
    me = bpy.data.meshes.new(n); ms = [m for m in MATS if any(q[2] == m for q in Q)]; me.from_pydata([p for q in Q for p in q[0]], [], [tuple(range(4*i, 4*i+4)) for i in range(len(Q))]); [me.materials.append(M[m]) for m in ms]; u = me.uv_layers.new(name='UVMap')
    for i, q in enumerate(Q):
        me.polygons[i].material_index = ms.index(q[2])
        for t in range(4): u.data[4*i+t].uv = q[1][t]
    o = bpy.data.objects.new(n, me); sc.collection.objects.link(o); tot += 2*len(Q); print('OBJET', n, 2*len(Q), ms)
# collisions : cellules pleines réunies en boîtes
RE = {c for c, g in G.items() if g == 'mur'}; bo = []
while RE:
    i, j, k = min(RE); a = i; best = None
    for ordre in itertools.permutations(range(3)):
        lo = [i, j, k]; hi = [i, j, k]
        for ax in ordre:
            while True:
                hi2 = hi[:]; hi2[ax] += 1; cel = [c for c in itertools.product(*(range(lo[t], hi2[t]+1) for t in range(3)))]
                if all(c in RE for c in cel): hi = hi2
                else: break
        vol = (XS[hi[0]+1]-XS[i])*(YS[hi[1]+1]-YS[j])*(ZS[hi[2]+1]-ZS[k])
        if best is None or vol > best[0]: best = (vol, hi)
    hi = best[1]; RE -= set(itertools.product(*(range((i, j, k)[t], hi[t]+1) for t in range(3)))); bo.append([r(v) for v in (XS[i]-13, ZS[k], 5-YS[hi[1]+1], XS[hi[0]+1]-13, ZS[hi[2]+1], 5-YS[j])])
json.dump(dict(murs=bo, luminaires=poses, ouvertures=[dict(genre=o[7], piece=o[6], x0=r(o[0]-13), x1=r(o[2]-13), z0=r(5-o[3]), z1=r(5-o[1]), y0=o[4], y1=o[5]) for o in OUV], pieces=[dict(nom=n, x0=a-13, x1=r(c-13), z0=r(5-d), z1=r(5-b)) for n, (a, b, c, d) in P.items()]), open(ICI+'/export/batiment.json', 'w'), indent=1)
ok = True
for n, (a, b, c, d) in P.items():                                                           # contrôle : aires au sol, au plafond et volume des murs
    aire = lambda o: sum(p.area for p in bpy.data.objects[o].data.polygons); rec = (c-a)*(d-b); s = sum((o[2]-o[0])*(o[3]-o[1]) for o in OUV if o[6] == n and o[4] == 0); t = len(LUM[n][3])*.576**2; b1 = abs(aire('Sol_'+n)-rec-s) < 1e-4; b2 = abs(aire('Plafond_'+n)-rec+t) < 1e-4; ok &= b1 and b2; print('AIRE', n, round(rec, 3), 'sol et plafond', 'OK' if b1 and b2 else 'ECART')
vol = sum((XS[i+1]-XS[i])*(YS[j+1]-YS[j])*(ZS[k+1]-ZS[k]) for (i, j, k), g in G.items() if g == 'mur'); vb = sum((b[3]-b[0])*(b[4]-b[1])*(b[5]-b[2]) for b in bo); ok &= abs(vol-vb) < 1e-3; print(f'MURS {vol:.3f} m3, boites {vb:.3f} m3, {len(bo)} boites ; plinthes {PL:.2f} m ; luminaires {len(poses)} ; triangles {tot}')
print('CONTROLE batiment', 'OK' if ok else 'ECART'); bpy.ops.wm.save_as_mainfile(filepath=ICI+'/batiment.blend'); bpy.ops.object.select_all(action='SELECT')
bpy.ops.export_scene.fbx(filepath=ICI+'/export/Batiment.fbx', use_selection=True, apply_unit_scale=True, apply_scale_options='FBX_SCALE_UNITS', axis_forward='-Z', axis_up='Y', bake_space_transform=True, object_types={'MESH'}, bake_anim=False, mesh_smooth_type='FACE')
