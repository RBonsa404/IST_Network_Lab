"""Campus et quartier autour du club. Repère du plan 04 (x est, y sud, mètres) -> Blender (13 - x, y - 5). Trame de voirie d'après OpenStreetMap (Ouaga 2000 : boulevard à deux chaussées, rues en terre) ; dimensions des maisons et des parcelles : hypothèses.
blender -b --python quartier.py [-- vue]"""
import bpy, math, random, sys, json
ICI='E:/IST_Network_Lab/Blender/21-Quartier'; TX='E:/IST_Network_Lab/Textures/21-Quartier/'; R=random.Random(226); bpy.ops.wm.read_factory_settings(use_empty=True); T={}; SOL=-.15; ARBRES=[]; LAMPES=[]
def quad(o,m,p,n,uv):
    q=[(13-x,y-5,z) for x,y,z in p]; nb=(-n[0],n[1],n[2]); u=[q[1][i]-q[0][i] for i in range(3)]; v=[q[2][i]-q[1][i] for i in range(3)]; s=sum((u[(i+1)%3]*v[(i+2)%3]-u[(i+2)%3]*v[(i+1)%3])*nb[i] for i in range(3))
    if s<0: q=q[::-1]; uv=uv[::-1]
    T.setdefault((o,m),[]).append((q,uv))
ECH=dict(parpaing=1.6,bitume=4,tole=1,beton=2,laterite=2,ecorce=.8)
def ech(m): return next((v for k,v in ECH.items() if m.startswith(k)),2)
def boite(o,m,x0,x1,y0,y1,z0,z1,sans=''):
    e=ech(m)
    if 'o' not in sans: quad(o,m,[(x0,y0,z0),(x0,y1,z0),(x0,y1,z1),(x0,y0,z1)],(-1,0,0),[(y0/e,z0/e),(y1/e,z0/e),(y1/e,z1/e),(y0/e,z1/e)])
    if 'e' not in sans: quad(o,m,[(x1,y0,z0),(x1,y1,z0),(x1,y1,z1),(x1,y0,z1)],(1,0,0),[(y0/e,z0/e),(y1/e,z0/e),(y1/e,z1/e),(y0/e,z1/e)])
    if 'n' not in sans: quad(o,m,[(x0,y0,z0),(x1,y0,z0),(x1,y0,z1),(x0,y0,z1)],(0,-1,0),[(x0/e,z0/e),(x1/e,z0/e),(x1/e,z1/e),(x0/e,z1/e)])
    if 's' not in sans: quad(o,m,[(x0,y1,z0),(x1,y1,z0),(x1,y1,z1),(x0,y1,z1)],(0,1,0),[(x0/e,z0/e),(x1/e,z0/e),(x1/e,z1/e),(x0/e,z1/e)])
    if 'h' not in sans: quad(o,m,[(x0,y0,z1),(x1,y0,z1),(x1,y1,z1),(x0,y1,z1)],(0,0,1),[(x0/e,y0/e),(x1/e,y0/e),(x1/e,y1/e),(x0/e,y1/e)])
    if 'b' not in sans: quad(o,m,[(x0,y0,z0),(x1,y0,z0),(x1,y1,z0),(x0,y1,z0)],(0,0,-1),[(x0/e,y0/e),(x1/e,y0/e),(x1/e,y1/e),(x0/e,y1/e)])
def tube(o,m,a,b,r0,r1=None,n=10):
    r1=r0 if r1 is None else r1; d=[b[i]-a[i] for i in range(3)]; L=math.sqrt(sum(v*v for v in d)); d=[v/L for v in d]; h=(0,0,1) if abs(d[2])<.9 else (1,0,0); cr=lambda p,q:[p[1]*q[2]-p[2]*q[1],p[2]*q[0]-p[0]*q[2],p[0]*q[1]-p[1]*q[0]]; u=cr(d,h); l=math.sqrt(sum(v*v for v in u)); u=[v/l for v in u]; w=cr(d,u)
    for i in range(n):
        t0,t1=2*math.pi*i/n,2*math.pi*(i+1)/n; f=lambda c,r,t:tuple(c[k]+r*(math.cos(t)*u[k]+math.sin(t)*w[k]) for k in range(3)); tm=(t0+t1)/2; quad(o,m,[f(a,r0,t0),f(a,r0,t1),f(b,r1,t1),f(b,r1,t0)],[math.cos(tm)*u[k]+math.sin(tm)*w[k] for k in range(3)],[(i/n,0),((i+1)/n,0),((i+1)/n,L),(i/n,L)])
