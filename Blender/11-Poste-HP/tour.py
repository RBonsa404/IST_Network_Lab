"""Unité centrale HP Pro SFF 400 G9 (fiche 13) : 270 x 308 x 95 mm, façade et arrière lus sur les photos HP. X à droite vu de face, Y vers l'arrière (0 = façade), Z vers le haut."""
exec(open('E:/IST_Network_Lab/Blender/11-Poste-HP/commun.py', encoding='utf8').read())
L, H, Z0 = 270, 95, 1.2; T = []
# --- capot et cadre de façade ---
def coque(y0, y1, e, m, r=10.5): return plaque('c', rond(-L/2+e, L/2-e, Z0+e, H-e, r-e, 6), y0, y1, m)
corps = joindre('corps', [loft('corps', [[(x, y, z) for x, z in rond(-L/2+e, L/2-e, Z0+e, H-e, 10.5-e, 6)] for y, e in ((5.2, .5), (5.6, .1), (6.2, 0), (303, 0), (303.6, .3))], NC)])
cadre = loft('cadre', [[(x, y, z) for x, z in rond(-L/2+e, L/2-e, Z0+e, H-e, 10.5-e, 6)] for y, e in ((0, 1.2), (.35, .5), (1.2, .1), (2, 0), (5, 0))], NC); bool_(cadre, coque(-1, 6, 3.1, NC))
bool_(corps, coque(300.5, 310, 2.2, NC))
# --- lamelles : dents de scie, arête basse en avant, pas de 10,16 mm ---
AR = [84.4-10.16*i for i in range(9)]; YB, YF = 1.0, 5.4; prof = [(YF+2.6, 93), (YF, 93)]; prof = [(8, 91.9), (YF, 91.9)]
for a in AR:
    if a > 5: prof += [(YB+.25, a+.35), (YB, a), (YB+.3, a-.25), (YF, a-.45)]
prof += [(YF-.6, 4.4), (8, 4.4)]; lam = profil('lamelles', prof, -L/2+3.2, L/2-3.2, NL)
bool_(lam, joindre('t', [pave('t', -22.95, -22.3, -1, YF+.3, 70.2, 93, NL)]), 'DIFFERENCE')
bool_(cadre, plaque('t', [(-121.9, 1), (-109.6, 27.7), (109.6, 27.7), (121.9, 1), (121.9, -2), (-121.9, -2)], -1, 9, NC)); bool_(lam, plaque('t', [(-122.4, 0), (-109.6, 27.8), (109.6, 27.8), (122.4, 0)], -1, 9, NL)); lisser(cadre)
for p in lam.data.polygons: p.use_smooth = False
fond = plaque('fond', rond(-L/2+3, L/2-3, Z0+3, H-3, 7.6, 5), 5.05, 7.9, NF) if False else None
# --- bandeau : connecteurs de façade ---
ZM = 13.5; USB = [(-2.7, ZM), (20, 17.9), (20, 9.4)]; bande = plaque('bande', [(-121.6, Z0+.1), (-111, 24.6), (-110.3, 25.9), (-108.8, 27.4), (108.8, 27.4), (110.3, 25.9), (111, 24.6), (121.6, Z0+.1)], .15, 5.1, GB, .25)
cut = [(rond(x-6.75, x+6.75, z-3.05, z+3.05, .5, 2), -1, 21) for x, z in USB] + [(rond(-23.5-4.75, -23.5+4.75, ZM-1.85, ZM+1.85, 1.84, 6), -1, 12)] + [([(72.3+2.1*math.cos(math.radians(22.5*k)), ZM+2.1*math.sin(math.radians(22.5*k))) for k in range(16)], -1, 16)] + [(rond(83.7, 100.6, ZM-1.8, ZM+1.8, .4, 2), -1, 4.4)]
bool_(bande, boites(cut, NF)); bool_(corps, boites(cut[:-1], NF)); bool_(bande, plaque('t', rond(35.8, 60.9, ZM-1.7, ZM+1.7, .3, 2), -1, .55, GB)); lisser(bande)
T += [corps, cadre, lam, bande, plaque('cache_sd', rond(36, 60.7, ZM-1.5, ZM+1.5, .3, 2), .25, 1, GB)]
def usb(x, z, y0, s, h=1):                                                                # prise USB-A : fourreau de 13,1 x 5,7 et languette ; s = sens vers le fond
    f = lambda a, b: tuple(sorted((y0+s*a, y0+s*b))); o = plaque('u', rond(x-6.7, x+6.7, z-3, z+3, .5, 2), *f(.05, 19.6), NI); bool_(o, plaque('t', rond(x-6.2, x+6.2, z-2.45, z+2.45, .3, 2), *f(-1, 19.2), NI)); lisser(o)
    return [o, pave('l', x-5.4, x+5.4, *f(1.2, 19.4), z+.3, z+1.75, N)]
