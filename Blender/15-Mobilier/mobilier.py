"""Mobilier de la salle et du local : bureau IKEA TROTTEN 120 x 70, chaise VIHALS, étagère HYLLIS 60 x 27 x 140, bac BITO 863051, tableau blanc 200 x 120.
X à droite vu de face, Y vers l'arrière, Z vers le haut (0 = sol ; tableau : 0 = centre). Cotes publiées : voir la fiche 21 ; sections de tube relevées sur les photos."""
s_ = open('E:/IST_Network_Lab/Blender/11-Poste-HP/commun.py', encoding='utf8').read().replace('11-Poste-HP', '15-Mobilier'); exec(s_)
BL_ = mat('Metal_blanc', (238, 238, 235), .45); PLA = mat('Plateau_frene', (206, 182, 148), .5); CHT = mat('Chant_frene', (196, 170, 134), .5); PPB = mat('PP_blanc', (240, 240, 236), .5); GA = mat('Galva', (160, 164, 165), .42, 1); NR = mat('Noir_pied', (22, 22, 23), .55)
GP = mat('Gris_patin', (128, 128, 126), .5); VI = mat('Vis_zinc', (198, 199, 200), .3, 1); BB = mat('PP_bleu', (38, 62, 170), .45); EM = mat('Email_blanc', (244, 245, 244), .12); AL = mat('Alu_anodise', (186, 188, 190), .35, 1); PG = mat('Coin_gris', (120, 122, 125), .5)
HZ = lambda nom, xy, z0, z1, m: objet(nom, [(x, y, z) for z in (z0, z1) for x, y in xy], [tuple(range(len(xy))), tuple(range(len(xy), 2*len(xy)))]+[(i, (i+1) % len(xy), (i+1) % len(xy)+len(xy), i+len(xy)) for i in range(len(xy))], m)
def tube(nom, P_, r, m, n=12):                                                             # tube rond le long d'une ligne brisée
    P_ = [Vector(p) for p in P_]; T_ = [(P_[min(i+1, len(P_)-1)]-P_[max(i-1, 0)]).normalized() for i in range(len(P_))]; u = T_[0].orthogonal().normalized(); S = []
    for p, t in zip(P_, T_): u = (u-t*u.dot(t)).normalized(); w = t.cross(u); S.append([tuple(p+u*r*math.cos(2*math.pi*k/n)+w*r*math.sin(2*math.pi*k/n)) for k in range(n)])
    return loft(nom, S, m, 50)
def niveaux(nom, x0, x1, y0, y1, r, L_, m, n=5, ang=40): return loft(nom, [[(x, y, z) for x, y in rond(x0+e, x1-e, y0+e, y1-e, max(r-e, 1), n)] for z, e in L_], m, ang)
def arrondi(P_, r, n=5):                                                                   # congés aux sommets d'une ligne brisée
    P_ = [Vector(p) for p in P_]; Q = [P_[0]]
    for a, b, c in zip(P_, P_[1:], P_[2:]):
        d = min(r, (a-b).length*.45, (c-b).length*.45); p, q = b+(a-b).normalized()*d, b+(c-b).normalized()*d
        Q += [p*(1-t)**2+b*2*t*(1-t)+q*t*t for t in (i/n for i in range(n+1))]
    return Q+[P_[-1]]
def fin(o, L_, P_, H_, z0=0):
    b = boite(o); [verif(o.name+' '+k, b[i][1]-b[i][0], v, .15) for i, (k, v) in enumerate((('largeur', L_), ('profondeur', P_), ('hauteur', H_)))]; aretes(o); return o

# --- bureau : plateau de 20 (750 - 730 libres), piètement en A, longeron, traverses ---
pl = niveaux('plateau', -600, 600, 0, 700, 3, [(730, .8), (730.8, 0), (749.2, 0), (750, .8)], CHT, 2); pl.data.materials.append(PLA)
for p in pl.data.polygons:
    if abs(p.normal.z) > .9: p.material_index = 1
