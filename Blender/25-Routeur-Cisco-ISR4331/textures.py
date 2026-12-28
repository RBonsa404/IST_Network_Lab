"""Textures du routeur ISR 4331 : palette et marquages, d'après les figures 1-20 et 1-21. Numéro de série fictif."""
import numpy as np, os, shutil, math
from PIL import Image, ImageDraw, ImageFont
R='E:/IST_Network_Lab/Textures/'; T=R+'25-Routeur-Cisco-ISR4331/'; os.makedirs(T, exist_ok=True); F='C:/Windows/Fonts/'
PAL=[((62,63,65),.1,.42),((44,45,47),0,.42),((176,180,184),.4,.55),((18,18,20),0,.45),((200,196,188),1,.74),((232,190,105),1,.78),((36,38,41),0,.2),((190,193,196),1,.62)]
b=np.zeros((16,256,3),np.uint8); m=np.zeros((16,256,4),np.uint8)
for i,(c,me,li) in enumerate(PAL): b[:,i*16:i*16+16]=c; m[:,i*16:i*16+16]=(me*255,255,255,round(li*255))
Image.fromarray(b).save(T+'routeur_couleur.png'); Image.fromarray(m,'RGBA').save(T+'routeur_masque.png'); shutil.copy(R+'02-Cordon-croise-StarTech-45CROSS3RD/grain_detail.png', T)
f=lambda n,s: ImageFont.truetype(F+n,round(s)); L,H=438.15,44.45; JA=(255,232,20,255); NO=(20,20,22,255); BL=(225,226,228,255)
def bandeau(d,k,x0,y0,x1,y1,t,g,haut):
    r=1.1*k; d.rounded_rectangle((x0*k,y0*k,x1*k,y1*k),r,fill=JA); d.rectangle((x0*k,(y0+1.2)*k if haut else y0*k,x1*k,y1*k if haut else (y1-1.2)*k),fill=JA); d.text(((x0+x1)/2*k,(y0+y1)/2*k),t,font=f('arialbd.ttf',g*k),fill=NO,anchor='mm')
# plaque des ports GE : 45,4 x 44,45 mm
k=2048/45.4; im=Image.new('RGBA',(2048,round(H*k)),(170,174,178,0)); d=ImageDraw.Draw(im); q=lambda x,y:((x-73)/9.583,(y-27)/9.583)
for x0,y0,x1,y1,t,h in ((130,79,476,104,'GE 0/0/0',1),(130,372,301,398,'GE 0/0/1',0),(329,372,477,398,'GE 0/0/2',0)): bandeau(d,k,*q(x0,y0),*q(x1,y1),t,2.1,h)
for x,y,t in ((119,127,'S'),(311,127,'L'),(119,354,'S'),(311,354,'L'),(317,239,'S'),(486,229,'E'),(486,249,'N')): a,b_=q(x,y); d.text((a*k,b_*k),t,font=f('arialbd.ttf',1.9*k),fill=NO,anchor='mm')
im.save(T+'avant.png')
# caches des emplacements : 384,2 x 33,9 mm
k=4096/384.2; im=Image.new('RGBA',(4096,round(33.9*k)),(170,174,178,0)); d=ImageDraw.Draw(im); g=(60,64,68,255)
for a0,a1,t in ((45.6,134,'NIM 1'),(134.6,223,'NIM 2'),(223.8,429.8,'SM 1')):
    c=(a0+a1)/2-45.6; y=22.5; d.polygon([((c-24)*k,(y+1.4)*k),((c-20.8)*k,(y+1.4)*k),((c-22.4)*k,(y-1.4)*k)],outline=g,width=4); d.text(((c-22.4)*k,(y+.4)*k),'!',font=f('arialbd.ttf',2*k),fill=g,anchor='mm'); d.text(((c-18.8)*k,y*k),'SEE MANUAL BEFORE REMOVING',font=f('arialbd.ttf',2.1*k),fill=g,anchor='lm'); d.text((c*k,30*k),t,font=f('arialbd.ttf',2.2*k),fill=g,anchor='mm')
