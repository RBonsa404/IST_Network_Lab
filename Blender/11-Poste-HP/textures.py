"""Textures du poste HP : palette, façade, arrière, clavier AZERTY, logos, fond d'écran maison. Tout est redessiné d'après la fiche 13."""
import json, math, os, shutil, numpy as np
from PIL import Image, ImageDraw, ImageFont
R='E:/IST_Network_Lab/Textures/'; T=R+'11-Poste-HP/'; F='C:/Windows/Fonts/'; f=lambda n,s: ImageFont.truetype(F+n,round(s))
PAL=[((22,22,23),0,.5),((32,32,33),0,.5),((60,60,64),.2,.5),((8,8,8),0,.2),((186,188,190),1,.55),((205,206,210),1,.8),((24,24,26),0,.5),((232,190,105),1,.78),((27,27,28),0,.45),((200,196,188),1,.75),((16,16,17),0,.15),((60,120,70),0,.6),((190,120,50),0,.6)]
b=np.zeros((16,256,3),np.uint8); m=np.zeros((16,256,4),np.uint8)
for i,(c,me,li) in enumerate(PAL): b[:,i*16:i*16+16]=c; m[:,i*16:i*16+16]=(round(me*255),255,255,round(li*255))
Image.fromarray(b).save(T+'poste_couleur.png'); Image.fromarray(m,'RGBA').save(T+'poste_masque.png'); shutil.copy(R+'02-Cordon-croise-StarTech-45CROSS3RD/grain_detail.png',T)
def hp(n,haut,bas):                                                                       # disque aux lettres évidées, penchées
    q=n*4; a=Image.new('L',(q,q),0); d=ImageDraw.Draw(a); d.ellipse((2,2,q-3,q-3),fill=255); r=q/2; c=.36
    def p(u0,u1,y0,y1): d.polygon([(r+(u+c*y)*r,r-y*r) for u,y in ((u0,y0),(u1,y0),(u1,y1),(u0,y1))],fill=0)
    p(-.66,-.48,-.42,1.1); p(-.66,-.18,.26,.42); p(-.34,-.16,-.42,.38); p(.02,.20,-1.1,.42); p(.02,.50,.26,.42); p(.36,.54,-.38,.38); p(.02,.50,-.42,-.26)
    a=a.resize((n,n),Image.LANCZOS); g=np.linspace(0,1,n)[:,None,None]; co=np.where(g<.5,np.array(haut)*(1-.35*g),np.array(bas)*(1+.0*g)); im=Image.fromarray(np.broadcast_to(co,(n,n,3)).astype(np.uint8).copy()).convert('RGBA'); im.putalpha(a); return im
# façade : x -122..122, z 1,5..27
k=16; im=Image.new('RGBA',(244*k,round(25.5*k)),(40,40,42,0)); d=ImageDraw.Draw(im); X=lambda x:(x+122)*k; Z=lambda z:(27-z)*k; W=(8,8,9,255)
g=hp(round(19.2*k),(170,171,175),(20,20,21)); im.alpha_composite(g,(round(X(-99.8)),round(Z(23.1)))); x=X(-75.7)
for c in 'PRO DESK': d.text((x,Z(13.5)),c,font=f('segoeuil.ttf',3.9*k),fill=W,anchor='lm',stroke_width=1,stroke_fill=W); x+=d.textlength(c,font=f('segoeuil.ttf',3.9*k))+1.75*k
def ss(x,z):
    d.text((X(x-1.9),Z(z)),'SS',font=f('ariblk.ttf',1.5*k),fill=W,anchor='mm'); d.line((X(x-.7),Z(z),X(x+2),Z(z)),fill=W,width=4); d.polygon([(X(x+1.9),Z(z+.45)),(X(x+2.7),Z(z)),(X(x+1.9),Z(z-.45))],fill=W); d.line((X(x),Z(z),X(x+.6),Z(z+.75),X(x+1.2),Z(z+.75)),fill=W,width=3); d.line((X(x+.2),Z(z),X(x+.8),Z(z-.75),X(x+1.3),Z(z-.75)),fill=W,width=3)
