"""Courant de la salle, cotes en mm. Double prise Legrand Mosaic 2 x 2P+T 0 771 02 (F02093FR/00 : 46 x 135 x 41 ; X à droite vu de face, Y vers le mur, 0 = face, Z haut).
Connecteurs de cordon IEC C13 et C15 (cotes Bulgin PX0587 : 26,4 x 18,4, 51,5 et 79) et DisplayPort : avant +X, nez à 0, haut +Z côté terre."""
s_ = open('E:/IST_Network_Lab/Blender/11-Poste-HP/commun.py', encoding='utf8').read().replace('11-Poste-HP', '14-Courant-et-cordons'); exec(s_)
s7 = open(BL+'/07-Bandeau-Legrand-LCS3-646822/bandeau.py', encoding='utf8').read(); exec(s7[s7.index('def anneau_'):s7.index('prises = []')]); exec(s7[s7.index('def sec('):s7.index('D = 18.45')])
W = mat('Blanc_9003', (236, 236, 231), .3); GR = mat('Gris_socle', (205, 206, 204), .45); N = mat('Noir_PVC', (24, 24, 25), .5); NI = mat('Nickel_c', (200, 196, 188), .3, 1); ECL = mat('Eclipse', (214, 214, 210), .45); PH = mat('Point_blanc', (250, 250, 250), .5); NF = mat('Noir_fond_c', (8, 8, 8), .8)
# --- double prise : plan de pose à y = 7 ---
PP_, FD, RB = 7.0, 15.0, 19.6; C = []; cote = plaque('plaque', [(-62.6, -23), (62.6, -23), (62.6, 23), (-62.6, 23)], 0, PP_, W, .5)
for x in (-45.1, 0, 45.1): bool_(cote, boites([([(x-.12, -24), (x+.12, -24), (x+.12, 24), (x-.12, 24)], -1, .5)], W))        # joints entre modules
CX = (-22.5, 22.5)
for x in CX: bool_(cote, cyl('t', (x, 3, 0), RB, 12, 'y', W, 64))
lisser(cote); C.append(cote); E0 = None
for x in CX:
    C.append(anneau_((x, 0), [(RB, .25), (19.35, .8), (19.15, FD), (19.15, FD+1.6), (20.6, FD+1.6), (20.6, PP_+.2), (RB, PP_-.1)], W)); fond = cyl('fond', (x, FD+1, 0), 19.14, 2, 'y', W, 64)
    for s in (-1, 1): bool_(fond, cyl('t', (x+s*9.5, FD+1, 0), 2.75, 6, 'y', W, 20))
    lisser(fond); C += [fond, cyl('terre', (x, FD-5.4, 10), 2.4, 11.2, 'y', NI, 20), cyl('terreb', (x, FD-11.7, 10), 1.35, 1.4, 'y', NI, 20, 2.4), cyl('phase', (x+14.6, FD-.01, 0), .8, .04, 'y', PH, 12)]
    if E0 is None: E0 = joindre('Eclipses', [cyl('e', (x+s*9.5, FD+2.6, 0), 3.4, .8, 'y', ECL, 20) for s in (-1, 1)])            # à gauche ; copiées dans Unity
so = pave('socle', -61, 61, PP_+.02, 34, -20.4, 20.4, GR, .6); bool_(so, pave('t', -43.5, 43.5, 6, 18.2, -20.42, 20.42, GR)) if False else None
for x in CX: bool_(so, cyl('t', (x, 11, 0), 20.75, 13.4, 'y', GR, 48))
for x in CX:
    for s in (-1, 1): bool_(so, cyl('t', (x+s*9.5, 26, 0), 2.75, 17.2, 'y', GR, 20))
lisser(so); C += [so, pave('bornes', -67.5, 67.5, 14, 41, -17, 17, GR, .8)]; bool_(C[-1], pave('t', -60.9, 60.9, 10, 34.05, -18, 18, GR)); lisser(C[-1])
for s in (-1, 1):
    for z in (-11, 0, 11): bool_(C[-1], pave('t', *sorted((s*63, s*70)), 27, 36, z-3.6, z+3.6, GR))
lisser(C[-1])
for x in (-53.8, 0, 53.8):
    for z in (1, -1): C.append(profil('crochet', [(PP_-.6, z*17.5), (PP_+6.5, z*17.5), (PP_+6.5, z*20.8), (PP_+4.2, z*23.4), (PP_+3.2, z*23.4), (PP_+2.6, z*20.8), (PP_-.6, z*20.8)], x-(6 if x else 1.6), x+(6 if x else 1.6), GR, .15))