def disque(o,m,x,y,z,r,n=12):
    for i in range(0,n,2): t=[2*math.pi*(i+k)/n for k in range(3)]; quad(o,m,[(x,y,z)]+[(x+r*math.cos(a),y+r*math.sin(a),z) for a in t],(0,0,1),[(0,0)]*4)
# une baie posée sur une façade : c = plan du mur, s = sens de sa normale, a0 a1 = le long du mur
def baie(o,axe,c,s,a0,a1,z0,z1,genre='fenetre',mp='porte_brun',det=True):
    def b(m,d0,d1,p0,p1,q0,q1):
        u=sorted((c+s*d0,c+s*d1)); boite(o,m,*(u if axe=='x' else (p0,p1)),*((p0,p1) if axe=='x' else u),q0,q1,{('x',1):'o',('x',-1):'e',('y',1):'n',('y',-1):'s'}[(axe,s)])
    if genre=='porte': b(mp,0,.04,a0,a1,z0,z1); b('beton',0,.07,a0-.1,a1+.1,z1,z1+.12); return
    b('vitre_sombre',0,.015,a0,a1,z0,z1)
    if not det: return
    for p in (a0,(a0+a1)/2,a1): b('alu',0,.045,p-.025,p+.025,z0,z1)
    for q in (z0,z1): b('alu',0,.045,a0,a1,q-.025,q+.025)
    b('beton',0,.12,a0-.08,a1+.08,z0-.1,z0-.03)
def grille(o,axe,c,a0,a1,z0,z1,m='porte_noir',pas=.13):                                    # barreaux de 14 mm
    n=round((a1-a0)/pas)
    for i in range(n+1): p=a0+(a1-a0)*i/n; boite(o,m,*((c-.007,c+.007,p-.007,p+.007) if axe=='x' else (p-.007,p+.007,c-.007,c+.007)),z0,z1,'b')
def citerne(o,x,y,z,r=.55,h=1.3,m='citerne'): tube(o,m,(x,y,z),(x,y,z+h),r,r,14); tube(o,m,(x,y,z+h),(x,y,z+h+.18),r,r*.35,14); disque(o,m,x,y,z+h+.18,r*.35)
def mur(o,axe,c,a0,a1,h,m,ouv=(),chap=True):                                               # mur de clôture de 15 cm, poteaux tous les 3 m
    L=sorted(ouv); p=a0; seg=[]
    for u,v in L: seg.append((p,u)); p=v
    seg.append((p,a1))
    for u,v in seg:
        if v-u<.05: continue
        q=(c-.075,c+.075,u,v) if axe=='x' else (u,v,c-.075,c+.075); boite(o,m,*q,SOL-.1,h,'b')
        if chap: q=(c-.12,c+.12,u,v) if axe=='x' else (u,v,c-.12,c+.12); boite(o,'beton',*q,h,h+.06)
        n=max(1,round((v-u)/3))
        for i in range(n+1): k=min(max(u+(v-u)*i/n,u+.13),v-.13); q=(c-.13,c+.13,k-.13,k+.13) if axe=='x' else (k-.13,k+.13,c-.13,c+.13); boite(o,m if m!='parpaing' else 'beton',*q,SOL-.1,h+.02,'b')
