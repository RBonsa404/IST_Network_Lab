"""Textures de la ville refaite : pavés autobloquants 20 x 10 cm (2 m), gazon (2 m), palme, bougainvillier, flamboyant, massif de fleurs. Complète textures.py, sans toucher aux siennes."""
import numpy as np
from PIL import Image, ImageDraw
s=open('E:/IST_Network_Lab/Blender/21-Quartier/textures.py',encoding='utf8').read(); exec(s[s.index('import numpy'):s.index("u=np.ones")]); g=np.random.default_rng(77); u=np.ones((N,N)); mm=2000/N
r=(Y*mm//100).astype(int); xx=(X*mm+(r%2)*100)%200; yy=Y*mm%100; d=np.minimum(np.minimum(xx,200-xx),np.minimum(yy,100-yy)); j=np.clip((5-d)/3,0,1); b=np.clip((9-d)/6,0,1); k=(((X*mm+(r%2)*100)//200)%10+r*10).astype(int)%200
for n,c in (('pave_gris',(150,146,138)),('pave_rouge',(150,92,74))): t=g.normal(0,8,200)[k]; sauver(n,np.array(c,float)+(t+bruit(260)*6+bruit(5)*5)[...,None]-(j*48)[...,None],-j*5-b*1.2+bruit(250)*.35,.16*u,1-.45*j,2000)
z=bruit(150)+.8*bruit(60); sauver('gazon',np.array([72,98,40.])+(z*13)[...,None]*np.array([1,1,.6])+(bruit(5)*9)[...,None]*np.array([1.3,.5,.2]),z*4,.08*u,np.clip(.8+z*.12,.4,1),2000)
Q=2
def finir(A,n,fond): A=A.resize((N,N),Image.LANCZOS); a=np.array(A); a[a[...,3]<8,:3]=fond; Image.fromarray(a).save(T+n+'_couleur.png')
def toile(f): A=Image.new('RGBA',(N*Q,N*Q),f+(0,)); return A,ImageDraw.Draw(A)
def feuille(D,x,y,a,l,la,c):
    t=np.linspace(0,1,12); w=np.sin(np.pi*t**.85)*l*la; D.polygon([(x+np.cos(a)*l*s-np.sin(a)*v,y+np.sin(a)*l*s+np.cos(a)*v) for s,v in zip(t,w)]+[(x+np.cos(a)*l*s+np.sin(a)*v,y+np.sin(a)*l*s-np.cos(a)*v) for s,v in zip(t[::-1],w[::-1])],fill=c+(255,))
teinte=lambda c,e:tuple(int(np.clip(v*e,0,255)) for v in c); M=N*Q
A,D=toile((66,96,44)); D.line([(M/2,M),(M/2,30)],fill=(120,118,66,255),width=22)                                   # palme : la nervure monte, les folioles partent de chaque côté
for i in range(74):
    f=i/73; y=M*(1-f*.97); l=M*.47*np.sin(np.pi*(.12+.8*f))**.6
    for e in (-1,1): feuille(D,M/2,y,-np.pi/2+e*(1.15-.5*f)+g.normal(0,.05),l,.028,teinte((70,104,46),g.uniform(.75,1.25)))
finir(A,'palme',(66,96,44))
def bouquet(n,fond,nb,vert,fleurs,tv,tf,part):
    A,D=toile(fond)
    for i in range(nb):
        a=g.uniform(0,2*np.pi); q=M*.40*np.sqrt(g.random()); x,y=M/2+np.cos(a)*q,M/2+np.sin(a)*q
        if g.random()>part: [feuille(D,x,y,g.uniform(0,6.3),M*tv,.27,teinte(vert,g.uniform(.7,1.3))) for _ in range(3)]
        else:
            c=teinte(fleurs[g.integers(len(fleurs))],g.uniform(.82,1.12)); a0=g.uniform(0,6.3)
            for p in range(5): feuille(D,x,y,a0+p*1.257,M*tf,.40,teinte(c,g.uniform(.9,1.1)))
            D.ellipse((x-9,y-9,x+9,y+9),fill=(245,225,150,255))
    finir(A,n,fond)
bouquet('bougainvillier',(150,30,92),330,(62,94,42),[(196,34,120),(214,52,140),(180,28,100)],.045,.036,.66); bouquet('flamboyant',(176,46,24),300,(78,112,44),[(214,52,24),(226,74,30),(200,38,22)],.055,.045,.62)
A,D=toile((70,104,44))                                                                                            # massif : tiges, feuilles, fleurs en haut
for i in range(70): x=g.uniform(.08,.92)*M; h=g.uniform(.35,.9)*M; x2=x+g.normal(0,M*.04); D.line([(x,M),(x2,M-h)],fill=(74,110,48,255),width=9); [feuille(D,x+(x2-x)*q,M-h*q,-np.pi/2+g.choice([-1,1])*g.uniform(.5,1.1),M*.13,.16,teinte((66,104,44),g.uniform(.75,1.25))) for q in (.15,.35,.55,.75)]
for i in range(46):
    x,y=g.uniform(.08,.92)*M,M*g.uniform(.08,.5); c=[(240,176,28),(232,106,30),(244,236,226),(206,40,60)][i%4]
    for p in range(9): feuille(D,x,y,p*.698+g.uniform(0,.3),M*.05,.33,teinte(c,g.uniform(.86,1.08)))
    D.ellipse((x-14,y-14,x+14,y+14),fill=(120,66,24,255))
finir(A,'fleurs',(70,104,44)); print('textures de la ville')
