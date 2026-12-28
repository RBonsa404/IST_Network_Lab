"""Imprimante HP LaserJet Pro M404dn (fiche 22) : 381 x 357 x 216 mm. Façade lue sur la photo HP, arrière sur la figure 1-2 du guide. X à droite vu de face, Y vers l'arrière (0 = façade), Z vers le haut."""
s_ = open('E:/IST_Network_Lab/Blender/11-Poste-HP/commun.py', encoding='utf8').read().replace('11-Poste-HP', '16-Imprimante-HP-M404dn'); exec(s_)
m_s = open(BL+'/15-Mobilier/mobilier.py', encoding='utf8').read(); exec(m_s[m_s.index('def niveaux'):m_s.index('def arrondi')])
BH = mat('Blanc_hp', (236, 237, 238), .55); JS = mat('Joint_sombre', (52, 53, 55), .7); NB = mat('Noir_bac', (17, 17, 18), .6); GV = mat('Gris_volet', (58, 59, 62), .55); NP = mat('Noir_panneau', (12, 12, 13), .18); GT = mat('Gris_touche', (150, 152, 156), .5)
YF, YA, XB, ZS, ZC = 4.0, 353.0, 187.0, 181.0, 196.0
# --- caisse et capot : joint du bac 2 à 69 mm, joint du capot à 181 mm ---
caisse = niveaux('caisse', -XB, XB, YF, YA, 13, [(3, 4), (4.5, 1.2), (7, 0), (68.3, 0), (68.6, 1.3), (69.6, 1.3), (69.9, 0), (179.6, 0), (180, .5), (180.9, 2.5)], BH, 6, 30); caisse.data.materials.append(JS)
for p in caisse.data.polygons:
    z = p.center.z/MM
    if 68.4 < z < 69.8 or 180.2 < z: p.material_index = len(caisse.data.materials)-1
