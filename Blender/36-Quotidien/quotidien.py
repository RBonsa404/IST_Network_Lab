"""Objets d'étudiants : gourde en acier 0,5 L (70 x 255 mm), cahier 17 x 22 cm et stylo, sac à dos 30 x 44 x 17 cm. Formats courants relevés à l'œil (hypothèse), sans marque.
Origine au sol de l'objet, façade vers -Y. blender -b --factory-startup -P quotidien.py"""
import bpy, bmesh, math
from mathutils import Vector
ICI = 'E:/IST_Network_Lab/Blender/36-Quotidien/'
bpy.ops.wm.read_factory_settings(use_empty=True)
def mat(n, c, r, m=0):
    a = bpy.data.materials.new(n); a.use_nodes = True; b = a.node_tree.nodes['Principled BSDF']; b.inputs['Base Color'].default_value = (*c, 1); b.inputs['Roughness'].default_value = r; b.inputs['Metallic'].default_value = m; return a
MA = [mat('Teinte', (.05, .12, .30), .45), mat('Bouchon', (.03, .03, .035), .5), mat('Papier', (.80, .79, .74), .8), mat('Toile', (.06, .07, .10), .9), mat('Sangle', (.02, .02, .025), .8)]
T, B, P, S, G = range(5)
class Maille:
    def __init__(s): s.V, s.F, s.M = [], [], []
    def grille(s, lignes, m, boucle=True, bouts=True): # lignes : anneaux de points, reliés entre eux
        k = len(s.V); n = len(lignes[0])
        for l in lignes: s.V += [tuple(p) for p in l]
        for j in range(len(lignes) - 1):
            for i in range(n if boucle else n - 1): a, b = k + j * n + i, k + j * n + (i + 1) % n; s.F.append((a, b, b + n, a + n)); s.M.append(m)
        if bouts: s.F += [tuple(k + i for i in range(n))[::-1], tuple(k + (len(lignes) - 1) * n + i for i in range(n))]; s.M += [m, m]
    def tour(s, prof, n, m, o=(0, 0, 0)): s.grille([[(o[0] + r * math.cos(2 * math.pi * i / n), o[1] + r * math.sin(2 * math.pi * i / n), o[2] + z) for i in range(n)] for r, z in prof], m)
    def boite(s, a, b, m): s.grille([[(a[0], a[1], z), (b[0], a[1], z), (b[0], b[1], z), (a[0], b[1], z)] for z in (a[2], b[2])], m)
    def bloc(s, c, d, m, n, q, e=.45, pince=0): # volume gonflé : section en carré arrondi, qui se referme en haut et en bas
        L = []
        for j in range(q + 1):
            v = -math.cos(math.pi * j / q); w = s.gonfle(v, pince); z = c[2] + v * d[2] / 2
            L.append([(c[0] + d[0] / 2 * w * math.copysign(abs(math.cos(t)) ** e, math.cos(t)), c[1] + d[1] / 2 * w * math.copysign(abs(math.sin(t)) ** e, math.sin(t)), z) for t in (2 * math.pi * (i + .5) / n for i in range(n))])
        s.grille(L, m)
    def gonfle(s, v, pince): return max(.12, (1 - abs(v) ** (3.2 if v > 0 else 12)) ** .5) * (1 - pince * max(0, v)) # fond plat, dessus rond
    def fermeture(s, c, d, z, a, m, e, pince, n): # suit la toile sur un angle de ±a autour de la façade
        w = s.gonfle((z - c[2]) / (d[2] / 2), pince); L = []
        for i in range(n + 1):
            t = -math.pi / 2 - a + 2 * a * i / n; q = lambda k: (c[0] + (d[0] / 2 * w + k) * math.copysign(abs(math.cos(t)) ** e, math.cos(t)), c[1] + (d[1] / 2 * w + k) * math.copysign(abs(math.sin(t)) ** e, math.sin(t))); (x0, y0), (x1, y1) = q(-.004), q(.003); L.append([(x0, y0, z - .004), (x1, y1, z - .004), (x1, y1, z + .004), (x0, y0, z + .004)])
        s.grille(L, m)
    def ruban(s, pts, l, ep, m): # sangle plate le long d'une ligne
        L = []
        for i, p in enumerate(pts):
            p = Vector(p); d = (Vector(pts[min(i + 1, len(pts) - 1)]) - Vector(pts[max(i - 1, 0)])).normalized(); x = Vector((1, 0, 0)); u = d.cross(x).normalized(); L.append([p - x * l / 2 - u * ep / 2, p + x * l / 2 - u * ep / 2, p + x * l / 2 + u * ep / 2, p - x * l / 2 + u * ep / 2])
        s.grille(L, m)
    def objet(s, nom):
        me = bpy.data.meshes.new(nom); me.from_pydata(s.V, [], s.F); [me.materials.append(x) for x in MA]; me.polygons.foreach_set('material_index', s.M); b = bmesh.new(); b.from_mesh(me); bmesh.ops.remove_doubles(b, verts=b.verts, dist=1e-5); bmesh.ops.recalc_face_normals(b, faces=b.faces); b.to_mesh(me); b.free(); me.uv_layers.new(name='UVMap')
        o = bpy.data.objects.new(nom, me); bpy.context.scene.collection.objects.link(o); bpy.context.view_layer.objects.active = o; o.select_set(True); bpy.ops.object.material_slot_remove_unused(); bpy.ops.object.shade_smooth_by_angle(angle=math.radians(40)); o.select_set(False)
