import bpy, math, sys, os
from mathutils import Vector, Matrix
ICI = os.path.dirname(bpy.data.filepath); OUT = 'E:/IST_Network_Lab/Rendus/05-Panneau-Legrand-LCS3-033761/'; os.makedirs(OUT, exist_ok=True)
s = open(os.path.join(os.path.dirname(ICI), '02-Cordon-croise-StarTech-45CROSS3RD', 'rendus.py'), encoding='utf8').read()
exec(s[s.index('S = bpy'):s.index("OUT = 'E:")].rstrip().rstrip(';') + '\n' + s[s.index('p = bpy.context.pref'):s.index('lc = bpy')])
S.cycles.samples = 48; a.inputs[1].default_value = .8; S.render.resolution_x = 1500; S.render.resolution_y = 800
aire((-.6, -.8, 1.0), Vector((0, .1, 0)), .8, 14); aire((.8, -.6, .5), Vector((0, .1, 0)), .6, 5)
k0, e0 = bpy.data.objects['Cassette'], bpy.data.objects['Etiquette']; im = bpy.data.images.load('E:/IST_Network_Lab/Textures/05-Panneau-Legrand-LCS3-033761/etiquettes_couleur.png')
for k in range(4):
    for o in (k0, e0):
        n = o.copy(); S.collection.objects.link(n); n.location.x = (k-1.5)*.11085
        if o is e0:
            n.data = o.data.copy(); m = bpy.data.materials.new('E'); m.use_nodes = True; q = m.node_tree; t = q.nodes.new('ShaderNodeTexImage'); t.image = im; q.links.new(t.outputs[0], next(x for x in q.nodes if x.type == 'BSDF_PRINCIPLED').inputs['Base Color']); n.data.materials[0] = m
            for l in n.data.uv_layers['palette'].data: l.uv[1] = (l.uv[1]+3-k)/4
k0.hide_render = e0.hide_render = True
for v in vues:
    if v == 'photo': cam(Vector((.75, -1.5, .62)), Vector((-.005, .08, .02)), focale=112)
    if v == 'face': cam(Vector((-.13, -.6, .022)), Vector((-.13, 0, .022)), ortho=.25)
    if v == 'arriere': cam(Vector((-.35, .85, .5)), Vector((-.08, .13, .01)), focale=80)
    if v == 'detail': cam(Vector((-.32, -.28, .12)), Vector((-.17, .01, .015)), focale=62)
    S.render.filepath = OUT + v + '.png'; bpy.ops.render.render(write_still=True); print('RENDU', v)
