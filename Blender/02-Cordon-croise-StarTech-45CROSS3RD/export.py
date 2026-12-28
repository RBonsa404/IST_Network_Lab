"""Versions allégées, coordonnées de texture et export FBX vers Unity (avant = +Z, haut = +Y)."""
import bpy, bmesh, math, json, os
from mathutils import Vector, Matrix
ICI = os.path.dirname(bpy.data.filepath); MM = .001; sc = bpy.context.scene
CASE = {'Manchon_rouge': 0, 'Gaine_PVC_rouge': 1, 'Contacts_dores': 2}
def case(n):
    if n in CASE: return CASE[n]
    if n == 'Fil_Orange' or n == 'Lisere_Blanc_orange': return 4
    if n == 'Fil_Vert' or n == 'Lisere_Blanc_vert': return 5
    if n == 'Fil_Bleu' or n == 'Lisere_Blanc_bleu': return 6
    if n == 'Fil_Marron' or n == 'Lisere_Blanc_marron': return 7
    if n.startswith('Fil_Blanc'): return 3
    raise ValueError(n)
OPA = bpy.data.materials.new('Connecteur_opaque'); PC = bpy.data.materials['Polycarbonate']; GA = bpy.data.materials['Gaine_PVC_rouge']
ROT = Matrix.Rotation(-math.pi/2, 4, 'Z')
def preparer(o):
    """UV0 = case de la palette, UV1 = projection du grain (1 carreau = 4 mm), deux matières au plus"""
    me = o.data; noms = [m.name for m in me.materials]; u0 = me.uv_layers.new(name='palette'); u1 = me.uv_layers.new(name='grain'); ind = []
    for p in me.polygons:
        nom = noms[p.material_index]; pc = nom == 'Polycarbonate'; k = 8 if pc else case(nom); ax = max(range(3), key=lambda i: abs(p.normal[i])); a, b = [i for i in range(3) if i != ax]
        for l in p.loop_indices: c = me.vertices[me.loops[l].vertex_index].co/MM/4; u0.data[l].uv = ((k+.5)/16, .5); u1.data[l].uv = (c[a], c[b])
        ind.append(1 if pc else 0)
    me.materials.clear(); me.materials.append(OPA); me.materials.append(PC); me.polygons.foreach_set('material_index', ind); return o
def copie(src, ratio):
    o = src.copy(); o.data = src.data.copy(); sc.collection.objects.link(o)
    if ratio < 1: o.modifiers.new('d', 'DECIMATE').ratio = ratio
    o.modifiers.new('t', 'TRIANGULATE').keep_custom_normals = True
    me = bpy.data.meshes.new_from_object(o.evaluated_get(bpy.context.evaluated_depsgraph_get())); o.modifiers.clear(); o.data = me
    if ratio < 1:                                                                         # normales refaites après réduction
        bpy.ops.object.select_all(action='DESELECT'); o.select_set(True); bpy.context.view_layer.objects.active = o
        if me.has_custom_normals: bpy.ops.mesh.customdata_custom_splitnormals_clear()
        me.shade_smooth(); me.set_sharp_from_angle(angle=math.radians(32)); w = o.modifiers.new('w', 'WEIGHTED_NORMAL'); w.keep_sharp = True
        o.data = bpy.data.meshes.new_from_object(o.evaluated_get(bpy.context.evaluated_depsgraph_get())); o.modifiers.clear()
    return o
def tronc(x0, x1, w0, h0, w1, h1, cz, m):
    v = [Vector((x, y*w/2, cz+z*h/2))*MM for x, w, h in ((x0, w0, h0), (x1, w1, h1)) for y, z in ((-1,-1),(1,-1),(1,1),(-1,1))]
    me = bpy.data.meshes.new('t'); me.from_pydata(v, [], [(3,2,1,0),(4,5,6,7),(0,1,5,4),(1,2,6,5),(2,3,7,6),(3,0,4,7)]); b = bmesh.new(); b.from_mesh(me); bmesh.ops.recalc_face_normals(b, faces=b.faces); bmesh.ops.triangulate(b, faces=b.faces); b.to_mesh(me); b.free()
    me.materials.append(m); o = bpy.data.objects.new('t', me); sc.collection.objects.link(o); return o
def joindre(nom, objs):
    bpy.ops.object.select_all(action='DESELECT')
    for o in objs: o.select_set(True)
    bpy.context.view_layer.objects.active = objs[0]; bpy.ops.object.join(); o = objs[0]; o.name = o.data.name = nom; o.data.transform(ROT); return o
def ergot(nom, r):                                                                        # pièce mobile : origine sur l'axe de flexion, à l'aplomb du nez
    o = joindre(nom, [preparer(copie(P['Ergot'], r))]); c = Vector((0, 0, 7.6))*MM; o.data.transform(Matrix.Translation(-c)); o.location = c; return o
