"""Rendus de validation en lumière neutre. Usage : blender -b croise.blend -P rendus.py -- vue1 vue2 ..."""
import bpy, math, sys
from mathutils import Vector, Matrix
S = bpy.context.scene; MM = .001; vues = sys.argv[sys.argv.index('--')+1:]; OUT = 'E:/IST_Network_Lab/Rendus/02-Cordon-croise-StarTech-45CROSS3RD/'
p = bpy.context.preferences.addons['cycles'].preferences; p.compute_device_type = 'OPTIX'; p.get_devices()
for d in p.devices: d.use = d.type == 'OPTIX'
S.render.engine = 'CYCLES'; S.cycles.device = 'GPU'; S.cycles.samples = 96; S.cycles.use_denoising = True; S.cycles.transmission_bounces = 16; S.cycles.transparent_max_bounces = 16; S.cycles.max_bounces = 16
S.view_settings.view_transform = 'Standard'; S.render.image_settings.file_format = 'PNG'
w = bpy.data.worlds.new('neutre'); S.world = w; w.use_nodes = True; nt = w.node_tree; nt.nodes.clear()   # fond blanc à l'image, ambiance grise pour l'éclairage
o = nt.nodes.new('ShaderNodeOutputWorld'); mx = nt.nodes.new('ShaderNodeMixShader'); lp = nt.nodes.new('ShaderNodeLightPath'); a = nt.nodes.new('ShaderNodeBackground'); b = nt.nodes.new('ShaderNodeBackground')
a.inputs[0].default_value = (.8, .8, .8, 1); a.inputs[1].default_value = .42; b.inputs[0].default_value = (1, 1, 1, 1)
nt.links.new(lp.outputs['Is Camera Ray'], mx.inputs[0]); nt.links.new(a.outputs[0], mx.inputs[1]); nt.links.new(b.outputs[0], mx.inputs[2]); nt.links.new(mx.outputs[0], o.inputs[0])
def aire(pos, vers, taille, puissance):
    l = bpy.data.lights.new('a', 'AREA'); l.size = taille; l.energy = puissance; ob = bpy.data.objects.new('a', l); S.collection.objects.link(ob); ob.visible_camera = False
    ob.matrix_world = Matrix.Translation(pos) @ (Vector(vers)-Vector(pos)).to_track_quat('-Z', 'Y').to_matrix().to_4x4()
def cam(pos, vers, ortho=None, focale=85, up='Y', roulis=0):
    c = bpy.data.cameras.new('c'); ob = bpy.data.objects.new('c', c); S.collection.objects.link(ob); S.camera = ob; c.clip_start = .001
    if ortho: c.type = 'ORTHO'; c.ortho_scale = ortho
    c.lens = focale; ob.matrix_world = Matrix.Translation(pos) @ (Vector(vers)-Vector(pos)).to_track_quat('-Z', up).to_matrix().to_4x4() @ Matrix.Rotation(roulis, 4, 'Z')
lc = bpy.context.view_layer.layer_collection.children['Connecteur_'+('B' if 'boutB' in vues else 'A')]
if vues[0] != 'cordon':
    for ob in S.collection.objects: ob.hide_render = True
    lc.exclude = False
    bpy.ops.mesh.primitive_cylinder_add(vertices=48, radius=2.75*MM, depth=40*MM, location=(-51.5*MM, 0, 3.3*MM), rotation=(0, math.pi/2, 0)); c = bpy.context.object; c.data.materials.append(bpy.data.materials['Gaine_PVC_rouge']); c.data.shade_smooth()
    aire((-.02, .10, .16), (-.02, 0, 0), .12, .36); aire((.10, -.12, .05), (-.02, 0, 0), .10, .12)
    C = Vector((-17, 0, 5))*MM; S.render.resolution_x = 1600; S.render.resolution_y = 800
else:
    aire((.1, .35, .6), (0, 0, 0), .5, 4.5); aire((-.5, -.3, .4), (0, 0, 0), .4, 1.5)
for v in vues:
    if v == 'photo':                                                                       # prise de vue retrouvée sur la photo officielle
        bpy.ops.mesh.primitive_plane_add(size=.6, location=(0, 0, -1.3*MM)); bpy.context.object.data.materials.append(bpy.data.materials.new('sol')); bpy.context.object.data.materials[0].diffuse_color = (1, 1, 1, 1)
        import json; q = json.load(open(OUT + 'prise-de-vue.json')); c = bpy.data.cameras.new('c'); ob = bpy.data.objects.new('c', c); S.collection.objects.link(ob); S.camera = ob
        c.clip_start = .001; c.sensor_width = 36; c.lens = q['f']/1600*36; d, b, a = map(Vector, q['Q']); ob.matrix_world = Matrix.Translation(Vector(q['pos'])*MM) @ Matrix((d, -b, -a)).transposed().to_4x4(); S.render.resolution_x = S.render.resolution_y = 1600
    elif v in ('trois_quarts', 'profil', 'dessous', 'boutB'): S.render.resolution_y = 800
    if v in ('trois_quarts', 'boutB'): cam(C + Vector((.13, -.13, .10)), C + Vector((.002, 0, 0)), focale=100)
    if v == 'profil': cam(C + Vector((0, -.30, 0)), C + Vector((0, 0, .001)), ortho=.062)
    if v == 'dessous': cam(C + Vector((.12, -.09, -.13)), C + Vector((.004, 0, 0)), focale=110)
    if v == 'cordon':
        q = [ob.matrix_world @ x.co for ob in S.collection.objects if ob.type == 'MESH' for x in ob.data.vertices]; g = [(min(p[i] for p in q)+max(p[i] for p in q))/2 for i in range(3)]
        t = max(max(p[i] for p in q)-min(p[i] for p in q) for i in range(2)); S.render.resolution_x = S.render.resolution_y = 1400; cam(Vector(g)+Vector((0, -.02, .9)), Vector(g), ortho=t+.11)
    S.render.filepath = OUT + v + '.png'; bpy.ops.render.render(write_still=True); print('RENDU', v)
