"""Équipements fixes de la Maison : chemins de câbles, câbles des postes, sanitaires, énergie, climatisation, extincteurs, sorties. Repère Unity (X est, Y haut, Z nord), mètres -> Blender (-X, -Z, Y).
Tout est dessiné par ce script. Dimensions usuelles (hypothèses) : chemin en fil soudé 300 x 54 mm, maille 100 x 50 ; cabines 1,10 x 1,50 m ; vasques à 0,86 m."""
import bpy, bmesh, json, math, os
from mathutils import Vector, Matrix
ICI = 'E:/IST_Network_Lab/Blender/24-Maison-du-reseau'; bpy.ops.wm.read_factory_settings(use_empty=True); H = 3.6; T = {}; COL = []; V3 = Vector
def ajoute(o, m, P, F, lisse=False): v, f, s = T.setdefault((o, m), ([], [], [])); k = len(v); v += [tuple(p) for p in P]; f += [tuple(k+i for i in q) for q in F]; s += [lisse]*len(F)
def boite(o, m, a, b, M=None):
    P = [V3((a[0] if i & 1 == 0 else b[0], a[1] if i & 2 == 0 else b[1], a[2] if i & 4 == 0 else b[2])) for i in range(8)]; ajoute(o, m, [M @ p for p in P] if M else P, [(0, 1, 3, 2), (4, 6, 7, 5), (0, 4, 5, 1), (2, 3, 7, 6), (0, 2, 6, 4), (1, 5, 7, 3)])
def col(a, b): COL.append(dict(b=[round(min(a[i], b[i]), 4) for i in range(3)]+[round(max(a[i], b[i]), 4) for i in range(3)], g='mur'))
def dur(o, m, a, b): boite(o, m, a, b); col(a, b)
def arrondi(pts, r=.03, n=3):                                                                     # coins remplacés par de petits arcs
    q = [V3(p) for p in pts]; L = [q[0]]
    for a, b, c in zip(q, q[1:], q[2:]):
        u, w = a-b, c-b; d = min(r, u.length*.48, w.length*.48); s, e = b+u.normalized()*d, b+w.normalized()*d; L += [(s*(1-t)+b*t)*(1-t)+(b*(1-t)+e*t)*t for t in [i/n for i in range(n+1)]]
    return L+[q[-1]]
def tube(o, m, pts, r, c=5, lisse=True):
    P, F = [], []; n1 = None
    for i, p in enumerate(pts):
        d = (pts[min(i+1, len(pts)-1)]-pts[max(i-1, 0)]).normalized(); n1 = (d.orthogonal() if n1 is None else n1-d*n1.dot(d)).normalized(); n2 = d.cross(n1); P += [p+(n1*math.cos(2*math.pi*k/c)+n2*math.sin(2*math.pi*k/c))*r for k in range(c)]
    n = len(pts); F = [(i*c+k, i*c+(k+1) % c, (i+1)*c+(k+1) % c, (i+1)*c+k) for i in range(n-1) for k in range(c)]+[tuple(range(c))[::-1], tuple((n-1)*c+k for k in range(c))]; ajoute(o, m, P, F, lisse)
def tour(o, m, ctr, prof, c=20, ex=1, ez=1):                                                       # profil (rayon, hauteur) fermé, tourné autour de Y
    n = len(prof); P = [V3((ctr[0]+r*ex*math.cos(2*math.pi*k/c), ctr[1]+y, ctr[2]+r*ez*math.sin(2*math.pi*k/c))) for r, y in prof for k in range(c)]; ajoute(o, m, P, [(i*c+k, i*c+(k+1) % c, (i+1) % n*c+(k+1) % c, (i+1) % n*c+k) for i in range(n) for k in range(c)], True)
