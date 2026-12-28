"""Textures du cordon : palette du connecteur, gaine imprimée, grain. Tout est produit ici, aucune image extérieure."""
import numpy as np
from PIL import Image, ImageDraw, ImageFont
T='E:/IST_Network_Lab/Textures/01-Cordon-Legrand-051762/'
# case : (couleur, métal, lissé). L'ordre est repris par export.py
PAL=[((10,112,178),0,.58),((178,178,182),1,.62),((232,190,105),1,.78),((240,236,230),0,.6),((232,120,30),0,.6),((40,140,70),0,.6),((30,90,190),0,.6),((120,70,40),0,.6),((196,204,212),0,.85)]
b=np.zeros((16,256,3),np.uint8); m=np.zeros((16,256,4),np.uint8)
for i,(c,me,li) in enumerate(PAL): b[:,i*16:i*16+16]=c; m[:,i*16:i*16+16]=(me*255,255,255,round(li*255))
Image.fromarray(b).save(T+'connecteur_couleur.png'); Image.fromarray(m,'RGBA').save(T+'connecteur_masque.png')
# gaine : 250 mm x 18,85 mm, texte blanc de 2 mm de haut
W,H=4096,256; K=W/250; g=Image.new('RGB',(W,H),(36,116,176)); a=Image.new('L',(W*2,H*2),0); d=ImageDraw.Draw(a)
txt='LEGRAND  0 517 62  F/UTP 4P AWG26  100 OHMS  CAT.6'; f=ImageFont.truetype('C:/Windows/Fonts/arial.ttf',10)
px=10
while True:
    f=ImageFont.truetype('C:/Windows/Fonts/arial.ttf',px); h=d.textbbox((0,0),'L',font=f); h=h[3]-h[1]
    if h/(2*H/18.85)>=2.0: break
    px+=1
bb=d.textbbox((0,0),txt,font=f); d.text((40*K*2,H-(bb[1]+bb[3])/2),txt,font=f,fill=235); a=a.resize((W,H),Image.LANCZOS)
rng=np.random.default_rng(51762); n=np.asarray(a).astype(float)*(1-.18*(rng.random((H,W))>.8)); a=Image.fromarray(n.astype(np.uint8)); g.paste((232,236,240),(0,0),a); g.save(T+'gaine_couleur.png')
print('texte',round((bb[2]-bb[0])/2/K),'mm de long sur 250')
q=np.zeros((H,W,4),np.uint8); q[...,1]=q[...,2]=255; q[...,3]=(0.52*255-np.asarray(a)*.08).astype(np.uint8); Image.fromarray(q,'RGBA').save(T+'gaine_masque.png')
# grain répétable, format « detail map » HDRP : R albédo, G normale Y, B lissé, A normale X
N=512; fx=np.fft.fftfreq(N)[:,None]; fy=np.fft.fftfreq(N)[None]; r=np.hypot(fx,fy); flt=np.exp(-((r-.05)/.035)**2)
z=np.real(np.fft.ifft2(np.fft.fft2(rng.standard_normal((N,N)))*flt)); z/=z.std(); gx=(np.roll(z,-1,1)-np.roll(z,1,1))/2; gy=(np.roll(z,-1,0)-np.roll(z,1,0))/2
c=lambda v:np.clip(128+v*127,0,255).astype(np.uint8); Image.fromarray(np.dstack([c(z*.03),c(-gy*.9),c(z*.10),c(gx*.9)]),'RGBA').save(T+'grain_detail.png')
