"""Onduleur APC Smart-UPS SMT1500RMI2U, 2U. Cotes de la fiche : 86 × 432 × 457 mm, 28,64 kg, 4 prises C13 et 2 cavaliers, entrée C14, SmartSlot, USB, série. Aspect : photo de la fiche. En mm.
X vers la droite vu de face, avant vers -Y (0 = face des montants), Z = 0 au bas de l'unité."""
import bpy, bmesh, math, os
from mathutils import Vector, Matrix
ICI = os.path.dirname(os.path.abspath(__file__)); BL = os.path.dirname(ICI)
src = open(os.path.join(BL, '02-Cordon-croise-StarTech-45CROSS3RD', 'croise.py'), encoding='utf8').read(); exec(src[src.index('ICI ='):src.index('# --- fiche transparente')]); ICI = os.path.dirname(os.path.abspath(__file__))
s2 = open(os.path.join(BL, '03-Prise-Legrand-Mosaic-076546', 'prise.py'), encoding='utf8').read(); exec(s2[s2.index('def plaque'):s2.index('arc = lambda')])
for m_ in list(bpy.data.materials): bpy.data.materials.remove(m_)
AC = mat('Acier', (188, 190, 192), .42, .6); N = mat('Noir_plastique', (26, 28, 30), .45); NB = mat('Noir_brillant', (12, 13, 15), .2); GF = mat('Gris_fonce', (60, 64, 68), .45); NI = mat('Nickel', (200, 196, 188), .3, 1); VT = mat('Vert_batterie', (60, 150, 90), .5); VO = mat('Voyant', (90, 110, 160), .4); PL = mat('Decor', (190, 193, 197), .5)
Z0 = (88.9-86)/2; Z1 = Z0+86; C = []; F0 = -36; P = 457+F0                                 # F0 : saillie de la façade, hypothèse
def B(x0, x1, y0, y1, z0, z1, m, b=0): o = pave('b', x0, x1, y0, y1, z0, z1, m, b); C.append(o); return o
B(-216, 216, 0, P-1.2, Z0, Z1, AC, .5); C += [cyl('creux', (x, y, Z1-.02), 14, .05, 'z', GF, 32) for x in (-110, -30) for y in (60, 130)] + [cyl('vis', (x, y, Z1-.05), 2.8, .2, 'z', GF, 16) for x in (-205, 205) for y in (24, 210, 400)]
# oreilles à quatre trous
def ov(x, z): return pave('t', x-5, x+5, -9, 9, z-3.4, z+3.4, N, 0)
for s in (-1, 1):
    a, b = sorted((s*214, s*241.3)); o = plaque('oreille', [(a, Z0+1), (b, Z0+1), (b, Z1-1), (a, Z1-1)], -2.6, 0, N, .4)
    for z in (6.35, 22.23, 66.67, 82.55): bool_(o, ov(s*232.6, z))
    C.append(o)
# façade
f = pave('facade', -215, 215, F0, -.2, Z0-.2, Z1+.2, N, 3); bool_(f, pave('t', -201, 112, F0-5, F0+9, Z0+11, Z1-13, N)); bool_(f, pave('t', 124, 203, F0-5, F0+7, Z0+9, Z1-13, N)); C.append(f)
for k in range(7):                                                                         # lames inclinées
    z = Z0+12.2+8.75*k; C.append(profil('lame', [(F0+1.2, z), (F0+9.2, z+1.8), (F0+9.2, z+8.0), (F0+7.6, z+7.8)], -200.5, 111.5, N, .3))
