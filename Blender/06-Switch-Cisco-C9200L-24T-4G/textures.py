"""Textures du switch : palette, grain, façade, capot, arrière. Tout est dessiné ici ; numéro de série et adresse MAC fictifs."""
import numpy as np, os, shutil, math, random
from PIL import Image, ImageDraw, ImageFont
R='E:/IST_Network_Lab/Textures/'; T=R+'06-Switch-Cisco-C9200L-24T-4G/'; os.makedirs(T, exist_ok=True); F='C:/Windows/Fonts/'
PAL=[((163,172,180),0,.45),((184,194,202),.35,.5),((18,18,20),0,.45),((200,196,188),1,.74),((232,190,105),1,.78),((36,38,41),0,.25),((190,193,196),1,.62),((120,130,135),0,.55)]
b=np.zeros((16,256,3),np.uint8); m=np.zeros((16,256,4),np.uint8)
for i,(c,me,li) in enumerate(PAL): b[:,i*16:i*16+16]=c; m[:,i*16:i*16+16]=(me*255,255,255,round(li*255))
Image.fromarray(b).save(T+'switch_couleur.png'); Image.fromarray(m,'RGBA').save(T+'switch_masque.png'); shutil.copy(R+'02-Cordon-croise-StarTech-45CROSS3RD/grain_detail.png', T)
f=lambda n,s: ImageFont.truetype(F+n,round(s))
BARRES=[.35,.6,1,.6,.35,.6,1,.6,.35]
def cisco(d,cx,y0,w,c,trait=None):                                                         # logo : neuf barres et le mot
    h=w*.24; e=w*.042
    for i,k in enumerate(BARRES):
        x=cx+(i-4)*w*.112; ym=y0+h*(.5 if k==1 else .62); hh=h*k/2; q=(x-e/2*1.15,ym-hh,x+e/2*1.15,ym+hh)
        d.rounded_rectangle(q,e/2,fill=None if trait else c,outline=c if trait else None,width=trait or 1)
    fo=f('ariblk.ttf',w*.28)
    if trait:
        im_=d._image; g_=Image.new('L',im_.size,0); q=ImageDraw.Draw(g_); q.text((cx,y0+h*1.18),'CISCO',font=fo,fill=255,stroke_width=trait,anchor='mt'); q.text((cx,y0+h*1.18),'CISCO',font=fo,fill=0,anchor='mt'); im_.paste(c,(0,0),g_)
    else: d.text((cx,y0+h*1.18),'CISCO',font=fo,fill=c,anchor='mt')
# façade : 445 x 44 mm
E=9.2; S=2; W,H=round(445*E*S),round(44*E*S); k=E*S; im=Image.new('RGBA',(W,H),(110,118,124,0)); d=ImageDraw.Draw(im); no=(52,56,60,255)
d.rounded_rectangle((.9*k,.9*k,108.8*k,8.8*k),1.6*k,fill=(203,212,219,255)); d.line((1*k,8.75*k,108.8*k,8.75*k),fill=(120,128,134,255),width=3); d.line((108.75*k,1*k,108.75*k,8.8*k),fill=(140,148,154,255),width=3)
for q in ((60,2.3,67.9,6),(73.6,2,86.5,7.5),(93.6,2,106.5,7.5),(4,1.5,8,5.5),(21.9,1.5,25.9,5.5)): d.rectangle([v*k for v in q],fill=(0,0,0,0))
cisco(d,14.6*k,2.2*k,8.4*k,no); g=f('arialbd.ttf',2.2*k); d.text((23.9*k,7.3*k),'>•<',font=g,fill=no,anchor='mm')
d.rounded_rectangle((50.3*k,5.5*k,69.3*k,8.4*k),1.2*k,outline=(120,128,134,255),width=4); d.rectangle((58*k,4.6*k,69.5*k,6.4*k),fill=(203,212,219,255)); d.rectangle((60*k,2.3*k,67.9*k,6*k),fill=(0,0,0,0))
for a in (71.6,91.6): d.line((a*k,2.6*k,a*k,7*k),fill=no,width=5); d.ellipse(((a-.45)*k,6.5*k,(a+.45)*k,7.4*k),fill=no); d.polygon([((a-.45)*k,3*k),((a+.45)*k,3*k),(a*k,2.2*k)],fill=no); d.line(((a-.9)*k,4.2*k,(a-.9)*k,5*k,a*k,5.8*k),fill=no,width=4); d.line(((a+.9)*k,3.8*k,(a+.9)*k,4.6*k,a*k,5.4*k),fill=no,width=4)
g=f('arialbd.ttf',2.3*k)
for a,t in ((187.6,'1X'),(271.6,'12X'),(278.6,'13X'),(362.6,'24X')): d.text((a*k,41.2*k),t,font=g,fill=no,anchor='mm')
for i in range(4): a=376.6+14.3*i+7.15; d.text(((a-3.4)*k,41.2*k),'G',font=f('arialbd.ttf',1.9*k),fill=no,anchor='mm'); d.text(((a+3.4)*k,41.2*k),str(i+1),font=g,fill=no,anchor='mm')
d.rounded_rectangle((328.6*k,2*k,361.8*k,7.6*k),1*k,fill=(196,205,212,255),outline=(70,76,80,255),width=6); d.text((345.2*k,4.8*k),'Catalyst 9200L 24 4x1G',font=f('arialbd.ttf',2.35*k),fill=no,anchor='mm')
im.resize((4096,406),Image.LANCZOS).save(T+'face.png')
# capot : 443 x 283 mm, haut de l'image vers l'arrière
k=4096/443; W,H=4096,round(283*k); im=Image.new('RGBA',(W,H),(150,160,168,0)); d=ImageDraw.Draw(im)
cisco(d,236*k,150*k,118*k,(140,151,160,255),7)
def etiq(x0,y0,x1,y1,c): d.rounded_rectangle((x0*k,y0*k,x1*k,y1*k),2*k,fill=c)
etiq(22,28,86,122,(243,245,246,255)); cisco(d,36*k,32*k,17*k,(30,34,38,255)); random.seed(4); p=f('arial.ttf',2.4*k); n=(40,44,48,255)
for i,t in enumerate(['Cisco Systems, Inc.','San Jose, CA, USA']): d.text((50*k,(33+3.6*i)*k),t,font=p,fill=n)
for i,t in enumerate(['PRODUCT NAME: Catalyst 9200L','MODEL NO.: C9200L-24T-4G','INPUT: 100-240 V~, 50-60 Hz','This device complies with part 15 of the','FCC Rules. Operation is subject to the','following two conditions: (1) this device','may not cause harmful interference, and','(2) this device must accept any','interference received.','','Exemplaire de formation - IST Network Lab']): d.text((25*k,(46+4.1*i)*k),t,font=p,fill=n)
d.text((25*k,98*k),'CE   UKCA   EAC',font=f('arialbd.ttf',4.2*k),fill=n); d.text((25*k,110*k),'Mfg. Date (Date de Fab.) : 05/2022',font=p,fill=n)
etiq(98,34,160,56,(243,245,246,255)); d.rectangle((98*k,55*k,160*k,118*k),fill=(238,196,28,255))
def barres(x0,y0,w,h):
    x=x0
    while x<x0+w: e=random.choice((.35,.7,1.05)); d.rectangle((x*k,y0*k,(x+e)*k,(y0+h)*k),fill=n); x+=e+random.choice((.35,.7))
