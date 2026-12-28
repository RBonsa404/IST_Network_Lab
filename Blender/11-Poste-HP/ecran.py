"""Écran HP P22 G5 FHD (fiche 13) : 488,4 x 294,3 x 51,2 mm sans pied, image 476 x 267,7. Pied lu sur la vue de côté HP, à l'échelle de la dalle. Z = 0 sur la table, Y = 0 au plan avant."""
exec(open('E:/IST_Network_Lab/Blender/11-Poste-HP/commun.py', encoding='utf8').read())
L, H, ZB = 488.4, 294.3, 75.0; ZT = ZB+H
dalle = loft('dalle', [[(x, y, z) for x, z in rond(-L/2+e, L/2-e, ZB+e, ZT-e, 4-e, 4)] for y, e in ((0, .6), (.3, .15), (.9, 0), (12.4, 0), (13, .5))], N); z0 = ZT-6.2-267.7
bool_(dalle, pave('t', -238.6, 238.6, -1, .7, z0-.6, z0+268.3, NF)); lisser(dalle)
menton = plaque('menton', rond(-L/2+.8, L/2-.8, ZB+.8, z0-1.4, 2.5, 3), -.0, 3, N) if False else None
def spl(pts, n=4):
    P_ = [Vector(p) for p in pts]; P_ = [2*P_[0]-P_[1]]+P_+[2*P_[-1]-P_[-2]]; r = []
    for i in range(1, len(P_)-2):
        a, b, c, d = P_[i-1:i+3]; r += [tuple(.5*((2*b)+(c-a)*t+(2*a-5*b+4*c-d)*t*t+(3*b-a-3*c+d)*t**3)) for t in (k/n for k in range(n))]
    return [(min(y, 51.2), z) for y, z in r+[tuple(P_[-2])]]
