"""Serveur Dell PowerEdge R250, 1U, façade 4 disques 3,5 pouces et capot avant. Cotes : manuel Dell, tableau 1 (Xa 482, Xb 434, Y 42,8, Za 35,64, Zb 534,59, Zc 563). Aspect : photo de la fiche. En mm.
X vers la droite vu de face, avant vers -Y (0 = face des montants), Z = 0 au bas de l'unité."""
import bpy, bmesh, math, os, json
from mathutils import Vector, Matrix
ICI = os.path.dirname(os.path.abspath(__file__)); BL = os.path.dirname(ICI)
src = open(os.path.join(BL, '02-Cordon-croise-StarTech-45CROSS3RD', 'croise.py'), encoding='utf8').read(); exec(src[src.index('ICI ='):src.index('# --- fiche transparente')]); ICI = os.path.dirname(os.path.abspath(__file__))
s2 = open(os.path.join(BL, '03-Prise-Legrand-Mosaic-076546', 'prise.py'), encoding='utf8').read(); exec(s2[s2.index('def plaque'):s2.index('arc = lambda')])
for m_ in list(bpy.data.materials): bpy.data.materials.remove(m_)
AC = mat('Acier', (176, 179, 183), .42, .8); N = mat('Noir_plastique', (22, 23, 25), .5); NB = mat('Noir_brillant', (12, 12, 14), .2); CH = mat('Champagne', (150, 143, 128), .38, .8); GF = mat('Gris_fonce', (52, 54, 58), .5); O_ = mat('Contacts_dores', (232, 190, 105), .22, 1); NI = mat('Nickel', (200, 196, 188), .3, 1); BO = mat('Bouton_orange', (196, 92, 52), .5); BV = mat('Bleu_vga', (34, 62, 140), .5); VO = mat('Voyant', (90, 110, 160), .4); PL = mat('Decor', (190, 193, 197), .5)
Z0 = (44.45-42.8)/2; Z1 = Z0+42.8; ZM = (Z0+Z1)/2; C = []
def B(x0, x1, y0, y1, z0, z1, m, b=0): o = pave('b', x0, x1, y0, y1, z0, z1, m, b); C.append(o); return o
def trous(o, l): [bool_(o, c) for c in l]
ch = pave('chassis', -217, 217, 0, 534.59, Z0, Z1, AC, .4)
trous(ch, [pave('t', x0, x1, 531, 540, z0, z1, N) for x0, x1, z0, z1 in ((-212, -128, Z0+2, Z1-2), (-118, 118, Z0+3, Z0+19), (128, 212, Z0+3, Z1-4))]); C.append(ch)
# capot : deux creux de prise, une ligne de jonction et des boutons de rail sur les flancs
B(-216.6, 216.6, 90, 90.8, Z1-.05, Z1+.0, GF); C += [cyl('creux', (-150, 60, Z1-.05), 13, .12, 'z', GF, 32), pave('creux', -18, 18, 118, 150, Z1-.05, Z1+.01, GF)]
C += [cyl('rail', (s*217.4, y, ZM), 2.6, 1.6, 'x', NI, 16) for s in (-1, 1) for y in (40, 205, 420)]
# oreilles et blocs de commande
for s in (-1, 1):
    a, b = sorted((s*216.8, s*241)); B(a, b, -2, 0, Z0, Z1, GF, .2); B(a+.2, b-.2, -22, -2, Z0+.2, Z1-.2, N, 1.2)
B(-238.5, -232.5, -22.25, -21.9, Z0+4, Z1-4, NB); C += [cyl('p', (-229, -22.1, z), .9, .3, 'y', GF, 12) for z in (10, 16, 22, 28, 34)]
C += [cyl('marche', (229, -22.3, 36), 3.4, .8, 'y', GF, 24), cyl('anneau', (229, -22.2, 36), 4.2, .4, 'y', NI, 24)]
B(226, 232, -22.15, -21.8, 17.5, 30, NB); B(228.3, 229.7, -22.2, -21.7, 18.6, 28.9, NI); B(227.5, 230.5, -22.15, -21.8, 8, 14.5, NB)
# quatre tiroirs de disque 3,5 pouces derrière le capot avant
for k in range(4):
    x0 = -212.5+106.4*k; x1 = x0+105.2; o = pave('disque', x0, x1, -19, 0, Z0+3, Z1-10, GF, .5); C.append(o)
    B(x0+4, x1-26, -19.6, -19, Z0+24, Z0+26, NI); B(x1-20, x1-3, -20.2, -19, Z0+6, Z0+25, N, .4); C.append(cyl('ouvre', (x1-11, -20.6, Z0+15.5), 4, 1, 'y', BO, 24)); C += [cyl('v', (x1-23, -19.1, z), .8, .4, 'y', VO, 10) for z in (Z0+9, Z0+22)]
B(-213, 213, -14, 0, Z1-9, Z1-2, N)
# capot avant : cadre, grille à nids d'abeille (image) et cinq entretoises
for z0, z1 in ((Z0+.3, Z0+3.4), (Z1-3.4, Z1-.3)): B(-216, 216, -33.6, -21, z0, z1, N, .5)
B(-216, -178, -33.6, -21, Z0+.3, Z1-.3, N, .6); B(178, 216, -33.6, -21, Z0+.3, Z1-.3, N, .6); B(-209, -187, -33.9, -33.4, Z0+9, Z1-9, GF, .3)
def barre(p, q, l=4.2):
    (x0, z0), (x1, z1) = p, q; d = math.hypot(x1-x0, z1-z0); u, v = (x1-x0)/d*.0, 0; n = l/2/abs((z1-z0)/d) if abs(z1-z0) > .01 else 0
    pts = [(x0-n, z0), (x0+n, z0), (x1+n, z1), (x1-n, z1)] if n else [(x0, z0-l/2), (x1, z0-l/2), (x1, z0+l/2), (x0, z0+l/2)]
    ar = sum(pts[i][0]*pts[(i+1) % 4][1]-pts[(i+1) % 4][0]*pts[i][1] for i in range(4)); C.append(plaque('barre', pts if ar > 0 else pts[::-1], -35.64, -29.5, CH, .5))
