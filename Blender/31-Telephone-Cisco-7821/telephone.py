"""Téléphone IP Cisco 7821 sur son pied à 45°. 207 × 206 × 28 mm sans le pied, 867 g (fiche Cisco). Formes relevées sur la figure « Buttons and Hardware » du guide (4,097 px/mm).
Construit à plat : X à droite, Z vers le haut du téléphone, face vers -Y ; puis incliné et posé sur la table (Z = 0)."""
import bpy, bmesh, math, os
from mathutils import Vector, Matrix
ICI = os.path.dirname(os.path.abspath(__file__)); BL = os.path.dirname(ICI)
src = open(os.path.join(BL, '02-Cordon-croise-StarTech-45CROSS3RD', 'croise.py'), encoding='utf8').read(); exec(src[src.index('ICI ='):src.index('# --- fiche transparente')]); ICI = os.path.dirname(os.path.abspath(__file__))
s2 = open(os.path.join(BL, '03-Prise-Legrand-Mosaic-076546', 'prise.py'), encoding='utf8').read(); exec(s2[s2.index('def plaque'):s2.index('arc = lambda')])
for m_ in list(bpy.data.materials): bpy.data.materials.remove(m_)
A_ = mat('Anthracite', (58, 60, 63), .55); G_ = mat('Combine', (50, 52, 55), .5); K_ = mat('Touches', (40, 42, 45), .4); V_ = mat('Noir_brillant', (10, 11, 13), .12); S_ = mat('Argent', (206, 208, 210), .35, .5); B_ = mat('Bague', (34, 48, 56), .3); N = mat('Noir_plastique', (18, 18, 20), .5); NI = mat('Nickel', (200, 196, 188), .3, 1); R_ = mat('Bandeau_rouge', (120, 40, 38), .3); EC = mat('Ecran', (170, 178, 182), .3); PL = mat('Decor', (230, 230, 230), .5)
E_ = 4.097; U = lambda x: (x-626)/E_; W = lambda y: (988-y)/E_; C = []
def ar(x0, x1, y0, y1, r, n=6):
    a, b, c, d = U(x0), U(x1), W(y1), W(y0); r /= E_
    return [(cx+r*math.cos(math.radians(a0+90*i/n)), cz+r*math.sin(math.radians(a0+90*i/n))) for cx, cz, a0 in ((b-r, d-r, 0), (a+r, d-r, 90), (a+r, c+r, 180), (b-r, c+r, 270)) for i in range(n+1)]
