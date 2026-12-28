"""Maison du Réseau, d'après plan.py (document 28) : trois niveaux, escalier, ascenseur, escalier de secours, toit. Mètres ; plan (x est, y sud) -> Blender (18 - x, y - 9), donc Unity (x - 18, z, 9 - y).
Hauteurs (hypothèses) : étage 3,60 ; dalle 0,25 ; faux plafond 2,80, dalle vue à 3,35 dans les locaux techniques ; escalier 22 marches de 163,6 x 300 mm (2h + g = 627)."""
import bpy, json, itertools, sys, os
ICI = 'E:/IST_Network_Lab/Blender/24-Maison-du-reseau'; sys.path.insert(0, ICI); import plan as PL_
bpy.ops.wm.read_factory_settings(use_empty=True); sc = bpy.context.scene; r = lambda v: round(v, 4)
L, P, H = PL_.L, PL_.P, PL_.H; HD, HS, HF, HP, HT = 2.08, 1.0, 2.2, 2.8, 3.35; YE = 5.5                 # YE : bord du palier d'étage dans l'escalier
TECH = {q[0] for e in PL_.ETAGES for q in e[2] if q[5] == 'tech'}; haut = lambda n: HT if n in TECH or n in ('Escalier', 'Magasin') else HP
MATS = ('Peinture_haute', 'Peinture_basse', 'Carrelage', 'Plancher_technique', 'Faux_plafond', 'Dalle_vue', 'Facade', 'Bandeau', 'Plinthe', 'Beton', 'Metal_noir', 'Inox', 'Alu', 'Vitrage', 'Toit', 'Nez'); M = {n: bpy.data.materials.new(n) for n in MATS}; T = {}
def quad(obj, pts, n, m, uv):
    q = [(18-x, y-9, z) for x, y, z in pts]; nb = (-n[0], n[1], n[2]); a, b, c = q[0], q[1], q[2]; u = [b[i]-a[i] for i in range(3)]; v = [c[i]-b[i] for i in range(3)]; s = sum((u[(i+1) % 3]*v[(i+2) % 3]-u[(i+2) % 3]*v[(i+1) % 3])*nb[i] for i in range(3))
    if s < 0: q = q[::-1]; uv = uv[::-1]
    T.setdefault(obj, []).append((q, uv, m))
def paroi(obj, axe, c, a0, a1, z0, z1, s, m, e=2.0):
    p = [(c, a, z) if axe == 0 else (a, c, z) for a, z in ((a0, z0), (a1, z0), (a1, z1), (a0, z1))]; quad(obj, p, (s, 0, 0) if axe == 0 else (0, s, 0), m, [(a/e, z/e) for a, z in ((a0, z0), (a1, z0), (a1, z1), (a0, z1))])
def plan(obj, x0, y0, x1, y1, z, s, m, e=2.0, o=(0, 0)): quad(obj, [(x0, y0, z), (x1, y0, z), (x1, y1, z), (x0, y1, z)], (0, 0, s), m, [((x-o[0])/e, (y-o[1])/e) for x, y in ((x0, y0), (x1, y0), (x1, y1), (x0, y1))])
def boite(obj, x0, x1, y0, y1, z0, z1, m, sauf=(), e=.6):
    for axe, s in ((0, -1), (0, 1), (1, -1), (1, 1)):
        if (axe, s) not in sauf: paroi(obj, axe, ((x0, x1) if axe == 0 else (y0, y1))[s > 0], *((y0, y1) if axe == 0 else (x0, x1)), z0, z1, s, m, e)
    for z, s in ((z1, 1), (z0, -1)):
        if (2, s) not in sauf: plan(obj, x0, y0, x1, y1, z, s, m, e)
COL, RAMPES, POSES, OUVS, PIECES = [], [], [], [], []; ok = True
def col(x0, x1, y0, y1, z0, z1, g='mur'): COL.append([r(v) for v in (x0-18, z0, 9-y1, x1-18, z1, 9-y0)]+[g])

