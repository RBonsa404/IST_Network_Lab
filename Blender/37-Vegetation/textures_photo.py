# Feuillages et fleurs composés à partir de photos libres (Poly Haven, CC0) : jacaranda, pervenche de Madagascar, gazania. Même cadrage que les anciens dessins.
import numpy as np, random, math, colorsys
from PIL import Image, ImageFilter, ImageEnhance
from scipy import ndimage as nd
P='E:/IST_Network_Lab/Telechargements/polyhaven/'; O='E:/IST_Network_Lab/Textures/37-Vegetation/'; N=2048
def sprites(diff,alpha=None,minus=900):
    c=np.asarray(Image.open(P+diff).convert('RGB')).astype(float)
    a=(np.asarray(Image.open(P+alpha).convert('L'))>110) if alpha else c.max(2)>26
    if not alpha: a=nd.binary_fill_holes(nd.binary_opening(a,iterations=1))
    l,n=nd.label(nd.binary_dilation(a,iterations=2)); out=[]
    # couleur étendue hors du bord : pas de liseré noir
    i=nd.distance_transform_edt(~nd.binary_erosion(a,iterations=2),return_distances=False,return_indices=True); c=c[i[0],i[1]]
    for k,s in enumerate(nd.find_objects(l)):
        m=a[s]&(l[s]==k+1)
        if m.sum()<minus: continue
        al=nd.gaussian_filter(m.astype(float),.6)*255; out.append((s[1].start,s[0].start,Image.fromarray(np.dstack([c[s],al]).astype('uint8'),'RGBA')))
    return out
def teinte(im,h=None,sat=1,val=1,dh=0):
    a=np.asarray(im).astype(float); hsv=np.asarray(Image.fromarray(a[...,:3].astype('uint8')).convert('HSV')).astype(float)
    if h is not None: hsv[...,0]=(h+(hsv[...,0]-np.median(hsv[...,0][a[...,3]>128]))*.4)%256
    hsv[...,0]=(hsv[...,0]+dh)%256; hsv[...,1]=np.clip(hsv[...,1]*sat,0,255); hsv[...,2]=np.clip(hsv[...,2]*val,0,255)
    return Image.fromarray(np.dstack([np.asarray(Image.fromarray(hsv.astype('uint8'),'HSV').convert('RGB')),a[...,3]]).astype('uint8'),'RGBA')
def pose(t,im,x,y,taille,ang,jour=1,ecrase=1,ombre=.45,pied=False):
    k=taille/max(im.size); im=im.resize((max(2,int(im.width*k)),max(2,int(im.height*k*ecrase))),Image.LANCZOS)
    if pied: q=Image.new('RGBA',(im.width*2,im.height)); q.paste(im,(im.width,0)); im=q # tourne autour du bout gauche
    im=im.rotate(ang,Image.BICUBIC,expand=True)
    if jour!=1: a=np.asarray(im).astype(float); a[...,:3]=np.clip(a[...,:3]*jour,0,255); im=Image.fromarray(a.astype('uint8'),'RGBA')
    M=30; x0,y0=int(x-im.width/2)-M,int(y-im.height/2)-M; w,h=im.width+2*M,im.height+2*M; b=(max(0,x0),max(0,y0),min(N,x0+w),min(N,y0+h))
    if b[2]<=b[0] or b[3]<=b[1]: return
    z=t.crop(b); c=Image.new('RGBA',(w,h)); c.paste(im,(M,M))
    if ombre: # ombre portée seulement sur ce qui est déjà là
        s=Image.new('L',(w,h)); s.paste(im.getchannel('A'),(M+6,M+12)); s=s.filter(ImageFilter.GaussianBlur(7)).crop((b[0]-x0,b[1]-y0,b[2]-x0,b[3]-y0)); T=np.array(z); T[...,:3]=(T[...,:3]*(1-ombre*np.asarray(s)[...,None]/255)).astype('uint8'); z=Image.fromarray(T,'RGBA')
    z.alpha_composite(c.crop((b[0]-x0,b[1]-y0,b[2]-x0,b[3]-y0))); t.paste(z,b[:2])
def fini(t,n,fond):
    a=np.array(t); m=a[...,3]>8; i=nd.distance_transform_edt(~m,return_distances=False,return_indices=True); a[...,:3]=a[i[0],i[1],:3]; Image.fromarray(a,'RGBA').save(O+n+'_couleur.png'); t.resize((512,512),Image.LANCZOS).save(O+'apercu_'+n+'.png')