for x in (118, 209): C.append(profil('poignee', [(F0-3.2, Z0+22), (F0-3.2, Z1-26), (F0+.6, Z1-10), (F0+.6, Z0+7)], x-4.6, x+4.6, GF, .8))
B(128, 199, F0+4.6, F0+7.2, Z0+10.5, Z1-14.5, NB, .5)
for x0, x1, z0, z1 in ((131, 196, Z1-21, Z1-17), (131, 161, Z0+13, Z0+17), (131, 161, Z0+20, Z0+24), (166, 196, Z0+13, Z0+17), (166, 196, Z0+20, Z0+24)): B(x0, x1, F0+3.8, F0+5, z0, z1, GF, .5)
# arrière (disposition : hypothèse) : 4 C13, C14, disjoncteur, SmartSlot, USB, série, connecteur de batterie, ventilation
PA = P; B(-215.5, 215.5, P-1.2, P-.0, Z0+.4, Z1-.4, N)
def c13(x, z, m=NB): B(x-14.2, x+14.2, P-.2, P+.5, z-11, z+11, N, .4); B(x-12.1, x+12.1, P+.4, P+.65, z-8.1, z+8.1, m, 0); C.extend(pave('fente', x+d-1, x+d+1, P+.6, P+.8, z-3+(2.5 if d == 0 else 0), z+3+(2.5 if d == 0 else 0), GF) for d in (-7, 0, 7))
for x in (-40, -8): [c13(x, z) for z in (Z0+24, Z0+50)]
B(-92, -62, P-.2, P+.8, Z0+34, Z0+58, N, .5); B(-89.5, -64.5, P+.7, P+.95, Z0+37, Z0+54, NB); C += [pave('broche', x-1, x+1, P+.8, P+1.1, Z0+43, Z0+49, NI) for x in (-84, -77, -70)]; C.append(cyl('disjoncteur', (-77, P+3, Z0+19), 5, 6.4, 'y', N, 24, 4.4))
B(20, 120, P-.2, P+.9, Z0+6, Z0+42, GF, .4); C += [cyl('v', (x, P+1.6, Z0+24), 3.2, 2, 'y', NI, 18) for x in (26, 114)]
B(24, 40, P-.2, P+.7, Z0+56, Z0+68, NI); B(26, 38, P+.6, P+.8, Z0+57, Z0+67, NB); B(52, 83, P-.2, P+.7, Z0+55.5, Z0+68, NI); B(56, 79, P+.6, P+1.4, Z0+57.5, Z0+66, NB, .4); B(150, 206, P-.2, P+1, Z0+8, Z0+44, VT, .6)
C += [pave('ouie', x, x+2.6, P-.2, P+.15, z0, z0+22, GF) for x in range(-206, -104, 6) for z0 in (Z0+10, Z0+36)]
ond = joindre('Onduleur_SMT1500', C)
def plan(nom, x0, x1, y, z0, z1, m, uv): o = objet(nom, [(x0, y, z0), (x1, y, z0), (x1, y, z1), (x0, y, z1)], [(0, 1, 2, 3)], m); u = o.data.uv_layers.new(name='palette'); [setattr(u.data[l.index], 'uv', uv[l.vertex_index]) for l in o.data.loops]; [p.flip() for p in o.data.polygons if p.normal.y > 0]; return o
plein = [(0, 0), (1, 0), (1, 1), (0, 1)]; plan('Deco_marque', -178, -142, F0+.4, Z0+31, Z0+43, PL, plein); plan('Voyant', 130, 197, F0+4.5, Z0+27, Z1-23, VO, plein)
ok = True
def verif(nom, lu, voulu, tol=.05):
    global ok; b = abs(lu-voulu) <= tol; ok &= b; print(f"COTE {nom}: {lu:.2f} pour {voulu:.2f} {'OK' if b else 'ECART'}")
q = [v.co/MM for v in ond.data.vertices]; ca = [p for p in q if p.y > 1]; verif('largeur du corps', max(p.x for p in ca)-min(p.x for p in ca), 432); verif('largeur aux oreilles', max(p.x for p in q)-min(p.x for p in q), 482.6); verif('hauteur', max(p.z for p in ca)-min(p.z for p in ca), 86, .1); verif('façade au dos', P-F0, 457)
bm = bmesh.new(); bm.from_mesh(ond.data); n = sum(1 for e in bm.edges if len(e.link_faces) != 2); bm.free(); print('ARETES ouvertes', n); ok &= n == 0
k = ond.modifiers.new('n', 'WEIGHTED_NORMAL'); k.keep_sharp = True; figer(ond); print('MAILLAGE', sum(len(p.vertices)-2 for p in ond.data.polygons))
for o in list(bpy.data.objects):
    if o.name not in {'Onduleur_SMT1500', 'Deco_marque', 'Voyant'}: bpy.data.objects.remove(o)
bpy.ops.outliner.orphans_purge(do_recursive=True); bpy.ops.wm.save_as_mainfile(filepath=os.path.join(ICI, 'onduleur.blend')); print('CONTROLE', 'OK' if ok else 'ECART')
