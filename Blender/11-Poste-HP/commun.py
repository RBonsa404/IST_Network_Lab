import bpy, bmesh, math, os, json, sys
from mathutils import Vector, Matrix
from mathutils.bvhtree import BVHTree
ICI = 'E:/IST_Network_Lab/Blender/11-Poste-HP'; BL = os.path.dirname(ICI)
src = open(os.path.join(BL, '02-Cordon-croise-StarTech-45CROSS3RD', 'croise.py'), encoding='utf8').read().replace("ICI = ", "ICI_ = "); exec(src[src.index('ICI_ ='):src.index('# --- fiche transparente')])
s2 = open(os.path.join(BL, '03-Prise-Legrand-Mosaic-076546', 'prise.py'), encoding='utf8').read(); exec(s2[s2.index('def plaque'):s2.index('arc = lambda')])
for m_ in list(bpy.data.materials): bpy.data.materials.remove(m_)
NL = mat('Noir_lamelles', (22, 22, 23), .5); NC = mat('Noir_capot', (32, 32, 33), .5); GB = mat('Gris_bandeau', (60, 60, 64), .5, .2); NF = mat('Noir_fond', (8, 8, 8), .8); AC = mat('Acier', (186, 188, 190), .45, 1); CH = mat('Chrome', (205, 206, 210), .2, 1); N = mat('Noir_plastique', (24, 24, 26), .5); O_ = mat('Contacts_dores', (232, 190, 105), .22, 1); TC = mat('Touches', (27, 27, 28), .55); NI = mat('Nickel', (200, 196, 188), .25, 1); CA = mat('Caoutchouc', (16, 16, 17), .85); VT = mat('Voyant_vert', (60, 120, 70), .4); OG = mat('Voyant_orange', (190, 120, 50), .4); PL = mat('Deco', (150, 150, 150), .5); EC = mat('Image', (30, 40, 60), .4)
def rond(x0, x1, z0, z1, r, n=5): return [(cx+r*math.cos(math.radians(a0+90*i/n)), cz+r*math.sin(math.radians(a0+90*i/n))) for cx, cz, a0 in ((x1-r, z1-r, 0), (x0+r, z1-r, 90), (x0+r, z0+r, 180), (x1-r, z0+r, 270)) for i in range(n+1)]
def boites(l, m):                                                                         # un seul outil fait de plusieurs prismes (contour, y0, y1)
    return joindre('t', [plaque('t', c, a, b, m) for c, a, b in l])
def deco(nom, pts, uv, vers, m=PL):
    o = objet(nom, pts, [tuple(range(4))], m); q = o.data.uv_layers.new(name='palette')
    for l in o.data.loops: c = o.data.vertices[l.vertex_index].co/MM; q.data[l.index].uv = uv[min(range(4), key=lambda k: (Vector(pts[k])-c).length)]
    for p in o.data.polygons:
        if p.normal.dot(Vector(vers)) < 0: p.flip()
    return o
ok = True
def boite(o): q = [v.co/MM for v in o.data.vertices]; return [(min(p[i] for p in q), max(p[i] for p in q)) for i in range(3)]
def verif(nom, lu, voulu, tol=.1):
    global ok; b = abs(lu-voulu) <= tol; ok &= b; print(f"COTE {nom}: {lu:.2f} pour {voulu:.2f} {'OK' if b else 'ECART'}")
def aretes(*os_):
    global ok
    for o in os_: b = bmesh.new(); b.from_mesh(o.data); n = sum(1 for e in b.edges if len(e.link_faces) != 2); t = sum(len(f.verts)-2 for f in b.faces); b.free(); ok &= n == 0; print('ARETES ouvertes', o.name, n, 'triangles', t)
def arbre(o, M=Matrix.Identity(4)): return BVHTree.FromPolygons([M @ v.co for v in o.data.vertices], [p.vertices for p in o.data.polygons])
def croiser(nom, a, b):
    global ok; n = len(a.overlap(b)); ok &= n == 0; print('CROISEMENT', nom, n, 'OK' if n == 0 else 'ECART')
def finir(nom): print('CONTROLE', nom, 'OK' if ok else 'ECART'); bpy.ops.wm.save_as_mainfile(filepath=f'{ICI}/{nom}.blend')