capot = niveaux('capot', -190.5, 190.5, 0, 357, 15, [(181.05, 2.2), (182.2, .4), (183, 0), (187, 0), (188.4, .7), (194.6, 8.6), (196, 11.5)], BH, 6, 30)
# --- bac de sortie : creux noir en pente, volet gris en trois parties ---
creux = lambda m: profil('t', [(18.5, 189), (54, 187.5), (250, 146), (285, 152), (285, 203), (18.5, 203)], -114, 113, m)
bool_(capot, creux(NB)); bool_(caisse, creux(NB))
rain = joindre('t', [pave('t', a, b, 89.7, 90.4, 195.3, 200, JS) for a, b in ((-179.2, -114.6), (113.6, 179.2))]); bool_(capot, rain); T = []
for a, b in ((-113.3, -47.6), (-46.8, 45.8), (46.6, 112.3)): T.append(profil('volet', [(19.2, 189.3), (19.2, 194.6), (20.4, 195.9), (40, 195.4), (53, 191.2), (53, 187.9)], a, b, GV, .4))
T += [pave('levre', -112, 111, 272, 284.8, 183, 188.5, NB, .8)] + [cyl('rouleau', (x, 271.5, 178.5), 5.2, 16, 'x', GV, 14) for x in (-78, -28, 26, 76)] + [pave('nervure', x-.6, x+.6, 70, 235, 151, 0+z_, NB) for x, z_ in ()]
# --- pupitre incliné à 22 degrés ---
T.append(profil('pupitre', [(106, 196.1), (107, 197), (153, 215.2), (155.5, 216), (158.5, 215.4), (161, 211), (162.5, 196.1)], 106, 182, NP, .9))
av, ha = Vector((0, 46, 18.2)).normalized(), Vector((0, -18.2, 46)).normalized()          # le long de la pente, puis perpendiculaire
def pente(x, s, d): q = Vector((x, 107, 197))+av*s+ha*d; return (q.x, q.y, q.z)
# --- façade : poignée du bac 2, niveau de papier, bouton de marche ---
bool_(caisse, plaque('t', [(-50, 30), (50, 30), (47, 7.5), (-47, 7.5)], YF-3, YF+13, BH)); bool_(caisse, plaque('t', rond(-121, -115.6, 19, 34, 1, 3), YF-3, YF+5, BH)); T += [pave('niveau', -119.9, -116.7, YF+1.2, YF+4.6, 26, 29.5, JS, .3), pave('niveau_fond', -119.9, -116.7, YF+2.6, YF+4.9, 20, 25.8, GT, .3)]
bool_(caisse, plaque('t', rond(143, 170, 159, 170.4, 2.4, 5), YF-3, YF+3, JS)); bouton = plaque('Bouton', rond(143.4, 169.6, 159.4, 170, 2, 5), YF-.2, YF+2, BH, .3); bouton.name = 'Bouton_marche'
# --- flancs : joint de porte, bouton d'ouverture à droite, prises de main ---
bool_(caisse, joindre('t', [pave('t', *sorted((s*(XB-.9), s*(XB+5))), 25, 25.8, 71, 179, JS) for s in (-1, 1)])); bool_(caisse, pave('t', XB-4, XB+5, 33, 47, 148, 166, JS)); T.append(pave('ouverture', XB-3.6, XB+.5, 33.5, 46.5, 148.5, 165.5, BH, .8))
bool_(caisse, joindre('t', [profil('t', [(130, 58), (215, 58), (207, 40), (138, 40)], *sorted((s*(XB-15), s*(XB+5))), BH) for s in (-1, 1)]))
# --- arrière : porte, cache du bac 2, étiquettes ---
def cadre(x0, x1, z0, z1, l=.9, p=1.0): return [([(x0, z0), (x1, z0), (x1, z0+l), (x0, z0+l)], YA-p, YA+4), ([(x0, z1-l), (x1, z1-l), (x1, z1), (x0, z1)], YA-p, YA+4), ([(x0, z0+l+.01), (x0+l, z0+l+.01), (x0+l, z1-l-.01), (x0, z1-l-.01)], YA-p, YA+4), ([(x1-l, z0+l+.01), (x1, z0+l+.01), (x1, z1-l-.01), (x1-l, z1-l-.01)], YA-p, YA+4)]
for q in cadre(-95, 170, 73, 176)+cadre(-93, 168, 22, 66): bool_(caisse, plaque('t', *q, JS))
bool_(caisse, plaque('t', rond(32, 82, 158, 171, 1.5, 3), YA-9, YA+4, BH)); T.append(pave('gachette', 35, 79, YA-7.5, YA-5.5, 165, 170.6, BH, .4)); bool_(caisse, plaque('t', [(30, 66.5), (84, 66.5), (84, 46), (30, 46)], YA-12, YA+4, NB))
# --- connecteurs, couchés d'un quart de tour (figure 1-2) ---
XP, ZA, ZU, ZR, XS, ZP = -144.0, 146.0, 125.0, 104.0, -126.0, 27.5
R9 = Matrix(((0, 0, -1, 0), (0, 1, 0, 0), (1, 0, 0, 0), (0, 0, 0, 1))); tr = lambda c, x, z: [(x-b, z+a) for a, b in c]
def coucher(o, x, z): o.data.transform(Matrix.Translation(Vector((x, 0, z))*MM) @ R9); return o
UB = lambda e=0: [(-4.25-e, -3.95-e), (4.25+e, -3.95-e), (4.25+e, 2.0+e*.4), (2.4+e*.4, 3.95+e), (-2.4-e*.4, 3.95+e), (-4.25-e, 2.0+e*.4)]
CI = lambda e: [(-12-e, 7.75+e), (12+e, 7.75+e), (12+e, -3.5-e*.4), (8-e*.1, -7.75-e), (-8+e*.1, -7.75-e), (-12-e, -3.5-e*.4)]
FR = [(-6.15, -5.35), (6.15, -5.35), (6.15, 1.75), (4.3, 1.75), (4.3, 3.2), (3.3, 3.2), (3.3, 5.35), (-3.3, 5.35), (-3.3, 3.2), (-4.3, 3.2), (-4.3, 1.75), (-6.15, 1.75)]
for c, x, z, p in ((rond(-6.75, 6.75, -3.05, 3.05, .5, 2), XP, ZA, 21), (rond(-6, 6, -5.7, 5.7, .6, 2), XP, ZU, 17), (rond(-7.5, 7.5, -7.6, 6.2, .3, 2), XP, ZR, 21), (rond(-15, 15, -10.6, 10.6, 1.5, 3), XS, ZP, 18.5)): bool_(caisse, plaque('t', tr(c, x, z), YA-p, YA+5, NF))
s11 = open(BL+'/11-Poste-HP/tour.py', encoding='utf8').read(); exec(s11[s11.index('def usb('):s11.index('for x, z in USB: T += usb')])
T += [coucher(o, XP, ZA) for o in usb(0, 0, YA, -1)]
o = plaque('usbb', rond(-5.9, 5.9, -5.6, 5.6, .6, 2), YA-16.5, YA+.1, N); bool_(o, plaque('t', UB(.05), YA-13, YA+3, N)); T += [coucher(o, XP, ZU), coucher(pave('langue', -2.7, 2.7, YA-13.2, YA-3.5, -1.5, 1.5, N, .2), XP, ZU)]
HAUT = 15.55; FB = HAUT-.115; YJ = 1.0; XJ = -7.93; yf = lambda x: YJ+x-XJ; zf = lambda z: FB-z
s6 = open(BL+'/06-Switch-Cisco-C9200L-24T-4G/switch.py', encoding='utf8').read(); exec(s6[s6.index('def port():'):s6.index('modele = port()')])
MR = Matrix.Translation(Vector((XP, 0, ZR))*MM) @ R9 @ Matrix.Translation(Vector((0, YA+.95, -5.2))*MM) @ Matrix.Rotation(math.pi, 4, 'Z') @ Matrix.Rotation(math.pi, 4, 'Y') @ Matrix.Translation(Vector((0, 0, -HAUT))*MM)
p_ = port(); p_.data.transform(MR); T.append(p_); q = pave('cadre_rj', -7.45, 7.45, YA-.1, YA+.35, -7.55, 6.15, NI); bool_(q, plaque('t', FR, YA-3, YA+3, NI)); T.append(coucher(q, XP, ZR))
bk = plaque('c14', rond(-14.9, 14.9, -10.5, 10.5, 1.4, 3), YA-18.4, YA+.3, N); bool_(bk, plaque('t', CI(.32), YA-17.1, YA+5, N)); T.append(coucher(bk, XS, ZP))
T += [coucher(pave('b', dx-1, dx+1, YA-17.6, YA-4.6, dz-2, dz+2, NI), XS, ZP) for dx, dz in ((-7, 1.8), (7, 1.8), (0, -2.2))]
for k in range(4): bool_(caisse, plaque('t', rond(-152+7*k, -149.6+7*k, 50, 78, 1.1, 3), YA-4, YA+4, NB))
T += [cyl('pied', (x, y, 1.6), 9, 3.2, 'z', CA, 16) for x in (-160, 160) for y in (32, 325)]
for o in (caisse, capot):                                                                  # intérieur du bac de sortie en noir
    if NB.name not in [m.name for m in o.data.materials]: o.data.materials.append(NB)
    i_ = [m.name for m in o.data.materials].index(NB.name); n_ = 0
    for p in o.data.polygons:
        c = p.center/MM
        if -114.2 < c.x < 113.2 and 18.3 < c.y < 285.2 and 145 < c.z < 195.9: p.material_index = i_; n_ += 1
    print('COTE noir', o.name, n_)
