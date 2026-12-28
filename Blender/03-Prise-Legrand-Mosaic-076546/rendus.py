"""Rendus de validation. Usage : blender -b prise.blend -P rendus.py -- vues"""
import bpy, math, sys, os
from mathutils import Vector, Matrix
ICI = os.path.dirname(bpy.data.filepath); OUT = 'E:/IST_Network_Lab/Rendus/03-Prise-Legrand-Mosaic-076546/'
s = open(os.path.join(os.path.dirname(ICI), '02-Cordon-croise-StarTech-45CROSS3RD', 'rendus.py'), encoding='utf8').read()
exec(s[s.index('S = bpy'):s.index("OUT = 'E:")].rstrip().rstrip(';') + '\n' + s[s.index('p = bpy.context.pref'):s.index('lc = bpy')])
S.cycles.samples = 64; a.inputs[1].default_value = .55
O = Vector((0, 0, 0)); aire((-.25, -.35, .35), O, .3, 3.2); aire((.35, -.3, .1), O, .3, 1.0); aire((0, .4, .3), O, .3, 1.6)
S.render.resolution_x = 1500; S.render.resolution_y = 850
YJ, XJ = 4.0, -7.93
def brancher(fic, col, x):
    with bpy.data.libraries.load(os.path.join(os.path.dirname(ICI), fic)) as (d, e): e.collections = [col]
    o = bpy.data.objects.new('b', None); o.instance_type = 'COLLECTION'; o.instance_collection = e.collections[0]; S.collection.objects.link(o)
    o.matrix_world = Matrix.Translation(Vector((x, YJ-XJ, 22.5-27.6-.115))*MM) @ Matrix(((0, 1, 0), (1, 0, 0), (0, 0, -1))).to_4x4()
for v in vues:
    if v == 'face': cam(Vector((0, -.5, 0)), O, ortho=.125, up='Y')
    if v == 'trois_quarts': cam(Vector((-.23, -.38, .20)), Vector((0, .008, 0)), focale=118)
    if v == 'dos': cam(Vector((.22, .36, .20)), Vector((0, .014, 0)), focale=110)
    if v == 'detail': bpy.data.objects['Volet_D'].location.z = .0122; cam(Vector((-.03, -.20, .05)), Vector((.004, 0, -.004)), focale=95)
    if v == 'branche':
        bpy.data.objects['Volet_D'].location.z = bpy.data.objects['Volet_G'].location.z = .0122
        brancher('01-Cordon-Legrand-051762/cordon.blend', 'Connecteur', -17.6); brancher('02-Cordon-croise-StarTech-45CROSS3RD/croise.blend', 'Connecteur_A', 17.6); cam(Vector((-.24, -.36, .16)), Vector((0, -.012, -.002)), focale=95)
    S.render.filepath = OUT + v + '.png'; bpy.ops.render.render(write_still=True); print('RENDU', v)