for k in range(-2, 3):
    c = k*74
    for s in (-1, 1): barre((c+s*24.5, Z1-.6), (c+s*13, ZM)); barre((c+s*24.5, Z0+.6), (c+s*13, ZM))
    barre((c-14.6, ZM), (c+14.6, ZM))
C += [cyl('serrure', (-161, -35, ZM), 8, 1.2, 'y', N, 32), cyl('barillet', (-161, -35.5, ZM), 4.2, .28, 'y', GF, 24)]
# arrière : alimentation, emplacements d'extension, ports (disposition : hypothèse)
P = 534.59; B(-211.5, -128.5, 533.6, 533.9, Z0+2.4, Z1-2.4, GF); C.append(cyl('ventilo', (-186, 533.9, ZM), 16.5, .4, 'y', N, 40)); C += [cyl('grille', (-186, 534.2, ZM), r, .5, 'y', NI, 40, r-.01) for r in (3,)]; B(-158, -131, 531.5, 534.2, ZM-11, ZM+11, N, .4); trou = B(-155.6, -133.4, 534.1, 534.35, ZM-7.2, ZM+7.2, NB); C += [pave('broche', x-1, x+1, 534.3, 534.5, ZM-2, ZM+3, NI) for x in (-151, -144.5, -138)]
B(-117.8, 117.8, 531.5, 532.5, Z0+3.2, Z0+18.8, AC); B(129, 211, 531.5, 532.5, Z0+3.2, Z1-4.2, GF); C += [pave('fente', x, x+2.2, 532.4, 532.7, Z0+8, Z1-9, NB) for x in range(136, 206, 5)]
for x, l in ((-106, 9.5), (-92, 9.5), (-76, 9.5)): B(x-l/2-1.6, x+l/2+1.6, 532.4, 534.4, Z0+4, Z0+18, NI, .2); B(x-5.9, x+5.9, 534.35, 534.5, Z0+5.4, Z0+14, NB)
for x in (-54, -38): B(x-6.7, x+6.7, 532.4, 534.4, Z0+7, Z0+13.6, NI); B(x-6, x+6, 534.35, 534.5, Z0+7.7, Z0+12.9, NB)
B(-22, 8.8, 532.4, 533.4, Z0+4.8, Z0+17.3, NI); B(-16, 2.8, 533.3, 534.4, Z0+6.3, Z0+15.8, BV, .6)
for x0, x1 in ((-207, -170), (-150, -113)):                                                   # deux anses, d'après la vue de dessus du manuel
    for x in (x0+1.7, x1-1.7): C.append(cyl('anse', (x, 547, Z0+7), 1.7, 28, 'y', NI, 14))
    C.append(cyl('anse', ((x0+x1)/2, 561.3, Z0+7), 1.7, x1-x0, 'x', NI, 14))
srv = joindre('Serveur_R250', C)
def plan(nom, x0, x1, y, z0, z1, m, uv): o = objet(nom, [(x0, y, z0), (x1, y, z0), (x1, y, z1), (x0, y, z1)], [(0, 1, 2, 3)], m); u = o.data.uv_layers.new(name='palette'); [setattr(u.data[l.index], 'uv', uv[l.vertex_index]) for l in o.data.loops]; [p.flip() for p in o.data.polygons if p.normal.y > 0]; return o
plein = [(0, 0), (1, 0), (1, 1), (0, 1)]
plan('Deco_grille', -178, 178, -29, Z0+3.4, Z1-3.4, PL, plein); plan('Deco_marque', -39, 39, -36.0, ZM-6.5, ZM+6.5, PL, plein); plan('Voyant', -233.6, -231.9, -22.35, Z0+9, Z1-9, VO, [(.5/64, .5)]*4)
ok = True
def verif(nom, lu, voulu, tol=.05):
    global ok; b = abs(lu-voulu) <= tol; ok &= b; print(f"COTE {nom}: {lu:.2f} pour {voulu:.2f} {'OK' if b else 'ECART'}")
q = [v.co/MM for v in srv.data.vertices]; verif('largeur', max(p.x for p in q)-min(p.x for p in q), 482); verif('hauteur', max(p.z for p in q)-min(p.z for p in q), 42.8); verif('avant', -min(p.y for p in q), 35.64); verif('arrière', max(p.y for p in q), 563, .1)
bm = bmesh.new(); bm.from_mesh(srv.data); n = sum(1 for e in bm.edges if len(e.link_faces) != 2); bm.free(); print('ARETES ouvertes', n); ok &= n == 0
k = srv.modifiers.new('n', 'WEIGHTED_NORMAL'); k.keep_sharp = True; figer(srv); print('MAILLAGE', sum(len(p.vertices)-2 for p in srv.data.polygons))
G = {'Serveur_R250', 'Deco_grille', 'Deco_marque', 'Voyant'}
for o in list(bpy.data.objects):
    if o.name not in G: bpy.data.objects.remove(o)
bpy.ops.outliner.orphans_purge(do_recursive=True); bpy.ops.wm.save_as_mainfile(filepath=os.path.join(ICI, 'serveur.blend')); print('CONTROLE', 'OK' if ok else 'ECART')
