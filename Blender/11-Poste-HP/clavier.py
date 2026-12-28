"""Clavier HP 125 AZERTY (fiche 13) : 436 x 138 x 20,5 mm. Pas de 18 mm lu sur la photo. Y = 0 au bord avant, vers l'arrière ; touches décrites dans touches.json pour la sérigraphie."""
exec(open('E:/IST_Network_Lab/Blender/11-Poste-HP/commun.py', encoding='utf8').read())
L, D = 436, 138; pl = lambda y: 9.7+(y-10)*5.6/118                                         # plan du châssis, plus haut à l'arrière
def contour(e, r): return rond(-L/2+e, L/2-e, e, D-e, r, 4)
ch = loft('chassis', [[(x*f, y, z(y)) for x, y in contour(e, 7)] for e, z, f in ((3, lambda y: 1, 1), (1, lambda y: 2.2, 1), (0, lambda y: 4, 1), (0, lambda y: pl(y)-3.4+min(0, (y-12)*.12), 1), (1.2, lambda y: pl(y)-.8+min(0, (y-12)*.10), .998), (3.2, lambda y: pl(y), .995))], N, 40)
U_ = 18.0; X0 = -L/2+11.5; Y1 = 12.5; KE = []                                              # x gauche, y bas, largeur, hauteur
def rang(y, x, l): 
    for w, t in l:
        if t is not None: KE.append((x, y, w*U_, U_, t))
        x += w*U_
R = [Y1+U_*i for i in range(5)]
rang(R[0], X0, [(1.25, 'Ctrl'), (1, 'Fn'), (1, 'WIN'), (1, 'Alt'), (6, ''), (1.5, 'Alt Gr'), (1.5, 'MENU'), (1.75, 'Ctrl')])
rang(R[1], X0, [(1.25, '⇧'), (1, '<|>')]+[(1, c) for c in ('W', 'X', 'C', 'V', 'B', 'N', ',|?', ';|.', ':|/', '!|§')]+[(2.75, '⇧ Maj')])
rang(R[2], X0, [(1.75, 'Verr maj')]+[(1, c) for c in 'QSDFGHJKLM']+[(1, 'ù|%'), (1, '*|µ')])
rang(R[3], X0, [(1.5, 'Tab ↹')]+[(1, c) for c in ('A', 'Z', 'E||€', 'R', 'T', 'Y', 'U', 'I', 'O', 'P', '^|¨', '$|£|¤')])
rang(R[4], X0, [(1, c) for c in ('²', '&|1', 'é|2|~', '"|3|#', "'|4|{", '(|5|[', '-|6||', 'è|7|`', '_|8|\\', 'ç|9|^', 'à|0|@', ')|°|]', '=|+|}')]+[(2, '⟵')])
KE.append((X0+13.75*U_, R[2], 1.25*U_, U_, 'ENTREE_BAS')); KE.append((X0+13.5*U_, R[3], 1.5*U_, U_, 'ENTREE'))
XN = X0+15*U_+8; XP = XN+3*U_+9; YF_ = R[4]+U_+4
for i, l in enumerate((('Inser', '↖', 'Pg préc'), ('Suppr', 'Fin', 'Pg suiv'))): rang(R[4-i], XN, [(1, c) for c in l])
rang(R[1], XN+U_, [(1, '↑')]); rang(R[0], XN, [(1, '←'), (1, '↓'), (1, '→')])
rang(R[4], XP, [(1, c) for c in ('Verr num', '/', '*', '-')])
for i, l in enumerate((('7', '8', '9'), ('4', '5', '6'), ('1', '2', '3'))): rang(R[3-i], XP, [(1, c) for c in l])
rang(R[0], XP, [(2, '0'), (1, '.')]); KE.append((XP+3*U_, R[2], U_, 2*U_, '+')); KE.append((XP+3*U_, R[0], U_, 2*U_, 'Entrée'))
def fx(x, l): 
    for t in l: KE.append((x, YF_, U_, 14.5, t)); x += U_