for x, z in USB: T += usb(x, z, .2, 1)
c_ = plaque('usbc', rond(-23.5-4.7, -23.5+4.7, ZM-1.8, ZM+1.8, 1.79, 6), .2, 9, NI); bool_(c_, plaque('t', rond(-23.5-4.2, -23.5+4.2, ZM-1.3, ZM+1.3, 1.29, 6), -1, 8.5, NI)); lisser(c_); T += [c_, pave('l', -26.6, -20.4, 1.2, 8.7, ZM-.35, ZM+.35, N)]
j_ = cyl('jack', (72.3, 4.2, ZM), 2.05, 8, 'y', N, 20); bool_(j_, cyl('t', (72.3, 3, ZM), 1.75, 8, 'y', NF, 16)); T.append(j_)
bouton = plaque('Bouton', rond(83.95, 100.35, ZM-1.55, ZM+1.55, .3, 2), -.25, 3.6, CH, .5, 1); bouton.name = 'Bouton_marche'; led = plaque('Voyant', [(106.4+.6*math.cos(math.pi*k/6), ZM+.6*math.sin(math.pi*k/6)) for k in range(12)], .08, .5, CH); led.name = 'Voyant_marche'
# --- arrière : tôle, bandeau noir, connecteurs ---
U = lambda p: -(p-997)/7.185; Z = lambda p: (832.6-p)/7.185; YA = 301.6
pt = [(58, 290), (75, 255), (390, 255), (440, 305), (945, 305), (985, 255), (1135, 255), (1145, 197), (1590, 197), (1610, 225), (1800, 225), (1830, 172), (1900, 172), (1900, 770), (58, 770)]
tole = plaque('tole', [(U(a), Z(b)) for a, b in pt], 300, YA, AC)
nb = plaque('bande_noire', rond(-L/2+2.4, L/2-2.4, Z0+2.4, H-2.4, 8, 5), 300, 303, NC); bool_(nb, plaque('t', [(U(a), Z(b)) for a, b in pt], 290, 310, NC)); lisser(nb)
def rc(a0, a1, b0, b1, r=.4): x0, x1 = sorted((U(a0), U(a1))); return rond(x0, x1, Z(b1), Z(b0), r, 2)
UA = [(U(p), Z(q)) for p, q in ((975, 663), (975, 723), (1114, 601), (1114, 663), (1114, 723))]; XR, ZR = U(975), Z(582)
HAUT = 15.55; FB = HAUT-.115; YJ = 1.0; XJ = -7.93; yf = lambda x: YJ+x-XJ; zf = lambda z: FB-z
s6 = open(os.path.join(BL, '06-Switch-Cisco-C9200L-24T-4G', 'switch.py'), encoding='utf8').read(); exec(s6[s6.index('def port():'):s6.index('modele = port()')])
MR = Matrix.Translation(Vector((XR, YA+.95, ZR-5.2))*MM) @ Matrix.Rotation(math.pi, 4, 'Z') @ Matrix.Rotation(math.pi, 4, 'Y') @ Matrix.Translation(Vector((0, 0, -HAUT))*MM)
hdmi = lambda x, z, e=0: [(x-7.1-e, z+2.3+e), (x-7.1-e, z-.6), (x-5.4, z-2.3-e), (x+5.4, z-2.3-e), (x+7.1+e, z-.6), (x+7.1+e, z+2.3+e)]
xd, xh, za = U(293), U(476), Z(728); dp = lambda e=0: [(xd-8+e*-1, za+2.4+e), (xd-8-e, za-2.4-e), (xd+6.2, za-2.4-e), (xd+8+e, za-.8), (xd+8+e, za+2.4+e)]
cut = lambda: [(rond(x-6.75, x+6.75, z-3.05, z+3.05, .5, 2), 281, 310) for x, z in UA] + [(rond(XR-7.1, XR+7.1, ZR-6.6, ZR+6, .3, 2), 281, 310), (hdmi(xh, za, .05), 290, 310), (dp(.05), 290, 310), (rc(1640, 1822, 272, 392, 1.5), 283, 310), ([(U(152)+3.9*math.cos(math.pi*k/10), Z(708)+3.9*math.sin(math.pi*k/10)) for k in range(20)], 290, 310)]
bool_(tole, boites(cut(), AC)); bool_(corps, boites(cut(), NF)); lisser(tole); lisser(corps); T += [tole, nb]
for x, z in UA: T += usb(x, z, YA, -1)
p_ = port(); p_.data.transform(MR); q = pave('cadre_rj', XR-7.4, XR+7.4, YA-.1, YA+.35, ZR-6.85, ZR+7.2, NI); bool_(q, plaque('t', [(XR+u, ZR-5.2+v) for u, v in ((-6.15, -.15), (6.15, -.15), (6.15, 6.95), (4.3, 6.95), (4.3, 8.4), (3.3, 8.4), (3.3, 10.55), (-3.3, 10.55), (-3.3, 8.4), (-4.3, 8.4), (-4.3, 6.95), (-6.15, 6.95))], 290, 310, NI)); T += [p_, q, pave('v', XR+4.4, XR+6.6, YA+.3, YA+.5, ZR+3.9, ZR+5.2, VT), pave('v', XR-6.6, XR-4.4, YA+.3, YA+.5, ZR+3.9, ZR+5.2, OG)]
for f_, l_ in ((hdmi, (xh, za)),):
    o = plaque('hdmi', f_(*l_), 291, YA+.4, NI); bool_(o, plaque('t', f_(*l_, -.45), 292, 310, NI)); T += [o, pave('l', xh-4.6, xh+4.6, 292, YA-.8, za+.2, za+1.0, N)]
