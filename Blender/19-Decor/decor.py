"""Décor du hall : loge vitrée du gardien (2,40 x 1,70 m, 2,10 de haut) et horloge murale de 30 cm. Dimensions : hypothèses usuelles, posées d'après le plan 04.
Loge : X vers la droite vue du hall, Y vers l'arrière, origine à l'angle extérieur, au sol. Face à guichet de 0 à 2400 ; retour avec porte de 0 à 1700. Les vitres sont posées dans Unity."""
s_ = open('E:/IST_Network_Lab/Blender/11-Poste-HP/commun.py', encoding='utf8').read().replace('11-Poste-HP', '19-Decor'); exec(s_)
AL = mat('Alu_blanc', (232, 233, 232), .4); PN = mat('Panneau_bleu', (88, 108, 134), .5); TB = mat('Tablette', (196, 182, 158), .45); IN = mat('Inox', (178, 180, 182), .38, 1); CA = mat('Cadran', (246, 246, 242), .5); NO = mat('Noir', (22, 22, 24), .5); RO = mat('Rouge', (176, 30, 28), .5)
E_ = 50; H = 2100; A = 1000; C = []
def montant(x, y, z0=0, z1=H): C.append(pave('montant', x-E_/2, x+E_/2, y, y+E_, z0, z1, AL, 1.5))
# façade du guichet : trois travées, y de 0 à 50
XM = [E_/2, 800, 1600, 2400-E_/2]
for x in XM: montant(x, 0)
for a, b in zip(XM, XM[1:]):
    x0, x1 = a+E_/2, b-E_/2
    for z in ((0, 60), (A-25, A+25), (H-50, H)): C.append(pave('traverse', x0, x1, 2, 48, *z, AL, 1))
    C.append(pave('allege', x0, x1, 12, 38, 60, A-25, PN, 1))
C.append(pave('guichet', XM[1]+E_/2, XM[2]-E_/2, 2, 48, 1195, 1225, AL, 1))                       # passe-documents de 170 mm
C.append(pave('tablette', XM[1]-60, XM[2]+60, -250, 0, A+25, A+53, TB, 3)); C += [pave('equerre', x-3, x+3, -200, 1.9, A-150, A+24.9, AL, .5) for x in (XM[2], XM[1])]
# retour : y de 50 à 1700, plan x de 0 à 50 ; porte de 830 entre 760 et 1610
def cote(y0, y1, z0, z1, m, e=0, b=1): C.append(pave('cote', e, 50-e, y0, y1, z0, z1, m, b))
for y in (710, 1650): cote(y, y+50, 0, H, AL)
for z in ((0, 60), (A-25, A+25), (H-50, H)): cote(50, 710, *z, AL, 2)
cote(50, 710, 60, A-25, PN, 12); cote(760, 1650, 2050, H, AL, 2)
loge = joindre('Loge', C); b = boite(loge); verif('loge largeur', b[0][1]-b[0][0], 2400); verif('loge hauteur', b[2][1]-b[2][0], 2100); aretes(loge)
# porte vitrée fermée, 884 x 2040
P = []
for y in ((763, 853), (1557, 1647)): P.append(pave('ouvrant', 5, 45, *y, 8, 2046, AL, 1.5))
for z in ((8, 118), (A-25, A+25), (1956, 2046)): P.append(pave('ouvrant', 6, 44, 853, 1557, *z, AL, 1))
P.append(pave('bas', 12, 38, 853, 1557, 118, A-25, PN, 1))
for s in (-1, 1):
    X = lambda d: (45+d) if s > 0 else (5-d); P += [cyl('rosace', (X(4), 815, 1050), 24, 8, 'x', IN, 24), cyl('axe', (X(28), 815, 1050), 9, 48, 'x', IN, 14), cyl('bec', (X(48), 875, 1050), 9, 125, 'y', IN, 14)]
porte = joindre('Porte_loge', P); aretes(porte)
# horloge de 300 mm : boîtier, cadran, 60 repères ; aiguilles séparées, axe à l'origine
def disque(nom, r, y0, y1, m, n=64): return cyl(nom, (0, (y0+y1)/2, 0), r, y1-y0, 'y', m, n)
co = disque('corps', 150, -40, 0, NO, 72); cr = disque('creux', 138, -45, -22, CA, 72); bool_(co, cr); K = [co, disque('cadran', 137.8, -23, -21.5, CA, 72)]
for i in range(60):
    g = i % 5 == 0; l, w = (22, 5) if g else (8, 1.6); a = math.radians(6*i); q = pave('repere', -w/2, w/2, -23.5, -22.5, 128-l, 128, NO); q.data.transform(Matrix.Rotation(a, 4, 'Y')); K.append(q)
h = joindre('Horloge', K); b = boite(h); verif('horloge diamètre', b[0][1]-b[0][0], 300); aretes(h)
def aiguille(nom, L, w, y, m, q): o = joindre(nom, [pave('a', -w/2, w/2, y-.6, y+.6, -q, L, m), cyl('moyeu', (0, y, 0), w*.9, 1.4, 'y', m, 20)]); return o
for a in (('Aiguille_heures', 76, 8, -26, NO, 16), ('Aiguille_minutes', 112, 5.5, -29, NO, 20), ('Aiguille_secondes', 118, 1.6, -32, RO, 28)): aretes(aiguille(*a))
finir('decor')