# ------------------------------------------------------------------ campus : x -20 à 42, y -8 à 40
C='Campus'; X0,X1,Y0,Y1=-20,42,-8,40; ENT='enduit_ocre'
mur(C,'y',Y0,X0,X1,2.2,ENT); mur(C,'x',X1,Y0,Y1,2.2,ENT); mur(C,'y',Y1,X0,X1,2.2,ENT); mur(C,'x',X0,Y0,Y1,2.2,ENT,((8.2,9.3),(9.9,14.9)))
for y in (8.1,9.6,15.0): boite(C,ENT,X0-.25,X0+.25,y-.3 if y!=9.6 else y-.3,y+.3,SOL-.1,2.9); boite(C,'beton',X0-.32,X0+.32,y-.37,y+.37,2.9,3.0)
boite(C,'beton',X0-.2,X0+.2,9.3,15.3,3.55,3.75); boite(C,ENT,X0-.2,X0+.2,9.3,9.9,3.0,3.55); boite(C,ENT,X0-.2,X0+.2,14.7,15.3,3.0,3.55)
grille(C,'x',X0,9.9,14.7,SOL+.06,2.5)                                                       # portail à deux vantaux, fermé
for z in (SOL+.06,1.1,2.45): boite(C,'porte_noir',X0-.03,X0+.03,9.9,14.7,z,z+.06)
for y in (9.93,12.27,12.33,14.67): boite(C,'porte_noir',X0-.03,X0+.03,y-.03,y+.03,SOL+.06,2.55)
grille(C,'x',X0,8.4,9.3,SOL+.06,2.1); [boite(C,'porte_noir',X0-.03,X0+.03,8.4,9.3,z,z+.05) for z in (SOL+.06,1.0,2.1)]
quad(C,'enseigne',[(X0-.21,10.8,3.0),(X0-.21,13.8,3.0),(X0-.21,13.8,3.75),(X0-.21,10.8,3.75)],(-1,0,0),[(0,0),(1,0),(1,.25),(0,.25)])
quad(C,'enseigne',[(X0+.21,13.8,3.0),(X0+.21,10.8,3.0),(X0+.21,10.8,3.75),(X0+.21,13.8,3.75)],(1,0,0),[(0,0),(1,0),(1,.25),(0,.25)])
boite(C,'enduit_bleu',X0-.205,X0+.205,10.8,13.8,3.0,3.56)
# club : acrotère, descentes, climatiseurs, perron ; murs de batiment.py inchangés
for a in ((-.2,24.2,.8,1.0),(-.2,0,1.0,6),(24,24.2,1,11.4)): pass
def acro(x0,x1,y0,y1): boite(C,ENT,x0,x1,y0,y1,3.2,3.6,'b'); boite(C,'beton',x0-.04,x1+.04,y0-.04,y1+.04,3.6,3.66)
acro(6.8,19.2,.8,1.0); acro(6.8,7,1,5.8); acro(-.2,7,5.8,6); acro(-.2,0,6,13); acro(-.2,5,13,13.2); acro(4.8,5,11.4,13); acro(5,24.2,11.2,11.4); acro(24,24.2,5.8,11.2); acro(19,24,5.8,6); acro(19,19.2,1,5.8)
for x,y in ((6.7,1.6),(19.3,4.9),(-.3,12.7),(23.5,11.5)): tube(C,'alu',(x,y,SOL),(x,y,3.3),.045)
for x,y in ((10.3,.8),(13.3,.8),(16.3,.8)): boite(C,'plastique',x-.4,x+.4,y-.36,y-.06,2.42,2.97); tube(C,'porte_noir',(x-.1,y-.375,2.695),(x-.1,y-.36,2.695),.21,.21,18); boite(C,'alu',x-.35,x-.31,y-.4,y,2.38,2.42); boite(C,'alu',x+.31,x+.35,y-.4,y,2.38,2.42)
boite(C,'beton',-1,25,0,14,SOL-.1,-.012,'b'); boite(C,'beton',-2.2,-1,8.6,11.8,SOL-.1,-.012,'b') # trottoir de propreté : même emprise que le sol de collision
boite(C,'beton',-3.0,-2.2,8.6,11.8,SOL-.1,-.085,'b')
boite(C,'beton',-2.4,-.2,9.2,11.2,2.42,2.56); [tube(C,'beton',(-2.25,y,SOL),(-2.25,y,2.42),.09,.09,14) for y in (9.35,11.05)]                 # auvent du hall
boite(C,'beton',X0+.2,-3.0,10.2,13.8,SOL-.1,SOL+.025,'b')                                    # allée du portail
# bâtiment de cours R+2 à coursives, au sud : x 0 à 38, y 25 à 34
def cours(x0,x1,y0,y1,n,niv,m,m2):
    H=3.4; o=C; yg=y0+2.2
    for k in range(niv):
        z=SOL+.3+k*H; boite(o,'beton',x0-.15,x1+.15,y0-.1,y1,z-.18,z); boite(o,m,x0,x1,yg,y1,z,z+H-.18,'bh'); boite(o,m2,x0-.012,x1+.012,yg-.012,yg,z,z+1.0,'bs')
        w=(x1-x0)/n
        for i in range(n):
            a=x0+i*w; baie(o,'y',yg-.012,-1,a+.5,a+1.4,z,z+2.1,'porte','porte_bleu'); baie(o,'y',yg,-1,a+2.1,a+3.9,z+1.1,z+2.3); baie(o,'y',yg,-1,a+4.4,a+w-.4,z+1.1,z+2.3)
            for u in (.8,3.4): baie(o,'y',y1,1,a+u,a+u+1.9,z+1.1,z+2.3)
        if k: boite(o,'alu',x0,x1,y0-.03,y0+.03,z+1.0,z+1.05); grille(o,'y',y0,x0,x1,z,z+1.0,'alu',.16)
        for i in range(n+1): a=x0+i*w; a=min(max(a,x0+.15),x1-.15); boite(o,m,a-.15,a+.15,y0-.1,y0+.2,z,z+H-.18,'bh')
    z=SOL+.3+niv*H; boite(o,'beton',x0-.4,x1+.4,y0-.4,y1+.3,z-.18,z); boite(o,m,x0-.4,x1+.4,y0-.4,y0-.25,z,z+.6,'b'); boite(o,m,x0-.4,x1+.4,y1+.15,y1+.3,z,z+.6,'b'); boite(o,m,x0-.4,x0-.25,y0-.25,y1+.15,z,z+.6,'b'); boite(o,m,x1+.25,x1+.4,y0-.25,y1+.15,z,z+.6,'b')
    citerne(o,x0+3,y1-2,z+.4,.8,1.6); boite(o,'beton',x0+2,x0+4,y1-3,y1-1,z,z+.4)
    # escalier en bout de coursive, dans sa cage ajourée
    xs=x0-3.2; boite(o,m,xs,xs+.2,yg,y1-2,SOL,z+.6); boite(o,m,xs,x0,y1-2.2,y1-2,SOL,z+.6); boite(o,'beton',xs,x0,yg-2.2,y1-2,z+.45,z+.6)
    for k in range(niv-1):
        zb=SOL+.3+k*H
        for i in range(10): boite(o,'beton',xs+.25,xs+1.55,yg+i*.28,yg+(i+1)*.28+.03,zb+i*.17-.1,zb+(i+1)*.17); boite(o,'beton',xs+1.65,x0-.05,yg+(9-i)*.28,yg+(10-i)*.28+.03,zb+1.7+i*.17-.1,zb+1.7+(i+1)*.17)
        boite(o,'beton',xs+.2,x0,yg+2.8,yg+4.2,zb+1.55,zb+1.7); boite(o,'beton',xs+.2,x0,y0-.1,yg,zb+H-.18,zb+H); boite(o,'alu',xs+.2,x0,y0-.03,y0+.03,zb+H+1.0,zb+H+1.05); grille(o,'y',y0,xs+.2,x0,zb+H,zb+H+1.0,'alu',.16)
    boite(o,'beton',xs,x0,y0-.1,yg+4.2,SOL-.1,SOL+.3,'b'); boite(o,m,xs,xs+.2,y0-.1,y0+.2,SOL,z+.6)
