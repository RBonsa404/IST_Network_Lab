"""Textures de la chaîne de console : palette des connecteurs, gaine plate bleue imprimée, gaine tressée de l'adaptateur. Tout est dessiné ici."""
import numpy as np, os, shutil
from PIL import Image, ImageDraw, ImageFont
R='E:/IST_Network_Lab/Textures/'; T=R+'08-Console-serie/'; os.makedirs(T, exist_ok=True)
PAL=[((152,190,226),0,.58),((18,104,184),0,.55),((200,194,180),1,.74),((112,62,150),0,.6),((12,66,112),0,.8),((0,132,146),0,.8),((240,240,238),0,.5),((172,172,166),0,.5),((246,252,250),0,.9),((232,190,105),1,.78),((32,30,32),0,.6),((112,66,38),0,.6),((206,40,34),0,.6),((238,118,30),0,.6),((238,206,40),0,.6),((40,150,74),0,.6)]
b=np.zeros((16,256,3),np.uint8); m=np.zeros((16,256,4),np.uint8)
for i,(c,me,li) in enumerate(PAL): b[:,i*16:i*16+16]=c; m[:,i*16:i*16+16]=(me*255,255,255,round(li*255))
Image.fromarray(b).save(T+'connecteur_couleur.png'); Image.fromarray(m,'RGBA').save(T+'connecteur_masque.png'); shutil.copy(R+'02-Cordon-croise-StarTech-45CROSS3RD/grain_detail.png', T)
def masque(n,li,W,H,me=0): q=np.zeros((H,W,4),np.uint8); q[...,0]=me; q[...,1]=q[...,2]=255; q[...,3]=round(li*255); Image.fromarray(q,'RGBA').save(T+n)
# gaine plate : 250 mm de long, tour de 2 x 5,8 + pi x 2,4 = 19,14 mm ; le milieu de l'image est l'axe de la face du dessus
W,H=4096,314; im=Image.new('RGB',(W,H),(152,190,226)); d=ImageDraw.Draw(im); f=ImageFont.truetype('C:/Windows/Fonts/arial.ttf',37)
for x,t in ((200,'CSA'),(520,'AWM'),(850,'I/II A'),(1250,'60°C'),(1560,'150V'),(1860,'FT2'),(2300,'AWM  STYLE  20251'),(3350,'IST LAB')): d.text((x,H/2),t,font=f,fill=(66,84,112),anchor='lm')
im.save(T+'gaine_plate_couleur.png'); masque('gaine_plate_masque.png',.55,64,16)
# gaine transparente sur tresse étamée : 250 mm x 14,45 mm
W,H=4096,256; x,y=np.meshgrid(np.arange(W),np.arange(H)); u=x/W*56; v=y/H*4; a=(u+v)%1; c=(u-v)%1; dessus=(np.floor(u+v)+np.floor(u-v))%2
s=np.where(dessus>0,np.sin(np.pi*a),np.sin(np.pi*c)); fil=np.where(dessus>0,.5+.5*np.sin(2*np.pi*c*5),.5+.5*np.sin(2*np.pi*a*5)); g=118+88*s**.6*(.78+.22*fil); Image.fromarray(np.dstack([g,g,g*.985]).clip(0,255).astype(np.uint8)).save(T+'gaine_tresse_couleur.png'); masque('gaine_tresse_masque.png',.82,64,16,90); print('textures ok')
