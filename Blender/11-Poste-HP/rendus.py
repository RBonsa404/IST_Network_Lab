import bpy, math, sys, os
from mathutils import Vector, Matrix
ICI = os.path.dirname(bpy.data.filepath); OUT = 'E:/IST_Network_Lab/Rendus/11-Poste-HP/'; quoi = os.path.basename(bpy.data.filepath)[:-6]
s = open(os.path.join(os.path.dirname(ICI), '02-Cordon-croise-StarTech-45CROSS3RD', 'rendus.py'), encoding='utf8').read()
exec(s[s.index('S = bpy'):s.index("OUT = 'E:")].rstrip().rstrip(';') + '\n' + s[s.index('p = bpy.context.pref'):s.index('lc = bpy')])
S.cycles.samples = 40; a.inputs[1].default_value = .9; O = bpy.data.objects; T = 'E:/IST_Network_Lab/Textures/11-Poste-HP/'
def habiller(prefixe, fichier):
    m = bpy.data.materials.new(fichier); m.use_nodes = True; nt = m.node_tree; p = next(n for n in nt.nodes if n.type == 'BSDF_PRINCIPLED'); i = nt.nodes.new('ShaderNodeTexImage'); i.image = bpy.data.images.load(T+fichier); nt.links.new(i.outputs[0], p.inputs['Base Color']); nt.links.new(i.outputs[1], p.inputs['Alpha']); p.inputs['Roughness'].default_value = .5
    if prefixe == 'Ecran_image': nt.links.new(i.outputs[0], p.inputs['Emission Color']); p.inputs['Emission Strength'].default_value = .8
    for o in O:
        if o.name.startswith(prefixe): o.data.materials.clear(); o.data.materials.append(m)
for p_, f in (('Deco_face', 'deco_face.png'), ('Deco_arriere', 'deco_arriere.png'), ('Deco_clavier', 'deco_clavier.png'), ('Deco_logo_clavier', 'deco_logo_clavier.png'), ('Deco_logo_ecran', 'deco_logo_ecran.png'), ('Deco_logo_souris', 'deco_logo_souris.png'), ('Ecran_image', 'image-ecran.png')): habiller(p_, f)
for o in O:
    if o.type == 'MESH' and o.name in ('Fiche', 'USB_A'): o.hide_render = True
VU = {'tour': (((0, .15, .05), .5), [('face', (0, -1.15, .21), (0, 0, .05), 125, (1400, 640)), ('biais', (-.62, -.95, .27), (0, .1, .045), 105, (1400, 640)), ('arriere', (0, 1.55, .20), (0, .30, .048), 135, (1400, 640))]), 'ecran': (((0, 0, .22), .8), [('ecran', (0, -1.9, .24), (0, 0, .19), 100, (1000, 900)), ('ecran_dos', (.9, 1.5, .45), (0, 0, .2), 100, (1000, 900)), ('ecran_cote', (-1.9, .03, .22), (0, .03, .19), 100, (1000, 900))]), 'clavier': (((0, .07, .01), .5), [('clavier', (0, -.52, .55), (0, .066, .01), 57, (1800, 760))]), 'souris': (((0, .055, .02), .25), [('souris', (-.25, .30, .28), (0, .055, .016), 105, (900, 800)), ('souris_face', (-.2, -.25, .16), (0, .055, .016), 105, (900, 800))])}
(c0, r), vs = VU[quoi]; c0 = Vector(c0); aire(c0+Vector((-r, -2*r, 2*r)), c0, r, 14*r*r); aire(c0+Vector((2*r, -r, r)), c0, r, 8*r*r); aire(c0+Vector((0, 2.2*r, 2*r)), c0, r, 10*r*r)
for n, pos, vers, fo, (S.render.resolution_x, S.render.resolution_y) in vs: cam(Vector(pos), Vector(vers), focale=fo); S.render.filepath = OUT+n+'.png'; bpy.ops.render.render(write_still=True); print('RENDU', n)
