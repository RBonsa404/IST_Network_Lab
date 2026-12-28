"""Textures du testeur : palette, sérigraphie de la face, dos, adaptateur, et carte des segments de l'écran. Tout est redessiné ici d'après la fiche 10 et les figures du manuel."""
import numpy as np, os, shutil, math, json
from PIL import Image, ImageDraw, ImageFont, ImageFilter
R='E:/IST_Network_Lab/Textures/'; T=R+'10-Testeur-Fluke-MS2-100/'; F='C:/Windows/Fonts/'; f=lambda n,s: ImageFont.truetype(F+n,round(s))
PAL=[((250,172,26),0,.45),((58,78,122),0,.42),((50,68,108),0,.42),((20,24,38),0,.9),((200,196,188),1,.74),((232,190,105),1,.78),((18,18,20),0,.45),((52,142,104),0,.55),((225,232,226),0,.5)]
b=np.zeros((16,256,3),np.uint8); m=np.zeros((16,256,4),np.uint8)
for i,(c,me,li) in enumerate(PAL): b[:,i*16:i*16+16]=c; m[:,i*16:i*16+16]=(me*255,255,255,round(li*255))
Image.fromarray(b).save(T+'testeur_couleur.png'); Image.fromarray(m,'RGBA').save(T+'testeur_masque.png'); shutil.copy(R+'02-Cordon-croise-StarTech-45CROSS3RD/grain_detail.png',T)
def fluke(d,x,z0,w,c1,c2,k):                                                              # FLUKE en italique large, « networks » décalé dessous
    im=d._image; n=round(w*k); g=Image.new('L',(n*2,n),0); q=ImageDraw.Draw(g); a=f('seguibli.ttf' if os.path.exists(F+'seguibli.ttf') else 'arialbi.ttf',n*.17); q.text((0,0),'FLUKE',font=a,fill=255); bb=g.getbbox(); g=g.crop(bb).resize((round(n*.54),round(n*.095)),Image.LANCZOS); im.paste(c1,(round(x),round(z0)),g)
    g=Image.new('L',(n*2,n),0); ImageDraw.Draw(g).text((0,0),'networks',font=f('ariali.ttf',n*.2),fill=255); g=g.crop(g.getbbox()).resize((round(n*.62),round(n*.125)),Image.LANCZOS); im.paste(c2,(round(x+n*.37),round(z0+n*.095)),g)
