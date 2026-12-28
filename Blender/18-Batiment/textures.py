"""Textures du bâtiment, calculées : carrelage 600 x 600 à joint de 3 mm et faux plafond T24 600 x 600 (motifs de 1,20 m), peinture au rouleau et enduit de façade (2 m). Masque : R métal, G occlusion, B détail, A lissé."""
import numpy as np
from PIL import Image
T='E:/IST_Network_Lab/Textures/18-Batiment/'; N=2048; g=np.random.default_rng(18); Y,X=np.mgrid[0:N,0:N]
def bruit(k,b=2.,n=N):                                                                      # bruit raccordable, coupé à k cycles
    f=np.hypot(np.fft.fftfreq(n)[:,None]*n,np.fft.fftfreq(n)[None]*n); s=np.fft.ifft2(np.fft.fft2(g.standard_normal((n,n)))*np.exp(-(f/k)**b)*(f>0)).real; return s/s.std()
def bande(a,b): return (lambda s:s/s.std())(bruit(b)-0) if a==0 else (lambda s:s/s.std())(bruit(b)*1.-bruit(a)*.0)
def sauver(n,c,h,li,ao,mm,taille,q=N):                                                      # h : relief en mm ; taille du motif en mm
    p=taille/N; dx=(np.roll(h,-1,1)-np.roll(h,1,1))/(2*p); dy=(np.roll(h,-1,0)-np.roll(h,1,0))/(2*p); l=np.sqrt(dx*dx+dy*dy+1); nm=np.stack([-dx/l,dy/l,1/l],-1)
    im=lambda a:Image.fromarray(np.clip(a+.5,0,255).astype(np.uint8)).resize((q,q),Image.LANCZOS) if q!=N else Image.fromarray(np.clip(a+.5,0,255).astype(np.uint8))
    im(c).save(T+n+'_couleur.png'); im((nm*.5+.5)*255).save(T+n+'_normale.png'); m=np.stack([np.zeros((N,N)),ao*255,np.full((N,N),255.),li*255],-1); im(m).save(T+n+'_masque.png'); print(n,c.reshape(-1,3).mean(0).round(1),'lissé',li.mean().round(2))
mm=1200/N; dx=np.minimum(X*mm%600,600-X*mm%600); dy=np.minimum(Y*mm%600,600-Y*mm%600); d=np.minimum(dx,dy)+.0
# carrelage : grès cérame clair, nuances par carreau
q=((X*mm//600)+2*(Y*mm//600)).astype(int); ton=np.array([0,-3.5,2.5,-1.5])[q]; ta=bruit(9)*2.2+bruit(60)*1.5+bruit(500)*1.8; c=np.array([201,193,180.])+(ton+ta)[...,None]*np.array([1,1,.95]); j=np.clip((2.1-d)/.6,0,1); c=c*(1-j[...,None])+np.array([132,126,118.])*j[...,None]
h=np.where(d<1.5,-1.,np.clip((d-1.5)/1.2,0,1)-1)+bruit(6)*.006; sauver('carrelage',c,h,np.clip(.74+bruit(40)*.02,0,1)*(1-j)+.2*j,1-.35*j,0,1200)
# faux plafond : dalle de fibre minérale à fines fissures, porteurs T24 (12 mm de chaque côté de la trame)
t=(d<12).astype(float); jo=np.exp(-((d-12.3)/.7)**2); f=bruit(330); f2=bruit(150); tr=np.clip((f-1.55)/.5,0,1)*np.clip((f2+.2),0,1); tr=np.clip(tr,0,1); c=np.array([233,233,229.])-(tr*62+bruit(700)*1.6+3)[...,None]; c=c*(1-t[...,None])+np.array([238,239,238.])*t[...,None]; c-=(jo*70)[...,None]
h=np.where(t>0,1.,0.)-tr*.7*(1-t)+bruit(500)*.03*(1-t); sauver('plafond',c,h,.12*(1-t)+.45*t,1-.4*jo-.4*tr*(1-t),0,1200)
# peinture : grain de rouleau ; teintes données dans Unity
r=bruit(420)*.6+bruit(180)*.5; r/=r.std(); b=bruit(5); c=np.repeat((250+b*1.2+r*.6)[...,None],3,2); sauver('peinture',c,r*.045+bruit(4)*.10,np.clip(.30+r*.012,0,1),np.ones((N,N)),0,2000,1024)
r=bruit(230); r2=bruit(700); c=np.array([222,205,172.])+(bruit(4)*4+r*3+r2*4)[...,None]; sauver('facade',c,r*.35+r2*.12,np.full((N,N),.12),np.clip(1+r*.06,0,1),0,2000,1024)
c=np.array([158,104,68.])+(bruit(7)*7+bruit(60)*6+bruit(600)*9)[...,None]*np.array([1,.85,.7]); sauver('laterite',c,bruit(40)*2+bruit(400)*.8,np.full((N,N),.08),np.ones((N,N)),0,2000,1024)
