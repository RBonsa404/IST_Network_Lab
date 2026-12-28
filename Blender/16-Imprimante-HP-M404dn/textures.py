"""Textures de l'imprimante : façade, pupitre, écran, arrière. Redessinées d'après la photo HP et le guide (fiche 22)."""
import math, numpy as np
from PIL import Image, ImageDraw, ImageFont
T='E:/IST_Network_Lab/Textures/16-Imprimante-HP-M404dn/'; F='C:/Windows/Fonts/'; f=lambda n,s: ImageFont.truetype(F+n,round(s))
s=open('E:/IST_Network_Lab/Blender/11-Poste-HP/textures.py',encoding='utf8').read(); exec(s[s.index('def hp('):s.index('# façade')])
# façade : x -170..175, z 75..175
k=8; im=Image.new('RGBA',(345*k,100*k),(225,226,228,0)); d=ImageDraw.Draw(im); X=lambda x:(x+170)*k; Z=lambda z:(175-z)*k
im.alpha_composite(hp(29*k,(176,177,180),(128,129,132)),(round(X(-14.5)),round(Z(138.5)))); G=(205,206,208,255)
d.rounded_rectangle((X(-163),Z(91),X(-85),Z(78.6)),1.5*k,outline=(222,223,225,255),width=3); d.text((X(-147.5),Z(84.8)),'LaserJet Pro M404dn',font=f('segoeui.ttf',5.4*k),fill=(52,53,56,255),anchor='lm')
d.text((X(151),Z(85)),'1',font=f('segoeuil.ttf',13*k),fill=G,anchor='mm'); W=(150,152,156,255); x,z=163.2,164.7
d.arc((X(x-2.4),Z(z+2.4),X(x+2.4),Z(z-2.4)),-55,235,fill=W,width=5); d.line((X(x),Z(z+3),X(x),Z(z+.2)),fill=W,width=5); im.save(T+'deco_face.png')
# pupitre : 72 x 46 mm, pente vers le haut
k=16; im=Image.new('RGBA',(72*k,46*k),(90,92,96,0)); d=ImageDraw.Draw(im); X=lambda x:x*k; Z=lambda z:(46-z)*k; C=(120,122,127,255)
d.rounded_rectangle((X(10.6),Z(40.4),X(59),Z(24)),k,outline=(46,47,50,255),width=5)
def b(x0,x1,z0,z1): d.rounded_rectangle((X(x0),Z(z1),X(x1),Z(z0)),1.6*k,outline=C,width=4)
b(24,33,11.5,18.5); b(34.5,46.5,11.5,18.5); b(48,57,11.5,18.5); b(24,33,2,8.6); b(48,57,2,8.6); g=lambda s_: f('segoeuib.ttf',s_*k)
for x,t in ((28.5,-1),(52.5,1)): d.polygon([(X(x+t*1.6),Z(15)),(X(x-t*1.1),Z(16.7)),(X(x-t*1.1),Z(13.3))],fill=C)
d.text((X(40.5),Z(15)),'OK',font=g(4),fill=C,anchor='mm'); d.arc((X(26.6),Z(7),X(30.4),Z(3.6)),-90,90,fill=C,width=5); d.polygon([(X(27),Z(7)),(X(29),Z(8)),(X(29),Z(6))],fill=C); [d.line((X(51),Z(5.3+a*1.5),X(54),Z(5.3-a*1.5)),fill=C,width=6) for a in (-1,1)]
d.ellipse((X(11),Z(16),X(12.4),Z(14.6)),fill=(70,170,80,255)); d.ellipse((X(11),Z(6),X(12.4),Z(4.6)),fill=(95,70,40,255)); im.save(T+'deco_panneau.png')
# écran : deux lignes, 45,5 x 13,5 mm
im=Image.new('RGB',(1092,324),(188,206,246)); d=ImageDraw.Draw(im); E_=(36,40,112); d.text((44,92),'Prêt',font=f('consolab.ttf',112),fill=E_,anchor='lm'); im.save(T+'ecran_lcd.png')
# arrière : x 90..-175 (la gauche de l'image est le côté +X), z 10..165
k=8; im=Image.new('RGBA',(265*k,155*k),(150,151,153,0)); d=ImageDraw.Draw(im); X=lambda x:(90-x)*k; Z=lambda z:(165-z)*k; N=(70,71,74,255)
d.rectangle((X(82),Z(150),X(32),Z(132)),fill=(214,215,217,255),outline=(170,171,173,255),width=3); d.rectangle((X(82),Z(112),X(32),Z(92)),fill=(248,248,248,255),outline=(120,121,123,255),width=3)
d.text((X(80),Z(108.5)),'HP LaserJet Pro M404dn',font=f('segoeuib.ttf',2.6*k),fill=N,anchor='lm'); d.text((X(80),Z(104.5)),'W1A53A   220-240 V~ 50/60 Hz',font=f('segoeui.ttf',2.2*k),fill=N,anchor='lm')
rn=np.random.default_rng(4); x=80
while x>38: w=rn.choice([.25,.5,.75]); d.rectangle((X(x),Z(101),X(x-w),Z(94.5)),fill=(20,20,20,255)); x-=w+rn.choice([.25,.5])
u=(-129.5,125); d.line((X(u[0]+3),Z(u[1]),X(u[0]-3),Z(u[1])),fill=N,width=5); d.ellipse((X(u[0]+4),Z(u[1]+1),X(u[0]+2),Z(u[1]-1)),fill=N); d.polygon([(X(u[0]-4.4),Z(u[1])),(X(u[0]-2.8),Z(u[1]+.9)),(X(u[0]-2.8),Z(u[1]-.9))],fill=N); d.line((X(u[0]+1.6),Z(u[1]),X(u[0]+.2),Z(u[1]+1.7),X(u[0]-1.4),Z(u[1]+1.7)),fill=N,width=4); d.line((X(u[0]+.6),Z(u[1]),X(u[0]-.8),Z(u[1]-1.7),X(u[0]-1.8),Z(u[1]-1.7)),fill=N,width=4)
v=(-129.5,104)
for a,c in ((0,2),(-2.4,-1.8),(2.4,-1.8)): d.rectangle((X(v[0]-a+1.5),Z(v[1]+c+1.1),X(v[0]-a-1.5),Z(v[1]+c-1.1)),outline=N,width=4)
d.line((X(v[0]+4),Z(v[1]),X(v[0]-4),Z(v[1])),fill=N,width=4); d.line((X(v[0]),Z(v[1]+.9),X(v[0]),Z(v[1])),fill=N,width=4); [d.line((X(v[0]-a),Z(v[1]),X(v[0]-a),Z(v[1]-.8)),fill=N,width=4) for a in (-2.4,2.4)]
im.save(T+'deco_arriere.png'); print('TEXTURES OK')
