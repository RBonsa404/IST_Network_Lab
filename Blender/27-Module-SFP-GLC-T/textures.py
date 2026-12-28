"""Étiquette du module : 28 × 11 mm. Numéro de série fictif."""
from PIL import Image, ImageDraw, ImageFont
F='C:/Windows/Fonts/'; k=1024/28; im=Image.new('RGBA',(1024,round(11*k)),(238,239,240,255)); d=ImageDraw.Draw(im); f=lambda n,s: ImageFont.truetype(F+n,round(s*k)); g=(28,30,34,255)
d.text((1*k,1.0*k),'Cisco Systems',font=f('arialbd.ttf',1.7),fill=g); d.text((1*k,3.2*k),'1000BASE-T SFP',font=f('arial.ttf',1.6),fill=g); d.text((1*k,5.4*k),'GLC-T',font=f('arial.ttf',1.4),fill=g); d.text((1*k,9.0*k),'S/N : FICTIF00001',font=f('arial.ttf',1.2),fill=g)
import random; random.seed(4); x=15.5
while x<26.6: w=random.choice((.15,.15,.3,.45)); d.rectangle((x*k,5.6*k,(x+w)*k,9.8*k),fill=g); x+=w+random.choice((.15,.3))
im.save('E:/IST_Network_Lab/Textures/27-Module-SFP-GLC-T/etiquette_sfp.png'); print('ETIQUETTE')
