"""Textures de la prise : palette, grain et étiquettes P01 à P32 (planche 4 x 8). Tout est produit ici."""
import numpy as np, shutil, os
from PIL import Image, ImageDraw, ImageFont
R='E:/IST_Network_Lab/Textures/'; T=R+'03-Prise-Legrand-Mosaic-076546/'; os.makedirs(T, exist_ok=True)
PAL=[((236,236,231),0,.68),((24,24,26),0,.5),((232,190,105),1,.78),((0,104,178),0,.58),((222,224,224),0,.6),((232,120,30),0,.5),((40,140,70),0,.5),((120,70,40),0,.5),((246,252,250),0,.9)]
b=np.zeros((16,256,3),np.uint8); m=np.zeros((16,256,4),np.uint8)
for i,(c,me,li) in enumerate(PAL): b[:,i*16:i*16+16]=c; m[:,i*16:i*16+16]=(me*255,255,255,round(li*255))
Image.fromarray(b).save(T+'prise_couleur.png'); Image.fromarray(m,'RGBA').save(T+'prise_masque.png'); shutil.copy(R+'02-Cordon-croise-StarTech-45CROSS3RD/grain_detail.png', T)
W,H=512,415; p=Image.new('RGB',(W*4,H*8),(245,246,250)); d=ImageDraw.Draw(p); f=ImageFont.truetype('C:/Windows/Fonts/arialbd.ttf',190)
for k in range(32): d.text((W*(k%4)+W/2,H*(k//4)+H/2),f'P{k+1:02d}',font=f,fill=(28,28,32),anchor='mm')
p.resize((2048,2048),Image.LANCZOS).save(T+'etiquettes_couleur.png')