mb = json.load(open(ICI+'/export/meubles.json', encoding='utf8')); SENS = dict(n=(0, 1), s=(0, -1), e=(1, 0), o=(-1, 0))
# ---------------------------------------------------------------- chemins de câbles
LZ = .3; f_ = .0024; nchem = 0
def fil(o, a, b): d = V3(b)-V3(a); L = [f_ if abs(d[i]) < 1e-6 else 0 for i in range(3)]; boite(o, 'Galva', [min(a[i], b[i])-L[i] for i in range(3)], [max(a[i], b[i])+L[i] for i in range(3)])
def chemin(o, axe, c, a0, a1, y, plaf, n=9):
    global nchem; nchem += 1; q = lambda t, h, w: (t, h, c+w) if axe == 'x' else (c+w, h, t)
    for w in [-.15+.05*i for i in range(7)]: fil(o, q(a0, y, w), q(a1, y, w))
    for w in (-.15, .15): [fil(o, q(a0, y+h, w), q(a1, y+h, w)) for h in (.027, .054)]
    t = a0+.05
    while t < a1: fil(o, q(t, y-.004, -.15), q(t, y-.004, .15)); [fil(o, q(t, y, w), q(t, y+.054, w)) for w in (-.154, .154)]; t += .1
    t = a0+.35
    while t < a1: [tube(o, 'Galva', [V3(q(t, y-.03, w)), V3(q(t, plaf, w))], .004, 5) for w in (-.18, .18)]; boite(o, 'Galva', [min(u, v) for u, v in zip(q(t-.02, y-.035, -.2), q(t+.02, y-.010, .2))], [max(u, v) for u, v in zip(q(t-.02, y-.035, -.2), q(t+.02, y-.010, .2))]); t += 1.5
    for k in range(n):                                                                           # câbles couchés dans le chemin
        w0 = -.115+.23*(k+.5)/n; L = []; t = a0; i = 0
        while t < a1-1e-6: L.append(V3(q(t, y+.0065+(.006 if k % 3 == 1 else 0), w0+.007*math.sin(i*1.7+k*2.1)))); t += .4; i += 1
        L.append(V3(q(a1, y+.0065, w0))); tube(o, ('Gaine_bleue', 'Gaine_bleue', 'Gaine_grise')[k % 3], L, .0031)
def descente(o, b, y, zc, n=6):                                                                  # du chemin au passage de câbles du toit de la baie
    e = b['e']*H; toit = e+1.991; boite(o, 'Noir', (b['x']-.12, toit, zc-.05), (b['x']+.12, toit+.012, zc+.05))
    for k in range(n): x = b['x']-.05+.02*k; tube(o, 'Gaine_bleue' if k % 3 else 'Gaine_grise', arrondi([(x-.32-.02*k, y+.016, zc-.03+.012*k), (x, y+.022, zc-.03+.012*k), (x+.004*math.sin(k), (y+toit)/2, zc-.02+.008*k), (x, toit+.004, zc-.02+.008*k)], .09, 4), .0031)
rangs = {}
for b in mb['baies']: rangs.setdefault((b['e'], b['piece'], b['z']), []).append(b)
BORD = {'Salle serveurs': (6.3, 15.0, 3.35), 'Labo réseau A': (-17.65, -7.65, 2.8), 'Labo réseau B': (-7.35, 2.85, 2.8), 'Arrivée opérateurs': (3.35, 7.05, 3.35)}
for (e, p, z), L in rangs.items():
    o = f'Chemins_{e}_{p}'; y = e*H+(2.35 if p.startswith('Labo') else 2.5); zc = z+(.22 if L[0]['v'] == 's' else -.22); x0, x1, pl = BORD.get(p, (-.25, 1.75, 3.35)); chemin(o, 'x', zc, x0, x1, y, e*H+pl); [descente(o, b, y, zc) for b in L]