o = plaque('dp', dp(.95), 289.5, YA+.4, N); bool_(o, plaque('t', dp(.2), 290.5, 310, N)); T += [o, pave('l', xd-5.5, xd+5.5, 292, YA-.8, za-.2, za+.8, N)]
o = cyl('audio', (U(152), 299, Z(708)), 3.85, 8, 'y', N, 24); bool_(o, cyl('t', (U(152), 300, Z(708)), 1.8, 10, 'y', NF, 16)); T.append(o)
xc, zc = U(1731), Z(332); cc = lambda e: [(xc-12-e, zc+7.75+e), (xc+12+e, zc+7.75+e), (xc+12+e, zc-3.5-e*.4), (xc+8-e*.1, zc-7.75-e), (xc-8+e*.1, zc-7.75-e), (xc-12-e, zc-3.5-e*.4)]
bk = plaque('c14', rc(1642, 1820, 274, 390, 1.4), 283.5, YA+.2, N); fl = plaque('c14b', rc(1617, 1840, 255, 420, 1), YA, YA+2, N)
for o in (bk, fl): bool_(o, plaque('t', cc(.32), 284.5, 310, N)); T.append(o)
T += [pave('b', xc+dx-1, xc+dx+1, 284, YA-3, zc+dz-2, zc+dz+2, NI) for dx, dz in ((-7, 1.8), (7, 1.8), (0, -2.2))]
T += [plaque('antenne', rc(70, 203, 305, 595, 1.2), YA, 307.6, N, .9), plaque('flex', rc(622, 868, 650, 750, .8), YA, 303, N, .3), plaque('boucle', [(U(a), Z(b)) for a, b in ((664, 305), (664, 235), (690, 195), (720, 183), (882, 183), (912, 195), (938, 235), (938, 305))], 302, 307.8, NC, 1.6), plaque('equerre', rc(1165, 1565, 170, 205, 1), YA, 306.5, N, .8), plaque('poignee', rc(1180, 1550, 212, 258, .3), YA, 305, AC, .4)]
T += [plaque('serial', rc(318, 408, 335, 545, 1), YA-.1, YA+.35, AC, .15)]              # emplacement du port série fermé : l'option est absente
for a in (1220, 1366): T.append(plaque('nervure', rc(a-11, a+11, 370, 755, 1.4), YA-.1, YA+.9, AC, .5))
T += [cyl('moletee', (U(1054), 304.2, Z(219)), 6.1, 7.2, 'y', N, 24)] + [cyl('vis', (U(a), YA+.6, Z(b)), 3.4, 1.6, 'y', AC, 16) for a, b in ((1868, 217), (1573, 283), (1568, 728), (1862, 743))] + [pave('psu', U(1905)+.8, U(1536), YA-.1, YA+.25, Z(768), Z(764), AC)]
T += [plaque('pied', rond(x-12, x+12, 0, Z0+.3, .1, 1), y, y+14, CA) for x in (-105, 105) for y in (22, 268)]
rai = joindre('t', [pave('t', *sorted((s*(L/2-.35), s*140)), 6.5, 299, 57.4, 57.9, NC) for s in (-1, 1)]); bool_(corps, rai); lisser(corps)
tour_ = joindre('Tour', T)
LO = [deco('Deco_face', [(-122, .11, 1.5), (122, .11, 1.5), (122, .11, 27), (-122, .11, 27)], [(0, 0), (1, 0), (1, 1), (0, 1)], (0, -1, 0)), deco('Deco_arriere', [(130, YA+.03, 3), (-130, YA+.03, 3), (-130, YA+.03, 92), (130, YA+.03, 92)], [(0, 0), (1, 0), (1, 1), (0, 1)], (0, 1, 0))]
b = boite(tour_); verif('largeur', b[0][1]-b[0][0], 270); verif('hauteur', b[2][1]-b[2][0], 95); verif('profondeur', b[1][1]-b[1][0], 308, .3); aretes(tour_, bouton, led); TT = arbre(tour_); croiser('bouton', TT, arbre(bouton)); croiser('bouton enfoncé 0,6', TT, arbre(bouton, Matrix.Translation((0, .0006, 0))))
def charger(f, n):
    with bpy.data.libraries.load(os.path.join(BL, f)) as (a, c): c.objects = [n]
    return c.objects[0]