dos = spl([(14, ZT-6), (30, ZT-70), (42, ZT-135), (50.4, ZT-190), (51.1, ZT-215), (46, ZB+42), (36, ZB+22), (32, ZB+3)])
bosse = loft('bosse', [[(x, 12.5+(y-12.5)*f, ZB+H/2+(z-ZB-H/2)*g) for y, z in dos]+[(x, 12.5, ZB+H/2+(dos[-1][1]-ZB-H/2)*g), (x, 12.5, ZB+H/2+(dos[0][1]-ZB-H/2)*g)] for x, f, g in ((-236, .10, .97), (-228, .55, .985), (-212, .85, .995), (-185, 1, 1), (185, 1, 1), (212, .85, .995), (228, .55, .985), (236, .10, .97))], N, 30)
bool_(bosse, pave('t', -95, 95, 22, 60, ZB-5, ZB+34, N)); bool_(bosse, pave('t', -22, 22, 28, 64, ZB+20, ZB+64, N)); bool_(bosse, pave('t', -52, 52, 40.6, 60, ZT-190-52, ZT-190+52, N)); lisser(bosse, 30)
C = [plaque('vesa', rond(-51.5, 51.5, ZT-241.5, ZT-138.5, 2, 2), 34, 41.2, N)] + [cyl('trou', (x, 41.3, ZT-190+z), 2.2, .4, 'y', NF, 12) for x in (-50+4, 50-4) for z in (-46, 46)]
ZP = ZB+34; C += [pave('hdmi', 60, 75, 29, 34, ZP-3, ZP+1, NI), pave('vga', 26, 57, 26, 37, ZP-3, ZP+1, NI), pave('vgab', 30, 53, 27.5, 35.5, ZP-5, ZP, mat('Voyant_bleu', (30, 60, 150), .4) if False else N), ]
# embases ouvertes vers le bas : C14 (axe -72 ; 34,5) et DisplayPort (axe -41,5 ; 31,5) ; orientation des pans coupés : hypothèse
hz = lambda nom, xy, z0, z1, m: objet(nom, [(x, y, z) for z in (z0, z1) for x, y in xy], [tuple(range(len(xy))), tuple(range(len(xy), 2*len(xy)))]+[(i, (i+1) % len(xy), (i+1) % len(xy)+len(xy), i+len(xy)) for i in range(len(xy))], m)
CA_ = [(-72-12.3, 34.5-8.1), (-72+12.3, 34.5-8.1), (-72+12.3, 34.5+3.6), (-72+8, 34.5+8.1), (-72-8, 34.5+8.1), (-72-12.3, 34.5+3.6)]; DA_ = [(-49.65, 29.0), (-33.35, 29.0), (-33.35, 34.0), (-47.6, 34.0), (-49.65, 32.0)]
for xy, z1 in ((CA_, ZP+16.4), (DA_, ZP+10)): bool_(bosse, hz('t', xy, ZP-1, z1, NF))
lisser(bosse, 30)
for q, xy, m in (((-86, -58, 24, 45), CA_, N), ((-50.6, -32.4, 28, 35), DA_, NI)): o = pave('cadre', *q, ZP-3, ZP+1, m); bool_(o, hz('t', xy, ZP-6, ZP+3, m)); lisser(o); C.append(o)
C += [pave('broche', x-1, x+1, y-2, y+2, ZP, ZP+16.6, NI) for x, y in ((-79, 32.5), (-65, 32.5), (-72, 36.5))]
C += [cyl('joypad', (205, 14, ZB+14), 4.5, 6, 'y', N, 16), plaque('led', rond(201.6, 203.0, ZB+4.6, ZB+5.4, .3, 1), -.08, 1, CH)]
C += [pave('oreille', *q, 27, 47, 105, 119, N, 1) for q in ((-21.5, -13), (13, 21.5))]
ecr = joindre('Ecran_corps', [dalle, bosse]+C)
im = deco('Ecran_image', [(-238, .45, z0), (238, .45, z0), (238, .45, z0+267.7), (-238, .45, z0+267.7)], [(0, 0), (1, 0), (1, 1), (0, 1)], (0, -1, 0), EC); ld = pave('vitre', -238.5, 238.5, .5, .75, z0-.5, z0+268.2, NF); ecr = joindre('Ecran_corps', [ecr, ld])
lg = deco('Deco_logo_ecran', [(-7, -.03, ZB+2.7), (7, -.03, ZB+2.7), (7, -.03, ZB+16.7), (-7, -.03, ZB+16.7)], [(0, 0), (1, 0), (1, 1), (0, 1)], (0, -1, 0))
# --- pied : socle en pente, colonne, bras jusqu'à la charnière ---
socle = objet('socle', [(x*(1 if k else 1.0), y, z) for k, (x, y, z) in enumerate([(-91, -47, 7), (91, -47, 7), (91, 107, 7), (-91, 107, 7), (-91, -47, 11), (91, -47, 11), (88, 104, 21), (-88, 104, 21)])], [(0, 1, 2, 3), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)], N); k = socle.modifiers.new('b', 'BEVEL'); k.width = .8*MM; k.segments = 2; figer(socle); lisser(socle)
semelle = pave('semelle', -86, 86, -42, 102, 0, 7.2, CA, .6)
col = loft('col', [[(x, y, z+dz*(y-40)/42) for x, y in rond(-11.5, 11.5, 40, 82, 2.5, 3)] for z, dz in ((13, 0), (108, -9), (108.4, -9))], N); bras = profil('bras', [(34, 106), (34, 119), (44, 121), (62, 112), (81, 101), (81, 92), (60, 96), (44, 101)], -11, 11, N, .6)
cha = cyl('charniere', (0, 40, 112), 6.5, 40, 'x', N, 20); clip = plaque('clip', rond(-14, 14, 90, 100, 2, 2), 81, 107, N, .5); bool_(clip, pave('t', -11.5, 11.5, 85, 104, 80, 110, N)); lisser(clip)
for t in (-5, 0, 10, 23): R_ = Matrix.Translation(Vector((0, 40, 112))*MM) @ Matrix.Rotation(-math.radians(t), 4, 'X') @ Matrix.Translation(Vector((0, -40, -112))*MM); [croiser(f'inclinaison {t} contre {o.name}', arbre(ecr, R_), arbre(o)) for o in (col, bras, socle, clip)]
pied = joindre('Pied', [socle, semelle, col, bras, cha, clip])
b = boite(ecr); verif('largeur', b[0][1]-b[0][0], 488.4); verif('hauteur sans pied', b[2][1]-b[2][0], 294.3); verif('épaisseur', b[1][1], 51.2, .3); aretes(ecr, pied); print('haut de la dalle', b[2][1]); json.dump({'pivot': [0, 40, 112]}, open(ICI+'/export/ecran.json', 'w')); finir('ecran')