cours(1,37,25,34,6,3,'enduit_creme','enduit_bleu')
boite(C,'beton',1,37.5,23.6,24.9,SOL-.1,SOL+.15,'b')
# abri des deux-roues contre le mur nord-ouest, bancs, mât, réservoir sur tour
for x in (-18.5,-14.5,-10.5): tube(C,'alu',(x,-3.2,SOL),(x,-3.2,2.35),.04); tube(C,'alu',(x,-7.6,SOL),(x,-7.6,2.75),.04)
for x in (-18.5,-14.5,-10.5): boite(C,'alu',x-.03,x+.03,-7.7,-3.0,2.35,2.41) if False else None
quad(C,'tole',[(-19,-7.8,2.8),(-10,-7.8,2.8),(-10,-2.9,2.38),(-19,-2.9,2.38)],(0,.09,1),[(-19,0),(-10,0),(-10,4.9),(-19,4.9)]); quad(C,'tole',[(-19,-7.8,2.79),(-10,-7.8,2.79),(-10,-2.9,2.37),(-19,-2.9,2.37)],(0,-.09,-1),[(-19,0),(-10,0),(-10,4.9),(-19,4.9)])
for x,y in ((-9,2.2),(9,17.9),(21.5,17.9),(-11.5,19.5)):
    for u in (-.65,.65): boite(C,'beton',x+u-.1,x+u+.1,y-.2,y+.2,SOL-.05,.24,'b')
    boite(C,'beton',x-.95,x+.95,y-.24,y+.24,.24,.32)
