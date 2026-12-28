# -*- coding: utf-8 -*-
"""Mobilier de la Maison du Réseau. Point de pose : milieu du bord avant du bureau ; « v » : côté où l'on s'assoit. Écrit export/meubles.json, vérifie portes et passages, dessine chaque étage."""
import json, math, os, sys
import plan as P
from PIL import Image, ImageDraw
V={'n':(0,-1),'s':(0,1),'e':(1,0),'o':(-1,0)}; IN={'n':'s','s':'n','e':'o','o':'e'}; M=[]; BAIES=[]; R=[{r[0]:P.interieur(r) for r in e[2]} for e in P.ETAGES]
COTE=dict(Bureau=(1.2,.70),Chaise=(.52,.55),Etagere=(.60,.27),Bac=(.60,.40),Tableau=(2.0,.05),Imprimante=(.38,.36),Baie=(.60,1.07))
def pose(e,piece,p,x,y,v,nom=''): M.append(dict(p=p,e=e,piece=piece,x=round(x,3),y=round(y,3),v=v,nom=nom))
def poste(e,piece,x,y,v,equipe=True):
    pose(e,piece,'Poste' if equipe else 'Bureau',x,y,v); pose(e,piece,'Chaise',x-V[v][0]*.10,y-V[v][1]*.10,v)
def ligne(e,piece,x0,y,n,v,equipe=True):
    for i in range(n): poste(e,piece,x0+.6+1.2*i,y,v,equipe)
def ilot(e,piece,x0,yc,n,equipe=True): ligne(e,piece,x0,yc-.70,n,'n',equipe); ligne(e,piece,x0,yc+.70,n,'s',equipe)     # dos à dos, yc : axe
def mural(e,piece,p,x,y,v): pose(e,piece,p,x,y,v)
def baie(e,piece,x,y,v): BAIES.append(dict(e=e,piece=piece,x=x,y=y,v=v))
# --- rez-de-chaussée
for x in (1.0,4.8):
    for y in (1.75,5.0): ilot(0,'Cafétéria',x,y,1,False)
s='Salle polyvalente'; pose(0,s,'Tableau',.3,14.15,'e'); poste(0,s,1.75,16.3,'o',False)
for i in range(7):
    for j in range(8): pose(0,s,'Rang',3.7+1.0*i,12.0+.62*j+(.9 if j>3 else 0),'o')
poste(0,'Hall',19.6,16.2,'e'); poste(0,'Hall',19.6,15.0,'e')
ligne(0,'Poste de sécurité',21.6,16.85,2,'n'); pose(0,'Poste de sécurité','Etagere',24.5,12.2,'o')
s='Atelier de câblage'
for x in (25.9,29.3,32.7): ilot(0,s,x,14.6,2)
for x in (29.8,30.45,31.1,31.75): pose(0,s,'Etagere',x+1.6,10.6,'s')
pose(0,s,'Bac',35.35,11.4,'o'); pose(0,s,'Bac',35.35,12.1,'o'); pose(0,s,'Tableau',35.7,14.6,'o')
s='Magasin'
for i in range(9): pose(0,s,'Etagere',30.5,.8+.62*i,'e'); pose(0,s,'Etagere',35.7,.8+.62*i,'o')
for i in range(8): pose(0,s,'Etagere',33.1,.9+.62*i,'o'); pose(0,s,'Etagere',33.1,.9+.62*i,'e')
baie(0,'Répartiteur RDC',19.4,3.0,'s'); baie(0,'Arrivée opérateurs',22.6,2.6,'s'); baie(0,'Arrivée opérateurs',23.3,2.6,'s')
# --- premier étage
s='Bureau du Club'; ligne(1,s,1.0,1.12,3,'s'); poste(1,s,1.12,4.4,'e'); [pose(1,s,'Etagere',5.9,y,'o') for y in (3.6,4.25,4.9)]; pose(1,s,'Tableau',5.9,2.0,'o')
s='Salle de réunion'; ilot(1,s,7.2,3.6,3,False); pose(1,s,'Tableau',11.9,3.6,'o')
# baie et bureaux serrés (2 cm de jeu) : il reste un passage d'au moins 90 cm au bout de chaque rangée, pour aller derrière les baies
for s,x0 in (('Labo réseau A',.36),('Labo réseau B',10.66)):
    for y in (13.5,16.6):
        for i in range(3): ligne(1,s,x0+3.06*i+.63,y,2,'s'); baie(1,s,x0+3.06*i+.31,y-.9,'s')
    pose(1,s,'Tableau',R[1][s][0],14.4,'e')