chemin('Chemins_1_Salle serveurs', 'z', 6.6, 1.65, 7.3, H+2.62, H+3.35, 9); chemin('Chemins_0_Énergie', 'x', 8.35, 7.35, 12.25, 2.5, 3.35, 5)
# ---------------------------------------------------------------- câbles de chaque poste, passe-câble et boîte de sol
npo = 0
for m in mb['meubles']:
    if m['p'] != 'Poste': continue
    npo += 1; vx, vz = SENS[m['v']]; o = f"Cables_{m['e']}_{m['piece']}"; Y = m['e']*H; g = npo*.61
    def Lo(x, y, z): return V3((m['x']+vz*x+vx*z, Y+y, m['z']-vx*x+vz*z))
    def B(mt, a, b): p, q = Lo(*a), Lo(*b); boite(o, mt, [min(p[i], q[i]) for i in range(3)], [max(p[i], q[i]) for i in range(3)])
    def C(mt, r, *p, a=.025): tube(o, mt, arrondi([Lo(*q) for q in p], a, 3), r)
    w = lambda k: .008*math.sin(g+k*1.9); GX, GZ = .205, -.655
    p = Lo(GX, .7502, GZ); tour(o, 'Noir', p, [(.034, 0), (.034, .004), (.026, .004), (.026, .0005)], 14); tour(o, 'Noir', p, [(.026, .0004), (.001, .0004), (.001, .001), (.026, .001)], 10)
    B('Gaine_bleue', (.4205, .7745, -.624), (.4335, .7865, -.600)); C('Gaine_bleue', .0029, (.427, .7803, -.62), (.427, .778, -.665+w(0)), (.34, .7535, -.672+w(1)), (GX+.01, .7545, GZ), (GX+.008, .70, GZ))
    B('Noir', (.518, .810, -.632), (.546, .830, -.602)); C('Noir', .0038, (.532, .820, -.63), (.532, .800, -.668), (.50, .7545, -.684), (GX+.03, .7545, -.676+w(2)*.5), (GX-.004, .755, GZ), (GX-.006, .70, GZ))
    C('Noir', .0038, (-.02, .90, -.482), (-.01, .84, -.560), (.03, .7545, -.620+w(3)), (.13, .7545, -.645), (GX-.016, .755, GZ-.004), (GX-.014, .70, GZ))
    B('Noir', (.318, .759, -.628), (.346, .7705, -.602)); C('Noir', .0034, (-.10, .90, -.482), (-.09, .83, -.575), (-.03, .754, -.632), (.15, .754, -.618+w(4)*.5), (.27, .754, -.632), (.332, .7645, -.640), (.332, .7647, -.62))
    for k, (dep, mil) in enumerate((((-.03, .760, -.200), (.10, .753, -.235)), ((-.32, .762, -.180), (-.30, .753, -.262)))):
        d = .012*k; C('Noir', .0018, dep, mil, (.125+d, .753, -.262-.02*(1-k)), (.120+d, .753, -.42), (.128+d+w(5+k)*.6, .753, -.585), (.255, .7525, -.655+d), (.427, .757, -.655+d), (.427, .7655+.0083*k, -.625), (.427, .7655+.0083*k, -.602), a=.03)
    tube(o, 'Noir', [Lo(GX, .748, GZ), Lo(GX+.004, .55, GZ+.006*math.sin(g)), Lo(GX+.002, .25, GZ+.012*math.sin(g+1)), Lo(GX, .045, GZ)], .0155, 7)
    a, b = Lo(GX-.075, 0, GZ-.040), Lo(GX+.075, .048, GZ+.09); boite(o, 'Alu', [min(a[i], b[i]) for i in range(3)], [max(a[i], b[i]) for i in range(3)])
# ---------------------------------------------------------------- sanitaires
def cuvette(o, x, y, z):                                                                         # adossée au mur ouest, x : le mur
    n = 22; S = []
    for yy, l, cx, la in ((0, .115, .30, .095), (.10, .12, .31, .10), (.24, .16, .33, .13), (.36, .225, .355, .175), (.395, .23, .36, .18), (.395, .175, .365, .13), (.30, .13, .36, .10), (.20, .05, .34, .05)): S.append([V3((x+cx+l*math.cos(2*math.pi*k/n), y+yy, z+la*math.sin(2*math.pi*k/n))) for k in range(n)])
    P = [p for s in S for p in s]; ajoute(o, 'Porcelaine', P, [(i*n+k, i*n+(k+1) % n, (i+1)*n+(k+1) % n, (i+1)*n+k) for i in range(len(S)-1) for k in range(n)]+[tuple(range(n)), tuple((len(S)-1)*n+k for k in range(n))], True)
    tour(o, 'Blanc', (x+.36, y+.396, z), [(.235, 0), (.235, .018), (.165, .018), (.165, 0)], 24, 1, .79); boite(o, 'Porcelaine', (x+.005, y+.40, z-.18), (x+.165, y+.78, z+.18)); boite(o, 'Porcelaine', (x+.0, y+.78, z-.19), (x+.175, y+.805, z+.19)); boite(o, 'Porcelaine', (x+.01, y+.02, z-.09), (x+.22, y+.40, z+.09)); tour(o, 'Inox', (x+.085, y+.805, z), [(.022, 0), (.022, .006), (.001, .006), (.001, 0)], 14)