im.save(T+'caches.png')
# face ventilation : 438,15 x 44,45 mm
k=8192/L; im=Image.new('RGBA',(8192,round(H*k)),(44,45,47,0)); d=ImageDraw.Draw(im); q=lambda x,y:((x-37)/5.68*k,(y-54)/5.68*k); g=f('arial.ttf',1.9*k)
for x,t in ((1406,'POE0'),(1449,'FLASH'),(1492,'TEMP'),(1536,'PWR')): d.text(q(x,89),t,font=g,fill=BL,anchor='mm')
for x,t in ((1406,'SSD'),(1449,'ISC'),(1492,'FAN'),(1536,'STAT')): d.text(q(x,174),t,font=g,fill=BL,anchor='mm')
for x in (1363,1406,1449,1492,1536):
    for y in (110,152): c=q(x,y); r=1.75*k; d.ellipse((c[0]-r,c[1]-r,c[0]+r,c[1]+r),fill=(150,154,158,255))
for x,y,t in ((353,95,'S'),(384,95,'GE 0'),(418,95,'L'),(187,208,'EN'),(298,245,'EN')): d.text(q(x,y),t,font=g,fill=BL,anchor='mm')
v=Image.new('RGBA',(round(8*k),round(3*k)),(0,0,0,0)); ImageDraw.Draw(v).text((4*k,1.5*k),'AUX',font=f('arial.ttf',2*k),fill=BL,anchor='mm'); v=v.rotate(90,expand=True); c=q(205,119); im.paste(v,(round(c[0]-v.width/2),round(c[1]-v.height/2)),v)
d.rounded_rectangle((*q(441,107),*q(458,175)),.8*k,fill=JA)
for i,t in enumerate('MGMT'): d.text(q(449.5,122+13*i),t,font=f('arialbd.ttf',1.9*k),fill=NO,anchor='mm')
d.rounded_rectangle((*q(120,237),*q(250,251)),.5*k,fill=(120,205,240,255)); d.text(q(184,244),'CONSOLE',font=f('arialbd.ttf',1.8*k),fill=NO,anchor='mm')
def symb(x,y):
    c=q(x,y); s=k; d.line((c[0]-2*s,c[1],c[0]+1.6*s,c[1]),fill=BL,width=5); d.polygon([(c[0]-2.3*s,c[1]),(c[0]-1.5*s,c[1]-.45*s),(c[0]-1.5*s,c[1]+.45*s)],fill=BL); d.ellipse((c[0]+1.3*s,c[1]-.45*s,c[0]+2.2*s,c[1]+.45*s),fill=BL); d.line((c[0]-.9*s,c[1],c[0]-.2*s,c[1]-.9*s,c[0]+.6*s,c[1]-.9*s),fill=BL,width=5); d.line((c[0]-.3*s,c[1],c[0]+.3*s,c[1]+.9*s,c[0]+.9*s,c[1]+.9*s),fill=BL,width=5)
symb(139,189); symb(384,245)
im.resize((4096,im.height//2),Image.LANCZOS).save(T+'arriere.png')
# capot : 438,15 x 434,15 mm ; logo embouti, haut de l'image vers la ventilation ; il se lit depuis les ports
k=4096/L; im=Image.new('RGBA',(4096,round(434.15*k)),(62,63,65,0)); w=96; cx,y0=215,190; cache=Image.new('L',im.size,0); d=ImageDraw.Draw(cache); B=[.35,.6,1,.6,.35,.6,1,.6,.35]; h=w*.24; e=w*.042
for i,q_ in enumerate(B): x=cx+(i-4)*w*.112; ym=y0+h*(.5 if q_==1 else .62); hh=h*q_/2; d.rounded_rectangle([v*k for v in (x-e/2,ym-hh,x+e/2,ym+hh)],e/2*k,fill=255)
d.text((cx*k,(y0+h*1.18)*k),'CISCO',font=f('ariblk.ttf',w*.28*k),fill=255,anchor='mt')
from PIL import ImageFilter,ImageChops
a=cache.filter(ImageFilter.GaussianBlur(2)); o=9; cl=ImageChops.subtract(a,ImageChops.offset(a,o,o)); so=ImageChops.subtract(a,ImageChops.offset(a,-o,-o))
im.paste((108,110,113,255),(0,0),cl.point(lambda v:v*.8)); im.paste((34,35,37,255),(0,0),so.point(lambda v:v*.8)); d=ImageDraw.Draw(im); im.save(T+'capot.png'); print('textures ok')