pr = joindre('Prise_077102', C); b = boite(pr); verif('prise, hauteur', b[2][1]-b[2][0], 46.8 if b[2][1] > 23.1 else 46); verif('prise, largeur', b[0][1]-b[0][0], 135); verif('prise, profondeur', b[1][1]-b[1][0], 41)
# --- connecteurs IEC : nez à pans coupés côté terre ---
NEZ = [(-11.8, -7.6), (11.8, -7.6), (11.8, 3.3), (7.7, 7.6), (-7.7, 7.6), (-11.8, 3.3)]; PINS = ((-7, -2), (7, -2), (0, 2))
def prisme(nom, yz, x0, x1, m, bi=0): return profil(nom, yz, x0, x1, m, bi)
for nom in ('IEC_C13', 'IEC_C15'):
    nz = prisme('nez', NEZ, -18.6, 0, N, .5)
    for y, z in PINS: bool_(nz, pave('t', -17, 1, y-1.35, y+1.35, z-2.35, z+2.35, N))
    if nom.endswith('15'): bool_(nz, prisme('t', [(-2.2, -9), (2.2, -9)]+[(2.2*math.cos(math.radians(a)), -4.9+2.2*math.sin(math.radians(a))) for a in range(0, 181, 20)], -18.09, 1, N))
    lisser(nz); co = loft('corps', [sec(-18.1, 25.8, 17.8, 2.6), sec(-18.6, 26.4, 18.4, 3), sec(-36, 26.4, 18.4, 3.4), sec(-46, 21, 17, 5), sec(-51.5, 14, 14, 6.2)], N); K = [nz, co]
    for x in (-24, -27, -30, -33): K += [pave('strie', x-.7, x+.7, -8, 8, *sorted((s*9.1, s*9.7)), N, .25) for s in (-1, 1)]
    if nom.endswith('13'): K += [cyl('manchon', (-65, 0, 0), 4.7, 28, 'x', N, 24, 4.7)] + [cyl('bague', (x, 0, 0), 5.5, 2.4, 'x', N, 24) for x in (-55, -59, -63, -67, -71, -75)]
    K += [pave('contact', -16.9, -15.6, y-1.3, y+1.3, z-2.3, z+2.3, NI) for y, z in PINS]
    o = joindre(nom, K); b = boite(o); verif(nom+', longueur', b[0][1]-b[0][0], 79 if nom.endswith('13') else 51.5); verif(nom+', largeur', b[1][1]-b[1][0], 26.4)
# --- DisplayPort : coquille à un coin coupé, boîtier surmoulé (hypothèse de forme, coquille 16,1 x 4,8 usuelle) ---
dpc = lambda e: [(-7.95-e, -2.3-e), (7.95+e, -2.3-e), (7.95+e, 2.3+e), (-6.0-e*.5, 2.3+e), (-7.95-e, .4+e*.5)]
sh = prisme('coq', dpc(0), -12, 0, NI); bool_(sh, prisme('t', dpc(-.45), -10.4, 1, NI)); lisser(sh)
dp = joindre('DisplayPort', [sh, loft('corps', [sec(-11, 20.4, 10.4, 2), sec(-11.5, 21, 11, 2.4), sec(-33, 21, 11, 2.8), sec(-40, 13, 9.5, 4)], N), cyl('manchon', (-48, 0, 0), 3.6, 17, 'x', N, 20)]+[cyl('bague', (x, 0, 0), 4.2, 1.8, 'x', N, 20) for x in (-43, -46.5, -50, -53.5)])
aretes(pr, E0, *[bpy.data.objects[n] for n in ('IEC_C13', 'IEC_C15', 'DisplayPort')])
# --- la prise dans la goulotte, la fiche CEE 7/7 dans la prise ---
with bpy.data.libraries.load(BL+'/13-Goulotte-Legrand-Mosaic-075603/goulotte.blend') as (a_, c_): c_.objects = ['Corps']
with bpy.data.libraries.load(BL+'/07-Bandeau-Legrand-LCS3-646822/bandeau.blend') as (a_, d_): d_.objects = ['Fiche_CEE77']
TP = arbre(pr); croiser('prise dans la goulotte', arbre(c_.objects[0], Matrix.Translation(Vector((-500, PP_+.02, -25.5))*MM)), TP)
for x in CX: MF = Matrix.Translation(Vector((x, FD-.05, 0))*MM) @ Matrix(((0, 1, 0), (1, 0, 0), (0, 0, 1))).to_4x4(); croiser('fiche dans la prise', TP, arbre(d_.objects[0], MF))
for x in CX: MF = Matrix.Translation(Vector((x, FD-.05, 0))*MM) @ Matrix(((0, -1, 0), (1, 0, 0), (0, 0, 1))).to_4x4(); croiser('fiche tournée', TP, arbre(d_.objects[0], MF))
for f, o_ in (('06-Switch-Cisco-C9200L-24T-4G/switch', 'C15'), ('11-Poste-HP/tour', 'C13')):
    with bpy.data.libraries.load(f'{BL}/{f}.blend') as (a_, e_): print('OBJETS', f, a_.objects)
_f = arbre(d_.objects[0], Matrix.Translation(Vector((-22.5, FD-.05, 0))*MM) @ Matrix(((0, -1, 0), (1, 0, 0), (0, 0, 1))).to_4x4()); _p = pr.data; _l = TP.overlap(_f); _c = [(_p.polygons[a].center/MM) for a, b in _l]
if _c: print('OU', [(round(min(c[i] for c in _c), 1), round(max(c[i] for c in _c), 1)) for i in range(3)], set(tuple(round(v) for v in c) for c in _c[:60]))
finir('courant')