def sanitaires(e, x):
    o = f'Sanitaires_{e}'; y = e*H; Z0, w = 5.4, 1.1; col((x, y, 5.38), (x+1.5, y+2, 5.42)); xf = x+1.5
    for k in range(4): z = Z0+w*k-(.015 if k < 3 else .03); (boite if k else dur)(o, 'Stratifie', (x+.002, y+.15, z), (xf, y+2, z+.03)); boite(o, 'Inox', (xf-.05, y, z+.005), (xf-.025, y+.15, z+.025)); k and k < 3 and col((x, y, z), (xf, y+2, z+.03))
    for k in range(3):
        z = Z0+w*k; a, b = z+.025, z+w-.025; g = [.19, .19]; boite(o, 'Stratifie', (xf-.03, y+.15, a), (xf, y+2, a+.19)); boite(o, 'Stratifie', (xf-.03, y+.15, b-.19), (xf, y+2, b)); col((xf-.03, y, a), (xf, y+2, a+.19)); col((xf-.03, y, b-.19), (xf, y+2, b)); ang = (0, 78, 4)[k]
        M = Matrix.Translation(V3((xf-.015, y, a+.195))) @ Matrix.Rotation(-math.radians(ang), 4, 'Y'); boite(o, 'Porte_cabine', (-.015, .15, 0), (.015, 2, b-a-.39), M); boite(o, 'Inox', (.015, 1.0, b-a-.47), (.045, 1.03, b-a-.41), M); boite(o, 'Inox', (-.045, 1.0, b-a-.47), (-.015, 1.03, b-a-.41), M)
        if ang < 10: col((xf-.03, y, a+.19), (xf, y+2, b-.19))
        cuvette(o, x, y, z+w/2); col((x, y, z+w/2-.19), (x+.6, y+.42, z+w/2+.19)); tube(o, 'Inox', arrondi([(x+.55, y+.72, z+.06), (x+.55, y+.72, z+.10), (x+.68, y+.72, z+.10)], .01, 2), .006, 6); tube(o, 'Blanc', [V3((x+.56, y+.72, z+.10)), V3((x+.67, y+.72, z+.10))], .052, 14)
    za, zb = 2.3, 4.9; dur(o, 'Stratifie', (x+.002, y+.80, za), (x+.52, y+.84, zb)); boite(o, 'Stratifie', (x+.002, y+.62, za+.02), (x+.03, y+.80, zb-.02)); [boite(o, 'Inox', (x+.03, y+.76, q), (x+.46, y+.80, q+.03)) for q in (za+.1, (za+zb)/2, zb-.13)]; boite(o, 'Miroir', (x+.002, y+1.12, za+.1), (x+.008, y+1.92, zb-.1))
    for z in (za+.45, (za+zb)/2, zb-.45):
        tour(o, 'Porcelaine', (x+.28, y+.84, z), [(.12, 0), (.185, .06), (.205, .125), (.195, .128), (.17, .06), (.09, .02), (.02, .015), (.02, .002)], 26, .92, 1.12); tour(o, 'Inox', (x+.28, y+.855, z), [(.022, 0), (.022, .003), (.001, .003), (.001, 0)], 12)
        tube(o, 'Inox', arrondi([(x+.055, y+.84, z), (x+.055, y+1.05, z), (x+.20, y+1.05, z), (x+.20, y+1.00, z)], .04, 5), .011, 10); tube(o, 'Inox', [V3((x+.055, y+.95, z+.01)), V3((x+.055, y+.96, z+.07))], .006, 6); tube(o, 'Blanc', arrondi([(x+.28, y+.80, z), (x+.28, y+.58, z), (x+.20, y+.58, z), (x+.20, y+.66, z), (x+.03, y+.66, z)], .03, 4), .018, 9)