R=random.Random(5)
J=[s for *_,s in sorted(sprites('jacaranda_tree/textures/jacaranda_tree_leaves_diff_2k.jpg','jacaranda_tree/textures/jacaranda_tree_leaves_alpha_2k.png',20000),key=lambda q:-q[2].width*q[2].height)][:3]
V=sprites('periwinkle_plant/textures/periwinkle_plant_diff_2k.jpg'); G=sprites('flower_gazania/textures/flower_gazania_diff_2k.jpg')
print([(x,y,s.size) for x,y,s in V]); print([(x,y,s.size) for x,y,s in G])
def moy(s): a=np.asarray(s).astype(float); return a[...,:3][a[...,3]>200].mean(0)
fl=[s for x,y,s in V if moy(s)[2]>moy(s)[1]+30]; fe=[s for x,y,s in V if moy(s)[1]>moy(s)[0]+15 and s.width<s.height*2.6 and s.width>90]; ga=sorted([s for x,y,s in G if s.width>380 and s.height>380 and moy(s)[0]>120 and s.width<700 and s.height<720],key=lambda s:-s.width)[:2]; gf=[s for x,y,s in G if moy(s)[0]<130 and 1.6<s.width/s.height<4 and s.width>200]
print(len(J),len(fl),len(fe),len(ga),len(gf))
# J : le pied est à gauche ou à droite de l'image ; on le met à gauche
J=[J[0],J[1].transpose(Image.FLIP_LEFT_RIGHT) if moy(J[1].crop((0,0,40,J[1].height))) is not None and np.asarray(J[1])[:, :60,3].sum()>np.asarray(J[1])[:, -60:,3].sum()*3 else J[1],J[2]]
import sys
def neuf(): return Image.new('RGBA',(N,N),(0,0,0,0))
def rayon(im,t,x,y,l,ang,jour): pose(t,im,x,y,l,ang,jour,pied=True,ombre=.35)
def branche(sprs,n,sat,val,dh,lon=.45,graine=1):
    r=random.Random(graine); t=neuf(); L=[]
    for k in range(n): L.append((r.random(),k))
    for rang,(u,k) in enumerate(sorted(L)):
        a=360*k/n+r.uniform(-14,14); d=r.uniform(.0,.05)*N if k%2 else r.uniform(.10,.22)*N; j=.62+.5*rang/n+r.uniform(-.06,.06); im=teinte(sprs[k%len(sprs)],sat=sat,val=val,dh=dh+r.uniform(-3,3)); rayon(im if k%2 else im,t,N/2+d*math.cos(math.radians(a)),N/2-d*math.sin(math.radians(a)),r.uniform(.8,1)*lon*N*(1 if k%2 else .62),a,j)
    return t
faire=sys.argv[1:] or ['feuillage','flamboyant','bougainvillier','fleurs']
r=random.Random(9)
if 'feuillage' in faire: fini(branche(J,26,1.15,.80,2,lon=.46,graine=3),'feuillage',None)
if 'flamboyant' in faire:
    t=branche(J,20,1.15,.85,0,graine=7); rouge=[teinte(f,h=3,sat=2.1,val=.98) for f in fl]+[teinte(f,h=8,sat=2.0,val=1) for f in fl]
    for b in range(12): # bouquets
        a,d=2.4*b+r.uniform(-.3,.3),.36*N*math.sqrt((b+.5)/12); cx,cy=N/2+d*math.cos(a),N/2+d*math.sin(a)
        for k in range(13): e=.085*N*math.sqrt(r.random()); q=r.uniform(0,6.28); pose(t,r.choice(rouge),cx+e*math.cos(q),cy+e*math.sin(q),r.uniform(.05,.075)*N,r.uniform(0,360),r.uniform(.72,1.08),r.uniform(.6,1),ombre=.3)
    fini(t,'flamboyant',None)
if 'bougainvillier' in faire:
    t=neuf()
    for k in range(330): a,d=r.uniform(0,2*math.pi),.42*N*math.sqrt(r.random()); pose(t,teinte(r.choice(fe),sat=1.0,val=r.uniform(.55,.9)),N/2+d*math.cos(a),N/2+d*math.sin(a),r.uniform(.07,.11)*N,r.uniform(0,360),1,r.uniform(.7,1),ombre=.3)
    br=[teinte(f,h=h,sat=s,val=v) for f in fe for h,s,v in ((226,1.05,1.75),(231,1.1,1.6),(222,.95,1.9))]
    for b in range(44):
        a,d=r.uniform(0,2*math.pi),.38*N*math.sqrt(r.random()); cx,cy=N/2+d*math.cos(a),N/2+d*math.sin(a)
        for k in range(7):
            e=.055*N*math.sqrt(r.random()); q=r.uniform(0,6.28); x,y=cx+e*math.cos(q),cy+e*math.sin(q); o0=r.uniform(0,360); j=r.uniform(.8,1.1); im=r.choice(br); l=r.uniform(.034,.046)*N
            for i in range(3): an=o0+120*i; pose(t,im,x+.32*l*math.cos(math.radians(an)),y-.32*l*math.sin(math.radians(an)),l,an,j*(1-.08*i),1.15,ombre=.22) # trois bractées, comme la vraie fleur
    fini(t,'bougainvillier',None)
if 'fleurs' in faire:
    t=neuf()
    for k in range(420): # feuillage du pied
        y=N-(.0+.62*r.random()**1.1)*N; x=r.uniform(.06,.94)*N; im=r.choice(fe) if r.random()<.75 else r.choice(gf); h=1-(N-y)/N; pose(t,teinte(im,sat=1,val=r.uniform(.5,.95)),x,y,r.uniform(.07,.12)*N,r.uniform(20,160),.7+.45*(1-h),r.uniform(.65,1),ombre=.35)
    co=[ga[0],ga[1],teinte(ga[0],h=30,sat=1,val=1.05),fl[0],fl[1],teinte(fl[0],h=250,sat=1.5,val=.95),teinte(fl[0],sat=.12,val=1.25)]
    for k in range(62):
        x=r.uniform(.07,.93)*N; y=N-(.38+.36*r.random())*N; pose(t,r.choice(co),x,y,r.uniform(.055,.085)*N,r.uniform(0,360),r.uniform(.85,1.08),r.uniform(.55,.95),ombre=.4)
    a=np.array(t); a[:4,:,3]=0; t=Image.fromarray(a,'RGBA'); fini(t,'fleurs',None)