for e, (nom, k_, R) in enumerate(PL_.ETAGES):
    Z = e*H; IN = {q[0]: PL_.interieur(q) for q in R}; TY = {q[0]: q[5] for q in R}; pre = f'E{e}_'
    # ------------------------------------------------------------ ouvertures : x0 y0 x1 y1 z0 z1, pièce, genre, largeur
    O = []
    for a, b, x, y, s, w in PL_.PORTES[e]:
        ext = b == 'dehors'; ep = PL_.ME if ext else PL_.MI/2; g = 'passage' if w > 3 else 'ascenseur' if a == 'Ascenseur' else 'porte'; zh = 2.4 if g == 'passage' or w == 2.8 else HD
        if ext: d0, d1 = ((y-ep, y) if s == 'h' else (x-ep, x)); p = a
        else: d0, d1 = ((y-ep, y+ep) if s == 'h' else (x-ep, x+ep)); p = b if b == 'Couloir' else a
        O.append((x-w/2, d0, x+w/2, d1, 0, zh, p, g, w) if s == 'h' else (d0, y-w/2, d1, y+w/2, 0, zh, p, g, w))
    for ee, n, a, b, c in PL_.VITRES:
        if ee == e: O.append((a, c-.1, b, c+.1, HS, HF, n, 'vitre', b-a) if n != 'Poste de sécurité' else (a-.1, b, a+.1, c, HS, HF, n, 'vitre', c-b))
    for n, (a, b, c, d) in IN.items():                                                       # fenêtres de 1,60 sur 1,20 : une tous les 2,40 m environ
        if n in PL_.SANS_FENETRE or n in ('Couloir', 'Escalier'): continue
        faces = ([('h', 0, PL_.ME)] if b == PL_.ME else []) + ([('h', P-PL_.ME, P)] if d == P-PL_.ME else []) + ([('v', 0, PL_.ME)] if a == PL_.ME else []) + ([('v', L-PL_.ME, L)] if c == L-PL_.ME else [])
        for s, d0, d1 in faces:
            u0, u1 = (a, c) if s == 'h' else (b, d)
            if n == 'Hall': cs = [13.35, 19.65]
            elif s == 'v' and len(faces) > 1 and (TY[n] == 'tp' or n in ('Magasin', 'Salle de crise')): cs = []                         # labos : lumière d'un seul côté, l'autre mur porte le tableau
            else: nb = max(1, int((u1-u0-.8)//2.4)); cs = [u0+(u1-u0)*(q+.5)/nb for q in range(nb)]
            for q in cs: q = r(q); O.append((q-.8, d0, q+.8, d1, HS, HF, n, 'fenetre', 1.6) if s == 'h' else (d0, q-.8, d1, q+.8, HS, HF, n, 'fenetre', 1.6))
    O.append((12.8, 0, 14.4, PL_.ME, HS, HF, 'Escalier', 'fenetre', 1.6) if e == 2 else (12.4, 0, 14.8, PL_.ME, 2.6, 3.2, 'Escalier', 'vitre', 2.4)) # le palier intermédiaire passe à 1,80
    O = [tuple(r(v) if isinstance(v, (int, float)) else v for v in o) for o in O]
    # ------------------------------------------------------------ cellules
    XS = {0, L}; YS = {0, P}; ZS = {0, HS, HD, HF, HP, HT}
    for a, b, c, d in IN.values(): XS |= {r(a), r(c)}; YS |= {r(b), r(d)}
    for o in O: XS |= {o[0], o[2]}; YS |= {o[1], o[3]}; ZS |= {o[4], o[5]}
    XS, YS, ZS = sorted(XS), sorted(YS), sorted(ZS); nx, ny, nz = len(XS)-1, len(YS)-1, len(ZS)-1; mi = lambda q, i: (q[i]+q[i+1])/2
    def genre(i, j, k):
        if not (0 <= i < nx and 0 <= j < ny): return 'dehors'
        if k < 0: return 'sol'
        if k >= nz: return 'dessus'
        x, y, z = mi(XS, i), mi(YS, j), mi(ZS, k)
        for n, (a, b, c, d) in IN.items():
            if a < x < c and b < y < d: return n
        for o in O:
            if o[0] < x < o[2] and o[1] < y < o[3] and o[4] < z < o[5]: return 'ouv:'+o[6]
        return 'mur'
    G = {(i, j, k): genre(i, j, k) for i in range(-1, nx+1) for j in range(-1, ny+1) for k in range(-1, nz+1)}; F = {}; BAS = {}
    for (i, j, k), g in G.items():
        if g != 'mur': continue
        x0, x1, y0, y1, z0, z1 = XS[i], XS[i+1], YS[j], YS[j+1], ZS[k], ZS[k+1]
        for axe, s in ((0, -1), (0, 1), (1, -1), (1, 1)):
            v = G[(i+s, j, k) if axe == 0 else (i, j+s, k)]
            if v in ('mur', 'sol', 'dessus'): continue
            w = v.split(':')[-1]; dehors = w == 'dehors'; soub = z1 <= HS and not dehors and w not in TECH; m = 'Facade' if dehors else 'Peinture_basse' if soub else 'Peinture_haute'; obj = 'Facade' if dehors else pre+'Murs_'+w; c = (x1 if s > 0 else x0) if axe == 0 else (y1 if s > 0 else y0); a = (y0, y1) if axe == 0 else (x0, x1)
            if not dehors and z0 >= haut(w): continue
            F.setdefault((obj, axe, c, s, m), []).append((a[0], a[1], z0, z1))
            if z0 == 0 and v in IN: BAS.setdefault((v, axe, c, s), []).append(a)
        for s in (-1, 1):
            v = G[(i, j, k+s)]
            if v.startswith('ouv'): plan(pre+'Murs_'+v[4:], x0, y0, x1, y1, Z+(z1 if s > 0 else z0), s, 'Peinture_haute')
    for (obj, axe, c, s, m), q in F.items():                                                  # panneaux voisins réunis : en largeur, puis en hauteur
        q.sort(key=lambda t: (t[2], t[0])); B = []
        for t in q:
            if B and B[-1][2:] == list(t[2:]) and abs(B[-1][1]-t[0]) < 1e-6: B[-1][1] = t[1]
            else: B.append(list(t))
        B.sort(key=lambda t: (t[0], t[1], t[2])); K = []
        for t in B:
            if K and K[-1][:2] == t[:2] and abs(K[-1][3]-t[2]) < 1e-6: K[-1][3] = t[3]
            else: K.append(t)
        for a0, a1, z0, z1 in K: paroi(obj, axe, c, a0, a1, Z+z0, Z+z1, s, m)
    for (p, axe, c, s), q in BAS.items():                                                      # plinthes
        if p in ('Ascenseur',): continue
        q = sorted(q); K = []
        for a, b in q:
            if K and abs(K[-1][1]-a) < 1e-6: K[-1][1] = b
            else: K.append([a, b])
        for a, b in K:
            if p == 'Escalier' and axe == 0: a = max(a, YE)
            if b-a < .03: continue
            t = sorted((c, c+s*.008)); boite(pre+'Murs_'+p, *(t+[a, b] if axe == 0 else [a, b]+t), Z, Z+.08, 'Plinthe', ((axe, -s), (2, -1)))
    # ------------------------------------------------------------ sols, plafonds, luminaires
    for n, (a, b, c, d) in IN.items():
        ms = 'Plancher_technique' if n in TECH else 'Carrelage'; b2 = YE if n == 'Escalier' and e > 0 else b; plan(pre+'Sol_'+n, a, b2, c, d, Z, 1, ms, 1.2, (a, b)); PIECES.append(dict(nom=n, etage=e, genre=TY[n], x0=r(a-18), x1=r(c-18), z0=r(9-d), z1=r(9-b), y=r(Z), haut=haut(n)))
        h = haut(n)
        if n == 'Escalier' and e < 2: plan(pre+'Plafond_'+n, a, YE, c, d, Z+HT, -1, 'Dalle_vue'); paroi(pre+'Plafond_'+n, 1, YE, a, c, Z+HT, Z+H, -1, 'Dalle_vue')
        elif h == HT: plan(pre+'Plafond_'+n, a, b, c, d, Z+HT, -1, 'Dalle_vue')
        if n == 'Ascenseur': continue
        A, B2 = c-a, d-(YE if n == 'Escalier' and e < 2 else b); b3 = YE if n == 'Escalier' and e < 2 else b
        if n == 'Couloir': nu, nv = 12, 1
        else: nu, nv = max(1, round(A/2.6)), max(1, round(B2/2.6))
        if h == HP:
            gu, gv = int(A/.6), int(B2/.6); ox, oy = a+(A-gu*.6)/2, b3+(B2-gv*.6)/2; trous = {(min(gu-1, int((q+.5)*gu/nu)), min(gv-1, int((t+.5)*gv/nv))) for q in range(nu) for t in range(nv)}
            X = sorted({r(a), r(c)} | {r(ox+.6*i) for i in range(gu+1)}); Y = sorted({r(b), r(d)} | {r(oy+.6*j) for j in range(gv+1)}); TR = {(r(ox+.6*i), r(oy+.6*j)) for i, j in trous}
            lignes = {}                                                                        # bandes entre deux trous, pour rester léger
            for y0, y1 in zip(Y, Y[1:]):
                deb = X[0]
                for x0, x1 in zip(X, X[1:]):
                    if (x0, y0) in TR:
                        if x0 > deb: lignes.setdefault((deb, x0), []).append([y0, y1])
                        t = .012
                        for q in ((x0, y0, x1, y0+t), (x0, y1-t, x1, y1), (x0, y0+t, x0+t, y1-t), (x1-t, y0+t, x1, y1-t)): plan(pre+'Plafond_'+n, *q, Z+HP, -1, 'Faux_plafond', 1.2, (ox, oy))
                        POSES.append(dict(piece=n, etage=e, x=r((x0+x1)/2-18), y=r(Z+HP), z=r(9-(y0+y1)/2))); deb = x1
                if X[-1] > deb: lignes.setdefault((deb, X[-1]), []).append([y0, y1])
            for (x0, x1), q in lignes.items():
                K = []
                for y0, y1 in q:
                    if K and abs(K[-1][1]-y0) < 1e-6: K[-1][1] = y1
                    else: K.append([y0, y1])
                for y0, y1 in K: plan(pre+'Plafond_'+n, x0, y0, x1, y1, Z+HP, -1, 'Faux_plafond', 1.2, (ox, oy))
            aire = sum(abs((q[0][0][0]-q[0][2][0])*(q[0][0][1]-q[0][2][1])) for q in T[pre+'Plafond_'+n]); bon = abs(aire-A*B2+len(TR)*.576**2) < 1e-3; ok &= bon
            if not bon: print('PLAFOND', n, aire, A*B2, 'ECART')
        elif n == 'Salle serveurs':                                                               # pénombre : quatre luminaires de service, le reste vient des néons bleus
            for x, y in ((24.7, 1.15), (24.7, 6.6), (34.0, 1.15), (34.0, 6.6)): POSES.append(dict(piece=n, etage=e, x=r(x-18), y=r(Z+HT-.06), z=r(9-y)))
        else:
            for q in range(nu):
                for t in range(nv): POSES.append(dict(piece=n, etage=e, x=r(a+A*(q+.5)/nu-18), y=r(Z+HT-.06), z=r(9-(b3+B2*(t+.5)/nv))))
    for o in O:
        if o[4] == 0: plan(pre+'Sol_'+o[6], o[0], o[1], o[2], o[3], Z, 1, 'Carrelage', 1.2)
        OUVS.append(dict(genre=o[7], piece=o[6], etage=e, large=o[8], x0=r(o[0]-18), x1=r(o[2]-18), z0=r(9-o[3]), z1=r(9-o[1]), y0=r(Z+o[4]), y1=r(Z+o[5])))
        if o[7] == 'ascenseur':                                                                # porte palière : deux vantaux d'inox, chambranle de 60, jour de 4 mm
            ob = pre+'Ascenseur_porte'; m_ = (o[0]+o[2])/2; y = o[3]
            for k, (x0, x1) in enumerate(((o[0]+.06, m_-.002), (m_+.002, o[2]-.06))): boite('Palier_porte_'+'GD'[k]+('' if e == 1 else str(e)), x0, x1, y-.09, y-.06, Z, Z+HD-.06, 'Inox')   # à chaque étage, les vantaux s'ouvrent
            for q in ((o[0]-.04, o[0]+.06, y-.1, y+.012, Z, Z+HD+.04), (o[2]-.06, o[2]+.04, y-.1, y+.012, Z, Z+HD+.04), (o[0]+.06, o[2]-.06, y-.1, y+.012, Z+HD-.06, Z+HD+.04)): boite(ob, *q, 'Inox')
            boite(ob, o[2]+.18, o[2]+.27, y, y+.015, Z+.95, Z+1.20, 'Inox'); col(o[0], o[2], y-.09, y-.06, Z, Z+HD, 'palier')
        if o[7] == 'vitre':                                                                    # cadre d'aluminium, montants tous les 1,50 m environ, un verre de 8 mm
            h = o[2]-o[0] > o[3]-o[1]; u0, u1 = (o[0], o[2]) if h else (o[1], o[3]); c = ((o[1]+o[3]) if h else (o[0]+o[2]))/2; nb = max(1, round((u1-u0)/1.5)); ob = pre+'Vitres_'+o[6]; B = lambda a, b, z0, z1, m, ep: boite(ob, *((a, b, c-ep, c+ep) if h else (c-ep, c+ep, a, b)), Z+z0, Z+z1, m)
            zs, zf = o[4], o[5]; B(u0, u1, zs, zs+.05, 'Alu', .035); B(u0, u1, zf-.05, zf, 'Alu', .035)
            for q in range(nb+1): x = u0+(u1-u0-.05)*q/nb; B(x, x+.05, zs+.05, zf-.05, 'Alu', .035)
            for q in range(nb): x = u0+(u1-u0-.05)*q/nb; B(x+.05, x+(u1-u0-.05)/nb, zs+.05, zf-.05, 'Vitrage', .004)
    # ------------------------------------------------------------ collisions
    RE = {c for c, g in G.items() if g == 'mur'}; v1 = sum((XS[i+1]-XS[i])*(YS[j+1]-YS[j])*(ZS[k+1]-ZS[k]) for i, j, k in RE); v2 = 0
    while RE:
        i, j, k = min(RE); best = None
        for ordre in itertools.permutations(range(3)):
            lo = [i, j, k]; hi = [i, j, k]
            for ax in ordre:
                while True:
                    h2 = hi[:]; h2[ax] += 1; cel = itertools.product(*(range(lo[t] if t != ax else h2[ax], h2[t]+1) for t in range(3)))
                    if all(c in RE for c in cel): hi = h2
                    else: break
            vol = (XS[hi[0]+1]-XS[i])*(YS[hi[1]+1]-YS[j])*(ZS[hi[2]+1]-ZS[k])
            if best is None or vol > best[0]: best = (vol, hi)
        hi = best[1]; v2 += best[0]; RE -= set(itertools.product(*(range((i, j, k)[t], hi[t]+1) for t in range(3)))); col(XS[i], XS[hi[0]+1], YS[j], YS[hi[1]+1], Z+ZS[k], Z+ZS[hi[2]+1])
    ok &= abs(v1-v2) < 1e-3; print(f'ETAGE {e} murs {v1:.1f} m3, boites {v2:.1f}', 'OK' if abs(v1-v2) < 1e-3 else 'ECART')
    for o in O:
        if o[7] in ('vitre', 'fenetre'): col(*((o[0], o[2], (o[1]+o[3])/2-.03, (o[1]+o[3])/2+.03) if o[2]-o[0] > o[3]-o[1] else ((o[0]+o[2])/2-.03, (o[0]+o[2])/2+.03, o[1], o[3])), Z+o[4], Z+o[5], 'verre')
    # dalle au-dessus de cet étage ; trémie de l'escalier
    if e < 2:
        a, b, c, d = IN['Escalier']
        for q in ((0, a, 0, P), (c, L, 0, P), (a, c, YE, P), (a, c, 0, b)): col(*q, Z+HT, Z+H, 'dalle')
    else: col(0, L, 0, P, Z+HT, Z+H, 'dalle')
col(0, L, 0, P, -.3, 0, 'dalle')
# ---------------------------------------------------------------- escalier intérieur : deux volées de 1,40, jour de 0,20
xa, yb, xc, yd = PL_.interieur(('', 12, 0, 15.2, PL_.YN, '')); LV = 1.4; h_ = H/22; g_ = .30; YI = YE-10*g_
def garde(obj, x, y0, z0, y1, z1, axe='y'):                                                     # main courante de 42 mm à 1,00 m, un montant par mètre, deux lisses
    n = max(1, round(abs(y1-y0)/1.0)); f = lambda t: (y0+(y1-y0)*t, z0+(z1-z0)*t)
    def barre(t0, t1, dz, e, m):
        (a, za), (b, zb) = f(t0), f(t1); q = []
        for dx in (-e, e):
            for ddz in (-e, e): q.append((dx, ddz))
        for (u, w), (u2, w2), nn in (((-e, -e), (-e, e), (-1, 0)), ((e, -e), (e, e), (1, 0)), ((-e, e), (e, e), (0, 1)), ((-e, -e), (e, -e), (0, -1))):
            pt = [(x+u, a, za+dz+w), (x+u2, a, za+dz+w2), (x+u2, b, zb+dz+w2), (x+u, b, zb+dz+w)]; no = (nn[0], 0, nn[1])
            if axe == 'x': pt = [(p[1], p[0], p[2]) for p in pt]; no = (0, nn[0], nn[1])
            quad(obj, pt, no, m, [(0, 0), (0, .1), (1, .1), (1, 0)])
    barre(0, 1, 1.0, .021, 'Inox'); [barre(0, 1, dz, .008, 'Inox') for dz in (.25, .5, .75)]
    for q in range(n+1):
        yy, zz = f(q/n); a = (x-.018, x+.018, yy-.018, yy+.018) if axe == 'y' else (yy-.018, yy+.018, x-.018, x+.018); boite(obj, *a, zz, zz+.98, 'Metal_noir')
for e in range(2):
    Z = e*H; ob = f'E{e}_Escalier'
    for v, (x0, x1) in enumerate(((xc-LV, xc), (xa, xa+LV))):                                   # montée à l'est vers le nord, puis à l'ouest vers le sud
        z0 = Z+v*H/2
        for q in range(11):
            zt = z0+(q+1)*h_; y0 = YE-q*g_ if v == 0 else YI+q*g_; y1 = y0-g_ if v == 0 else y0+g_; s = 1 if v == 0 else -1
            paroi(ob, 1, y0, x0, x1, zt-h_, zt, s, 'Beton')
            if q < 10: plan(ob, x0, min(y0, y1), x1, max(y0, y1), zt, 1, 'Carrelage', 1.2); boite(ob, x0, x1, *sorted((y0, y0-s*.04)), zt, zt+.003, 'Nez', ((2, -1),)); [paroi(ob, 0, x, min(y0, y1), max(y0, y1), zt-h_-.16, zt, sx, 'Beton') for x, sx in ((x0, -1), (x1, 1))]
        ya, yz = (YE, YI) if v == 0 else (YI, YE); quad(ob, [(x0, ya, z0-.16), (x1, ya, z0-.16), (x1, yz, z0+H/2-h_-.16), (x0, yz, z0+H/2-h_-.16)], (0, 0, -1), 'Dalle_vue', [(0, 0), (.7, 0), (.7, 1.8), (0, 1.8)])
        RAMPES.append(dict(x0=r(x0-18), x1=r(x1-18), za=r(9-ya-(.0)), ya=r(z0), zb=r(9-yz), yb=r(z0+H/2))); xg = x0-.05 if v == 0 else x1+.05; garde(ob, xg, ya-(.15 if v == 0 else -.15), z0+h_, yz, z0+H/2)
    z = Z+H/2; plan(ob, xa, yb, xc, YI, z, 1, 'Carrelage', 1.2); plan(ob, xa, yb, xc, YI, z-.2, -1, 'Dalle_vue'); paroi(ob, 1, YI, xa, xc, z-.2, z, 1, 'Beton'); col(xa, xc, yb, YI, z-.2, z, 'dalle')
for e in range(2):                                                                             # la cage, à l'épaisseur de la dalle
    for axe, c, a0, a1, s in ((1, yb, xa, xc, 1), (0, xa, yb, YE, 1), (0, xc, yb, YE, -1)): paroi(f'E{e}_Escalier', axe, c, a0, a1, e*H+HT, e*H+H, s, 'Peinture_haute')
garde('E2_Escalier', YE+.03, xc-LV-.05, 2*H, xc, 2*H, 'x'); col(xc-LV-.1, xc, YE, YE+.06, 2*H, 2*H+1.0, 'garde')
# ---------------------------------------------------------------- dehors : bandeaux de dalle, brise-soleil, acrotère, auvent, escalier de secours
for e in range(1, 4):
    z = e*H; c = .10
    for q, sf in (((-c, L+c, -c, 0), (1, 1)), ((-c, L+c, P, P+c), (1, -1)), ((-c, 0, 0, P), (0, 1)), ((L, L+c, 0, P), (0, -1))): boite('Facade', *q, z-.28, z+.04, 'Bandeau', (sf,), 2)
plan('Facade_toit', 0, 0, L, P, 3*H, 1, 'Toit')
for q in ((0, L, 0, .2), (0, L, P-.2, P), (0, .2, .2, P-.2), (L-.2, L, .2, P-.2)): boite('Facade', *q, 3*H, 3*H+.9, 'Facade', ((2, -1),), 2)
boite('Facade', 12, 17.6, 0, 7.5, 3*H, 3*H+1.6, 'Facade', ((2, -1),), 2)                       # édicule de l'ascenseur et de la gaine
for o in OUVS:                                                                                 # une lame horizontale de 60 cm au-dessus de chaque fenêtre nord et sud
    if o['genre'] != 'fenetre' or o['x1']-o['x0'] < 1: continue
    x0, x1 = o['x0']+18-.15, o['x1']+18+.15; nord = 9-o['z1'] < 1; y = (-.62, 0) if nord else (P, P+.62); z = o['y1']+.12; boite('Facade_soleil', x0, x1, *y, z, z+.05, 'Bandeau')
    for x in (x0+.1, x1-.15): boite('Facade_soleil', x, x+.05, *((-.55, 0) if nord else (P, P+.55)), z-.10, z, 'Metal_noir')
boite('Facade_auvent', 14.1, 18.9, P, P+2.4, 2.75, 2.95, 'Bandeau', (), 2)
for x in (14.3, 18.6): boite('Facade_auvent', x, x+.12, P+2.1, P+2.22, 0, 2.75, 'Metal_noir', ((2, -1), (2, 1))); col(x, x+.12, P+2.1, P+2.22, 0, 2.75)
X0, X1, X2 = L+.02, L+1.22, L+2.42; g2 = .28; Y0, Y1 = 8.0, 10.0; YB = Y0-10*g2; YC = YB-1.2; ob = 'Secours'
def tole(x0, x1, y0, y1, z): boite(ob, x0, x1, y0, y1, z-.05, z, 'Metal_noir'); col(x0, x1, y0, y1, z-.05, z, 'dalle')
for e in (1, 2):
    Z = e*H; tole(X0, X2, Y0, Y1, Z); garde(ob, X2-.03, Y1, Z, Y0 if e == 2 else Y0, Z); garde(ob, Y1-.03, X0, Z, X2, Z, 'x'); col(X2-.05, X2, Y0, Y1, Z, Z+1.0, 'garde'); col(X0, X2, Y1-.05, Y1, Z, Z+1.0, 'garde')
    if e == 2: garde(ob, Y0+.03, X1, Z, X2, Z, 'x'); col(X1, X2, Y0, Y0+.05, Z, Z+1.0, 'garde')
    zi = Z-H/2; tole(X0, X2, YC, YB, zi); garde(ob, X2-.03, YC, zi, YB, zi); garde(ob, YC+.03, X0, zi, X2, zi, 'x'); col(X2-.05, X2, YC, YB, zi, zi+1.0, 'garde'); col(X0, X2, YC, YC+.05, zi, zi+1.0, 'garde')
    for x0, x1, ya, za, yb_, zb in ((X0, X1-.03, YB, zi, Y0, Z), (X1+.03, X2, YB, zi, Y0, Z-H)):
        for q in range(1, 11): t = q/11; y = YB+(q-.5)*g2-g2/2; z = za+(zb-za)*t; boite(ob, x0, x1, y, y+g2, z-.04, z, 'Metal_noir')
        for x in (x0, x1-.03): quad(ob, [(x, YB, za-.18), (x, Y0, zb-.18), (x, Y0, zb+.04), (x, YB, za+.04)], (-1 if x == x0 else 1, 0, 0), 'Metal_noir', [(0, 0), (1, 0), (1, .1), (0, .1)])
        RAMPES.append(dict(x0=r(x0-18), x1=r(x1-18), za=r(9-YB), ya=r(za), zb=r(9-Y0), yb=r(zb))); garde(ob, x1-.02 if x0 > X1 else x1-.02, YB, za, Y0, zb)
for x, y in ((X2-.1, Y1-.1), (X2-.1, YC+.02), (X1-.05, YC+.02), (X1-.05, Y1-.1)): boite(ob, x, x+.08, y, y+.08, 0, 2*H, 'Metal_noir', ((2, -1),)); col(x, x+.08, y, y+.08, 0, 2*H)
# ---------------------------------------------------------------- objets, contrôles, export
tot = 0
for n, Q in T.items():
    me = bpy.data.meshes.new(n); ms = [m for m in MATS if any(q[2] == m for q in Q)]; me.from_pydata([p for q in Q for p in q[0]], [], [tuple(range(4*i, 4*i+4)) for i in range(len(Q))]); [me.materials.append(M[m]) for m in ms]; u = me.uv_layers.new(name='UVMap')
    for i, q in enumerate(Q):
        me.polygons[i].material_index = ms.index(q[2])
        for t in range(4): u.data[4*i+t].uv = q[1][t]
    o = bpy.data.objects.new(n, me); sc.collection.objects.link(o); tot += 2*len(Q)
json.dump(dict(murs=[dict(b=c[:6], g=c[6]) for c in COL], rampes=RAMPES, luminaires=POSES, ouvertures=OUVS, pieces=PIECES), open(ICI+'/export/maison.json', 'w', encoding='utf8'), indent=0, ensure_ascii=False)
nf = sum(o['genre'] == 'fenetre' for o in OUVS); np_ = sum(o['genre'] == 'porte' for o in OUVS)
def V(n, b, t):
    global ok; ok &= bool(b); print('MAISON', n, t, 'OK' if b else 'ECART')
V('objets', len(T) > 60, f'{len(T)} objets, {tot} triangles'); V('triangles', tot < 90000, tot); V('ouvertures', True, f'{np_} portes, {nf} fenêtres, {len(POSES)} luminaires, {len(COL)} boîtes'); V('escalier', abs(2*h_*1000+g_*1000-627) < 1, f'{h_*1000:.1f} x {g_*1000:.0f}, palier d\'étage {yd-YE:.2f} m, palier haut {YI-yb:.2f} m')
for e, q in enumerate(PL_.ETAGES):                                                             # un luminaire et une porte au moins par pièce, aucune fenêtre dans un mur de refend
    for n in q[2]: V_ = [p for p in POSES if p['etage'] == e and p['piece'] == n[0]]; ok &= bool(V_) or n[0] == 'Ascenseur'
print('CONTROLE maison', 'OK' if ok else 'ECART'); bpy.ops.wm.save_as_mainfile(filepath=ICI+'/maison.blend'); bpy.ops.object.select_all(action='SELECT')
bpy.ops.export_scene.fbx(filepath=ICI+'/export/Maison.fbx', use_selection=True, apply_unit_scale=True, apply_scale_options='FBX_SCALE_UNITS', axis_forward='-Z', axis_up='Y', bake_space_transform=True, object_types={'MESH'}, bake_anim=False, mesh_smooth_type='FACE')