def P(pts, y0, y1, m, b=0): o = plaque('p', pts, y0, y1, m, b); C.append(o); return o
def touche(x0, x1, y0, y1, r=11): P(ar(x0, x1, y0, y1, r, 4), -1.6, .5, K_, .45)
# corps en L : colonne du combiné et clavier
lp = [(1050, 960)]+[(1022+28*math.cos(math.radians(t)), 960+28*math.sin(math.radians(t))) for t in (22, 45, 68, 90)]+[(230-28*math.sin(math.radians(t)), 960+28*math.cos(math.radians(t))) for t in (0, 22, 45, 68, 90)]+[(230-28*math.cos(math.radians(t)), 190-28*math.sin(math.radians(t))) for t in (0, 30, 60, 90)]+[(419+28*math.sin(math.radians(t)), 190-28*math.cos(math.radians(t))) for t in (0, 30, 60, 90)]+[(447, 370), (452, 394), (466, 410), (490, 416)]+[(1022+28*math.sin(math.radians(t)), 444-28*math.cos(math.radians(t))) for t in (0, 30, 60, 90)]
q = [(U(x), W(y)) for x, y in lp]; aire = sum(q[i][0]*q[(i+1) % len(q)][1]-q[(i+1) % len(q)][0]*q[i][1] for i in range(len(q))); P(q if aire > 0 else q[::-1], 0, 28, A_, 1.6)
# bloc écran : dos, cadre argent à ventre, vitre
P(ar(470, 1024, 135, 480, 30), 1, 24, A_, 1.2)
vt = [(1024, 440), (1016, 458), (990, 470), (930, 478), (880, 487), (848, 505), (822, 535), (796, 562), (770, 576), (747, 581), (724, 576), (698, 562), (672, 535), (646, 505), (614, 487), (564, 478), (504, 470), (478, 458), (470, 440), (470, 160), (478, 143), (496, 135), (998, 135), (1016, 143), (1024, 160)]
q = [(U(x), W(y)) for x, y in vt]; aire = sum(q[i][0]*q[(i+1) % len(q)][1]-q[(i+1) % len(q)][0]*q[i][1] for i in range(len(q))); P(q if aire > 0 else q[::-1], -3.2, 2, S_, .7)
P(ar(471, 1023, 178, 425, 4, 2), -3.75, -2.5, V_, .25)
def bouton(x0, x1, y0, y1): P(ar(x0, x1, y0, y1, 6, 3), -4.6, -3.4, K_, .3)
[bouton(504, 541, y, y+22) for y in (247, 295)]; [bouton(x, x+50, 384, 412) for x in (595, 681, 768, 848)]
C += [cyl('bague', (U(747), -3.9, W(511)), 14.6, 2.2, 'y', B_, 48, 13.9), cyl('selection', (U(747), -4.9, W(511)), 9.6, 2.4, 'y', S_, 40, 9.0)]
# touches
[touche(*b) for b in ((549, 620, 536, 577), (505, 576, 589, 629), (593, 664, 589, 629), (872, 943, 534, 577), (828, 899, 589, 629), (917, 988, 589, 629), (917, 988, 721, 763), (917, 988, 775, 818), (917, 988, 829, 872), (522, 561, 720, 874))]
[touche(630+83*i, 699+83*i, 664+69.5*j, 720+69.5*j) for i in range(3) for j in range(4)]
# combiné : sections le long de Z, creux au milieu, deux pavillons
def sect(z, w, y0, y1, r, n=5): h = [(cx+r*math.cos(math.radians(a0+90*i/n)), cy+r*math.sin(math.radians(a0+90*i/n))) for cx, cy, a0 in ((w-r, y1-r, 0), (-w+r, y1-r, 90), (-w+r, y0+r, 180), (w-r, y0+r, 270)) for i in range(n+1)]; return [(U(320)+x, y, z) for x, y in h]
zb, zh = W(948), W(100); L_ = zh-zb; PR = [(0, 17.5, -19, -4), (.012, 20.6, -23, -1.6), (.035, 22.2, -26, -.6), (.12, 22.45, -28.6, -.6), (.22, 22.3, -28.2, -.8), (.32, 21.8, -26.6, -5.5), (.5, 21.6, -25.4, -7.5), (.68, 21.8, -26.4, -5.5), (.78, 22.3, -28, -.8), (.9, 22.45, -28.8, -.6), (.97, 22.2, -26.4, -.6), (.99, 20.6, -23.4, -1.6), (1, 17.5, -19, -4)]
C.append(loft('combine', [sect(zb+L_*t, w, a, b, 5.5) for t, w, a, b in PR], G_, 50)); P(ar(311, 325, 128, 200, 5, 3), -28.95, -26, R_, .2)
# cordon en spirale : du bas du combiné au flanc gauche
cx = [(312, 946, -12), (314, 1010, -9), (306, 1062, -6), (262, 1094, -5), (205, 1090, -5), (140, 1052, -5), (100, 990, -5), (84, 920, -5), (110, 862, -4), (160, 826, 2), (203, 815, 9)]
pts = [Vector((U(x), y, W(z))) for x, z, y in cx]
RI = Matrix.Rotation(math.radians(-45), 3, 'X'); T_ = -28*math.sin(math.radians(45))        # la table, vue du téléphone incliné : le cordon s'y pose
for i, v_ in enumerate(pts): r_ = RI @ v_; r_.z = max(r_.z, T_+4.6); pts[i] = RI.inverted() @ r_
def cat(t): i = min(int(t), len(pts)-2); f = t-i; a, b, c, d = pts[max(0, i-1)], pts[i], pts[i+1], pts[min(len(pts)-1, i+2)]; return .5*((2*b)+(c-a)*f+(2*a-5*b+4*c-d)*f*f+(3*b-a-3*c+d)*f**3)
N_, tours, ray, fil = 420, 44, 3.1, 1.15; secs = []; H = []
for i in range(N_+1):
    t = i/N_*(len(pts)-1); c = cat(t); d = (cat(min(t+.02, len(pts)-1))-cat(max(t-.02, 0))).normalized(); n1 = d.cross(Vector((0, 1, 0))).normalized(); n2 = d.cross(n1); e = min(1, i/14, (N_-i)/14); a = 2*math.pi*tours*i/N_; H.append(c+(n1*math.cos(a)+n2*math.sin(a))*ray*e)
