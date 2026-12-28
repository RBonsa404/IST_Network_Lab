"""Textures de la baie APC AR3100 : palette, tôle perforée à 69 % (manuel 990-2183F), numéros d'U, plaque de marque."""
import numpy as np, math, os, shutil
from PIL import Image, ImageDraw, ImageFont
R='E:/IST_Network_Lab/Textures/'; T=R+'26-Baie-APC-AR3100/'; F='C:/Windows/Fonts/'
PAL=[((26,26,28),.0,.38),((20,20,22),0,.30),((178,182,186),1,.62),((12,12,13),0,.12),((34,34,37),0,.55),((60,62,65),.0,.45)]
b=np.zeros((16,256,3),np.uint8); m=np.zeros((16,256,4),np.uint8)
for i,(c,me,li) in enumerate(PAL): b[:,i*16:i*16+16]=c; m[:,i*16:i*16+16]=(me*255,255,255,round(li*255))
Image.fromarray(b).save(T+'baie_couleur.png'); Image.fromarray(m,'RGBA').save(T+'baie_masque.png'); shutil.copy(R+'02-Cordon-croise-StarTech-45CROSS3RD/grain_detail.png',T)
# trous ronds en quinconce : diamètre 5 mm (hypothèse), pas = d·racine(0,9069/0,69) ; un carreau = 8 pas x 4 rangs doubles
d=5; p=d*math.sqrt(.9069/.69); W,H=8*p,4*p*math.sqrt(3); N=1024; y,x=np.mgrid[0:N,0:N]; x=(x+.5)/N*W; y=(y+.5)/N*H; q=np.full((N,N),1e9)
for dx,dy in ((0,0),(p/2,p*math.sqrt(3)/2)):
    u=(x-dx+p/2)%p-p/2; v=(y-dy+p*math.sqrt(3)/2)%(p*math.sqrt(3))-p*math.sqrt(3)/2; q=np.minimum(q,np.hypot(u,v))
a=np.clip((q-d/2)*N/W+.5,0,1); im=np.zeros((N,N,4),np.uint8); im[...,:3]=26; im[...,3]=np.round(a*255); Image.fromarray(im,'RGBA').save(T+'perforation.png'); print('OUVERTURE %.3f'%(1-a.mean()),'carreau',W,H)
im=Image.new('RGBA',(1024,1024),(235,235,235,0)); g=ImageDraw.Draw(im); f=ImageFont.truetype(F+'arialbd.ttf',100)                      # grille 7 x 6, U1 en haut à gauche
for i in range(42): g.text(((i%7+.5)*1024/7,(i//7+.5)*1024/6),str(i+1),font=f,fill=(235,235,235,255),anchor='mm')
im.save(T+'numeros.png')
im=Image.new('RGBA',(512,352),(0,0,0,0)); g=ImageDraw.Draw(im); g.ellipse((4,4,508,348),fill=(196,199,203,255)); g.ellipse((20,20,492,332),fill=(24,24,26,255)); g.text((256,170),'APC',font=ImageFont.truetype(F+'ariblk.ttf',150),fill=(232,234,236,255),anchor='mm'); im.save(T+'plaque.png')