for i,t in enumerate(['PID: C9200L-24T-4G-E','S/N: FORMATION001']): barres(101,36.5+9*i,34,3.6); d.text((101*k,(40.6+9*i)*k),t,font=p,fill=n)
d.rectangle((103*k,60*k,155*k,69*k),outline=n,width=6); d.text((129*k,64.5*k),'CLASS 1 LASER PRODUCT',font=f('arialbd.ttf',3*k),fill=n,anchor='mm')
for i,t in enumerate(['CAUTION: electrostatic sensitive devices.','ATTENTION : dispositifs sensibles aux','décharges électrostatiques.','','WARNING: this unit may have more than one','power supply connection. Disconnect all','power cords before servicing.','','AVERTISSEMENT : débrancher tous les','cordons avant toute intervention.']): d.text((101*k,(73+4.1*i)*k),t,font=p,fill=n)
im.save(T+'capot.png')
# arrière : 443 x 42 mm, vu de l'arrière
k=4096*2/443; W,H=8192,round(42*k); im=Image.new('RGBA',(W,H),(150,158,164,0)); d=ImageDraw.Draw(im); ox=1; so=(24,26,28,255)
def nid(a0,a1,t0,t1,r,fond):                                                               # grille en nid d'abeilles
    d.rectangle(((a0-ox)*k,(t0-1)*k,(a1-ox)*k,(t1-1)*k),fill=fond); px=r*2.25; py=px*.866; j=0; t=t0+r
    while t<t1-r*.6:
        a=a0+r+(px/2 if j%2 else 0)
        while a<a1-r*.6: d.polygon([((a-ox+r*math.sin(math.radians(60*q)))*k,(t-1+r*math.cos(math.radians(60*q)))*k) for q in range(6)],fill=so); a+=px
        t+=py; j+=1
nid(73.3,112.1,2.7,42.1,1.9,(176,184,190,255)); nid(142.5,182.1,2.7,42.1,1.9,(176,184,190,255)); nid(219.6,320,2.6,41.6,1.45,(186,190,193,255))
d.rectangle(((228.4-ox)*k,9.2*k,(259.6-ox)*k,31.8*k),fill=(0,0,0,0)); d.rectangle(((222-ox)*k,8*k,(226-ox)*k,34*k),fill=(186,190,193,255))
for a,t in ((271,'AC OK'),(294,'PS OK')): d.ellipse(((a-2.6-ox)*k,6.2*k,(a+2.6-ox)*k,11.4*k),fill=(186,190,193,255)); d.rectangle(((a+3-ox)*k,7*k,(a+13-ox)*k,10.6*k),fill=(186,190,193,255)); d.text(((a+8-ox)*k,8.8*k),t,font=f('arialbd.ttf',2.4*k),fill=n,anchor='mm')
for a in (57.5,127): cisco(d,(a-ox)*k,4.6*k,15*k,(60,66,71,255))
d.rounded_rectangle(((188-ox)*k,6.6*k,(214-ox)*k,13*k),k,fill=(240,242,243,255),outline=(120,126,130,255),width=4); d.text(((201-ox)*k,9.8*k),'C9200L-24T-4G',font=f('arialbd.ttf',2.7*k),fill=n,anchor='mm')
g=f('arialbd.ttf',2.3*k); d.text(((18.6-ox)*k,16*k),'CONSOLE',font=f('arialbd.ttf',1.9*k),fill=n,anchor='rm'); d.text(((18.6-ox)*k,30*k),'MGMT',font=g,fill=n,anchor='rm')
im.resize((4096,H//2),Image.LANCZOS).save(T+'arriere.png'); print('textures ok')