for o in (caisse, capot): lisser(o)
im_ = joindre('Imprimante', [caisse, capot]+T)
YD = YF-.27; q4 = [(0, 0), (1, 0), (1, 1), (0, 1)]
deco('Deco_face', [(-170, YD, 75), (175, YD, 75), (175, YD, 175), (-170, YD, 175)], q4, (0, -1, 0)); deco('Deco_arriere', [(90, YA+.45, 10), (-175, YA+.45, 10), (-175, YA+.45, 165), (90, YA+.45, 165)], q4, (0, 1, 0))
deco('Deco_panneau', [pente(108, 1.5, .06), pente(180, 1.5, .06), pente(180, 47.5, .06), pente(108, 47.5, .06)], q4, ha); deco('Ecran_lcd', [pente(120, 27, .12), pente(165.5, 27, .12), pente(165.5, 40.5, .12), pente(120, 40.5, .12)], q4, ha)
b = boite(im_); verif('largeur', b[0][1]-b[0][0], 381); verif('profondeur', b[1][1]-b[1][0], 357); verif('hauteur', b[2][1]-b[2][0], 216); aretes(im_, bouton); TT = arbre(im_); croiser('bouton', TT, arbre(bouton)); croiser('bouton enfoncé 0,6', TT, arbre(bouton, Matrix.Translation((0, .0006, 0))))
def charger(f, n):
    with bpy.data.libraries.load(os.path.join(BL, f)) as (a, c): c.objects = [n]
    return c.objects[0]
PR = MR @ Matrix.Translation(Vector((0, YJ-XJ, FB))*MM); croiser('fiche RJ45 à fond', TT, arbre(charger('08-Console-serie/serie.blend', 'Fiche'), PR @ Matrix(((0, 1, 0, 0), (1, 0, 0, 0), (0, 0, -1, 0), (0, 0, 0, 1)))))
c13 = charger('14-Courant-et-cordons/courant.blend', 'IEC_C13'); a_, h_ = Vector((0, -1, 0)), Vector((1, 0, 0)); Rc = Matrix((a_, h_.cross(a_), h_)).transposed().to_4x4(); nez = Vector((XS, YA+.3-16.3, ZP))
for rec in (0, 4, 9, 14): croiser(f'C13, recul {rec}', TT, arbre(c13, Matrix.Translation((nez-a_*rec)*MM) @ Rc))
usa = charger('08-Console-serie/serie.blend', 'USB_A'); croiser('USB-A à fond', TT, arbre(usa, Matrix.Translation(Vector((XP, YA-18.4, ZA))*MM) @ R9 @ Matrix.Rotation(-math.pi/2, 4, 'Z')))
json.dump({'rj45': [c/MM for c in PR.translation], 'rj45_haut': [*(MR.to_3x3() @ Vector((0, 0, -1)))], 'c14': [*nez], 'c14_haut': [1, 0, 0], 'usb_a': [XP, YA-18.4, ZA], 'usb_b': [XP, YA, ZU]}, open(ICI+'/export/poses.json', 'w'), indent=1); print(open(ICI+'/export/poses.json').read()); finir('imprimante')