C = [pl, pave('longeron', -470, 470, 330, 370, 690, 729.9, BL_, 1.5)]
for s in (-1, 1):
    x = s*505; C.append(loft('traverse', [[(x-17, y, z0), (x+17, y, z0), (x+17, y, 729.9), (x-17, y, 729.9)] for y, z0 in ((45, 712), (60, 708), (270, 688), (430, 688), (640, 708), (655, 712))], BL_, 30))
    for t in (-1, 1):                                                                      # jambes en tube de 45 x 25, coupées à l'horizontale
        S = [[(x+a, 350+t*yc+b, z) for a, b in ((-12.5, -23), (12.5, -23), (12.5, 23), (-12.5, 23))] for z, yc in ((4, 296), (687.9, 62))]; C.append(loft('jambe', S, BL_, 30)); C.append(pave('patin', x-12, x+12, 350+t*297.3-22, 350+t*297.3+22, 0, 3.95, GP, .6))
    C.append(HZ('gousset', [(x-s*17.1, 318), (x-s*17.1, 382), (x-s*92, 371), (x-s*92, 329)], 687, 689.9, BL_))
    for t in (-1, 1): C.append(cyl('vis', (x-s*70, 350+t*21, 712), 4.5, 2, 'y', VI, 10))
fin(joindre('Bureau', C), 1200, 700, 750)

# --- chaise : assise 39 x 40 à 45, dossier de 43, tubes de 18 relevés sur la photo ---
C = []; r = 9.0
for s in (-1, 1):
    C.append(tube('avant', arrondi([(s*184, 14, 6), (s*180, 32, 424), (s*150, 60, 432)], 26), r, BL_)); C.append(cyl('p', (s*184, 14, 3), 9.6, 6, 'z', GP, 12))
    mont = arrondi([(s*215.4, 419, 6), (s*213, 392, 430), (s*207, 402, 560), (s*203, 446, 760)], 120, 6); C.append(tube('arriere', mont, r, BL_)); C.append(cyl('p', (s*215.4, 419, 3), 9.6, 6, 'z', GP, 12))
C.append(tube('traverse', [(-211, 391, 431), (211, 391, 431)], 8, BL_)); C.append(tube('traverse', [(-150, 60, 430), (150, 60, 430)], 8, BL_)); C += [tube('longeron', [(s*150, 58, 430), (s*150, 391, 430)], 8, BL_) for s in (-1, 1)]
a = niveaux('assise', -195, 195, 0, 400, 62, [(424, 14), (421, 9), (420, 3), (424, 0), (440, 0), (446, 2.5), (449.4, 8), (450, 16), (449.2, 60), (447, 120), (446, 170)], PPB, 7); C.append(a)
d = loft('dossier', [[(x, y, z) for x, z in rond(-215+e, 215-e, 615+e, 790-e, max(66-e, 4), 8)] for y, e in ((0, 9), (2, 3), (6, 0), (14, 0), (18, 3), (20, 9), (20, 40), (20, 80))], PPB, 40)
for v in d.data.vertices: x, y, z = v.co/MM; v.co = Vector((x, y+430+(z-700)*.21-24*(x/215)**2, z))*MM
C.append(d); ch = joindre('Chaise', C); b = boite(ch); print('BOITE chaise', b)
for v in ch.data.vertices: v.co.y = (v.co.y/MM-b[1][0])*470/(b[1][1]-b[1][0])*MM
fin(ch, 450, 470, 790)

# --- étagère : cornières de 25, tablettes à 100 mm du sol puis tous les 410 mm libres ; tôle pliée de 17,5 ---
C = []; EZ = [100+k*427.5 for k in range(4)]
for sx in (-1, 1):
    for sy in (-1, 1):
        X_ = lambda q: sx*(300-q); Y_ = lambda q: 135+sy*(135-q); C.append(HZ('corniere', [(X_(0), Y_(0)), (X_(25), Y_(0)), (X_(25), Y_(1)), (X_(1), Y_(1)), (X_(1), Y_(25)), (X_(0), Y_(25))], 6, 1400, GA))
        C.append(pave('pied', *sorted((X_(-.0), X_(26))), *sorted((Y_(0), Y_(26))), 0, 5.95, NR, .6))
        for z in EZ: C += [cyl('vis', (X_(15), Y_(-.0)+sy*-.35, z+8.7), 3.6, 2.6, 'y', VI, 10), cyl('vis', (X_(.35), Y_(15), z+8.7), 3.6, 2.6, 'x', VI, 10)]
