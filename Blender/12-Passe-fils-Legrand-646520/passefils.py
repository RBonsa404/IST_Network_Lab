"""Passe-fils 1U Legrand Linkeo 6 465 20 : profondeur 68, bracelets 39 x 45 utiles en acier de 2,5, panneau de 1 mm (F02824FR p. 4). X à droite vu de face, Y vers l'arrière (0 = façade), Z vers le haut (0 = dessous)."""
s_ = open('E:/IST_Network_Lab/Blender/11-Poste-HP/commun.py', encoding='utf8').read().replace('11-Poste-HP', '12-Passe-fils-Legrand-646520'); exec(s_)
NM = mat('Noir_9005', (20, 20, 22), .5, .0); H = 44.0; R = []
def ruban(P_, e):                                                                          # ruban d'épaisseur e à gauche du tracé
    P_ = [Vector(p) for p in P_]; n = len(P_); D = [(P_[i+1]-P_[i]).normalized() for i in range(n-1)]; N_ = [Vector((-d.y, d.x)) for d in D]; Q = []
    for i in range(n):
        a, b = N_[max(i-1, 0)], N_[min(i, n-2)]; m = (a+b).normalized(); Q.append(P_[i]+m*(e/m.dot(a)))
    return [tuple(p) for p in P_]+[tuple(q) for q in reversed(Q)]
pan = joindre('panneau', [plaque('p', rond(-241.3, 241.3, 0, H, 3, 3), 0, 1, NM)])
bool_(pan, boites([(rond(x-5, x+5, z-3.25, z+3.25, 3.2, 4), -2, 4) for x in (-232.55, 232.55) for z in (6.1, 37.9)], NM)); lisser(pan)
ail = [objet('aile', [(x, y, z) for z in (z0, z0+1) for x, y in ((-219, .5), (219, .5), (214, 12.5), (-214, 12.5))], [(0, 1, 2, 3), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)], NM) for z0 in (0, H-1)]
e = 2.5; tr = [(-40.5, 26.5), (-40.5, 41.5), (-2.5, 41.5), (-2.5, 2.5), (-47.5, 2.5), (-47.5, 20), (-53, 28), (-53, 35)]   # tracé intérieur ; crochet relevé sur la photo
prof = ruban(tr, e)
for i in range(5): R.append(profil('bracelet', prof, (i-2)*90-6, (i-2)*90+6, NM, .35)); R.append(cyl('rivet', ((i-2)*90, -2.7, 22), 2.6, .5, 'y', NM, 12))
V_ = []
for x in (-232.55, 232.55):                                                               # vis M6 livrées, tête cylindrique bombée cruciforme ; séparées pour pouvoir être vissées
    for z in (6.1, 37.9):
        h = cyl('tete', (x, -1.75, z), 5.2, 3.4, 'y', NM, 24, 4.4); bool_(h, joindre('t', [pave('a', x-2.9, x+2.9, -4, -1.6, z-.55, z+.55, NM), pave('b', x-.55, x+.55, -4, -1.6, z-2.9, z+2.9, NM)])); lisser(h); V_ += [h, cyl('fut', (x, 6, z), 2.9, 11.9, 'y', NM, 16)]
vis = joindre('Vis', V_); aretes(vis)
pf = joindre('Passe_fils', [pan]+ail+R); b = boite(pf); verif('largeur', b[0][1]-b[0][0], 482.6); verif('hauteur', b[2][1]-b[2][0], 44, .5); verif('profondeur', b[1][1]-b[1][0], 68, .1); aretes(pf)
BR = arbre(joindre('mesure', [profil('m', prof, -6, 6, NM)])); C_ = Vector((0, -25, 12))*MM; d_ = lambda v, o=C_: BR.ray_cast(o, Vector(v))[3]/MM
verif('bracelet, hauteur utile', d_((0, 0, 1))+d_((0, 0, -1)), 39); verif('bracelet, profondeur utile', d_((0, 1, 0))+d_((0, -1, 0)), 45); bpy.data.objects.remove(bpy.data.objects['mesure']); f_ = min(math.dist((-43, 26.5), (-47.5, 20)), 53-43); print(f'PASSAGE entre crochet et bras {f_:.1f} mm'); ok &= f_ > 6
v = 482.6*44*1+2*431*12+5*12*e*(17+43+44+50+17.5+9.7+7); print(f'MASSE calculée acier 7,85 : {v*7.85e-6:.3f} kg'); finir('passefils')