def exporter(fic, objs):
    bpy.ops.object.select_all(action='DESELECT')
    for o in objs: o.select_set(True); print('LOD', o.name, 'triangles', sum(len(p.vertices)-2 for p in o.data.polygons))
    bpy.ops.export_scene.fbx(filepath=os.path.join(ICI, 'export', fic), use_selection=True, apply_unit_scale=True, apply_scale_options='FBX_SCALE_UNITS', axis_forward='-Z', axis_up='Y', bake_space_transform=True, object_types={'MESH'}, bake_anim=False, mesh_smooth_type='OFF')
P = {o.name: o for l in 'AB' for o in bpy.data.collections['Connecteur_'+l].objects}
MA = bpy.data.materials['Manchon_rouge']
for l in 'AB':                                                                            # deux bouts : T568A et T568B
    F = 'Fils_T568'+l; N = 'Connecteur_45CROSS3RD_'+l
    def lod(k, ratios): return joindre(f'{N}_LOD{k}', [preparer(copie(P[n], r)) for n, r in ratios.items()])
    l0 = lod(0, {'Manchon': 1, 'Contacts': 1, F: 1, 'Fiche': 1, 'Lettres_BON': 1})
    l1 = lod(1, {'Manchon': .28, 'Contacts': .10, F: .12, 'Fiche': .5})
    c2 = [preparer(tronc(-32.2, -20.9, 11.6, 8.2, 12.1, 9.0, 3.5, MA)), preparer(tronc(-22, -18, 11.0, 2.4, 8.4, 1.6, 10.2, MA)), preparer(tronc(-18.6, -13.2, 7.2, 1.45, 6.0, 1.45, 13.6, MA)), preparer(tronc(-20.9, -10.2, 11.2, 6.2, 11.2, 6.2, 3.3, GA)),
          preparer(tronc(-10.2, 0, 11.68, 6.6, 11.68, 6.6, 3.3, PC)), preparer(tronc(-15.9, .8, 3.25, 1, 6.1, 1.4, 8.4, PC))]
    for o in c2[4:]: o.data.materials[1] = OPA                                            # de loin, la fiche devient opaque
    l2 = joindre(N+'_LOD2', c2); e = [ergot('Ergot_LOD0', 1), ergot('Ergot_LOD1', .4)]; exporter(N+'.fbx', [l0, l1, l2] + e); [bpy.data.objects.remove(o) for o in e]   # mêmes noms au bout suivant
# câble dans la pose de présentation
src = bpy.data.objects['Gaine']; a = list(src['axe']); axe = [Vector(a[i:i+3]) for i in range(0, len(a), 3)]; cab = []
for k, (n, pas) in enumerate(((20, 1), (10, 2), (6, 5))):
    pts = axe[::pas] + ([axe[-1]] if (len(axe)-1) % pas else []); v = []; uv = []; s = 0
    for i, p in enumerate(pts):
        if i: s += (p-pts[i-1]).length
        t = (pts[min(i+1, len(pts)-1)] - pts[max(i-1, 0)]).normalized(); lat = Vector((0, 0, 1)).cross(t).normalized(); up = t.cross(lat)
        for j in range(n+1): w = j/n; g = 2*math.pi*(w-.25); v.append((p + lat*2.75*math.cos(g) + up*2.75*math.sin(g))*MM); uv.append((s/250, 1-w))
    f = [(i*(n+1)+j, i*(n+1)+j+1, (i+1)*(n+1)+j+1, (i+1)*(n+1)+j) for i in range(len(pts)-1) for j in range(n)]
    me = bpy.data.meshes.new(f'Cable_45CROSS3RD_LOD{k}'); me.from_pydata(v, [], f); u0 = me.uv_layers.new(name='gaine'); u1 = me.uv_layers.new(name='grain')
    for l in me.loops: q = uv[l.vertex_index]; u0.data[l.index].uv = q; u1.data[l.index].uv = (q[0]*250/4, q[1]*5)
    b = bmesh.new(); b.from_mesh(me)
    if (b.faces[:][0].normal if False else True):
        b.faces.ensure_lookup_table(); b.normal_update(); fa = b.faces[0]
        if fa.normal.dot(fa.calc_center_median()/MM - (pts[0]+pts[1])/2) < 0: bmesh.ops.reverse_faces(b, faces=b.faces)
    b.to_mesh(me); b.free(); me.shade_smooth(); me.materials.append(GA); o = bpy.data.objects.new(me.name, me); sc.collection.objects.link(o); cab.append(o)
exporter('Cable_45CROSS3RD_pose.fbx', cab)
U = lambda p: [-p[0], p[2], -p[1]]                                                        # Blender -> Unity
bouts = []
for n in ('Bout_A', 'Bout_B'): m = bpy.data.objects[n].matrix_world; bouts.append(dict(nom=n, position=U(m.translation), avant=U(m.to_3x3() @ Vector((1, 0, 0))), haut=U(m.to_3x3() @ Vector((0, 0, 1)))))
json.dump(dict(bouts=bouts), open(os.path.join(ICI, 'export', 'pose.json'), 'w'), indent=1); print('EXPORT FINI')