for z in EZ:
    t = pave('tablette', -298.9, 298.9, 1.1, 268.9, z, z+17.4, GA, .7); bool_(t, pave('t', -297.9, 297.9, 2.1, 267.9, z-3, z+16.4, GA)); C.append(t)
et = joindre('Etagere', C); b = boite(et); print('BOITE étagère', b); verif('étagère largeur', b[0][1]-b[0][0], 600, 2.2); verif('étagère profondeur', b[1][1]-b[1][0], 270, 2.2); verif('étagère hauteur', b[2][1], 1400); aretes(et)

# --- bac 400 x 300 x 220 à parois pleines, poignées ouvertes sur les petits côtés ---
corps = niveaux('Bac', -200, 200, 0, 300, 14, [(0, 9), (2, 7), (11, 7), (12, 5), (176, 5), (177, 0), (219, 0), (220, 1)], BB, 4, 30); bool_(corps, niveaux('t', -200, 200, 0, 300, 14, [(3, 10.5), (221, 8.5), (230, 8.5)], BB, 4)); C = []
for s in (-1, 1): bool_(corps, plaque('t', [(q, z) for q, z in ((-45, 176), (45, 176), (41, 158), (28, 152), (-28, 152), (-41, 158))], -10, 10, BB)) if False else None
poi = [(150+q, z) for q, z in ((-46, 184), (46, 184), (42, 165), (28, 158), (-28, 158), (-42, 165))]
bool_(corps, objet('t', [(x, y, z) for x in (-215, 215) for y, z in poi], [tuple(range(6)), tuple(range(6, 12))]+[(i, (i+1) % 6, (i+1) % 6+6, i+6) for i in range(6)], BB)); lisser(corps, 30)
R_ = []
for x in (-128, -84, -40, 0, 40, 84, 128): R_ += [pave('n', x-1, x+1, 0.05, 5.6, 178, 205, BB)] if False else []
for s in (0, 1):
    for x in (-172, 172): R_.append(pave('nervure', x-1.2, x+1.2, *((1.5, 5.4) if s == 0 else (294.6, 298.5)), 12.5, 176.8, BB))
    for y in (28, 272): R_.append(pave('nervure', *((-198.5, -194.6) if s == 0 else (194.6, 198.5)), y-1.2, y+1.2, 12.5, 176.8, BB))
    R_.append(pave('porte', -40, 40, *((3.4, 5.3) if s == 0 else (294.7, 296.6)), 60, 112, BB, .5))
fin(joindre('Bac', [corps]+R_), 400, 300, 220)

# --- tableau 200 x 120 : émail, cadre alu de 22 x 15, coins, auget de 300 x 60 ---
C = [pave('email', -985, 985, 5, 13, -585, 585, EM)]
for s in (-1, 1): C += [pave('cadre', -980, 980, 0, 15, *sorted((s*578, s*599.9)), AL, 1.2), pave('cadre', *sorted((s*978, s*999.9)), 0, 15, -580, 580, AL, 1.2)] + [pave('coin', *sorted((s*975, s*1000)), -.4, 15, *sorted((t*575, t*600)), PG, 1.5) for t in (-1, 1)]
au = profil('auget', [(13, -601), (13, -628), (-52, -628), (-52, -618), (-50, -618), (-50, -626), (11, -626), (11, -601)], -300, 300, AL, .4); C.append(au)
tb = joindre('Tableau', C); b = boite(tb); verif('tableau largeur', b[0][1]-b[0][0], 2000); verif('tableau hauteur', b[2][1]+600, 1200); aretes(tb)
finir('mobilier')
