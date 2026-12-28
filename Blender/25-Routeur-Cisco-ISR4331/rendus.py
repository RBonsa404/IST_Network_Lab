import bpy, math, sys, os
from mathutils import Vector, Matrix
ICI = os.path.dirname(bpy.data.filepath); OUT = 'E:/IST_Network_Lab/Rendus/25-Routeur-Cisco-ISR4331/'; TX = 'E:/IST_Network_Lab/Textures/25-Routeur-Cisco-ISR4331/'; os.makedirs(OUT, exist_ok=True)
s = open(os.path.join(os.path.dirname(ICI), '02-Cordon-croise-StarTech-45CROSS3RD', 'rendus.py'), encoding='utf8').read()
exec(s[s.index('S = bpy'):s.index("OUT = 'E:")].rstrip().rstrip(';') + '\n' + s[s.index('p = bpy.context.pref'):s.index('lc = bpy')])
P_ = .438; S.cycles.samples = 40; a.inputs[1].default_value = .8; S.render.resolution_x = 1500; S.render.resolution_y = 800
aire((-.6, -.8, 1.0), Vector((0, .1, 0)), .8, 14); aire((.8, -.6, .5), Vector((0, .1, 0)), .6, 5)
for o_, f_ in (('Deco_avant', 'avant'), ('Deco_caches', 'caches'), ('Deco_capot', 'capot'), ('Deco_arriere', 'arriere')):
    m = bpy.data.materials.new(o_); m.use_nodes = True; q = m.node_tree; t = q.nodes.new('ShaderNodeTexImage'); t.image = bpy.data.images.load(TX+f_+'.png'); b_ = next(x for x in q.nodes if x.type == 'BSDF_PRINCIPLED'); q.links.new(t.outputs[0], b_.inputs['Base Color']); q.links.new(t.outputs[1], b_.inputs['Alpha']); bpy.data.objects[o_].data.materials[0] = m
if any(v != 'photo' for v in vues): pass
for v in vues:
    bpy.data.objects['Equerres'].hide_render = bpy.data.objects['Vis_fixation'].hide_render = v != 'photo'
    if v == 'photo': cam(Vector((-.75, -1.4, .85)), Vector((0, .19, .0)), focale=85)
    if v == 'ports': cam(Vector((-.27, -.24, .11)), Vector((-.17, 0, .022)), focale=80)
    if v == 'arriere': cam(Vector((.55, 1.5, .5)), Vector((0, .35, .015)), focale=85)
    if v == 'console': cam(Vector((.24, .72, .12)), Vector((.16, P_, .022)), focale=75)
    if v == 'secteur': cam(Vector((-.08, .75, .12)), Vector((-.13, P_, .022)), focale=75)
    S.render.filepath = OUT + v + '.png'; bpy.ops.render.render(write_still=True); print('RENDU', v)
