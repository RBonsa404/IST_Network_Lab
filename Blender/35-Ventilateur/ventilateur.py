"""Ventilateur de plafond trois pales. Cotes de la fiche Havells Xpress HS Regular : envergure 1200 mm, tige 260 mm, 370 tr/min, 4,53 kg.
Le reste est relevé à l'œil sur ce type d'appareil (hypothèse) : cloche 120 x 70 mm, moteur 230 x 95 mm, pales de 130 mm inclinées de 10 degrés.
Origine au plafond, l'appareil descend vers -Z. blender -b --factory-startup -P ventilateur.py"""
import bpy, math, sys
ICI = 'E:/IST_Network_Lab/Blender/35-Ventilateur/'
bpy.ops.wm.read_factory_settings(use_empty=True)
def mat(n, c, r, m=0):
    a = bpy.data.materials.new(n); a.use_nodes = True; b = a.node_tree.nodes['Principled BSDF']; b.inputs['Base Color'].default_value = (*c, 1); b.inputs['Roughness'].default_value = r; b.inputs['Metallic'].default_value = m; return a
BLANC, GRIS = mat('Email_blanc', (.78, .77, .72), .35), mat('Acier', (.42, .42, .43), .4, .8)
class Maille:
    def __init__(s): s.V, s.F, s.M = [], [], []
    def tour(s, prof, n, m): # solide de révolution, profil (rayon, z)
        k = len(s.V)
        for r, z in prof: s.V += [(r * math.cos(2 * math.pi * i / n), r * math.sin(2 * math.pi * i / n), z) for i in range(n)]
        for j in range(len(prof) - 1):
            for i in range(n): a, b = k + j * n + i, k + j * n + (i + 1) % n; s.F.append((a, a + n, b + n, b)); s.M.append(m)
    def bande(s, coupes, ang, m, ep): # pale ou patte : coupes (x, demi-largeur, inclinaison, bombé, z), tournées de ang
        k = len(s.V); q = 5; c, d = math.cos(ang), math.sin(ang)
        for x, l, inc, bo, z0 in coupes:
            for cote in (0, 1):
                for i in range(q): u = -1 + 2 * i / (q - 1); y = u * l; z = z0 + y * math.tan(inc) + bo * (1 - u * u) - cote * ep; s.V.append((x * c - y * d, x * d + y * c, z))
        def i(a, b, e): return k + a * 2 * q + b * q + e
        N = len(coupes)
        for a in range(N - 1):
            for e in range(q - 1): s.F += [(i(a, 0, e), i(a + 1, 0, e), i(a + 1, 0, e + 1), i(a, 0, e + 1)), (i(a, 1, e), i(a, 1, e + 1), i(a + 1, 1, e + 1), i(a + 1, 1, e))]; s.M += [m, m]
            s.F += [(i(a, 0, 0), i(a, 1, 0), i(a + 1, 1, 0), i(a + 1, 0, 0)), (i(a, 0, q - 1), i(a + 1, 0, q - 1), i(a + 1, 1, q - 1), i(a, 1, q - 1))]; s.M += [m, m]
        for a in (0, N - 1):
            for e in range(q - 1): f = (i(a, 0, e), i(a, 0, e + 1), i(a, 1, e + 1), i(a, 1, e)); s.F.append(f if a == 0 else f[::-1]); s.M.append(m)
    def objet(s, nom):
        import bmesh
        me = bpy.data.meshes.new(nom); me.from_pydata(s.V, [], s.F); me.materials.append(BLANC); me.materials.append(GRIS); me.polygons.foreach_set('material_index', s.M); b = bmesh.new(); b.from_mesh(me); bmesh.ops.remove_doubles(b, verts=b.verts, dist=1e-5); bmesh.ops.recalc_face_normals(b, faces=b.faces); b.to_mesh(me); b.free(); me.uv_layers.new(name='UVMap')
        o = bpy.data.objects.new(nom, me); bpy.context.scene.collection.objects.link(o); bpy.context.view_layer.objects.active = o; o.select_set(True); bpy.ops.object.shade_smooth_by_angle(angle=math.radians(35)); o.select_set(False); return o