boite(C,'beton',-7.6,-6.4,14.9,16.1,SOL-.1,.1,'b'); tube(C,'alu',(-7,15.5,.1),(-7,15.5,7.5),.045,.03)
for a,b in ((38.6,20.6),(40.4,20.6),(38.6,22.4),(40.4,22.4)): boite(C,'beton',a-.12,a+.12,b-.12,b+.12,SOL,6)
for z in (3,5.8): boite(C,'beton',38.4,40.6,20.4,22.6,z,z+.2)
citerne(C,39.5,21.5,6,.95,2.0)
ARBRES+=[(-9.5,.2,0,1.0),(-13.5,20.8,1,1.05),(-6.5,21.5,2,.85),(9,19.8,0,.95),(21.5,19.6,1,.9),(32.5,18.5,2,1.0),(31,3.5,0,.9),(38,-3,1,.8),(12,37.5,2,.7),(30,37.6,0,.7),(1.5,-4.2,2,.62)]
# ------------------------------------------------------------------ maisons : parcelles de 15 x 20 m
EN=['enduit_ocre','enduit_creme','enduit_blanc','enduit_saumon','enduit_gris','enduit_creme','enduit_blanc']; PO=['porte_bleu','porte_vert','porte_brun','porte_noir']
def maison(o,x0,x1,y0,y1,rue,pres):                                                         # rue : côté de la rue, n s o e
    m=R.choice(EN); mm=R.choice([m,m,'parpaing','enduit_blanc']); po=R.choice(PO); h=R.uniform(1.95,2.5); axe='y' if rue in 'ns' else 'x'; c=dict(n=y0,s=y1,o=x0,e=x1)[rue]; a,b=(x0,x1) if axe=='y' else (y0,y1); g=a+R.uniform(1,3.5); pt=R.choice([None,a+R.uniform(6,b-a-3)])
    ouv=[(g,g+3.4)]+([(pt,pt+.95)] if pt and pt>g+4.2 else [])
    mur(o,axe,c,a,b,h,mm,ouv,pres); s=-1 if rue in 'no' else 1
    for u,v in ouv: q=(c-.025,c+.025,u,v) if axe=='x' else (u,v,c-.025,c+.025); boite(o,po,*q,SOL+.05,min(h,2.3)); [boite(o,po,*((c-.045,c+.045,k-.03,k+.03) if axe=='x' else (k-.03,k+.03,c-.045,c+.045)),SOL+.05,min(h,2.3)) for k in (u+.03,(u+v)/2,v-.03)]
    if rue in 'ns': mur(o,'x',x0,y0,y1,h-.1,'parpaing',(),False)
    else: mur(o,'y',y0,x0,x1,h-.1,'parpaing',(),False)
    if R.random()<.10: ARBRES.append(((x0+x1)/2,(y0+y1)/2,R.randrange(3),R.uniform(.6,.9))); return        # parcelle vide
    niv=R.choice([1,1,1,2,2,2,3]) ; e=R.uniform(1.2,2.2); f=R.uniform(4,6); X=[x0+e,x1-e,y0+e,y1-e]
    if rue=='n': X[2]=y0+f
    if rue=='s': X[3]=y1-f
    if rue=='o': X[0]=x0+f
    if rue=='e': X[1]=x1-f
    u0,u1,v0,v1=X; H=3.15; brut=niv>1 and R.random()<.18; tp=R.random()<.45 and niv==1; mu='parpaing' if brut else m; b0,b1=(u0,u1) if axe=='y' else (v0,v1); cf=dict(n=v0,s=v1,o=u0,e=u1)[rue]
    for k in range(niv):
        z=SOL+.25+k*H; boite(o,mu,u0,u1,v0,v1,z-(.35 if k==0 else 0),z+H,'bh' if k<niv-1 else 'b')
        if k: boite(o,'beton',u0-.06,u1+.06,v0-.06,v1+.06,z-.16,z+.02)
        for ax,cc,ss,p,q in (('y',v0,-1,u0,u1),('y',v1,1,u0,u1),('x',u0,-1,v0,v1),('x',u1,1,v0,v1)):
            n=max(1,int((q-p)/3.4)); w=(q-p)/n; avant=cc==cf and ax==axe
            for i in range(n):
                t=p+w*(i+.5)
                if avant and i==n//2: baie(o,ax,cc,ss,t-.5,t+.5,z,z+2.1,'porte',po)
                elif R.random()<.88: l=R.choice([.6,.75]); baie(o,ax,cc,ss,t-l,t+l,z+1.0,z+2.15,det=pres)
        if k and not brut:                                                                   # balcon sur rue
            d=sorted((cf,cf+s*1.35)); q=(b0,b1,*d) if axe=='y' else (*d,b0,b1); boite(o,'beton',*q,z-.16,z); fr=cf+s*1.3; q=(b0,b1,fr-.05,fr+.05) if axe=='y' else (fr-.05,fr+.05,b0,b1); boite(o,m,*q,z,z+.9)
            for t in (b0+.15,(b0+b1)/2,b1-.15): q=(t-.12,t+.12,fr-.12,fr+.12) if axe=='y' else (fr-.12,fr+.12,t-.12,t+.12); boite(o,m,*q,SOL,z-.16)
    z=SOL+.25+niv*H
    if tp:                                                                                  # toit en bac alu à une pente
        q=[(u0-.5,v0-.6,z+.75),(u1+.5,v0-.6,z+.75),(u1+.5,v1+.6,z+.12),(u0-.5,v1+.6,z+.12)]; L=v1-v0+1.2; uv=[(u0,0),(u1+1,0),(u1+1,L),(u0,L)]; quad(o,'tole',q,(0,.07,1),uv); quad(o,'tole',[(a_,b_,c_-.02) for a_,b_,c_ in q],(0,-.07,-1),uv); boite(o,m,u0,u1,v0,v0+.15,z,z+.7,'b')
        for xx in (u0,u1-.15): quad(o,m,[(xx,v0,z),(xx,v1,z),(xx,v1,z+.17),(xx,v0,z+.7)],(-1,0,0),[(0,0),(4,0),(4,.1),(0,.35)]); quad(o,m,[(xx+.15,v0,z),(xx+.15,v1,z),(xx+.15,v1,z+.17),(xx+.15,v0,z+.7)],(1,0,0),[(0,0),(4,0),(4,.1),(0,.35)])
    else:
        boite(o,'beton',u0-.35,u1+.35,v0-.35,v1+.35,z-.02,z+.14)
        if brut:
            for px in (u0+.15,(u0+u1)/2,u1-.15):
                for py in (v0+.15,v1-.15): boite(o,'beton',px-.1,px+.1,py-.1,py+.1,z,z+.8); [tube(o,'rouille',(px+dx,py+dy,z+.8),(px+dx*1.3,py+dy*1.3,z+1.6),.008,.008,4) for dx,dy in ((-.06,-.06),(.06,.06),(-.06,.06),(.06,-.06))]
        else:
            for q in ((u0-.35,u1+.35,v0-.35,v0-.2),(u0-.35,u1+.35,v1+.2,v1+.35),(u0-.35,u0-.2,v0-.2,v1+.2),(u1+.2,u1+.35,v0-.2,v1+.2)): boite(o,m,*q,z+.14,z+.75,'b')
        if R.random()<.6: tx,ty=u0+1.4,v1-1.4; [boite(o,'beton',tx+dx-.08,tx+dx+.08,ty+dy-.08,ty+dy+.08,z,z+1.5) for dx in (-.5,.5) for dy in (-.5,.5)]; boite(o,'beton',tx-.65,tx+.65,ty-.65,ty+.65,z+1.5,z+1.62); citerne(o,tx,ty,z+1.62)
    if R.random()<.5: ax,ay={'n':((x0+x1)/2+3,y0+2.4),'s':((x0+x1)/2+3,y1-2.4),'o':(x0+2.4,(y0+y1)/2+4),'e':(x1-2.4,(y0+y1)/2+4)}[rue]; ARBRES.append((ax,ay,R.randrange(3),R.uniform(.45,.7)))