for i, h in enumerate(H):
    d = (H[min(i+1, N_)]-H[max(i-1, 0)]).normalized(); n1 = d.cross(Vector((.13, 1, .07))).normalized(); n2 = d.cross(n1); secs.append([tuple(h+(n1*math.cos(k*2*math.pi/5)+n2*math.sin(k*2*math.pi/5))*fil) for k in range(5)])
C.append(loft('spirale', secs, N, 80))
# dos : ports (réseau, ordinateur, auxiliaire, combiné, casque), d'après la figure de l'arrière
for x, w, h, z in ((62, 7.5, 7.5, 58), (40, 14, 12, 58), (22, 14, 12, 58), (6, 10, 9, 58), (-16, 9, 7, 52), (-16, 9, 7, 64)): C.append(pave('port', x-w/2, x+w/2, 27.9, 28.35, z-h/2, z+h/2, N, .1))
tel = joindre('Telephone_7821', C)
def plan(nom, x0, x1, y, z0, z1, m): o = objet(nom, [(x0, y, z0), (x1, y, z0), (x1, y, z1), (x0, y, z1)], [(0, 1, 2, 3)], m); u = o.data.uv_layers.new(name='palette'); [setattr(u.data[l.index], 'uv', [(0, 0), (1, 0), (1, 1), (0, 1)][l.vertex_index]) for l in o.data.loops]; [p.flip() for p in o.data.polygons if p.normal.y > 0]; return o
ec = plan('Ecran', U(569), U(920), -3.85, W(353), W(214), EC); d1 = plan('Deco_touches', U(490), U(1000), -1.68, W(945), W(530), PL); d2 = plan('Deco_marque', U(715), U(780), -3.28, W(170), W(140), PL)
ok = True
def verif(nom, lu, voulu, tol=.05):
    global ok; b = abs(lu-voulu) <= tol; ok &= b; print(f"COTE {nom}: {lu:.2f} pour {voulu:.2f} {'OK' if b else 'ECART'}")
v = [p.co/MM for p in tel.data.vertices]; co = [p for p in v if 3 < p.y < 27.5 and p.x > U(202)-.1]; verif('largeur', max(p.x for p in co)-min(p.x for p in co), 207, .3); verif('hauteur', max(p.z for p in co)-min(p.z for p in co), 206, 2.5); verif('épaisseur du corps', max(p.y for p in co) > 25 and 28, 28)
bm = bmesh.new(); bm.from_mesh(tel.data); n = sum(1 for e in bm.edges if len(e.link_faces) != 2); bm.free(); print('ARETES ouvertes', n); ok &= n == 0
# inclinaison de 45° et pied
RX = Matrix.Rotation(math.radians(-45), 4, 'X')
for o in (tel, ec, d1, d2): o.data.transform(RX)
v = [p.co/MM for p in tel.data.vertices]; bas = min((RX @ Vector((0, 28, 0))).z, 0); cz = [p.z for p in v]
pied = [profil('pied', [(26, -19.8), (92, -19.8), (92, -16.6), (62, -16.6), (90, 40), (84, 43), (54, -16.6), (26, -16.6)], -58, 58, N, .5)]
k = tel.modifiers.new('n', 'WEIGHTED_NORMAL'); k.keep_sharp = True; figer(tel); tel = joindre('Telephone_7821', [tel]+pied); z0 = min(p.co.z for p in tel.data.vertices); y0 = 0
for o in (tel, ec, d1, d2): o.data.transform(Matrix.Translation((0, -.045, -z0)))
v = [p.co/MM for p in tel.data.vertices]; print('ENCOMBREMENT', [(round(min(p[i] for p in v), 1), round(max(p[i] for p in v), 1)) for i in range(3)]); print('MAILLAGE', sum(len(p.vertices)-2 for p in tel.data.polygons))
for o in list(bpy.data.objects):
    if o.name not in {'Telephone_7821', 'Ecran', 'Deco_touches', 'Deco_marque'}: bpy.data.objects.remove(o)
bpy.ops.outliner.orphans_purge(do_recursive=True); bpy.ops.wm.save_as_mainfile(filepath=os.path.join(ICI, 'telephone.blend')); print('CONTROLE', 'OK' if ok else 'ECART')