for x,z in ((-34.8,13.5),(-13.6,13.5),(9.6,17.9),(9.6,9.4)): ss(x,z)
d.polygon([(X(a),Z(13.5+c)) for a,c in ((-30.3,1.1),(-31.2,-.2),(-30.6,-.2),(-31,-1.2),(-29.8,.3),(-30.4,.3))],fill=W)
d.arc((X(65.8),Z(15),X(68.4),Z(12.2)),180,360,fill=W,width=5); [d.rounded_rectangle((X(a),Z(13.7),X(a+.7),Z(12.3)),4,fill=W) for a in (65.6,67.9)]
d.arc((X(79.8),Z(14.6),X(82),Z(12.4)),-55,235,fill=W,width=5); d.line((X(80.9),Z(14.9),X(80.9),Z(13.5)),fill=W,width=5); im.save(T+'deco_face.png')
# arrière : coordonnées de la photo, 2 points par point
K=2; im=Image.new('RGBA',(1868*K,640*K),(120,122,124,0)); d=ImageDraw.Draw(im); q=lambda x,y:((x-63)*K,(y-171.6)*K); N=(9,9,10,255); G=(70,72,74,255)
def hexa(x,y,r): d.polygon([q(x+r*math.cos(math.pi*i/3),y+r*math.sin(math.pi*i/3)) for i in range(6)],fill=N)
def trou(x,y,r): d.ellipse((*q(x-r,y-r),*q(x+r,y+r)),fill=N)
for i in range(12):
    for j in range(9):
        x,y=505+36*i,344+41*j+(0 if i%2==0 else -20.5)
        if y>322 and y<630 and not(i<2 and y<360) and not(x>870 and y>500): hexa(x,y,18.5)
for j in range(12): [trou(x,321+26.6*j,8) for x in (445,472)]
for x,y in ((499,321),(526,321),(553,321),(499,348)): trou(x,y,8)
for i in range(17):
    for j in range(15):
        x,y=1560+18.7*i,434+21.6*j+(0 if i%2==0 else -10.8)
        if 428<y<742 and not((x<1600 or x>1830) and y>690): hexa(x,y,10)
for x,y,r in ((1053,431,12),(981,476,17),(103,637,12),(258,602,12),(396,619,12)): trou(x,y,r)
for x in (1220,1366,1512): d.rounded_rectangle((*q(x-6,292),*q(x+6,350)),8,fill=G)
for x in (1240,1346,1386,1492):
    for y in (370,465,557,650): d.rectangle((*q(x-5,y-12),*q(x+5,y+12)),fill=G)
