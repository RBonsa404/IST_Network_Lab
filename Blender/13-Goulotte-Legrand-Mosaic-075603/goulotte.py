"""Goulotte Legrand Mosaic 50 x 130 à deux compartiments, 0 756 03 (F00886FR/05) : corps, couvercle de 45, embout 0 756 13, angle intérieur 0 756 23, joint de couvercle 0 756 69.
X le long du mur, Y vers le mur (0 = face avant, 50 = mur), Z vers le haut (0 = axe). Corps et couvercle font 1 m ; ils s'étirent en X dans Unity."""
s_ = open('E:/IST_Network_Lab/Blender/11-Poste-HP/commun.py', encoding='utf8').read().replace('11-Poste-HP', '13-Goulotte-Legrand-Mosaic-075603'); exec(s_)
BL_ = mat('Blanc_9003', (236, 236, 231), .3); E_ = 1.8; RA = 15; arcq = lambda cy, cz, r, s, n=6: [(cy-r*math.sin(math.radians(90*i/n)), s*(cz+r*math.cos(math.radians(90*i/n)))) for i in range(n+1)]
def moitie(s):                                                                             # demi-coque, de l'axe vers l'extérieur ; retour d'aile de 17
    ext = [(50, 0), (50, s*65)]+arcq(RA, 65-RA, RA, s)+[(0, s*48), (E_, s*48), (E_, s*50), (8, s*50), (8, s*52.4), (6.6, s*52.4), (6.6, s*51.4), (1.874, s*51.4)]
    int_ = list(reversed(arcq(RA, 65-RA, RA-E_, s)))[1:]+[(50-E_, s*(65-E_)), (50-E_, s*.7), (8, s*.7), (8, s*3), (6.6, s*3), (6.6, s*1.2), (1.4, s*1.2), (1.4, s*3), (0, s*3)]
    return ext, int_
eh, ih = moitie(1); eb, ib = moitie(-1); contour = eh[1:]+ih+list(reversed(ib))+list(reversed(eb[1:]))
corps = profil('Corps', contour, 0, 1000, BL_)
corps.data.polygons.foreach_set('use_smooth', [False]*len(corps.data.polygons)); lisser(corps, 25)
couv = lambda z0: [(0, z0+.15), (0, z0+44.85), (1.4, z0+44.85), (1.4, z0+44.2), (2.6, z0+44.2), (3.4, z0+46), (4.2, z0+46), (5.2, z0+44), (5.2, z0+42.8), (1.4, z0+42.8), (1.4, z0+2.2), (5.2, z0+2.2), (5.2, z0+1), (4.2, z0-1), (3.4, z0-1), (2.6, z0+.8), (1.4, z0+.8), (1.4, z0+.15)]
cv = profil('Couvercle', couv(3), 0, 1000, BL_); lisser(cv, 25)                            # compartiment haut ; le bas se pose 51 mm plus bas
# --- embout : capot qui recouvre la coupe sur 8 mm ---
def coque_ext(d): return [(50, 65+d)]+arcq(RA, 65-RA, RA+d, 1)+list(reversed(arcq(RA, 65-RA, RA+d, -1)))+[(50, -65-d)]
emb = profil('Embout', coque_ext(1.4), -3, 8, BL_, .8); bool_(emb, profil('t', [(60, 65.1)]+coque_ext(.12)[1:-1]+[(60, -65.1)], -.8, 20, BL_)); lisser(emb)
# --- joint de couvercle : bande de 12 mm ---
jo = profil('Joint_couvercle', [(-1.1, 3.2), (-1.1, 47.8), (-.02, 47.8), (-.02, 3.2)], -6, 6, BL_, .4)
# --- angle intérieur : la face avant tourne en arc, le dos suit les deux murs. Coin des murs en (0, 50), second mur vers -Y ---
DD = 82.0; RF = DD-50
def coude(nom, prof, n=14, droit=14):                                                      # prof = (profondeur depuis la face avant, z)
    S = [[(-DD-droit, y, z) for y, z in prof]]
    for i in range(n+1):
        a = math.radians(90*i/n); c, s = math.cos(a), math.sin(a); rm = DD/max(c, s); sec = []
        for y, z in prof: r = RF+(rm-RF)*y/50 if y >= 0 else RF+y; sec.append((-DD+r*s, 50-DD+r*c, z))
        S.append(sec)
    S.append([(y-50, 50-DD-droit, z) for y, z in prof]); return loft(nom, S, BL_, 30)
peau = lambda s: [(49.9, s*66.3)]+arcq(RA, 65-RA, RA+1.3, s)+[(-1.3, s*48.6), (-.1, s*48.6)]+list(reversed(arcq(RA, 65-RA, RA+.1, s)))+[(49.9, s*65.1)]
def ferme(p): return p
an = [coude('ang', peau(1)), coude('ang', peau(-1)), coude('ang', [(-.9, -2.8), (-.9, 2.8), (3, 2.8), (3, -2.8)])]+[coude('ang', [(0, z+.15), (0, z+44.85), (1.4, z+44.85), (1.4, z+.15)]) for z in (3, -48)]
for o in an:
    b_ = bmesh.new(); b_.from_mesh(o.data); bmesh.ops.recalc_face_normals(b_, faces=b_.faces); b_.to_mesh(o.data); b_.free()
ang = joindre('Angle_interieur', an)
for o, n in ((corps, 'Corps'), (cv, 'Couvercle'), (emb, 'Embout'), (jo, 'Joint_couvercle')): b_ = bmesh.new(); b_.from_mesh(o.data); bmesh.ops.recalc_face_normals(b_, faces=b_.faces); b_.to_mesh(o.data); b_.free(); o.name = n
b = boite(corps); verif('hauteur', b[2][1]-b[2][0], 130); verif('profondeur', b[1][1]-b[1][0], 50); aretes(corps, cv, emb, jo, ang)
def aire(p): return abs(sum(p[i][0]*p[(i+1) % len(p)][1]-p[(i+1) % len(p)][0]*p[i][1] for i in range(len(p))))/2
sec = aire([(50-E_, 65-E_)]+list(arcq(RA, 65-RA, RA-E_, 1))+[(1.4, 3), (8, .7), (50-E_, .7)]); print(f'SECTION utile par compartiment {sec:.0f} mm² (Legrand : 2442)'); print(f'MASSE PVC 1,45 : corps {aire(contour)*1.45e-3:.3f} kg/m, couvercle {aire(couv(3))*1.45e-3:.3f} kg/m')
TC_, TV = arbre(corps), arbre(cv); croiser('couvercle clippé', TC_, TV); croiser('couvercle bas', TC_, arbre(cv, Matrix.Translation((0, 0, -.051)))); croiser('embout', TC_, arbre(emb)); croiser('embout et couvercle', TV, arbre(emb)); croiser('joint', TV, arbre(jo, Matrix.Translation((.5, 0, 0))))
with bpy.data.libraries.load(BL+'/03-Prise-Legrand-Mosaic-076546/prise.blend') as (a_, c_): print('PRISE', a_.objects); c_.objects = [n for n in a_.objects if 'LOD' not in n]
for o in c_.objects:
    if o and o.type == 'MESH' and len(o.data.polygons):
        n = len(TC_.overlap(arbre(o, Matrix.Translation(Vector((500, -11, 25.5))*MM)))); ok &= n == 0; q = boite(o); print('PRISE dans la goulotte', o.name, n, [tuple(round(v, 1) for v in r) for r in q])
finir('goulotte')