# face : 64 x 128 mm, origine en bas au milieu
k=32; im=Image.new('RGBA',(64*k,128*k),(235,238,242,0)); d=ImageDraw.Draw(im); X=lambda x:(x+32)*k; Z=lambda z:(128-z)*k; W=(240,242,245,255)
fluke(d,X(-23.2),Z(122.0),20.8,W,(238,160,40,255),k)
x=X(.9)
for t,s in (('M',3.5),('ICRO',2.75),('S',3.5),('CANNER',2.75)): g=f('segoeuiz.ttf',s*k); d.text((x,Z(118.1)),t,font=g,fill=W,anchor='ls'); x+=d.textlength(t,font=g)
d.text((x+.2*k,Z(119.3)),'2',font=f('segoeuiz.ttf',2.4*k),fill=W,anchor='ls')
d.text((X(-11.6),Z(66.4)),'SET NVP',font=f('segoeui.ttf',2.2*k),fill=W,anchor='mm')
for s in (-1,1): xa=-11.6+s*4.6; xb=-11.6+s*6.3; d.line([(X(xa),Z(66.4)),(X(xb),Z(66.4)),(X(xb),Z(63.8))],fill=W,width=9,joint='curve'); d.polygon([(X(xb-.65),Z(64)),(X(xb+.65),Z(64)),(X(xb),Z(62.7))],fill=W)
XB=[-18.25,-6.05,6.2,18.4]; ZB=[53.7,52.9,52.9,53.7]
for i,t in ((0,'PORT'),(3,'MODE')): d.text((X(XB[i]),Z(ZB[i])),t,font=f('segoeuib.ttf',2.75*k),fill=W,anchor='mm')
for i,s in ((1,1),(2,-1)): d.polygon([(X(XB[i]-2.05),Z(ZB[i]-1.8*s)),(X(XB[i]+2.05),Z(ZB[i]-1.8*s)),(X(XB[i]),Z(ZB[i]+1.9*s))],fill=W)
cx,cz=16.3,23.5; d.ellipse((X(cx-2.45),Z(cz+2.45),X(cx+2.45),Z(cz-2.45)),outline=W,width=13); d.line((X(cx),Z(cz+1.25),X(cx),Z(cz-1.25)),fill=W,width=13); im.save(T+'face.png')
k=36; im=Image.new('RGBA',(28*k,9*k),(44,60,98,0)); d=ImageDraw.Draw(im); fluke(d,.6*k,.8*k,26.5,(38,52,86,255),(38,52,86,255),k); im.save(T+'adaptateur.png')
k=30; im=Image.new('RGBA',(36*k,30*k),(228,231,234,255)); d=ImageDraw.Draw(im); n=(34,38,46,255); fluke(d,2*k,2*k,18,n,n,k)
for i,t in enumerate(['MicroScanner2   MS2-100','2 x 1,5 V  AA  LR6','IEC 61010-1   CE','S/N : FORMATION001','Exemplaire de formation','IST Network Lab']): d.text((2*k,(8.2+3.3*i)*k),t,font=f('segoeui.ttf',2.3*k),fill=n)
im.save(T+'dos.png')
# --- écran : chaque segment a son numéro (rouge) ; la couverture (alpha) porte l'antialias. Repère 545 x 543 unités, haut à gauche ---
Q=1024; SS=3; ex=Q*SS/545; ez=Q*SS/543; ident=np.zeros((Q,Q),np.uint8); couv=np.zeros((Q,Q),np.uint8); NOMS={}
def seg(i,nom,fn):
    g=Image.new('L',(Q*SS,Q*SS),0); q=ImageDraw.Draw(g); fn(q,g); a=np.asarray(g.resize((Q,Q),Image.BOX)); assert a.max()>0,nom; pr=(a>0)&(couv>0); assert pr.sum()<200,(nom,int(pr.sum())); s=a>couv; ident[s]=i; couv[s]=a[s]; assert i not in NOMS,i; NOMS[i]=nom
P=lambda *p:[(x*ex,z*ez) for x,z in p]; li=lambda q,pts,w,**o: (q.line(P(*pts),fill=255,width=round(w*ex),joint='curve'))
def rond(q,x,z,r,w=0): q.ellipse((*P((x-r,z-r))[0],*P((x+r,z+r))[0]),fill=None if w else 255,outline=255,width=round(w*ex) if w else 1)
def arcs(q,x,z,r,a0,a1,w): q.arc((*P((x-r,z-r))[0],*P((x+r,z+r))[0]),a0,a1,fill=255,width=round(w*ex))
def txt(t,x,z,h,police='arialbd.ttf',anc='mm'): return lambda q,g: q.text(P((x,z))[0],t,font=f(police,h*ez),fill=255,anchor=anc)
def sept(i0,nom,x,z,w,h,e,inc=.0):                                                        # a haut, b haut droite, c bas droite, d bas, e bas gauche, f haut gauche, g milieu
    j=e*.12; m_=h/2; t=e
    S=[[(0,0),(w,0),(w-t,t),(t,t)],[(w,0),(w,m_),(w-t*.5,m_),(w-t,m_-t*.5),(w-t,t)],[(w,m_),(w,h),(w-t,h-t),(w-t,m_+t*.5),(w-t*.5,m_)],[(0,h),(w,h),(w-t,h-t),(t,h-t)],[(0,m_),(t*.5,m_),(t,m_+t*.5),(t,h-t),(0,h)],[(0,0),(t,t),(t,m_-t*.5),(t*.5,m_),(0,m_)],[(t*.6,m_),(t*1.1,m_-t*.5),(w-t*1.1,m_-t*.5),(w-t*.6,m_),(w-t*1.1,m_+t*.5),(t*1.1,m_+t*.5)]]
    for n,s in enumerate(S):
        c=(sum(p[0] for p in s)/len(s),sum(p[1] for p in s)/len(s)); r=[]
        for a,b_ in s: dx,dz=a-c[0],b_-c[1]; l=max(math.hypot(dx,dz),1e-6); a,b_=a-dx/l*j*1.6,b_-dz/l*j*1.6; r.append((x+a+(h-b_)*inc,z+b_))
        seg(i0+n,f'{nom}.{"abcdefg"[n]}',lambda q,g,r=r: q.polygon(P(*r),fill=255))