sanitaires(0, -10.9); sanitaires(2, 13.1)
# ---------------------------------------------------------------- énergie, climatisation, batteries
def armoire(o, a, b, face, m='Gris_armoire', portes=1, voy=(), grille=False):                       # face : 's' (vers -Z) ou 'e' (vers +X)
    dur(o, m, (a[0], a[1]+.1, a[2]), b); boite(o, 'Noir', (a[0]+.02, a[1], a[2]+.02), (b[0]-.02, a[1]+.1, b[2]-.02)); s = face == 's'; L = (b[0]-a[0]) if s else (b[2]-a[2]); w = L/portes
    def f(u0, u1, y0, y1, e0, e1, mt): boite(o, mt, *(((a[0]+u0, y0, a[2]-e1), (a[0]+u1, y1, a[2]-e0)) if s else ((b[0]+e0, y0, a[2]+u0), (b[0]+e1, y1, a[2]+u1))))
    for k in range(portes):
        f(w*k+.012, w*(k+1)-.012, a[1]+.115, b[1]-.015, 0, .014, m); f(w*(k+1)-.075, w*(k+1)-.050, a[1]+.95, a[1]+1.13, .014, .034, 'Noir')
        if grille: [f(w*k+.08, w*(k+1)-.12, a[1]+.25+.035*i, a[1]+.27+.035*i, .013, .0155, 'Noir') for i in range(16)]
    for u, y, mt in voy: f(u-.011, u+.011, a[1]+y-.011, a[1]+y+.011, .014, .022, mt)
    return f
o = 'Energie_0'; vv = [(.2, 1.7, 'Led_verte'), (.26, 1.7, 'Led_verte'), (.32, 1.7, 'Led_verte')]
for i in range(4): f = armoire(o, (8.0+.8*i, 0, 8.08), (8.8+.8*i, 2.0, 8.68), 's', voy=vv if i < 2 else ()); i < 3 and f(.45, .60, 1.62, 1.77, .014, .020, 'Ecran_noir')
f = armoire(o, (7.32, 0, 4.7), (8.17, 1.9, 5.5), 'e', 'Noir_armoire', 1, [(.55, 1.45, 'Led_verte')], True); f(.2, .45, 1.35, 1.52, .014, .018, 'Ecran_noir'); armoire(o, (7.32, 0, 3.85), (8.17, 1.9, 4.65), 'e', 'Noir_armoire', 1, (), True); armoire(o, (11.65, 0, 4.4), (12.28, 1.7, 5.4), 'w') if False else None
[armoire(o, (7.32, 0, 1.70+.95*i), (7.92, 1.8, 2.60+.95*i), 'e', 'Gris_armoire', 1, [(.2, 1.55, 'Led_verte')]) for i in range(2)]   # batteries
# ---------------------------------------------------------------- salle serveurs (d'après 03-References/Salle-serveurs : allée froide fermée, dalles perforées, chemin de fibres jaune)
import random; random.seed(20)
o = 'Serveurs_1'; XA, XB, ZA, ZB = 7.2, 15.0, 4.7, 5.9; HB = 1.991; XR = [(9.6, 9.9), (12.3, 12.6)]
for x0, x1 in XR:                                                                                # climatiseurs de rangée, 300 x 1070 x 1991 mm (fiche APC InRow RD)
    for za, zb, zf, s in ((3.63, 4.7, 4.7, 1), (5.9, 6.97, 5.9, -1)):
        dur('Clim_1', 'Noir_armoire', (x0+.002, H+.03, za), (x1-.002, H+HB, zb)); boite('Clim_1', 'Noir', (x0+.02, H, za+.03), (x1-.02, H+.03, zb-.03)); f = lambda u0, u1, y0, y1, e, m: boite('Clim_1', m, (x0+u0, H+y0, min(zf, zf+s*e)), (x0+u1, H+y1, max(zf, zf+s*e)))
        [f(.03, .27, .12+.030*i, .134+.030*i, .010, 'Alu') for i in range(44) ]; f(.05, .25, 1.55, 1.80, .012, 'Gris_armoire'); f(.075, .225, 1.66, 1.77, .015, 'Ecran_bleu'); f(.14, .16, 1.60, 1.615, .017, 'Led_verte')