s='Salle de supervision'
for x in (25.2,28.0): [poste(1,s,x,12.9+1.2*i,'e') for i in range(3)]
s='Salle de crise'; ilot(1,s,31.7,14.4,2,False); pose(1,s,'Tableau',35.7,14.4,'o')
# salle serveurs : deux rangées de douze baies face à face, allée froide fermée de 1,20 m ; deux climatiseurs de rangée (30 cm) après la 4e et la 8e baie
for i in range(12):
    x=25.5+.6*i+.3*(i//4); baie(1,'Salle serveurs',x,2.565,'s'); baie(1,'Salle serveurs',x,4.835,'n')
baie(1,'Répartiteur étage 1',19.4,3.0,'s')
# --- deuxième étage
for x in (.75,6.75):
    for y in (1.45,3.55,5.65): ligne(2,'Salle TP 1',x,y,4,'s')
    for y in (12.8,14.9,17.0): ligne(2,'Salle TP 2',x,y,4,'n')
pose(2,'Salle TP 1','Tableau',.3,2.5,'e') if False else None
s='Labo sans-fil et voix'; ligne(2,s,12.9,13.6,6,'n'); ligne(2,s,12.9,16.4,6,'n'); pose(2,s,'Tableau',20.9,14.4,'o')
s='Plateau entreprise'
for i in range(4): ilot(2,s,22.0+3.4*i,14.8,2)
s='Salle de cours'; pose(2,s,'Tableau',30.9,3.7,'o'); poste(2,s,29.4,5.6,'e',False)
for i in range(4):
    for j in range(4): x,y=22.9+1.55*i,1.3+1.42*j; pose(2,s,'Bureau',x,y,'o'); pose(2,s,'Chaise',x+.12,y-.29,'o'); pose(2,s,'Chaise',x+.12,y+.29,'o')
baie(2,'Répartiteur étage 2',19.4,3.0,'s')
# --- contrôle : emprise dans la pièce, pas de recouvrement, débattement des portes et passage de 1 m devant
def emprise(m,p=None):
    p=p or m['p']; l,d=COTE[dict(Poste='Bureau',Rang='Chaise').get(p,p)]; vx,vy=V[m['v']]; x,y=m['x'],m['y']
    if p in('Chaise','Rang'): x+=vx*.30; y+=vy*.30; a=(x-.26,y-.27,x+.26,y+.27); return a
    if p=='Baie': cx,cy=x,y; h,k=((l,d) if vy else (d,l)); return (cx-h/2,cy-k/2,cx+h/2,cy+k/2)
    s=1 if p in('Etagere','Tableau','Bac','Imprimante') else -1                              # contre un mur : en avant ; bureau : en arrière du bord
    if vy: b=sorted((y,y+s*vy*d)); return (x-l/2,b[0],x+l/2,b[1])
    b=sorted((x,x+s*vx*d)); return (b[0],y-l/2,b[1],y+l/2)
mal=[]; T=[(m,emprise(m),m['p']) for m in M]+[(b,emprise(b,'Baie'),'Baie') for b in BAIES]
for m,q,p in T:
    a=R[m['e']][m['piece']]
    if q[0]<a[0]-1e-3 or q[1]<a[1]-1e-3 or q[2]>a[2]+1e-3 or q[3]>a[3]+1e-3: mal.append(('hors pièce',m['piece'],p,m['x'],m['y']))
for i,(m,q,p) in enumerate(T):
    for n,r,o in T[i+1:]:
        if m['e']!=n['e'] or m['piece']!=n['piece'] or {p,o}<={'Poste','Bureau','Chaise'} and 'Chaise' in(p,o): continue
        if min(q[2],r[2])-max(q[0],r[0])>1e-3 and min(q[3],r[3])-max(q[1],r[1])>1e-3: mal.append(('touche',m['piece'],p,o,m['x'],m['y'],n['x'],n['y']))
for e,L in enumerate(P.PORTES):
    for a,b,x,y,s,w in L:
        z=(x-w/2,y-1.05,x+w/2,y+1.05) if s=='h' else (x-1.05,y-w/2,x+1.05,y+w/2)
        for m,q,p in T:
            if m['e']==e and min(q[2],z[2])-max(q[0],z[0])>1e-3 and min(q[3],z[3])-max(q[1],z[1])>1e-3: mal.append(('porte gênée',a,b,p,m['x'],m['y']))
n={}
for m in M:
    if m['p']=='Poste': n[m['piece']]=n.get(m['piece'],0)+1
for k,v in P.POSTES.items():
    if n.get(k)!=v: mal.append(('postes',k,n.get(k),v))
for x in mal: print('MEUBLES',x,'ECART')
for e in range(3):
    im=Image.new('RGB',(36*36+20,18*36+20),'white'); d=ImageDraw.Draw(im); K=lambda q:[10+36*t for t in q]
    for a in R[e].values(): d.rectangle(K(a),outline='#1D2A3A',width=2)
    for m,q,p in T:
        if m['e']==e: d.rectangle(K(q),fill=dict(Poste='#7FB0DE',Bureau='#D8B98A',Baie='#333333',Etagere='#999999',Tableau='#CC4444').get(p,'#BBD8B0'),outline='#444')
    for a,b,x,y,s,w in P.PORTES[e]: d.rectangle(K((x-w/2,y-.1,x+w/2,y+.1) if s=='h' else (x-.1,y-w/2,x+.1,y+w/2)),fill='#E08A2E')
    im.save(f'export/meubles-{e}.png')
json.dump(dict(meubles=[dict(m,x=round(m['x']-18,3),z=round(9-m['y'],3)) for m in M],baies=[dict(b,x=round(b['x']-18,3),z=round(9-b['y'],3)) for b in BAIES]),open('export/meubles.json','w',encoding='utf8'),ensure_ascii=False)
print('MEUBLES',len(M),'poses,',sum(n.values()),'postes,',len(BAIES),'baies'); print('CONTROLE meubles','ECART' if mal else 'OK')