def ant(q,g): rond(q,23,20,4.5,2); [arcs(q,23,20,10.5,a-38,a+38,2) for a in (0,180)]
seg(1,'activite',ant); seg(2,'IntelliTone',txt('IntelliTone',187,26,33))
def pile(q,g): q.rectangle((*P((473,13))[0],*P((526,44))[0]),outline=255,width=round(2.4*ex)); q.rectangle((*P((526,22))[0],*P((531,35))[0]),fill=255); txt('!',499,28,22)(q,g)
seg(3,'pile',pile); seg(4,'centaine',lambda q,g: (q.polygon(P((13,60),(22,66),(22,97),(17,100),(13,96)),fill=255),q.polygon(P((13,104),(17,102),(22,106),(22,137),(11,143)),fill=255)))
for n,x in enumerate((48,118,190)): sept(10+7*n,f'nombre{n}',x,60,52,83,10,.03)
seg(5,'virgule',lambda q,g: q.rectangle((*P((176,134))[0],*P((184,142))[0]),fill=255)); seg(6,'ft',txt('ft',272,84,34)); seg(7,'m',txt('m',272,122,36)); seg(8,'PoE',txt('PoE',61,184,50))
def note(q,g): rond(q,46,258,4.5); rond(q,59,254,4.5); li(q,[(49.5,257),(49.5,238),(62.5,234),(62.5,253)],2.6); [arcs(q,54,248,r,a-42,a+42,2.4) for r in (21,28,34) for a in (0,180) if r!=21]
seg(9,'tonalite',note)
seg(31,'loupe',lambda q,g:(rond(q,51,310,20,3),li(q,[(42,329),(28,360)],7)))
def fichef(q,g): q.polygon(P((112,287),(121,292),(110,316),(99,311)),fill=255); li(q,[(105,314),(98,330)],6); li(q,[(97,331),(94,338)],2)
def ficher(q,g): q.polygon(P((122,290),(130,290),(133,322),(121,322)),fill=255); li(q,[(124,323),(125,340),(131,340),(132,323)],2.4)
seg(32,'port_coaxial',fichef); seg(33,'port_rj45',ficher)
def tel(q,g): li(q,[(334,40),(331,28),(345,20),(372,19),(398,28),(414,42),(409,53),(393,49),(394,39),(372,31),(352,31),(349,42),(334,40)],2.6)
seg(34,'telephone',tel)
def court(q,g): rond(q,336,74,7); li(q,[(336,48),(336,100)],3); li(q,[(321,95),(352,53)],3)
seg(35,'court',court)
def adap(q,g): li(q,[(364,73),(395,75),(434,90),(432,124),(414,130),(380,122),(352,104),(364,73)],2.6); li(q,[(352,104),(391,108),(432,123)],2); li(q,[(378,107),(378,118),(391,121),(391,109)],2)
seg(36,'adaptateur',adap)
def rep(q,g): li(q,[(471,56),(467,68),(476,72),(481,60),(471,56)],2.4); li(q,[(465,70),(478,75),(464,108),(452,103),(465,70)],2.6); li(q,[(455,106),(448,124)],4)
seg(37,'repere_distant',rep); sept(38,'identifiant',496,62,28,47,6.5,.02); seg(45,'point_identifiant',lambda q,g: rond(q,500,131,4))
seg(46,'port_ethernet',lambda q,g:(q.rectangle((*P((455,184))[0],*P((526,210))[0]),outline=255,width=round(2.6*ex)),[q.rectangle((*P((460+16.5*i,190))[0],*P((471+16.5*i,204))[0]),outline=255,width=round(2*ex)) for i in range(4)]))
bez=lambda a,c,b_,n=16:[((1-t)**2*a[0]+2*t*(1-t)*c[0]+t*t*b_[0],(1-t)**2*a[1]+2*t*(1-t)*c[1]+t*t*b_[1]) for t in (i/n for i in range(n+1))]
seg(47,'cable0',lambda q,g: li(q,bez((132,268),(146,198),(190,200))+[(236,200)],6)); seg(48,'cable_court',lambda q,g: li(q,bez((246,190),(300,170),(325,104)),6)); seg(49,'cable1',lambda q,g: li(q,[(242,200),(308,200)],6)); seg(50,'cable_adaptateur',lambda q,g: li(q,bez((318,190),(350,172),(377,135)),6))
seg(51,'cable2',lambda q,g: li(q,[(314,200),(384,200)],6)); seg(52,'cable_repere',lambda q,g: li(q,bez((394,190),(428,172),(454,132)),6)); seg(53,'cable3',lambda q,g: li(q,[(390,200),(450,200)],6))
def app(q,g):
    o=[(56,360),(70,352),(124,366),(134,376),(133,400),(118,470),(100,512),(84,518),(44,504),(20,482),(30,430),(56,360)]; li(q,o,3); li(q,[(58,372),(114,385),(100,437),(42,424),(58,372)],2.4); li(q,[(74,351),(76,345),(84,346),(86,354)],3); rond(q,78,494,6,2)
    for i in range(4): x=37+16.5*i; z=436+4*i; li(q,[(x,z),(x+11,z+2.6),(x+9,z+13),(x-2,z+10.4),(x,z)],2)