for lod in (0, 1):
    n = 28 if lod == 0 else 10
    g = Maille(); g.tour([(.030, 0), (.0345, .003), (.035, .010), (.035, .175), (.033, .190), (.025, .205), (.0225, .210)], n, T); g.tour([(.0225, .211), (.0245, .213), (.0245, .247), (.022, .255)], n, B); g.objet(f'Gourde_LOD{lod}')
    c = Maille(); c.boite((-.085, -.11, 0), (.085, .11, .0008), T); c.boite((-.083, -.108, .0008), (.083, .108, .0072), P); c.boite((-.085, -.11, .0072), (.085, .11, .008), T)
    k = len(c.V); c.tour([(.0008, 0), (.004, .010), (.004, .125), (.0045, .126), (.0045, .148), (.003, .150)], 10 if lod == 0 else 5, B); a = .5; c.V[k:] = [(.02 + z * math.sin(a) - .04 + x * math.cos(a), -.07 + z * math.cos(a) - x * math.sin(a), .0126 + y) for x, y, z in c.V[k:]]; c.objet(f'Cahier_LOD{lod}')
    s = Maille(); q = 12 if lod == 0 else 5; n = 28 if lod == 0 else 10; s.bloc((0, 0, .22), (.30, .15, .44), S, n, q, .55, .12); s.bloc((0, -.075, .135), (.24, .075, .23), S, n, q, .5)
    m = 12 if lod == 0 else 5
    for x in (-.075, .075): s.ruban([(x, .062 + .055 * math.sin(math.pi * i / m) + .012, .40 - .34 * i / m) for i in range(m + 1)], .055, .010, G)
    s.ruban([(0, .03 + .035 * math.cos(math.pi * i / 6), .418 + .042 * math.sin(math.pi * i / 6)) for i in range(7)], .028, .005, G)
    if lod == 0:
        s.fermeture((0, 0, .22), (.30, .15, .44), .335, 1.75, G, .55, .12, 30); s.fermeture((0, -.075, .135), (.24, .075, .23), .205, 1.35, G, .5, 0, 18)
    s.objet(f'Sac_LOD{lod}')
for o in bpy.data.objects: P_ = [v.co for v in o.data.vertices]; print('PIECE', o.name, 'triangles', sum(len(p.vertices) - 2 for p in o.data.polygons), [round(max(p[i] for p in P_) - min(p[i] for p in P_), 3) for i in range(3)], 'bas %.4f' % min(p.z for p in P_))
bpy.ops.wm.save_as_mainfile(filepath=ICI + 'quotidien.blend'); bpy.ops.export_scene.fbx(filepath=ICI + 'quotidien.fbx', object_types={'MESH'}, apply_scale_options='FBX_SCALE_ALL', axis_forward='-Z', axis_up='Y', bake_anim=False)
C_ = bpy.context.scene
for o in bpy.data.objects: o.hide_render = o.name.endswith('1'); o.location.x = {'G': -.28, 'C': -.12, 'S': .16}[o.name[0]] ; o.location.y = -.12 if o.name[0] == 'C' else 0; o.rotation_euler.z = .35 if o.name[0] == 'S' else 0
w = bpy.data.worlds.new('W'); C_.world = w; w.use_nodes = True; w.node_tree.nodes['Background'].inputs[0].default_value = (.6, .63, .68, 1); bpy.ops.mesh.primitive_plane_add(size=6)
L = bpy.data.lights.new('L', 'AREA'); L.energy = 25; L.size = 1; l = bpy.data.objects.new('L', L); C_.collection.objects.link(l); l.location = (-1, -1, 1.4); l.rotation_euler = (Vector((0, 0, .1)) - l.location).to_track_quat('-Z', 'Y').to_euler()
D = bpy.data.cameras.new('C'); D.lens = 42; d = bpy.data.objects.new('C', D); C_.collection.objects.link(d); C_.camera = d; d.location = (-.25, -1.15, .62); d.rotation_euler = (Vector((-.02, 0, .17)) - d.location).to_track_quat('-Z', 'Y').to_euler()
C_.render.engine = 'BLENDER_EEVEE'; C_.render.resolution_x, C_.render.resolution_y = 1100, 750; C_.render.filepath = ICI + 'ensemble.png'; bpy.ops.render.render(write_still=True)
