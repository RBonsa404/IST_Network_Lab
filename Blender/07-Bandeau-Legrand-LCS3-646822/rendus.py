import bpy, math, sys, os
from mathutils import Vector, Matrix
ICI = os.path.dirname(bpy.data.filepath); OUT = 'E:/IST_Network_Lab/Rendus/07-Bandeau-Legrand-LCS3-646822/'; os.makedirs(OUT, exist_ok=True)
s = open(os.path.join(os.path.dirname(ICI), '02-Cordon-croise-StarTech-45CROSS3RD', 'rendus.py'), encoding='utf8').read()
exec(s[s.index('S = bpy'):s.index("OUT = 'E:")].rstrip().rstrip(';') + '\n' + s[s.index('p = bpy.context.pref'):s.index('lc = bpy')])
S.cycles.samples = 48; a.inputs[1].default_value = .8; S.render.resolution_x = 1500; S.render.resolution_y = 800
aire((-.6, -.8, 1.0), Vector((0, 0, 0)), .8, 14); aire((.6, -.8, .4), Vector((0, 0, 0)), .6, 6)
ec = bpy.data.objects['Eclipses']
for i in range(1, 8): o = ec.copy(); bpy.context.scene.collection.objects.link(o); o.location.x += .0417*i
f = bpy.data.objects['Fiche_CEE77']; e = math.radians(35); f0 = Matrix.Translation((-.29, -.02, -.02)) @ Matrix.Rotation(math.radians(20), 4, 'Z') @ Matrix.Rotation(math.radians(75), 4, 'X')
def pose(i): z = Vector((math.sin(e), 0, math.cos(e))); x = Vector((0, 1, 0)); return Matrix.Translation(((103.25+41.7*i-221)*.001, .015, .02215)) @ Matrix((x, z.cross(x), z)).transposed().to_4x4()
for v in vues:
    f.matrix_world = f0
    for n in ('Equerres', 'Attaches'): bpy.data.objects[n].hide_render = v == 'photo'
    if v == 'photo': cam(Vector((-.62, -.85, .36)), Vector((-.02, .02, .02)), focale=78)
    if v == 'face': f.matrix_world = Matrix.Translation((9, 0, 0)); cam(Vector((0, -.6, .022)), Vector((0, 0, .022)), ortho=.5)
    if v == 'bout': cam(Vector((-.40, -.28, .14)), Vector((-.2, .01, .02)), focale=70)
    if v == 'prises': f.matrix_world = pose(2); cam(Vector((-.17, -.26, .13)), Vector((-.075, 0, .02)), focale=60)
    if v == 'fiche': cam(Vector((-.10, -.16, .06)), Vector((-.29, -.02, -.02)), focale=80)
    S.render.filepath = OUT + v + '.png'; bpy.ops.render.render(write_still=True); print('RENDU', v)
