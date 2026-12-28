"""Caractères des étiquettes (fiche 23) : grille de 12 x 5 cases, noir sur blanc ; la première case, vide, sert de fond."""
from PIL import Image, ImageDraw, ImageFont
S=" ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789-/.:·_+()>#&"; W,H=80,112; im=Image.new('RGB',(12*W,5*H),(243,243,240)); d=ImageDraw.Draw(im); f=ImageFont.truetype('C:/Windows/Fonts/arialbd.ttf',88)
for i,c in enumerate(S): x,y=(i%12)*W,(i//12)*H; d.text((x+W/2,y+88),c,font=f,fill=(16,16,17),anchor='ms')
im.save('E:/IST_Network_Lab/Textures/17-Etiquettes/etiquette_caracteres.png'); print(len(S),im.size,[c for c in S if d.textlength(c,font=f)>W-4])