def boutique(o,x,y,s,i):                                                                    # échoppe en tôle face au boulevard, 3,0 x 2,4 m ; s = côté de la rue
    c=R.choice(['porte_bleu','porte_vert','enduit_saumon','enduit_bleu']); boite(o,c,x-1.2,x+1.2,y-1.5,y+1.5,SOL,2.35); f=x+s*1.2; u=sorted((f,f+s*.02)); boite(o,'vitre_sombre',*u,y-.9,y+.9,.75,1.75); u=sorted((f,f+s*.4)); boite(o,'bois',*u,y-1,y+1,.68,.74)
    quad(o,'tole',[(x-s*1.4,y-1.8,2.75),(x-s*1.4,y+1.8,2.75),(f+s*1.3,y+1.8,2.3),(f+s*1.3,y-1.8,2.3)],(s*.1,0,1),[(0,0),(3.6,0),(3.6,4),(0,4)]); quad(o,'tole',[(x-s*1.4,y-1.8,2.74),(x-s*1.4,y+1.8,2.74),(f+s*1.3,y+1.8,2.29),(f+s*1.3,y-1.8,2.29)],(-s*.1,0,-1),[(0,0),(3.6,0),(3.6,4),(0,4)])
    for k in (-1.7,1.7): tube(o,'bois',(f+s*1.2,y+k,SOL),(f+s*1.2,y+k,2.3),.035,.035,6)
    v=1-(i%6+1)*.125; p=[(f+s*1.33,y-1.5,2.0),(f+s*1.33,y+1.5,2.0),(f+s*1.33,y+1.5,2.42),(f+s*1.33,y-1.5,2.42)]; uv=[(0,v),(1,v),(1,v+.125),(0,v+.125)]; quad(o,'enseigne',p,(s,0,0),[uv[1],uv[0],uv[3],uv[2]] if s>0 else uv)