fi = charger('08-Console-serie/serie.blend', 'Fiche'); croiser('fiche RJ45 dans le port réseau', TT, arbre(fi, MR @ Matrix.Translation(Vector((0, YJ-XJ, FB))*MM) @ Matrix(((0, 1, 0, 0), (1, 0, 0, 0), (0, 0, -1, 0), (0, 0, 0, 1)))))
us = charger('08-Console-serie/serie.blend', 'USB_A')
for i, (x, z) in enumerate(USB): croiser(f'USB façade {i+1}, à fond', TT, arbre(us, Matrix.Translation(Vector((x, 18.6, z))*MM) @ Matrix.Rotation(math.pi/2, 4, 'Z')))
for i, (x, z) in enumerate(UA): croiser(f'USB arrière {i+1}, à fond', TT, arbre(us, Matrix.Translation(Vector((x, YA-18.4, z))*MM) @ Matrix.Rotation(-math.pi/2, 4, 'Z')))
json.dump({'rj45': [[*(MR @ (Vector((0, YJ-XJ, FB))*MM))], [*(MR.to_3x3() @ Vector((0, 1, 0)))], [*(MR.to_3x3() @ Vector((0, 0, -1)))]], 'usb_face': USB, 'usb_dos': UA, 'c14': [xc, YA, zc], 'dp': [xd, YA, za]}, open(ICI+'/export/tour.json', 'w')); finir('tour')
