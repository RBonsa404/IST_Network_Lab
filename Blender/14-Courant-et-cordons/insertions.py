"""Contrôle : chaque connecteur à fond dans son embase, sans croisement. Écrit les poses pour Unity (mm, repère Blender de l'appareil)."""
s_ = open('E:/IST_Network_Lab/Blender/11-Poste-HP/commun.py', encoding='utf8').read().replace('11-Poste-HP', '14-Courant-et-cordons'); exec(s_)
def lire(f, n):
    with bpy.data.libraries.load(f'{BL}/{f}.blend') as (a, b): b.objects = [n]
    return b.objects[0]
C = {n: arbre(lire('14-Courant-et-cordons/courant', n)) for n in ('IEC_C13', 'IEC_C15', 'DisplayPort')}
sw = lire('06-Switch-Cisco-C9200L-24T-4G/switch', 'Switch'); to = lire('11-Poste-HP/tour', 'Tour'); ec = lire('11-Poste-HP/ecran', 'Ecran_corps'); G = json.load(open(BL+'/11-Poste-HP/export/tour.json')); YA = 301.6
X_, Y_, Z__ = Vector((1, 0, 0)), Vector((0, 1, 0)), Vector((0, 0, 1)); bs = boite(sw)
P = 288; XA = lambda a: 222.5-a; T_ = lambda t: 44-t   # repères de switch.py
D = {}
def poser(nom, con, app, tip, av, haut):
    R = Matrix((av, haut.cross(av), haut)).transposed(); n = 0
    for rec in (0, 4, 9, 14): n += len(TA[app].overlap(BVHTree.FromPolygons([(R @ v)+(Vector(tip)-av*rec)*MM for v in SV[con][0]], SV[con][1])))
    if n:
        for rec in (0, 4, 9, 14): l = TA[app].overlap(BVHTree.FromPolygons([(R @ v)+(Vector(tip)-av*rec)*MM for v in SV[con][0]], SV[con][1])); o_ = dict(sw=sw, to=to, ec=ec)[app].data; print('OU', rec, set((tuple(round(c/MM, 1) for c in o_.polygons[a].center), o_.materials[o_.polygons[a].material_index].name) for a, b in l), [tuple(round(c/MM, 1) for c in bpy.data.objects[con].data.polygons[b].center) for a, b in l][:4])
    global ok; ok &= n == 0; print('CROISEMENT', nom, n, 'OK' if n == 0 else 'ECART'); D[nom] = dict(connecteur=con, nez=list(tip), avant=list(av), haut=list(haut))
SV = {n: ([v.co.copy() for v in bpy.data.objects[n].data.vertices], [list(p.vertices) for p in bpy.data.objects[n].data.polygons]) for n in C}
TA = dict(sw=arbre(sw), to=arbre(to), ec=arbre(ec)); ZP = 109
poser('switch', 'IEC_C15', 'sw', (XA(244), P-16.45, T_(21.5)), -Y_, Z__)
poser('poste', 'IEC_C13', 'to', (G['c14'][0], 285.6, G['c14'][2]), -Y_, -Z__); poser('poste_dp', 'DisplayPort', 'to', (G['dp'][0], 291.05, G['dp'][2]), -Y_, -Z__)
poser('ecran', 'IEC_C13', 'ec', (-72, 34.5, ZP+15.05), Z__, Y_); poser('ecran_dp', 'DisplayPort', 'ec', (-41.5, 31.5, ZP+7.95), Z__, Y_)
json.dump(D, open(ICI+'/export/poses.json', 'w'), indent=1); print('CONTROLE insertions', 'OK' if ok else 'ECART')
