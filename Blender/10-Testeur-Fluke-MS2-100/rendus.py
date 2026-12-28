import bpy, math, sys, os
from mathutils import Vector, Matrix
ICI = os.path.dirname(bpy.data.filepath); OUT = 'E:/IST_Network_Lab/Rendus/10-Testeur-Fluke-MS2-100/'; vues = sys.argv[sys.argv.index('--')+1:]
s = open(os.path.join(os.path.dirname(ICI), '02-Cordon-croise-StarTech-45CROSS3RD', 'rendus.py'), encoding='utf8').read()
exec(s[s.index('S = bpy'):s.index("OUT = 'E:")].rstrip().rstrip(';') + '\n' + s[s.index('p = bpy.context.pref'):s.index('lc = bpy')])
S.cycles.samples = 40; a.inputs[1].default_value = .8; S.render.resolution_x, S.render.resolution_y = 700, 950
c0 = Vector((0, .018, .08)); aire((-.25, -.5, .5), c0, .3, 6); aire((.5, -.2, .3), c0, .3, 3); aire((0, .5, .5), c0, .3, 3)
O = bpy.data.objects; T = 'E:/IST_Network_Lab/Textures/10-Testeur-Fluke-MS2-100/'
def habiller(prefixe, fichier):
    if not os.path.exists(T+fichier): return
    m = bpy.data.materials.new(fichier); m.use_nodes = True; nt = m.node_tree; p = next(n for n in nt.nodes if n.type == 'BSDF_PRINCIPLED'); i = nt.nodes.new('ShaderNodeTexImage'); i.image = bpy.data.images.load(T+fichier); nt.links.new(i.outputs[0], p.inputs['Base Color']); nt.links.new(i.outputs[1], p.inputs['Alpha']); p.inputs['Roughness'].default_value = .4
    for o in O:
        if o.name.startswith(prefixe): o.data.materials.clear(); o.data.materials.append(m)
for p_, f in (('Deco_face', 'face.png'), ('Deco_Touche', 'face.png'), ('Deco_dos', 'dos.png'), ('Deco_adaptateur', 'adaptateur.png'), ('Ecran', 'ecran-tous.png')): habiller(p_, f)
for v in vues:
    for o in O:
        if o.type == 'MESH': o.hide_render = v == 'dessus' and 'daptateur' in o.name or v == 'dessous' and 'daptateur' not in o.name
    if v == 'face': cam(Vector((0, -.9, .0815)), Vector((0, 0, .0815)), focale=170)
    if v == 'dessus': cam(Vector((-.10, -.26, .36)), Vector((0, .015, .105)), focale=95)
    if v == 'dessous': cam(Vector((-.03, -.16, -.02)), Vector((0, .016, .147)), focale=95)
    if v == 'dos': cam(Vector((.28, .5, .22)), Vector((0, .018, .08)), focale=110)
    S.render.filepath = OUT + v + '.png'; bpy.ops.render.render(write_still=True); print('RENDU', v)