E_=(30,31,33,255); d.text(q(475,688),'HDMI',font=f('arialbd.ttf',19*K),fill=E_,anchor='mm'); d.text(q(300,684),'DP',font=f('arialbd.ttf',21*K),fill=E_,anchor='mm'); d.text(q(1045,574),'LAN',font=f('arialbd.ttf',13*K),fill=E_,anchor='lm') if False else None
trou(152,652,4); [d.arc((*q(152-r,652-r),*q(152+r,652+r)),a,a+80,fill=E_,width=4) for r in (10,16) for a in (-40,140)]
for x,y in ((1042,566),(1042,586)): d.rectangle((*q(x-6,y-5),*q(x+6,y+5)),outline=E_,width=3); d.line((*q(x+9,y-7),*q(x+9,y+7)),fill=E_,width=3)
im.save(T+'deco_arriere.png')
# clavier : la texture couvre 436 x 138 mm
k=4096/436; im=Image.new('RGBA',(4096,round(138*k)),(120,120,122,0)); d=ImageDraw.Draw(im); W=(226,227,229,255); X=lambda x:(x+218)*k; Y=lambda y:(138-y)*k; TO=json.load(open('E:/IST_Network_Lab/Blender/11-Poste-HP/export/touches.json',encoding='utf8')); xp=max(t[0] for t in TO)-3*18-1
FL='←↑→↓↖'; lettre=lambda s: 'seguisym.ttf' if any(c in '⇧⟵↹↵'+FL for c in s) else 'segoeui.ttf'; PN={'7':'↖','8':'↑','9':'Pg préc','4':'←','6':'→','1':'Fin','2':'↓','3':'Pg suiv','0':'Inser','.':'Suppr'}; n=0
def t_(x,y,s,h,anc='lm'): d.text((X(x),Y(y)),s,font=f(lettre(s),h*k),fill=W,anchor=anc)
for x,y,w,h,t in TO:
    if t in ('','ENTREE_BAS'): continue
    n+=1; g=x+3.9; hh=y+h-4.6; bb=y+6.2
    if h<16: hh,bb=y+h-4.6,y+5.2
    if t=='WIN': [d.rectangle((X(x+w/2+a*1.9-.85),Y(y+9.3+c*1.9+.85),X(x+w/2+a*1.9+.85),Y(y+9.3+c*1.9-.85)),fill=W) for a in (-.5,.5) for c in (-.5,.5)]
    elif t=='MENU': d.rectangle((X(x+w/2-2),Y(y+11.3),X(x+w/2+2),Y(y+7.3)),outline=W,width=3); [d.line((X(x+w/2-1.2),Y(y+a),X(x+w/2+1.2),Y(y+a)),fill=W,width=3) for a in (10.2,9.3,8.4)]
    elif t=='VERROU': d.rectangle((X(x+w/2-1.4),Y(y+8.6),X(x+w/2+1.4),Y(y+6.4)),fill=W); d.arc((X(x+w/2-1),Y(y+10),X(x+w/2+1),Y(y+7.4)),180,360,fill=W,width=4)
    elif t=='ENTREE': t_(x+w-5,y+h-7,'↵',5,'mm')
    elif x>=xp and t in PN and h==18: t_(g,hh,t,4.1); t_(g,bb-.4,PN[t],2.2 if len(PN[t])>1 else 3)
    elif len(t)==1: t_(*((x+w/2,y+9.6,t,4.6,'mm') if t in FL else (g,hh,t,4.2)))
    elif '|' in t and not t.startswith('F'):
        p=(t.split('|')+['','',''])[:3]
        if t=='-|6||': p=['-','6','|']
        if p[0].isalpha() and p[0].isupper(): t_(g,hh,p[0],4.2)
        else: t_(g,hh,p[1],3.4); t_(g,bb,p[0],3.4)
        if p[2]: t_(x+w-4.2,bb,p[2],3.1,'rm')
    else: t_(g if h>15 else x+w/2, y+(9.4 if h>15 else 7.4), t, 2.5 if len(t)>4 else 2.8, 'lm' if h>15 else 'mm')
im.save(T+'deco_clavier.png'); print('légendes',n)
def carre(nom,h,b_,n=256): i=Image.new('RGBA',(n,n),(*b_,0)); i.alpha_composite(hp(n-8,h,b_),(4,4)); i.save(T+nom)
carre('deco_logo_clavier.png',(120,121,124),(70,70,72)); carre('deco_logo_ecran.png',(165,166,170),(96,97,100)); carre('deco_logo_souris.png',(78,78,80),(58,58,60))
# fond d'écran du laboratoire, dessiné ici
w,h=1920,1080; yy,xx=np.mgrid[0:h,0:w].astype(np.float32); t=(xx/w*.5+yy/h*.5)[...,None]; o=np.array([12,34,66])*(1-t)+np.array([18,92,120])*t
for i in range(7): c=h*(.62+.05*i)+70*np.sin(xx/w*(4+.35*i)+i*.8); o+=(np.exp(-((yy-c)/(5+3*i))**2)*(46-4*i))[...,None]*np.array([.5,.9,1])
im=Image.fromarray(o.clip(0,255).astype(np.uint8)); d=ImageDraw.Draw(im,'RGBA'); d.text((960,360),'IST Network Lab',font=f('segoeuisl.ttf',96),fill=(245,248,250,255),anchor='mm'); d.text((960,450),"Club Informatique de l'IST",font=f('segoeuil.ttf',42),fill=(215,228,235,255),anchor='mm'); d.rectangle((0,1032,1920,1080),fill=(14,20,28,225)); [d.rounded_rectangle((888+i*52,1040,888+i*52+34,1074),6,fill=c) for i,c in enumerate(((60,150,215,255),(230,180,70,255),(90,170,110,255)))]; d.text((1890,1056),'08:00',font=f('segoeui.ttf',20),fill=(235,238,240,255),anchor='rm'); im.save(T+'image-ecran.png')
