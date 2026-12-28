"""Portes, fenêtres, luminaire. X à droite vu de face, Y vers l'arrière, Z vers le haut ; origine : milieu bas de l'ouverture (vantaux : axe des paumelles ; luminaire : centre de la face).
Vantaux de 40 x 2040 (cote de commerce) ; huisseries, poignées, profils de fenêtre et grille : hypothèses usuelles. Luminaire Philips RC065B 595 x 595 x 60."""
s_ = open('E:/IST_Network_Lab/Blender/11-Poste-HP/commun.py', encoding='utf8').read().replace('11-Poste-HP', '18-Batiment'); exec(s_)
VP = mat('Porte_bleue', (70, 92, 122), .5); CV = mat('Chant_porte', (60, 78, 104), .55); HU = mat('Huisserie_grise', (150, 156, 160), .45); IN = mat('Inox_brosse', (178, 180, 182), .38, 1); AB = mat('Alu_blanc', (236, 238, 238), .35); JO = mat('Joint_noir', (22, 22, 23), .7); GR = mat('Grille_anthracite', (52, 56, 60), .5); LB = mat('Luminaire_blanc', (240, 241, 240), .4)
def cadre(nom, prof, W, H, m, bas=False):                                                    # profil (distance à l'axe, y) balayé autour de l'ouverture, onglets compris
    S = [[(-d, y, 0) for d, y in prof], [(-d, y, H+d-W/2) for d, y in prof], [(d, y, H+d-W/2) for d, y in prof], [(d, y, 0) for d, y in prof]]; return loft(nom, S, m, 30)
def cadre4(nom, prof, x0, x1, z0, z1, m):                                                    # cadre fermé ; profil (retrait vers l'intérieur, y)
    n = len(prof); v = [p for sx, sz in ((0, 0), (1, 0), (1, 1), (0, 1)) for p in [((x1-e if sx else x0+e), y, (z1-e if sz else z0+e)) for e, y in prof]]; return objet(nom, v, [((k*n+i), (k*n+(i+1) % n), (((k+1) % 4)*n+(i+1) % n), (((k+1) % 4)*n+i)) for k in range(4) for i in range(n)], m, 30)
def huisserie(nom, W):
    a = W/2-32; o = cadre(nom, [(a, -8), (W/2+25, -8), (W/2+25, 0), (W/2-.5, 0), (W/2-.5, 200), (W/2+25, 200), (W/2+25, 208), (a, 208), (a, 62), (a-12, 62), (a-12, 36), (a, 36)], W, 2080, HU); b = boite(o); verif(nom+' passage', 2*a, W-64); verif(nom+' haut', b[2][1], 2105); aretes(o); return o
def vantail(nom, L, s, serrure=True):                                                        # s = +1 : paumelles à droite vu de face, le vantail s'étend vers -X
    X = lambda x: -s*x; pv = plaque('pan', [(X(1.5), 5), (X(1.5+L), 5), (X(1.5+L), 2045), (X(1.5), 2045)], 7, 47, CV, 1, 2); pv.data.materials.append(VP); C = [pv]                 # axe à 13 mm devant le nu du mur, face à -6
    for p in pv.data.polygons:
        if abs(p.normal.y) > .9: p.material_index = 1
    for z in (230, 1025, 1820): C += [cyl('paumelle', (0, 0, z), 7, 110, 'z', IN, 14), pave('lame', *sorted((X(.5), X(32))), 5.0, 6.9, z-55, z+55, IN, .3)]
    xh = L-60
    for t in (-1, 1):
        f = 7 if t < 0 else 47; Y = lambda d: f+t*d; C += [cyl('rosace', (X(xh), Y(4), 1050), 26, 8, 'y', IN, 28), cyl('axe', (X(xh), Y(28), 1050), 9, 48, 'y', IN, 16)]
        S = [[(X(xh+9-q*133), Y(52)+9.5*math.cos(2*math.pi*k/14)*e, 1050+9.5*math.sin(2*math.pi*k/14)*e) for k in range(14)] for q, e in ((0, .8), (.012, 1), (.985, 1), (1, .8))]; C.append(loft('bec', S, IN, 40))
        if serrure: C += [cyl('rosace2', (X(xh), Y(4), 960), 26, 8, 'y', IN, 28), cyl('cylindre', (X(xh), Y(10), 960), 8.5, 5, 'y', IN, 16)]
    o = joindre(nom, C); b = boite(pv if pv.name in bpy.data.objects and pv != o else o); verif(nom+' hauteur', b[2][1]-b[2][0], 2040); aretes(o); return o
