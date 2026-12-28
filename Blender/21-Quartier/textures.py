"""Textures du quartier, calculées : parpaing 40 x 20 (motif 1,60 m), bitume (4 m), bac alu nervuré (1 m), béton (2 m), feuillage et écorce, enseignes. Masque : R métal, G occlusion, B détail, A lissé."""
import numpy as np
from PIL import Image, ImageDraw, ImageFont
T='E:/IST_Network_Lab/Textures/21-Quartier/'; N=1024; g=np.random.default_rng(21); Y,X=np.mgrid[0:N,0:N]
def bruit(k,n=N):
    f=np.hypot(np.fft.fftfreq(n)[:,None]*n,np.fft.fftfreq(n)[None]*n); s=np.fft.ifft2(np.fft.fft2(g.standard_normal((n,n)))*np.exp(-(f/k)**2)*(f>0)).real; return s/s.std()
def im(a): return Image.fromarray(np.clip(a+.5,0,255).astype(np.uint8))
def sauver(n,c,h,li,ao,taille,me=0.):
    p=taille/N; dx=(np.roll(h,-1,1)-np.roll(h,1,1))/(2*p); dy=(np.roll(h,-1,0)-np.roll(h,1,0))/(2*p); l=np.sqrt(dx*dx+dy*dy+1); im(c).save(T+n+'_couleur.png'); im((np.stack([-dx/l,dy/l,1/l],-1)*.5+.5)*255).save(T+n+'_normale.png'); im(np.stack([np.full((N,N),me*255),ao*255,np.full((N,N),255.),li*255],-1)).save(T+n+'_masque.png')
u=np.ones((N,N)); mm=1600/N; r=(Y*mm//200).astype(int); xx=(X*mm+(r%2)*200)%400; yy=Y*mm%200; d=np.minimum(np.minimum(xx,400-xx),np.minimum(yy,200-yy)); j=np.clip((8-d)/3,0,1); k=(((X*mm+(r%2)*200)//400)%4+r*5).astype(int)%23; ton=g.normal(0,7,23)[k]
sauver('parpaing',np.array([150,144,135.])+(ton+bruit(300)*7+bruit(12)*4)[...,None]-(j*14)[...,None],-j*4+bruit(250)*.7,.08*u,1-.4*j,1600)
sauver('bitume',np.array([74,71,68.])+(bruit(6)*4+bruit(400)*7)[...,None]+(np.clip(bruit(5),0,3)*5)[...,None]*np.array([1.6,1,.6]),bruit(400)*.9,.15*u,u,4000)
b=X*1000/N%250; h=np.interp(b,[0,20,45,85,110,250],[0,0,30,30,0,0]); sauver('tole',np.array([168,168,165.])+(bruit(5)*5+bruit(200)*2)[...,None]+(np.clip(bruit(9)-1.1,0,2)*26)[...,None]*np.array([.6,-.5,-1.2]),h,.45*u,u,1000,.75)
sauver('beton',np.array([158,152,142.])+(bruit(5)*6+bruit(300)*4)[...,None],bruit(200)*.5,.14*u,u,2000)
sauver('ecorce',np.array([112,100,88.])+(bruit(40)*13+bruit(200)*8)[...,None],bruit(40)*4,.1*u,u,800)
# feuillage : rameau de feuilles composées (caïlcédrat : 3 à 6 paires de folioles), fond transparent
Q=2; A=Image.new('RGBA',(N*Q,N*Q),(58,82,36,0)); D=ImageDraw.Draw(A)
def feuille(x,y,a,l,c):
    t=np.linspace(0,1,14); w=np.sin(np.pi*t**.8)*l*.19; P=[(x+np.cos(a)*l*s-np.sin(a)*v,y+np.sin(a)*l*s+np.cos(a)*v) for s,v in zip(t,w)]+[(x+np.cos(a)*l*s+np.sin(a)*v,y+np.sin(a)*l*s-np.cos(a)*v) for s,v in zip(t[::-1],w[::-1])]; D.polygon(P,fill=c+(255,)); D.line([(x,y),(x+np.cos(a)*l*.9,y+np.sin(a)*l*.9)],fill=tuple(min(255,int(v*1.25)) for v in c)+(255,),width=3)
for i in range(46):
    a=g.uniform(0,2*np.pi); R=N*Q*g.uniform(.02,.30); x,y=N*Q/2+np.cos(a)*R,N*Q/2+np.sin(a)*R; b=a+g.normal(0,.5); L=N*Q*.19; to=g.uniform(.72,1.25); c=tuple(int(v*to) for v in (64,92,38)); D.line([(x,y),(x+np.cos(b)*L,y+np.sin(b)*L)],fill=(96,88,50,255),width=6)
    for s in np.linspace(.15,1,5):
        for e in (-1,1): feuille(x+np.cos(b)*L*s,y+np.sin(b)*L*s,b+e*1.0+g.normal(0,.12),N*Q*.085,c)
A=A.resize((N,N),Image.LANCZOS); a=np.array(A); a[a[...,3]<8,:3]=(58,82,36); Image.fromarray(a).save(T+'feuillage_couleur.png')
# enseignes : génériques, sauf le portail du campus
F=lambda s:ImageFont.truetype('C:/Windows/Fonts/arialbd.ttf',s); E=Image.new('RGB',(1024,1024),'white'); D=ImageDraw.Draw(E)
for i,(t,f,c) in enumerate([('ALIMENTATION GÉNÉRALE',(190,40,34),(255,240,200)),('COIFFURE',(32,92,150),'white'),('QUINCAILLERIE',(236,186,40),(40,40,40)),('PHOTOCOPIE - SAISIE',(40,120,70),'white'),('KIOSQUE À CAFÉ',(120,60,30),(255,235,200)),('COUTURE',(120,50,110),'white')]): D.rectangle((0,i*128,1024,i*128+127),fill=f); D.text((512,i*128+64),t,font=F(72),fill=c,anchor='mm')
D.rectangle((0,768,1024,1023),fill=(24,44,82)); D.text((512,850),'IST',font=F(120),fill='white',anchor='mm'); D.text((512,958),'Institut Supérieur de Technologies',font=F(50),fill=(255,205,120),anchor='mm'); E.save(T+'enseignes_couleur.png')
