"""Textures du cordon croisé : palette du connecteur, gaine sans texte, relief des paires, grain. Tout est produit ici, aucune image extérieure."""
import numpy as np
from PIL import Image, ImageDraw, ImageFont
T='E:/IST_Network_Lab/Textures/02-Cordon-croise-StarTech-45CROSS3RD/'
# case : (couleur, métal, lissé). L'ordre est repris par export.py
PAL=[((224,28,24),0,.56),((226,34,28),0,.58),((232,190,105),1,.78),((240,236,230),0,.6),((232,120,30),0,.6),((40,140,70),0,.6),((30,90,190),0,.6),((120,70,40),0,.6),((196,204,212),0,.85)]
b=np.zeros((16,256,3),np.uint8); m=np.zeros((16,256,4),np.uint8)
for i,(c,me,li) in enumerate(PAL): b[:,i*16:i*16+16]=c; m[:,i*16:i*16+16]=(me*255,255,255,round(li*255))
Image.fromarray(b).save(T+'connecteur_couleur.png'); Image.fromarray(m,'RGBA').save(T+'connecteur_masque.png')
# gaine : 250 mm x 17,28 mm, sans marquage (aucun visible sur les photos)
W,H=1024,128; rng=np.random.default_rng(45033); bruit=rng.normal(0,1.2,(H,W,1)); Image.fromarray(np.clip(np.array([226,34,28])+bruit,0,255).astype(np.uint8)).save(T+'gaine_couleur.png')
q=np.zeros((H,W,4),np.uint8); q[...,1]=q[...,2]=255; q[...,3]=round(.54*255); Image.fromarray(q,'RGBA').save(T+'gaine_masque.png')
# relief des paires sous la gaine, mêmes bosses que le modèle Blender (mm), répétable tous les 250 mm
u=(np.arange(W)+.5)/W; w=1-(np.arange(H)[::-1]+.5)[:,None]/H; f=lambda u,w: .07*np.cos(2*np.pi*(2*w+7*u))+.05*np.cos(2*np.pi*(3*w-5*u)); e=1e-4
du=(f(u+e,w)-f(u-e,w))/(2*e*250); dv=-(f(u,w+e)-f(u,w-e))/(2*e*17.28); n=np.dstack([-du,-dv,np.ones_like(du)]); n/=np.linalg.norm(n,axis=2,keepdims=True); Image.fromarray(np.clip(128+127*n,0,255).astype(np.uint8)).save(T+'gaine_normale.png')
# grain répétable, format « detail map » HDRP : R albédo, G normale Y, B lissé, A normale X
N=512; fx=np.fft.fftfreq(N)[:,None]; fy=np.fft.fftfreq(N)[None]; r=np.hypot(fx,fy); flt=np.exp(-((r-.05)/.035)**2)
z=np.real(np.fft.ifft2(np.fft.fft2(rng.standard_normal((N,N)))*flt)); z/=z.std(); gx=(np.roll(z,-1,1)-np.roll(z,1,1))/2; gy=(np.roll(z,-1,0)-np.roll(z,1,0))/2
c=lambda v:np.clip(128+v*127,0,255).astype(np.uint8); Image.fromarray(np.dstack([c(z*.03),c(-gy*.9),c(z*.10),c(gx*.9)]),'RGBA').save(T+'grain_detail.png')
