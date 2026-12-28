"""Angle minimal de l'ergot à chaque profondeur, sans croisement avec l'embase, et jeu de la fiche enclenchée."""
import bpy, os, math
from mathutils import Matrix, Vector
from mathutils.bvhtree import BVHTree
BL = 'E:/IST_Network_Lab/Blender/'; MM = .001; YJ, XJ, FB = 4.0, -7.93, 22.5-27.6-.115
E = bpy.data.objects['Embases']; EB = BVHTree.FromPolygons([v.co for v in E.data.vertices], [tuple(p.vertices) for p in E.data.polygons])
FA = bpy.data.objects['Facade']; FB_ = BVHTree.FromPolygons([v.co for v in FA.data.vertices], [tuple(p.vertices) for p in FA.data.polygons])
c = Vector((0, 0, 7.6))*MM
for fic, col in (('01-Cordon-Legrand-051762/cordon.blend', 'Connecteur'), ('02-Cordon-croise-StarTech-45CROSS3RD/croise.blend', 'Connecteur_A')):
    with bpy.data.libraries.load(BL+fic) as (a, b): b.collections = [col]
    o = next(o for o in b.collections[0].objects if o.name.startswith('Ergot')); q = [v.co/MM for v in o.data.vertices]; print('ERGOT', fic[:2], [(round(min(p[i] for p in q), 2), round(max(p[i] for p in q), 2)) for i in range(3)])
    T = [tuple(p.vertices) for p in o.data.polygons]
    def croise(rec, ang):
        M = Matrix.Translation(Vector((-17.6, YJ-XJ-rec, FB))*MM) @ Matrix(((0,1,0),(1,0,0),(0,0,-1))).to_4x4() @ Matrix.Translation(c) @ Matrix.Rotation(math.radians(-ang), 4, 'Y') @ Matrix.Translation(-c)
        t = BVHTree.FromPolygons([M @ v.co for v in o.data.vertices], T); return len(t.overlap(EB)) + len(t.overlap(FB_))
    tab = []
    for r in [i*.1 for i in range(0, 16)] + [2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 14]:
        an = [a/2 for a in range(0, 33) if not croise(r, a/2)]; tab.append((round(r, 2), an[0] if an else None, an[-1] if an else None))
    print('ANGLES', tab)