seg(54,'appareil',app); seg(55,'alerte',lambda q,g:(li(q,[(157,424),(190,483),(124,483),(157,424),(162,433)],4),txt('!',157,463,42)(q,g))); seg(56,'SPLIT',txt('SPLIT',155,501,21))
XC=[205,240,284,319,364,398,443,477,521]
for n,x in enumerate(XC): sept(60+7*n,f'haut{n}',x-10,229,20,39,5)
AL={'1':'bc','2':'abged','3':'abgcd','6':'afgedc','4':'fgbc','5':'afgcd','7':'abc','8':'abcdefg'}
def bas(q,t,x):
    w,h,t_=20,39,5; z=493; m_=h/2; x-=10; r=lambda a,b_,c,d: q.rectangle((*P((x+a,z+b_))[0],*P((x+c,z+d))[0]),fill=255)
    B={'a':(1,0,w-1,t_),'b':(w-t_,.8,w,m_-.8),'c':(w-t_,m_+.8,w,h-.8),'d':(1,h-t_,w-1,h),'e':(0,m_+.8,t_,h-.8),'f':(0,.8,t_,m_-.8),'g':(3,m_-t_/2,w-3,m_+t_/2)}
    for s in AL[t]: r(*B[s])
for n,(t,x) in enumerate(zip('12364578',XC)): seg(123+n,'bas'+t,lambda q,g,t=t,x=x: bas(q,t,x))
seg(131,'bas_blindage',lambda q,g: li(q,[(514,494),(528,494),(528,509),(514,509),(514,492)],4))
ZS=[(485,438),(432,384),(377,330),(324,275)]                                              # du bas (proche) vers le haut (loin)
for n,x in enumerate(XC):
    for j,(a,c) in enumerate(ZS): seg(132+4*n+j,f'fil{n}.{j}',lambda q,g,x=x,a=a,c=c: li(q,[(x,a),(x,c)],4.2))
for n in range(8): seg(168+n,f'pont{n}',lambda q,g,n=n: li(q,[(XC[n]+3.5,380.5),(XC[n+1]-3.5,380.5)],3.4))
im=np.dstack([ident,np.zeros_like(ident),np.zeros_like(ident),couv]); Image.fromarray(im,'RGBA').save(T+'ecran-segments.png'); json.dump(NOMS,open(T+'segments.json','w',encoding='utf8'),ensure_ascii=False,indent=0)
a=couv[...,None]/255.; fond=np.array([204,222,226.]); Image.fromarray((fond*(1-a)+np.array([38,42,46.])*a).astype(np.uint8)).save(T+'ecran-tous.png'); print('textures ok',len(NOMS),'segments')