# ------------------------------------------------------------------ voirie : boulevard nord-sud à l'ouest (2 chaussées de 7,5 m, terre-plein de 5 m, contre-allées), rues en terre de 10 m
LIM=250; B0,B1=-66,-20; ax=(B0+B1)/2
for x0,x1 in ((ax-10,ax-2.5),(ax+2.5,ax+10)):
    for y in range(-LIM,LIM,50): boite('Voirie_%d'%((y+LIM)//100),'bitume',x0,x1,y,y+50,SOL-.1,SOL+.03,'bns')
    for y in range(-LIM,LIM,6): o='Voirie_%d'%((y+LIM)//100); xm=(x0+x1)/2; boite(o,'peinture_route',xm-.06,xm+.06,y,y+3,SOL+.03,SOL+.034,'bnsoe')
    for x in (x0+.2,x1-.2): [boite('Voirie_%d'%((y+LIM)//100),'peinture_route',x-.06,x+.06,y,y+50,SOL+.03,SOL+.034,'bnsoe') for y in range(-LIM,LIM,50)]
for y in range(-LIM,LIM,50):
    o='Voirie_%d'%((y+LIM)//100)
    for x in (ax-2.5,ax+2.35,ax-10.15,ax+10): boite(o,'beton',x,x+.15,y,y+50,SOL-.1,SOL+.17,'bns')
for y in range(-240,250,30): o='Voirie_%d'%((y+LIM)//100); tube(o,'alu',(ax,y,SOL),(ax,y,9),.09,.05); [boite(o,'alu',*sorted((ax,ax+s*2.2)),y-.03,y+.03,8.9,8.96) or boite(o,'alu',*sorted((ax+s*2.0,ax+s*2.7)),y-.14,y+.14,8.84,8.95) for s in (-1,1)]; LAMPES.append((ax,y))
for y in range(-225,250,22):
    if abs(y-12)>9: ARBRES.append((-24.5+R.uniform(-.5,.5),y+R.uniform(-2,2),R.randrange(3),R.uniform(.75,1.05)))
    ARBRES.append((-62+R.uniform(-.5,.5),y+7+R.uniform(-2,2),R.randrange(3),R.uniform(.75,1.05)))
for i in range(-6,7):                                                                       # ligne électrique, poteaux de béton
    y=i*38+4; o='Voirie_%d'%int((y+LIM)//100); boite(o,'beton',-22.12,-21.88,y-.09,y+.09,SOL,9); boite(o,'alu',-22.6,-21.4,y-.04,y+.04,8.6,8.68)
    for x in (-22.5,-22,-21.5):
        P=[(x,y+38*t,8.75-4*.55*t*(1-t)) for t in [k/6 for k in range(7)]]
        if i<6: [tube(o,'porte_noir',p,q,.012,.012,3) for p,q in zip(P,P[1:])]
i=0
for y in (-31,-23,24,33,58,66,-60): boutique('Boutiques',-22.2 if False else -27.5,y,-1,i); i+=1
for y in (-40,-12,-4,18,40,49): boutique('Boutiques',-60.5,y,1,i); i+=1
def ilot(x0,y0,nx,axeNS=True):                                                              # deux rangées dos à dos : 15 m de large, 20 m de profondeur
    for i in range(nx):
        for j,ru in ((0,'n'),(1,'s')): a,b=x0+i*15,y0+j*20; cx,cy=a+7.5,b+10; d=math.hypot(cx-5,cy-12); maison('Ilot_%d_%d'%(cx//60,cy//60),a,a+15,b,b+20,ru,d<95)
for x,n in ((-20,5),(65,5),(150,6)):                                                        # à l'est du boulevard
    for y in (-218,-168,-118,-68,50,100,150,200): ilot(x,y,n)
for x in (52,137): 
    for y in (0,) : ilot(x+13,y,5) if x==52 else ilot(150,y,6)
ilot(-20,-18-40-10+0,0)
for x,n in ((-141,5),(-226,5)):
    for y in (-218,-168,-118,-68,-18,32,82,132,182): ilot(x,y,n)
# ------------------------------------------------------------------ maillages
MAT={}
COUL=dict(enduit_ocre=(222,190,140),enduit_creme=(232,216,184),enduit_blanc=(232,229,220),enduit_saumon=(214,160,130),enduit_gris=(176,172,164),enduit_bleu=(98,126,160),porte_bleu=(44,82,132),porte_vert=(44,98,70),porte_brun=(98,62,40),porte_noir=(38,38,40),vitre_sombre=(24,30,36),alu=(176,178,180),plastique=(224,224,218),citerne=(28,30,34),peinture_route=(222,220,210),bois=(128,92,58),rouille=(120,70,44),parpaing=(150,144,135),bitume=(76,72,69),tole=(168,168,165),beton=(158,152,142),enseigne=(255,255,255))
def mat(n):
    if n in MAT: return MAT[n]
    m=MAT[n]=bpy.data.materials.new(n); m.use_nodes=True; b=m.node_tree.nodes['Principled BSDF']; b.inputs['Base Color'].default_value=[(v/255)**2.2 for v in COUL[n]]+[1]; b.inputs['Roughness'].default_value=.15 if n.startswith('vitre') else .8
    f={'parpaing':'parpaing','bitume':'bitume','tole':'tole','enseigne':'enseignes'}.get(n)
    if f: t=m.node_tree.nodes.new('ShaderNodeTexImage'); t.image=bpy.data.images.load(TX+f+'_couleur.png',check_existing=True); m.node_tree.links.new(t.outputs[0],b.inputs[0])
    return m
par={}
for (o,m),Q in T.items(): par.setdefault(o,[]).append((m,Q))
tri=0
for o,L in par.items():
    me=bpy.data.meshes.new(o); V=[]; F=[]; U=[]; I=[]
    for k,(m,Q) in enumerate(L):
        me.materials.append(mat(m))
        for q,uv in Q: F.append(tuple(range(len(V),len(V)+4))); V+=q; U+=uv; I.append(k)
    me.from_pydata(V,[],F); u=me.uv_layers.new(name='UVMap'); u.data.foreach_set('uv',[c for p in U for c in p]); me.polygons.foreach_set('material_index',I); ob=bpy.data.objects.new(o,me); bpy.context.scene.collection.objects.link(ob); tri+=2*len(F)
print('QUARTIER',len(par),'objets',tri,'triangles',len(ARBRES),'arbres; campus',2*sum(len(q) for m,q in par['Campus']),'plus gros',sorted(((2*sum(len(q) for m,q in L),o) for o,L in par.items()))[-3:])
json.dump(dict(arbres=[dict(x=x-13,z=5-y,v=v,e=e) for x,y,v,e in ARBRES],lampes=[dict(x=x-13,z=5-y) for x,y in LAMPES]),open(ICI+'/export/quartier.json','w'))
bpy.ops.wm.save_as_mainfile(filepath=ICI+'/quartier.blend'); bpy.ops.export_scene.fbx(filepath=ICI+'/export/quartier.fbx',object_types={'MESH'},apply_scale_options='FBX_SCALE_ALL',axis_forward='-Z',axis_up='Y',bake_anim=False)
