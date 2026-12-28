"""Palette de 16 couleurs (RVB, métal, lissé) lue dans reglages.json ; argument : dossier de l'objet."""
import json,sys,shutil,os,numpy as np
from PIL import Image
D=sys.argv[1]; R='E:/IST_Network_Lab/Textures/'; T=R+D+'/'; os.makedirs(T,exist_ok=True); g=json.load(open('E:/IST_Network_Lab/Blender/'+D+'/reglages.json',encoding='utf8'))
b=np.zeros((16,256,3),np.uint8); m=np.zeros((16,256,4),np.uint8)
for i,(n,c,me,li) in enumerate(g['palette']): b[:,i*16:i*16+16]=c; m[:,i*16:i*16+16]=(round(me*255),255,255,round(li*255))
Image.fromarray(b).save(T+g['prefixe']+'_couleur.png'); Image.fromarray(m,'RGBA').save(T+g['prefixe']+'_masque.png'); shutil.copy(R+'02-Cordon-croise-StarTech-45CROSS3RD/grain_detail.png',T); print('PALETTE',D)