fx(X0, ['Échap']); fx(X0+2*U_, ['F1', 'F2', 'F3', 'F4']); fx(X0+6.5*U_, ['F5', 'F6', 'F7', 'F8']); fx(X0+11*U_, ['F9', 'F10', 'F11', 'F12']); fx(XN, ['Impr écr', 'Pause', 'VERROU'])
T = []; DQ = []; DU = []
fosses = [(X0-1, X0+15*U_+1, R[0]-1, R[4]+U_+1), (XN-1, XN+3*U_+1, R[3]-1, R[4]+U_+1), (XN-1, XN+3*U_+1, R[0]-1, R[0]+U_+1), (XN+U_-1, XN+2*U_+1, R[1]-2, R[1]+U_+1), (XP-1, XP+4*U_+1, R[0]-1, R[4]+U_+1)]+[(a-1, b+1, YF_-1, YF_+15.5) for a, b in ((X0, X0+U_), (X0+2*U_, X0+6*U_), (X0+6.5*U_, X0+10.5*U_), (X0+11*U_, X0+15*U_), (XN, XN+3*U_))]
for a, b, c, d in fosses:                                                                 # fosses de 2 mm autour des touches
    v = [(x, y, pl(y)+z) for z in (-2, 5) for x, y in ((a, c), (b, c), (b, d), (a, d))]; bool_(ch, objet('t', v, [(0, 1, 2, 3), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)], TC))
lisser(ch, 40)
for x, y, w, h, t in KE:
    g = .5; t0, t1 = (2.1, 3.2) if h > 15 else (1.6, 2.2); ho = 6.45 if y < YF_ else 5.6; b0, d0 = (y+g, y+h-g)
    if t == 'ENTREE_BAS': d0 = y+h+g+.6
    base = rond(x+g, x+w-g, b0, d0, 1, 1); a0, a1, c0, c1 = x+g+t0, x+w-g-t0, b0+t1, d0-1.3
    if t == 'ENTREE_BAS': c1 = y+h+g+.4
    if t == 'ENTREE': c0 = b0+(0 if False else t1*.2)
    top = rond(a0, a1, c0, c1, 1.6, 1); mid = rond(a0-.35, a1+.35, c0-.35, c1+.35, 1.7, 1)
    T.append(loft('k', [[(p, q, pl(q)-1.8) for p, q in base], [(p, q, pl(q)+ho-.45) for p, q in mid], [(p, q, pl(q)+ho) for p, q in top]], TC, 40))
    if t: v = [(a0, c0), (a1, c0), (a1, c1), (a0, c1)]; DQ.append((v, ho)); 
json.dump([(x, y, w, h, t) for x, y, w, h, t in KE], open(ICI+'/export/touches.json', 'w', encoding='utf8'), ensure_ascii=False)
v = [(p, q, pl(q)+ho+.03) for c, ho in DQ for p, q in c]; de = objet('Deco_clavier', v, [tuple(range(4*i, 4*i+4)) for i in range(len(DQ))]+[], PL); u = de.data.uv_layers.new(name='palette')
lg = [(x, y, pl(y)+.03) for x, y in ((-6, 123.6), (6, 123.6), (6, 133.2), (-6, 133.2))]
for l in de.data.loops: c = de.data.vertices[l.vertex_index].co/MM; u.data[l.index].uv = ((c.x+L/2)/L, c.y/D)
for p in de.data.polygons:
    if p.normal.z < 0: p.flip()
lo = deco('Deco_logo_clavier', lg, [(0, .1), (1, .1), (1, .9), (0, .9)], (0, 0, 1))
T += [ch, cyl('sortie', (0, 139.5, 9.5), 2.6, 7, 'y', CA, 14)] + [pave('pied', x-9, x+9, y, y+5, 0, 2, CA) for x in (-190, 190) for y in (8, 122)] + [objet('barre', [(x, y, pl(y)+z) for z in (-.5, .35) for x, y in ((XP-6, 125.6), (L/2-9, 125.6), (L/2-9, 128.4), (XP-6, 128.4))], [(0, 1, 2, 3), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)], GB)]
cl = joindre('Clavier', T); b = boite(cl); verif('largeur', b[0][1]-b[0][0], 436); verif('hauteur', b[2][1], 20.5, .4); print('profondeur avec la sortie du câble', b[1]); print('touches', len(KE)-1); aretes(cl); finir('clavier')
