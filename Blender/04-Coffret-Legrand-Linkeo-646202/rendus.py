"""Rendus de validation. Usage : blender -b coffret.blend -P rendus.py -- vues"""
import bpy, math, sys, os
from mathutils import Vector, Matrix
ICI = os.path.dirname(bpy.data.filepath); OUT = 'E:/IST_Network_Lab/Rendus/04-Coffret-Legrand-Linkeo-646202/'; os.makedirs(OUT, exist_ok=True)
s = open(os.path.join(os.path.dirname(ICI), '02-Cordon-croise-StarTech-45CROSS3RD', 'rendus.py'), encoding='utf8').read()
exec(s[s.index('S = bpy'):s.index("OUT = 'E:")].rstrip().rstrip(';') + '\n' + s[s.index('p = bpy.context.pref'):s.index('lc = bpy')])
S.cycles.samples = 48; a.inputs[1].default_value = .8; S.render.resolution_x = S.render.resolution_y = 1000
O = Vector((0, .22, .31)); aire((-1.2, -1.6, 2.2), O, 1.5, 70); aire((1.8, -1.2, .8), O, 1.2, 25)
def image(m, f):
    m = bpy.data.materials[m] if m in bpy.data.materials else bpy.data.materials.new(m); m.use_nodes = True; n = m.node_tree; b = next(x for x in n.nodes if x.type == 'BSDF_PRINCIPLED'); t = n.nodes.new('ShaderNodeTexImage'); t.image = bpy.data.images.load('E:/IST_Network_Lab/Textures/04-Coffret-Legrand-Linkeo-646202/'+f); n.links.new(t.outputs[0], b.inputs['Base Color']); n.links.new(t.outputs[1], b.inputs['Alpha']); return m
for o, f in (('Logo', 'logo'), ('Serigraphie', 'serigraphie'), ('Reperes_G', 'reperes'), ('Reperes_D', 'reperes')): bpy.data.objects[o].data.materials[0] = image('D_'+f, f+'.png')
def ouvrir(a):
    p = Vector((37-302.5, 9.6, 0))*.001; q = Vector((526-302.5, 0, 312.5))*.001; M = Matrix.Translation(p) @ Matrix.Rotation(-math.radians(a), 4, 'Z') @ Matrix.Translation(-p)
    for n in ('Porte_verre', 'Porte_ferrures', 'Serigraphie', 'Came', 'Cle'): bpy.data.objects[n].matrix_world = M @ (Matrix.Translation(q) @ Matrix.Rotation(math.radians(90), 4, 'Y') @ Matrix.Translation(-q) if n in ('Came', 'Cle') and a else Matrix.Identity(4))
for v in vues:
    ouvrir(100 if v == 'ouvert' else 0)
    if v == 'photo': cam(Vector((-.95, -2.5, 1.35)), O, focale=95)
    if v == 'face': cam(Vector((0, -3, .3125)), Vector((0, 0, .3125)), ortho=.68)
    if v == 'ouvert': cam(Vector((.9, -2.1, 1.0)), Vector((-.1, 0, .3)), focale=62)
    if v == 'detail': cam(Vector((.12, -.5, .47)), Vector((.245, .05, .36)), focale=60)
    S.render.filepath = OUT + v + '.png'; bpy.ops.render.render(write_still=True); print('RENDU', v)