O_L = [huisserie('Huisserie_900', 900), huisserie('Huisserie_1400', 1400), vantail('Vantail_830_D', 830, 1), vantail('Vantail_830_G', 830, -1), vantail('Vantail_663_D', 663, 1), vantail('Vantail_663_G', 663, -1)]
# contrôle : vantaux fermés puis tournés, sans croiser l'huisserie
def pose(n, x, ang): return Matrix.Translation(Vector((x, -13, 0))*MM) @ Matrix.Rotation(math.radians(ang), 4, 'Z')
def pan(n):                                                                                  # panneau seul : paumelles et chambranle sont liés
    o = bpy.data.objects[n]; b = bmesh.new(); b.from_mesh(o.data); f = [p for p in b.faces if o.data.materials[p.material_index].name in ('Chant_porte', 'Porte_bleue')]; V_ = {}; F_ = []
    for p in f: F_.append(tuple(V_.setdefault(v.index, len(V_)) for v in p.verts))
    L = [v.co.copy() for v in sorted((b.verts[:] and [b.verts[i] for i in V_] if not b.verts.ensure_lookup_table() else []), key=lambda v: V_[v.index])]; b.free(); return L, F_
for h, n, x, s in (('Huisserie_900', 'Vantail_830_D', 416.5, 1), ('Huisserie_900', 'Vantail_830_G', -416.5, -1), ('Huisserie_1400', 'Vantail_663_D', 666.5, 1), ('Huisserie_1400', 'Vantail_663_G', -666.5, -1)):
    A = arbre(bpy.data.objects[h]); V_, F_ = pan(n)
    for a in (0, 5, 20, 45, 90, 100): M_ = pose(n, x, s*a); croiser(f'{n} ouvert à {a}', A, BVHTree.FromPolygons([M_ @ v for v in V_], F_))
# fenêtre coulissante 1600 x 1200, dormant de 60, deux vantaux ; grille de protection dehors
C = [cadre4('dormant', [(0, 70), (0, 130), (42, 130), (42, 70)], -799.5, 799.5, .5, 1199.5, AB)]
for i, (x0, x1, y) in enumerate(((-757, 25, 103), (-25, 757, 76))): C += [cadre4('ouvrant', [(0, y), (0, y+22), (48, y+22), (48, y)], x0, x1, 42.5, 1157.5, AB), cadre4('joint', [(47, y+6), (47, y+16), (51, y+16), (51, y+6)], x0, x1, 42.5, 1157.5, JO)]
C.append(pave('tirage', -14, 12, 71, 76.4, 560, 680, JO, 1)); f = joindre('Fenetre_1600x1200', C); b = boite(f); verif('fenêtre largeur', b[0][1]-b[0][0], 1599); verif('fenêtre hauteur', b[2][1]-b[2][0], 1199); aretes(f)
C = [cyl('barreau', (-800+1600*(k+1)/15, 170, 600), 6, 1198, 'z', GR, 10) for k in range(14)]+[pave('traverse', -799.5, 799.5, 163, 177, z-15, z+15, GR, .5) for z in (60, 600, 1140)]; g = joindre('Grille_1600x1200', C); aretes(g)
# luminaire : corps de 60, bord vu de 12, diffuseur posé dans Unity à 1 mm en retrait
l = pave('Luminaire_RC065B', -297.5, 297.5, -297.5, 297.5, 0, 60, LB, .8); t = pave('t', -285.5, 285.5, -285.5, 285.5, -5, 2, LB); bool_(l, t); b = boite(l); [verif('luminaire '+n, b[i][1]-b[i][0], v) for i, (n, v) in enumerate((('L', 595), ('l', 595), ('H', 60)))]; aretes(l)
finir('ouvrants')