def cote_o(o, x, z0, z1, y1, y0=H):                                                               # climatiseur de salle, face à l'ouest
    dur(o, 'Gris_armoire', (x, y0+.1, z0), (17.68, y1, z1)); boite(o, 'Noir', (x+.03, y0, z0+.03), (17.66, y0+.1, z1-.03)); w = (z1-z0)/3
    for k in range(3): a, b = z0+w*k, z0+w*(k+1); boite(o, 'Gris_armoire', (x-.016, y0+.115, a+.008), (x, y1-.015, b-.008)); [boite(o, 'Noir', (x-.019, y0+.22+.045*i, a+.07), (x-.015, y0+.245+.045*i, b-.07)) for i in range(20)]; boite(o, 'Noir', (x-.036, y0+1.18, b-.06), (x-.016, y0+1.34, b-.035))
    m = (z0+z1)/2; boite(o, 'Noir', (x-.022, y0+1.46, m-.16), (x-.016, y0+1.74, m+.16)); boite(o, 'Ecran_bleu', (x-.025, y0+1.52, m-.12), (x-.022, y0+1.69, m+.12)); boite(o, 'Led_verte', (x-.026, y0+1.485, m-.01), (x-.022, y0+1.5, m+.01))
    for q in range(2): tube(o, 'Isolant', arrondi([(17.3, y1-.01, m-.1+.2*q), (17.3, y0+2.92, m-.1+.2*q), (17.3, y0+2.92, 1.75+.12*q), (17.6, y0+2.92, 1.75+.12*q)], .1, 5), .034, 10)
cote_o('Clim_1', 16.84, 5.0, 6.95, H+1.97); cote_o('Clim_1', 16.84, 2.6, 4.55, H+1.97)
# allée froide : dalles perforées, toit vitré, portes ouvertes aux deux bouts
for i in range(13):
    for j in range(2):
        x, z = XA+.6*i, ZA+.6*j; boite(o, 'Noir', (x+.004, H+.0004, z+.004), (x+.596, H+.0012, z+.596)); [boite(o, 'Galva', a, b) for a, b in (((x+.004, H+.0012, z+.004), (x+.596, H+.005, z+.034)), ((x+.004, H+.0012, z+.566), (x+.596, H+.005, z+.596)), ((x+.004, H+.0012, z+.034), (x+.034, H+.005, z+.566)), ((x+.566, H+.0012, z+.034), (x+.596, H+.005, z+.566)))]; [boite(o, 'Galva', (x+.034+.0355*k+.017, H+.0012, z+.034), (x+.034+.0355*k+.0355, H+.005, z+.566)) for k in range(15)]
yt = H+HB+.035
for z in (ZA-.03, ZB-.01): boite(o, 'Alu', (XA, H+HB+.002, z), (XB, yt+.03, z+.04))
for i in range(14): x = XA+.6*i; boite(o, 'Alu', (max(XA, x-.015), yt, ZA+.01), (min(XB, x+.015), yt+.03, ZB-.01))
for i in range(13): x = XA+.6*i; boite(o, 'Verre', (x+.016, yt+.011, ZA+.011), (x+.584, yt+.017, ZB-.011))
for x, s in ((XA, -1), (XB, 1)):
    for z0, z1 in ((ZA, ZA+.05), (ZB-.05, ZB)): dur(o, 'Alu', (min(x, x+s*.05), H, z0), (max(x, x+s*.05), yt+.03, z1))
    boite(o, 'Alu', (min(x, x+s*.05), H+HB-.04, ZA+.05), (max(x, x+s*.05), yt+.03, ZB-.05))
    for z, d in ((ZA+.05, -1), (ZB-.05, 1)):                                                     # vantaux coulissés devant les baies de bout
        a, b = sorted((z-.02*d, z+.56*d)); xx = x+s*.075; xa, xb = min(xx, xx+s*.03), max(xx, xx+s*.03); col((xa, H, a), (xb, H+2, b)); [boite(o, 'Alu', (xa, H+u0, w0), (xb, H+u1, w1)) for u0, u1, w0, w1 in ((.01, .07, a, b), (1.93, 1.99, a, b), (.07, 1.93, a, a+.045), (.07, 1.93, b-.045, b))]; boite(o, 'Verre', (xa+.011, H+.07, a+.045), (xb-.011, H+1.93, b-.045))
