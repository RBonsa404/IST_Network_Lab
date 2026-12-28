"""Palette et grain du bandeau 6 468 22. Tout est dessiné ici."""
import numpy as np, os, shutil
from PIL import Image
R='E:/IST_Network_Lab/Textures/'; T=R+'07-Bandeau-Legrand-LCS3-646822/'; os.makedirs(T, exist_ok=True)
PAL=[((21,21,22),0,.55),((12,12,13),0,.4),((150,150,148),.9,.58),((206,198,180),1,.78),((190,196,196),1,.66),((8,8,9),0,.2),((33,33,35),0,.6),((238,240,242),0,.7)]
b=np.zeros((16,256,3),np.uint8); m=np.zeros((16,256,4),np.uint8)
for i,(c,me,li) in enumerate(PAL): b[:,i*16:i*16+16]=c; m[:,i*16:i*16+16]=(me*255,255,255,round(li*255))
Image.fromarray(b).save(T+'bandeau_couleur.png'); Image.fromarray(m,'RGBA').save(T+'bandeau_masque.png'); shutil.copy(R+'02-Cordon-croise-StarTech-45CROSS3RD/grain_detail.png', T); print('textures ok')
