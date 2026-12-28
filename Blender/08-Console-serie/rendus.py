import bpy, math, sys, os
from mathutils import Vector, Matrix
ICI = os.path.dirname(bpy.data.filepath); OUT = 'E:/IST_Network_Lab/Rendus/08-Console-serie/'; os.makedirs(OUT, exist_ok=True)
s = open(os.path.join(os.path.dirname(ICI), '02-Cordon-croise-StarTech-45CROSS3RD', 'rendus.py'), encoding='utf8').read()
exec(s[s.index('S = bpy'):s.index("OUT = 'E:")].rstrip().rstrip(';') + '\n' + s[s.index('p = bpy.context.pref'):s.index('lc = bpy')])
S.cycles.samples = 48; a.inputs[1].default_value = .8; S.render.resolution_x = S.render.resolution_y = 850
aire((-.1, -.3, .4), Vector((0, 0, 0)), .2, 1.4); aire((.3, .1, .2), Vector((0, 0, 0)), .15, .6)
O = bpy.data.objects; RJ = ('Fiche', 'Ergot', 'Contacts', 'Fils_Plat', 'insert')
for v in vues:
    for o in O:
        if o.type == 'MESH': o.hide_render = not (o.name == {'db9f': 'DB9_femelle', 'db9m': 'DB9_male', 'usb': 'USB_A'}.get(v) or v == 'rj45' and o.name in RJ)
    if v == 'db9f': cam(Vector((.13, -.075, .085)), Vector((-.016, 0, 0)), focale=95)
    if v == 'db9m': cam(Vector((.15, -.10, .085)), Vector((-.026, 0, 0)), focale=90)
    if v == 'usb': cam(Vector((.12, -.10, .10)), Vector((-.026, 0, 0)), focale=90)
    if v == 'rj45': cam(Vector((.075, -.018, .08)), Vector((-.010, 0, .003)), focale=100)
    S.render.filepath = OUT + v + '.png'; bpy.ops.render.render(write_still=True); print('RENDU', v)
