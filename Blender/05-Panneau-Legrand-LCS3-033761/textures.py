"""Textures du panneau : palette, grain, bandes d'étiquettes des quatre cassettes (ports 1 à 24). Tout est dessiné ici."""
import numpy as np, os, shutil
from PIL import Image, ImageDraw, ImageFont
R='E:/IST_Network_Lab/Textures/'; T=R+'05-Panneau-Legrand-LCS3-033761/'; os.makedirs(T, exist_ok=True); F='C:/Windows/Fonts/'
PAL=[((30,30,31),0,.55),((186,189,191),1,.58),((222,32,24),0,.6),((172,174,175),0,.5),((20,98,160),0,.58),((204,199,188),1,.78),((232,190,105),1,.78),((240,240,238),0,.4),((246,252,250),0,.9),((118,112,100),1,.6)]
b=np.zeros((16,256,3),np.uint8); m=np.zeros((16,256,4),np.uint8)
for i,(c,me,li) in enumerate(PAL): b[:,i*16:i*16+16]=c; m[:,i*16:i*16+16]=(me*255,255,255,round(li*255))
Image.fromarray(b).save(T+'panneau_couleur.png'); Image.fromarray(m,'RGBA').save(T+'panneau_masque.png'); shutil.copy(R+'02-Cordon-croise-StarTech-45CROSS3RD/grain_detail.png', T)
E=19; W,H=round(106.5*E),round(21.1*E); p=Image.new('RGB',(W,H*4),(240,240,237)); d=ImageDraw.Draw(p); lg=ImageFont.truetype(F+('GOTHICB.TTF' if os.path.exists(F+'GOTHICB.TTF') else 'arialbd.ttf'),58); nu=ImageFont.truetype(F+'arialbd.ttf',150)
for k in range(4):
    t=Image.new('L',(300,80),0); ImageDraw.Draw(t).text((0,0),'legrand',font=lg,fill=255); t=t.rotate(90,expand=True); p.paste((120,121,124),(round(2.2*E),k*H+90),t)
    for i in range(6):
        x=(53.25+(i-2.5)*18.09)*E; d.text((x+(26 if i==0 else 0),k*H+H*.46),str(k*6+i+1),font=nu,fill=(30,30,34),anchor='mm')
        if i: X=(53.25+(i-3)*18.09)*E; d.rectangle((X-3,k*H+H*.42,X+3,k*H+H*.98),fill=(40,40,42))
p.resize((2048,1624),Image.LANCZOS).save(T+'etiquettes_couleur.png')