# néons bleus : le long du toit de l'allée, au pied des baies, au dos des rangées
for z in (ZA+.012, ZB-.024): boite(o, 'Neon_bleu', (XA+.06, yt-.014, z), (XB-.06, yt-.002, z+.012))
for z in (3.58, 7.02): boite(o, 'Alu', (XA, H+HB+.03, z-.012), (XB, H+HB+.05, z+.012)); boite(o, 'Neon_bleu', (XA+.03, H+HB+.018, z-.006), (XB-.03, H+HB+.0299, z+.006))
for x in (XA-.012, XB+.004): [boite(o, 'Neon_bleu', (x, H+.05, z0), (x+.008, H+1.97, z0+.008)) for z0 in (3.66, 6.93)]
for a, b in (((5.92, H+3.0, 8.66), (17.66, H+3.012, 8.672)), ((17.655, H+3.0, 1.75), (17.667, H+3.012, 8.66))): boite(o, 'Neon_bleu', a, b)
# voyants des serveurs, juste derrière la porte grillagée
for x0 in [XA+.6*i+.3*(i//4) for i in range(12)]:
    for zf, s in ((4.7, -1), (5.9, 1)):
        for u in range(5, 37):
            y = H+.09+.04445*u
            if random.random() < .12: continue
            for q in range(random.choice((2, 3, 5, 8))): x = x0+.075+(.022*q if u % 3 else .056*q); e = random.choice(('Voy_a', 'Voy_b', 'Voy_c', 'Voy_d', 'Voy_e')); boite('Voyants_1', e, (x, y, min(zf+s*.050, zf+s*.054)), (x+.005, y+.004, max(zf+s*.050, zf+s*.054)))
# goulotte de fibres jaune au-dessus de l'allée, extinction par gaz
for (a, b) in (((XA-.6, H+2.60, 5.18), (XB, H+2.606, 5.42)), ((XA-.6, H+2.606, 5.18), (XB, H+2.70, 5.186)), ((XA-.6, H+2.606, 5.414), (XB, H+2.70, 5.42))): boite(o, 'Fibre_jaune', a, b)
for k in range(7): tube(o, 'Fibre_jaune', [V3((XA-.55+.4*i, H+2.612+.005*(k % 2), 5.22+.026*k+.006*math.sin(i*1.3+k))) for i in range(21)], .0025, 5)
for i in range(6): x = XA+.3+1.45*i; [tube(o, 'Galva', [V3((x, H+2.58, z)), V3((x, H+3.35, z))], .004, 5) for z in (5.15, 5.45)]; boite(o, 'Galva', (x-.02, H+2.575, 5.13), (x+.02, H+2.598, 5.47))
for z in (1.95, 2.28): tour(o, 'Rouge', (17.42, H, z), [(.001, .02), (.13, .02), (.14, .05), (.14, 1.25), (.10, 1.36), (.04, 1.42), (.001, 1.42)], 22); tour(o, 'Inox', (17.42, H+1.42, z), [(.001, 0), (.032, 0), (.032, .09), (.001, .09)], 12)
col((17.26, H, 1.8), (17.68, H+1.5, 2.43)); tube(o, 'Rouge', arrondi([(17.42, H+1.5, 1.95), (17.42, H+3.2, 1.95), (17.42, H+3.2, 4.4), (8.0, H+3.2, 4.4)], .06, 4), .017, 8)
for x in (9.0, 11.6, 14.2): tube(o, 'Rouge', [V3((x, H+3.2, 4.4)), V3((x, H+3.08, 4.4))], .014, 8); tour(o, 'Inox', (x, H+3.03, 4.4), [(.001, 0), (.026, 0), (.03, .05), (.001, .05)], 12)
# ---------------------------------------------------------------- sécurité incendie
for e, L in enumerate(((-11.8, 12.4), (-12, 14.9), (-11.5, 13.0))):
    for x in L:
        o = f'Securite_{e}'; y = e*H; tour(o, 'Rouge', (x, y+.55, 1.305), [(.001, 0), (.07, 0), (.078, .02), (.078, .38), (.06, .43), (.025, .455), (.001, .455)], 18); boite(o, 'Noir', (x-.02, y+1.0, 1.24), (x+.02, y+1.05, 1.33)); boite(o, 'Noir', (x-.012, y+1.055, 1.17), (x+.012, y+1.07, 1.33)); tube(o, 'Noir', arrondi([(x+.02, y+1.02, 1.3), (x+.10, y+1.02, 1.3), (x+.10, y+.62, 1.3)], .04, 4), .009, 7); boite(o, 'Noir', (x-.03, y+.68, 1.38), (x+.03, y+.95, 1.398)); boite(o, 'Rouge', (x-.1, y+1.55, 1.392), (x+.1, y+1.75, 1.398)); col((x-.09, y+.5, 1.2), (x+.09, y+1.07, 1.4))
SORT = [(e, -4.4, 1.4, 's') for e in range(3)]+[(e, 17.7, 0, 'o') for e in range(3)]+[(0, -1.5, -8.7, 'n')]; quads = []
for e, x, z, v in SORT:
    vx, vz = SENS[v]; y = e*H+2.2; o = f'Securite_{e}'; a = V3((x-abs(vz)*.17, y, z-abs(vx)*.17)); b = V3((x+abs(vz)*.17+vx*.045, y+.17, z+abs(vx)*.17+vz*.045)); boite(o, 'Blanc', [min(a[i], b[i]) for i in range(3)], [max(a[i], b[i]) for i in range(3)])
    c = V3((x+vx*.046, 0, z+vz*.046)); d = V3((-vz, 0, vx)); quads.append([c-d*.16*s1+V3((0, h, 0)) for s1, h in ((1, y+.01), (-1, y+.01), (-1, y+.16), (1, y+.16))]+[V3((vx, 0, vz))])
# ---------------------------------------------------------------- objets et export
def B_(p): return (-p[0], -p[2], p[1])
objs = {}
for (o, m), (P, F, S) in T.items(): objs.setdefault(o, []).append((m, P, F, S))
mats = {}; tri = 0; ouv = 0
for o, L in objs.items():
    V, F, S, I = [], [], [], []; ms = []
    for m, P, f, s in L: k = len(V); V += [B_(p) for p in P]; F += [tuple(k+i for i in q) for q in f]; S += s; I += [len(ms)]*len(f); ms.append(m)
    me = bpy.data.meshes.new(o); me.from_pydata(V, [], F); me.update()
    for m in ms: mats.setdefault(m, bpy.data.materials.new(m)); me.materials.append(mats[m])
    me.polygons.foreach_set('material_index', I); me.polygons.foreach_set('use_smooth', S); bm = bmesh.new(); bm.from_mesh(me); bmesh.ops.recalc_face_normals(bm, faces=bm.faces); ouv += sum(1 for e in bm.edges if len(e.link_faces) != 2); [e.__setattr__('smooth', e.calc_face_angle(0) < .7) for e in bm.edges]; bm.to_mesh(me); bm.free(); me.uv_layers.new(name='UVMap'); tri += sum(len(p.vertices)-2 for p in me.polygons)
    bpy.context.scene.collection.objects.link(bpy.data.objects.new(o, me))
me = bpy.data.meshes.new('Panneaux_sortie'); me.from_pydata([B_(p) for q in quads for p in q[:4]], [], [tuple(range(4*i, 4*i+4)) for i in range(len(quads))]); u = me.uv_layers.new(name='UVMap'); mats['Sortie'] = bpy.data.materials.new('Sortie'); me.materials.append(mats['Sortie'])
for l in me.loops: u.data[l.index].uv = ((0, 0), (1, 0), (1, 1), (0, 1))[l.vertex_index % 4]
me.update()
for i, p in enumerate(me.polygons):
    if Vector(B_(quads[i][4])).dot(p.normal) < 0: p.flip()
bpy.context.scene.collection.objects.link(bpy.data.objects.new('Panneaux_sortie', me))
json.dump(dict(murs=COL), open(ICI+'/export/equipements.json', 'w', encoding='utf8'), ensure_ascii=False)
print('EQUIPER', len(objs), 'objets,', tri, 'triangles,', nchem, 'chemins,', npo, 'postes câblés,', len(COL), 'boîtes, arêtes ouvertes', ouv, 'matières', sorted(mats)); print('CONTROLE equiper', 'OK' if npo == 126 and ouv == 0 and tri < 520000 else 'ECART')
bpy.ops.wm.save_as_mainfile(filepath=ICI+'/equipements.blend'); bpy.ops.object.select_all(action='SELECT'); bpy.ops.export_scene.fbx(filepath=ICI+'/export/Equipements_maison.fbx', use_selection=True, apply_unit_scale=True, apply_scale_options='FBX_SCALE_UNITS', axis_forward='-Z', axis_up='Y', bake_space_transform=True, object_types={'MESH'}, bake_anim=False, mesh_smooth_type='FACE')