Zm = -.070 - .260 - .005                                          # dessus du moteur : la cloche couvre 70 mm, la tige sort de 260 mm
for lod, n in ((0, 40), (1, 14)):
    f = Maille(); f.tour([(1e-4, 0), (.052, 0), (.060, -.012), (.060, -.030), (.040, -.062), (.016, -.070), (1e-4, -.070)], n, 0); f.tour([(.0105, -.055), (.0105, Zm + .004)], max(8, n // 3), 1); f.tour([(1e-4, Zm + .055), (.022, Zm + .052), (.034, Zm + .010), (.034, Zm - .002), (1e-4, Zm - .002)], n, 0); f.objet(f'Fixe_LOD{lod}')
    t = Maille(); t.tour([(1e-4, Zm - .003), (.060, Zm - .003), (.096, Zm - .014), (.113, Zm - .030), (.115, Zm - .046), (.115, Zm - .060), (.108, Zm - .066), (.090, Zm - .084), (.058, Zm - .095), (1e-4, Zm - .098)], n, 0)
    for k in range(3):
        a = 2 * math.pi * k / 3; inc = math.radians(10); zp = Zm - .052
        t.bande([(.085, .030, 0, 0, zp), (.125, .026, 0, 0, zp), (.165, .034, inc * .6, 0, zp + .002), (.215, .044, inc, .002, zp + .002)], a, 1, .003)
        co = [(.175, .044), (.185, .054), (.24, .058), (.40, .062), (.52, .065), (.575, .064), (.592, .055), (.600, .036)] if lod == 0 else [(.175, .046), (.24, .058), (.575, .064), (.600, .040)]
        t.bande([(x, l, inc, .007, zp + .0035) for x, l in co], a, 0, .0012)
        if lod == 0:
            for x, y in ((.190, -.022), (.190, .022), (.208, 0)): # trois vis par pale
                c, d = math.cos(a), math.sin(a); k0 = len(t.V); t.tour([(1e-4, 0), (.0045, 0), (.0045, .003)], 8, 1); z = zp + y * math.tan(inc) - .0035; t.V[k0:] = [(vx + x * c - y * d, vy + x * d + y * c, vz + z - .002) for vx, vy, vz in t.V[k0:]]
    t.objet(f'Tourne_LOD{lod}')
for o in bpy.data.objects:
    P = [v.co for v in o.data.vertices]; print('PIECE', o.name, 'triangles', sum(len(p.vertices) - 2 for p in o.data.polygons), 'z %.3f a %.3f' % (min(p.z for p in P), max(p.z for p in P)), 'rayon %.3f' % max(math.hypot(p.x, p.y) for p in P))
bpy.ops.wm.save_as_mainfile(filepath=ICI + 'ventilateur.blend'); bpy.ops.export_scene.fbx(filepath=ICI + 'ventilateur.fbx', object_types={'MESH'}, apply_scale_options='FBX_SCALE_ALL', axis_forward='-Z', axis_up='Y', bake_anim=False)
S = bpy.context.scene
for o in bpy.data.objects: o.hide_render = o.name.endswith('1')
w = bpy.data.worlds.new('W'); S.world = w; w.use_nodes = True; w.node_tree.nodes['Background'].inputs[0].default_value = (.55, .6, .66, 1); w.node_tree.nodes['Background'].inputs[1].default_value = .7
bpy.ops.mesh.primitive_plane_add(size=6); L = bpy.data.lights.new('L', 'AREA'); L.energy = 45; L.size = 1.5; l = bpy.data.objects.new('L', L); S.collection.objects.link(l); l.location = (1.4, -1.6, -1.3); l.rotation_euler = (math.radians(120), 0, math.radians(40))
C = bpy.data.cameras.new('C'); C.lens = 40; c = bpy.data.objects.new('C', C); S.collection.objects.link(c); S.camera = c; from mathutils import Vector
S.render.engine = 'BLENDER_EEVEE'; S.render.resolution_x, S.render.resolution_y = 1100, 700
for nom, p, v, fo in (('ensemble', (1.25, -1.35, -.95), (0, 0, -.32), 40), ('moteur', (.42, -.48, -.62), (.06, 0, -.36), 45)):
    c.location = p; C.lens = fo; c.rotation_euler = (Vector(v) - Vector(p)).to_track_quat('-Z', 'Y').to_euler(); S.render.filepath = ICI + nom + '.png'; bpy.ops.render.render(write_still=True)
