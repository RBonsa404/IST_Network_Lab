import bpy, math, sys, os
from mathutils import Vector, Matrix
ICI = os.path.dirname(bpy.data.filepath); OUT = 'E:/IST_Network_Lab/Rendus/06-Switch-Cisco-C9200L-24T-4G/'; TX = 'E:/IST_Network_Lab/Textures/06-Switch-Cisco-C9200L-24T-4G/'; os.makedirs(OUT, exist_ok=True)
s = open(os.path.join(os.path.dirname(ICI), '02-Cordon-croise-StarTech-45CROSS3RD', 'rendus.py'), encoding='utf8').read()
exec(s[s.index('S = bpy'):s.index("OUT = 'E:")].rstrip().rstrip(';') + '\n' + s[s.index('p = bpy.context.pref'):s.index('lc = bpy')])
S.cycles.samples = 48; a.inputs[1].default_value = .8; S.render.resolution_x = 1500; S.render.resolution_y = 800
aire((-.6, -.8, 1.0), Vector((0, .1, 0)), .8, 14); aire((.8, -.6, .5), Vector((0, .1, 0)), .6, 5)
for o_, f_ in (('Deco_face', 'face'), ('Deco_capot', 'capot'), ('Deco_arriere', 'arriere')):
    m = bpy.data.materials.new(o_); m.use_nodes = True; q = m.node_tree; t = q.nodes.new('ShaderNodeTexImage'); t.image = bpy.data.images.load(TX+f_+'.png'); b_ = next(x for x in q.nodes if x.type == 'BSDF_PRINCIPLED'); q.links.new(t.outputs[0], b_.inputs['Base Color']); q.links.new(t.outputs[1], b_.inputs['Alpha']); bpy.data.objects[o_].data.materials[0] = m
if any(v != 'photo' for v in vues): pass
for v in vues:
    bpy.data.objects['Equerres'].hide_render = bpy.data.objects['Vis_fixation'].hide_render = v in ('photo', 'face')
    if v == 'photo': cam(Vector((-.62, -1.35, .75)), Vector((.0, .11, .015)), focale=105)
    if v == 'face': cam(Vector((0, -.6, .022)), Vector((0, 0, .022)), ortho=.46)
    if v == 'arriere': cam(Vector((.45, 1.1, .4)), Vector((0, .26, .015)), focale=95)
    if v == 'gauche': cam(Vector((-.25, -.28, .13)), Vector((-.16, 0, .02)), focale=75)
    if v == 'droite': cam(Vector((.10, -.33, .12)), Vector((.14, 0, .02)), focale=75)
    S.render.filepath = OUT + v + '.png'; bpy.ops.render.render(write_still=True); print('RENDU', v)
