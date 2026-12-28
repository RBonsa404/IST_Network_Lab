"""Souris HP 125 (fiche 13) : 112 x 63 x 36 mm. Formes lues sur la photo. Y = 0 à l'avant (câble), vers l'arrière."""
exec(open('E:/IST_Network_Lab/Blender/11-Poste-HP/commun.py', encoding='utf8').read())
def f(t, P_):
    for (a, u), (b, v) in zip(P_, P_[1:]):
        if a <= t <= b: k = (t-a)/(b-a); k = k*k*(3-2*k) if False else k; return u+(v-u)*k
    return P_[-1][1]
def cr(t, P_):
    x = [p[0] for p in P_]; i = max(0, min(len(P_)-2, sum(1 for q in x if q <= t)-1)); y = [p[1] for p in P_]; h = x[i+1]-x[i]; k = (t-x[i])/h; m = lambda j: 0 if j in (0, len(P_)-1) and False else ((y[min(j+1, len(y)-1)]-y[max(j-1, 0)])/(x[min(j+1, len(x)-1)]-x[max(j-1, 0)]))
    return (2*k**3-3*k**2+1)*y[i]+(k**3-2*k**2+k)*h*m(i)+(-2*k**3+3*k**2)*y[i+1]+(k**3-k**2)*h*m(i+1)
W = [(2, 21), (6, 25.2), (14, 27.4), (30, 29.2), (50, 30.8), (68, 31.5), (84, 30.2), (96, 26), (105, 18.5), (109.5, 11.5)]; HH = [(2, 13), (6, 17), (14, 21.5), (30, 28.4), (50, 34), (66, 36), (84, 33.2), (96, 27.6), (105, 20), (109.5, 14)]
ys = [0, .6, 2, 4, 6, 9, 13, 18, 24, 31, 38, 46, 54, 62, 70, 77, 84, 90, 95.5, 100, 104, 107.4, 110, 111.6, 112]; ys = sorted(ys+[(p+q)/2 for p, q in zip(ys[3:-3], ys[4:-2])]); n = 30; S = []
for y in ys:
    q = min(max(y, 2), 109.5); e = {0: .78, .6: .92, 110: 1.0, 111.6: .72, 112: .55}.get(y, 1); w, h = cr(q, W)*e, cr(q, HH)*(.72+.28*e if e < 1 else 1); p = []
    for i in range(n+1): a = math.pi*i/n; c, s = math.cos(a), math.sin(a); p.append((w*math.copysign(abs(c)**.62, c), y, 5+(h-5)*s**.8))
    p += [(-w*.97, y, 2.2), (-w*.90, y, .8), (w*.90, y, .8), (w*.97, y, 2.2)]; S.append(p)
sou = loft('coque', S, N, 40); m0 = max(v.co.z for v in sou.data.vertices)/MM; print('hauteur brute', m0)
so = arbre(sou); haut = lambda x, y: so.ray_cast(Vector((x, y, 100))*MM, Vector((0, 0, -1)))[0].z/MM
g = 40; av = [(x, y) for y in range(-2, 49, 3) for x in (0,)]
rain = [[(x, y, haut(0, min(max(y, .7), 111))+d) for x, d in ((-3.9, -1.3), (3.9, -1.3), (3.9, 9), (-3.9, 9))] for y in (.7, 4, 8, 13, 19, 26, 33, 41, 47)]; rain[-1][0:2] = [(x, y, z+1.7) for x, y, z in rain[-1][0:2]]; bool_(sou, loft('t', [[(x, -3, z) for x, _, z in rain[0]]]+rain, NF))
co = [(x, y) for x, y in ((-30, 40), (30, 40))]
bool_(sou, joindre('t', [pave('t', -4.9, 4.9, 6.5, 27.5, 6, 40, NF)])); lisser(sou, 40)
rz = haut(0, 17)-6.8; roue = cyl('Molette', (0, 17, rz), 8.5, 6.6, 'x', CA, 28); k = roue.modifiers.new('b', 'BEVEL'); k.width = 1*MM; k.segments = 2; k.limit_method = 'ANGLE'; k.angle_limit = math.radians(60); figer(roue); lisser(roue); fo = pave('fond', -4.8, 4.8, 6.6, 27.4, 5, 6.2, NF)
bo = cyl('sortie', (0, -2.2, 9), 2.4, 6, 'y', CA, 14); pa = [plaque('p', [(0, 0)]*3, 0, 1, CA) for _ in ()] + [cyl('patin', (0, y, .45), 9, .9, 'z', CA, 20) for y in (16, 96)]
so2 = arbre(sou); G = 6; v = []; fa = []; uv = []; cx, cy, r = 0, 80, 6.5
for j in range(G+1):
    for i in range(G+1): x, y = cx-r+2*r*i/G, cy-r+2*r*j/G; h = so2.ray_cast(Vector((x, y, 100))*MM, Vector((0, 0, -1)))[0]; v.append((x, y, h.z/MM+.06)); uv.append((i/G, j/G))
fa = [(j*(G+1)+i, j*(G+1)+i+1, (j+1)*(G+1)+i+1, (j+1)*(G+1)+i) for j in range(G) for i in range(G)]; lo = objet('Deco_logo_souris', v, fa, PL); q = lo.data.uv_layers.new(name='palette')
for l in lo.data.loops: c = lo.data.vertices[l.vertex_index].co/MM; q.data[l.index].uv = (1-(c.x-cx+r)/2/r, 1-(c.y-cy+r)/2/r)
for p in lo.data.polygons:
    if p.normal.z < 0: p.flip()
s_ = joindre('Souris', [sou, fo, bo]+pa); b = boite(s_); verif('largeur', b[0][1]-b[0][0], 63); verif('longueur', b[1][1], 112); verif('hauteur', b[2][1], 36, .3); aretes(s_, roue); croiser('molette', arbre(s_), arbre(roue)); finir('souris')
