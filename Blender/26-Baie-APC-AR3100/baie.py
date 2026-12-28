"""Baie APC NetShelter SX AR3100, 42U, 600 x 1070 x 1991 mm, d'après le manuel 990-2183F (figure ns0609b, tableau p. 21). Cotes en mm.
Origine au sol, au milieu. X vers la droite vu de l'avant, avant vers -Y, Z vers le haut. Unity : (-x, z, -y).
Sourcé : encombrement, 42U, 69 % d'ouverture, surfaces perforées (593 018 et 669 276 mm²), 60,96 mm entre porte et montant. Mesuré sur la figure : traverses, poignée, serrures, plaque. Hypothèse : profils pliés, galbe de 24 mm, bas de l'U1 à 85 mm, 736,6 mm entre montants."""
import bpy, bmesh, math, os, json
from mathutils import Vector, Matrix
ICI=os.path.dirname(os.path.abspath(__file__)); MM=.001; bpy.ops.wm.read_factory_settings(use_empty=True); sc=bpy.context.scene
W,D,H=600,1070,1991; U=44.45; Z1=85; YA=-444.0; YR=YA+736.6; PX=460; PXR=259.6; PH=42*U
OP=bpy.data.materials.new('Baie_opaque'); PE=bpy.data.materials.new('Perforation'); NU=bpy.data.materials.new('Numeros'); PL=bpy.data.materials.new('Plaque'); TW,TH=8*5*math.sqrt(.9069/.69),4*5*math.sqrt(3*.9069/.69)
NOIR,PLAST,ACIER,FOND,CAOUT,GRIS=range(6); PI={}; ok=True
def V(n,b,t): global ok; ok=ok and b; print('BAIE',n,t,'OK' if b else 'ECART')
class G:
    def __init__(s): s.b=bmesh.new(); s.u=s.b.loops.layers.uv.new('palette'); s.g=s.b.loops.layers.uv.new('grain')
    def face(s,pts,case,uv=None,n=None):
        P=[Vector(p) for p in pts]; nn=(P[1]-P[0]).cross(P[2]-P[0])
        if n is not None and nn.dot(Vector(n))<0: P=P[::-1]; uv=uv[::-1] if uv else None; nn=-nn
        f=s.b.faces.new([s.b.verts.new(p*MM) for p in P]); ax=max(range(3),key=lambda i:abs(nn[i])); a,c=[i for i in range(3) if i!=ax]
        for i,l in enumerate(f.loops): l[s.u].uv=uv[i] if uv else ((case+.5)/16,.5); l[s.g].uv=(P[i][a]/4,P[i][c]/4)
        return f
    def boite(s,x0,x1,y0,y1,z0,z1,case=NOIR,ch=0,sauf=()):
        """pavé, arêtes chanfreinées de ch"""
        c=((x0+x1)/2,(y0+y1)/2,(z0+z1)/2); h=((x1-x0)/2,(y1-y0)/2,(z1-z0)/2); ch=min(ch,*(v*.45 for v in h))
        P=lambda sx,sy,sz,k:tuple(c[i]+(sx,sy,sz)[i]*(h[i]-(0 if i==k else ch)) for i in range(3))
        for k in range(3):
            i,j=[q for q in range(3) if q!=k]
            for s_ in (-1,1):
                if (k,s_) in sauf: continue
                q=[]
                for a,b in ((-1,-1),(1,-1),(1,1),(-1,1)): t=[0,0,0]; t[k]=s_; t[i]=a; t[j]=b; q.append(P(*t,k))
                n=[0,0,0]; n[k]=s_; s.face(q,case,n=n)
        if ch:
            for k in range(3):                                                             # douze arêtes puis huit coins
                i,j=[q for q in range(3) if q!=k]
                for a in (-1,1):
                    for b in (-1,1):
                        q=[]
                        for w,f_ in ((-1,i),(1,i),(1,j),(-1,j)): t=[0,0,0]; t[k]=w; t[i]=a; t[j]=b; q.append(P(*t,f_))
                        n=[0,0,0]; n[i]=a; n[j]=b; s.face(q,case,n=n)
            for t in ((a,b,e) for a in (-1,1) for b in (-1,1) for e in (-1,1)): s.face([P(*t,k) for k in range(3)],case,n=t)
    def tole(s,o,eu,ev,u0,u1,v0,v1,ep,trous,case=NOIR,chants=True,dos=True):
        """tôle percée de rectangles ; o origine, eu ev axes, épaisseur ep derrière la face (sens -n)"""
        o,eu,ev=Vector(o),Vector(eu),Vector(ev); n=eu.cross(ev); X=lambda u,v,e=0:tuple(o+eu*u+ev*v-n*e); E=sorted({v0,v1,*[t[2] for t in trous],*[t[3] for t in trous]})
        def quads(a,b,c,d):
            s.face([X(a,c),X(b,c),X(b,d),X(a,d)],case,n=n)
            if dos: s.face([X(a,c,ep),X(b,c,ep),X(b,d,ep),X(a,d,ep)],case,n=-n)
        prec=None; deb=E[0]
        for a,b in zip(E,E[1:]):
            q=sorted((t[0],t[1]) for t in trous if t[2]<=a and t[3]>=b); L=[]; x=u0
            for p0,p1 in q: L.append((x,p0)); x=p1
            L.append((x,u1)); L=[t for t in L if t[1]-t[0]>1e-6]
            if prec is not None and L!=prec: [quads(*t,deb,a) for t in prec]; deb=a
            prec=L
        [quads(*t,deb,E[-1]) for t in prec]
        if chants:
            for t,sg in [((u0,u1,v0,v1),1)]+[(t,-1) for t in trous]:
                a,b,c,d=t
                for p,q,m_ in (((a,c),(b,c),-ev),((a,d),(b,d),ev),((a,c),(a,d),-eu),((b,c),(b,d),eu)): s.face([X(*p),X(*q),X(*q,ep),X(*p,ep)],case,n=m_*sg)
    def cyl(s,c,r,l,axe,case,n=20,r2=None):
        r2=r if r2 is None else r2; i,j=[q for q in range(3) if q!=axe]; A=[]
        for e,rr in ((-1,r),(1,r2)):
            q=[]
            for k in range(n): t=list(c); t[axe]+=e*l/2; t[i]+=rr*math.cos(2*math.pi*k/n); t[j]+=rr*math.sin(2*math.pi*k/n); q.append(tuple(t))
            A.append(q); m_=[0,0,0]; m_[axe]=e; s.face(q,case,n=m_)
        for k in range(n):
            m_=[0,0,0]; m_[i]=math.cos(2*math.pi*(k+.5)/n); m_[j]=math.sin(2*math.pi*(k+.5)/n); s.face([A[0][k],A[0][(k+1)%n],A[1][(k+1)%n],A[1][k]],case,n=m_)
    def fin(s,nom,m=OP,lisse=35):
        bmesh.ops.remove_doubles(s.b,verts=s.b.verts,dist=2e-6); me=bpy.data.meshes.new(nom); bmesh.ops.triangulate(s.b,faces=[f for f in s.b.faces if len(f.verts)>4]); s.b.to_mesh(me); s.b.free(); me.materials.append(m); o=bpy.data.objects.new(nom,me); sc.collection.objects.link(o); me.shade_smooth(); me.set_sharp_from_angle(angle=math.radians(lisse)); w=o.modifiers.new('w','WEIGHTED_NORMAL'); w.keep_sharp=True; return o
def miroir(f): [f(s) for s in (-1,1)]
def px(g,s,a,b,*r,**k): g.boite(*sorted((s*a,s*b)),*r,**k)
YF0,YF1=-505,510; ZB=40; ZT=1975                                                           # ossature : de la porte avant aux portes arrière
def caisse(l):
    g=G(); c=[1.2,0,0][l]
    for s in (-1,1):
        for y0,y1 in ((YF0,YF0+50),(YF1-50,YF1)): px(g,s,246,284,y0,y1,ZB,ZT,ch=c)                    # poteaux
        for z0,z1 in ((ZB,ZB+90),(985,1075),(ZT-100,ZT)):
            px(g,s,262 if l<2 else 250,284,YF0+50,YF1-50,z0,z1,ch=c)
            if l==0:
                for z in (z0+20,z1-20): px(g,s,246,262,YF0+50,YF1-50,z-3,z+3)                        # plis de la traverse
                g.tole((s*262.05,0,0),(0,-s,0),(0,0,1),*sorted((-s*(YF0+50),-s*(YF1-50))),(z0+z1)/2-6,(z0+z1)/2+6,1.2,[],case=ACIER,chants=False,dos=False)
        for k,(z0,z1) in enumerate(((ZB+4,1012),(1016,ZT-2))):                                       # panneaux latéraux et serrures
            px(g,s,285,299.4,YF0+3,YF1-3,z0,z1,ch=[2,0,0][l])
            if l<2: px(g,s,299.4,W/2,-16,16,z1-105,z1-45,PLAST); 
            if l==0: g.cyl((s*300,0,z1-88),8,1.2,0,ACIER,16); px(g,s,299.5,300.3,-9,9,z1-70,z1-52,FOND)
        for y in (YF0+75,YF1-75):
            if l<2:
                x=s*215; g.boite(x-24,x+24,y-24,y+24,34,ZB,ACIER); [g.boite(x+q-1.5,x+q+1.5,y-14,y+20,14,34,ACIER) for q in (-15,15)]; g.cyl((x,y+4,22),22,24,0,CAOUT,[24,12][l])
                g.cyl((s*262,y-48 if y<0 else y+48,12),20,6,2,ACIER,[20,10][l]); g.cyl((s*262,y-48 if y<0 else y+48,27),6,30,2,ACIER,[12,6][l])
    for y0,y1 in ((YF0,YF0+45),(YF1-45,YF1)): g.boite(-246,246,y0,y1,ZB,ZB+45,ch=c); g.boite(-246,246,y0,y1,ZT-45,ZT,ch=c)
    T=[]                                                                                               # toit : quatre passages à balais, deux rangs de lumières
    if l<2:
        for s in (-1,1):
            for y in (-300,230): T.append((s*225-45,s*225+45,y-85,y+85))
    if l==0: T+=[(s*120-7,s*120+7,y-3,y+3) for s in (-1,1) for y in range(-460,480,40)]+[(s*225-7,s*225+7,y-3,y+3) for s in (-1,1) for y in (-470,-430,-10,30,370,410,450)]
    g.tole((0,0,H),(1,0,0),(0,1,0),-W/2,W/2,YF0-1,YF1,1.5,T,dos=l<2)
    for a,b,q in ((-W/2,W/2,((YF0-1,YF0+.5),(YF1-1.5,YF1))),): [g.boite(a,b,*y,ZT+1,H-1.5) for y in q]
    miroir(lambda s: px(g,s,W/2-1.5,W/2,YF0,YF1,ZT+1,H-1.5))
    for t in T[:4]:
        g.boite(t[0],t[1],(t[2]+t[3])/2-85,(t[2]+t[3])/2+85,H-9,H-7,FOND)
        if l==0:
            for k in range(34): y=t[2]+2.5+k*5; [g.boite(a,b,y-1.8,y+1.8,H-6,H-4,FOND,sauf=((2,-1),)) for a,b in ((t[0],t[0]+44.2),(t[0]+45.8,t[1]))]     # poils
    return g.fin(f'Caisse_LOD{l}')
def montants(l):
    g=G(); tr=[(q*U+z-4.75,q*U+z+4.75) for q in range(42) for z in (6.35,22.225,38.1)]                     # EIA-310 : 15,875 - 15,875 - 12,7
    for s in (-1,1):
        for y,f in ((YA,1),(YR,-1)):                                                              # f : sens de l'âme, vers l'intérieur de la baie
            a,b=224.8,243; eu=(f,0,0); T=[(*sorted((s*f*227.8,s*f*237.3)),*t) for t in tr] if l<2 else []
            g.tole((0,y,Z1),eu,(0,0,1),*sorted((s*f*a,s*f*b)),0,PH,2,T,chants=l==0,dos=l==0)
            y0,y1=sorted((y,y+f*78)); px(g,s,b-2,b,y0,y1,Z1,Z1+PH); px(g,s,b-16,b,*sorted((y+f*76,y+f*78)),Z1,Z1+PH)
            if l==0:
                for z in (ZB+45,1030,ZT-50): g.cyl((s*240,y+f*38,z),6,3,0,ACIER,12); px(g,s,238.5,241,*sorted((y+f*20,y+f*56)),z-40,z-28,GRIS)
        T=[(e+a,e+b,z+c,z+d) for e in (0,) for z in [k*310+60 for k in range(6)] for a,b,c,d in ((-32,32,0,105),(-16,16,140,190),(-44,-32,150,185),(32,44,150,185))] if l==0 else []   # goulotte 0U arrière
        g.tole((s*243,390,Z1),(0,-s,0) if s<0 else (0,-1,0),(0,0,1),-52,52,0,PH-10,1.5,T,chants=False)
        for y in (338,442): px(g,s,222,243,y-.8,y+.8,Z1,Z1+PH-10)
    return g.fin(f'Montants_LOD{l}')
def numeros(l):
    g=G()
    for s in (-1,1):
        for y,f in ((YA,1),(YR,-1)):
            for u in range(42):
                z=Z1+u*U+22.225; x0,x1=sorted((s*237.7,s*242.7)); c,r=u%7,u//7; ua,ub,va,vb=c/7,(c+1)/7,1-(r+1)/6,1-r/6
                if f<0: x0,x1=x1,x0                                                           # se lit depuis le côté équipé
                g.face([(x0,y-f*.12,z-2.9),(x1,y-f*.12,z-2.9),(x1,y-f*.12,z+2.9),(x0,y-f*.12,z+2.9)],0,[(ua,va),(ub,va),(ub,vb),(ua,vb)],n=(0,-f,0))
    return g.fin(f'Numeros_LOD{l}',NU)
def galbe(x): return -535+24*(x/298)**2                                                     # face avant de la porte
def arc(g,x0,x1,z0,z1,n,case,uv=False,e=0,sens=-1):
    X=[x0+(x1-x0)*k/n for k in range(n+1)]
    for a,b in zip(X,X[1:]): g.face([(a,galbe(a)+e,z0),(b,galbe(b)+e,z0),(b,galbe(b)+e,z1),(a,galbe(a)+e,z1)],case,[(a/TW,z0/TH),(b/TW,z0/TH),(b/TW,z1/TH),(a/TW,z1/TH)] if uv else None,n=(0,sens,0))
def porte_av(l):
    n=[18,10,6][l]; m=max(1,n//6); z0,z1=ZB+6,ZT+8; p0,p1=Z1,Z1+PH; g=G(); q=PX/2
    for e,s_ in ((0,-1),(1.5,1)):
        for a,b,k in ((-298,-q,m),(q,298,m)): arc(g,a,b,z0,z1,k,NOIR,e=e,sens=s_)
        for a,b in ((z0,p0),(p1,z1)): arc(g,-q,q,a,b,n,NOIR,e=e,sens=s_)
    X=[-298+596*k/n for k in range(n+1)]
    for a,b in zip(X,X[1:]):
        for z,s_ in ((z0,-1),(z1,1)): g.face([(a,galbe(a),z),(b,galbe(b),z),(b,YF0-1.5,z),(a,YF0-1.5,z)],NOIR,n=(0,0,s_))
    miroir(lambda s: g.boite(*sorted((s*297,s*298)),-511,YF0-1.5,z0,z1))
    if l<2:
        miroir(lambda s: px(g,s,q,q+4,-520,YF0-1.5,p0,p1)); yh=galbe(263); g.boite(248,278,yh-3,yh+3,930,1100,PLAST,ch=[3,0][l]); g.boite(254,272,yh-7,yh-2.5,965,1090,NOIR,ch=[2,0][l]); g.cyl((263,yh-3.6,948),7,1.5,1,ACIER,[20,10][l])
        for z in (330,1010,1690): g.cyl((-292,-508,z),5,60,2,ACIER,[12,6][l])
    a=g.fin(f'Porte_avant_LOD{l}'); g=G(); arc(g,-q,q,p0,p1,n,FOND,uv=l<2,e=.7)
    if l<2: arc(g,-q,q,p0,p1,n,FOND,uv=True,e=.8,sens=1)
    return a,g.fin(f'Perfo_avant_LOD{l}',PE if l<2 else OP)
def porte_ar(l,s):
    g=G(); z0,z1=ZB+6,ZT+8; x0,x1=(s*1.0,s*298); a,b=sorted((x0,x1)); c=s*149.5; T=[(-c-PXR/2,-c+PXR/2,Z1,Z1+PH)]; g.tole((0,535,0),(-1,0,0),(0,0,1),-b,-a,z0,z1,1.5,T)
    for x in (a,b-1.2): g.boite(x,x+1.2,YF1+1.5,533.5,z0,z1)
    for z in (z0,z1-1.2): g.boite(a,b,YF1+1.5,533.5,z,z+1.2)
    if l<2:
        if s>0: g.boite(8,17.5,533,541,930,1100,PLAST,ch=[2,0][l]) if False else g.boite(3,17,534,D/2+.1,930,1100,PLAST)
        for z in (330,1690): g.cyl((s*292,513,z),4,50,2,ACIER,[12,6][l])
    nom='gauche' if s<0 else 'droite'; o=g.fin(f'Porte_arriere_{nom}_LOD{l}'); g=G()
    for y,sg in ((534.4,1),(534.2,-1))[:2 if l<2 else 1]: g.face([(c-PXR/2,y,Z1),(c+PXR/2,y,Z1),(c+PXR/2,y,Z1+PH),(c-PXR/2,y,Z1+PH)],FOND,[(u/TW,v/TH) for u,v in ((0,0),(PXR,0),(PXR,PH),(0,PH))] if l<2 else None,n=(0,sg,0))
    return o,g.fin(f'Perfo_arriere_{nom}_LOD{l}',PE if l<2 else OP)
def plaque(l):
    g=G(); x,z=-18,1650; y=galbe(x)-1.6
    if l<2: g.face([(x-35,y,z-24),(x+35,y,z-24),(x+35,y,z+24),(x-35,y,z+24)],0,[(0,0),(1,0),(1,1),(0,1)],n=(0,-1,0)); return g.fin(f'Plaque_LOD{l}',PL)
    g.b.free(); return None
L=[]
for l in range(3): L+=[caisse(l),montants(l),numeros(l) if l<1 else None,*porte_av(l),*porte_ar(l,-1),*porte_ar(l,1),plaque(l)]
L=[o for o in L if o]; bpy.context.view_layer.update(); dg=bpy.context.evaluated_depsgraph_get()
for o in L: me=bpy.data.meshes.new_from_object(o.evaluated_get(dg)); o.modifiers.clear(); o.data=me
for l in range(3): n=sum(sum(len(p.vertices)-2 for p in o.data.polygons) for o in L if o.name.endswith(f'LOD{l}')); V(f'triangles LOD{l}',n<(45000,9000,900)[l],n)
P=[v.co for o in L if o.name.endswith('LOD0') for v in o.data.vertices]; d=[(max(p[i] for p in P)-min(p[i] for p in P))*1000 for i in range(3)]; V('largeur',abs(d[0]-W)<1.3,f'{d[0]:.2f} pour 600'); V('profondeur',abs(d[1]-D)<4,f'{d[1]:.2f} pour 1070'); V('hauteur',abs(d[2]-H)<.5 and abs(min(p[2] for p in P))<.0005,f'{d[2]:.2f} pour 1991')
V('jeu porte et montant',abs(YA-YF0-60.96)<.1,f'{YA-YF0:.1f} mm entre montant et dos de porte, 60,96 attendus'); V('surface avant',abs(PX*PH*.69-593018)<2500,f'{PX*PH*.69:.0f} mm² pour 593 018'); V('surface arrière',abs(2*PXR*PH*.69-669276)<2500,f'{2*PXR*PH*.69:.0f} mm² pour 669 276'); V('sommet des U',Z1+PH<ZT-20,f'{Z1+PH:.1f} mm')
json.dump(dict(u1=Z1,u=U,avant=YA,arriere=YR,trous=232.55,charniere_avant=[-292,-508],charniere_arriere=[292,513]),open(ICI+'/export/baie.json','w'))
bpy.ops.wm.save_as_mainfile(filepath=ICI+'/baie.blend'); bpy.ops.object.select_all(action='SELECT')
bpy.ops.export_scene.fbx(filepath=ICI+'/export/Baie_AR3100.fbx',use_selection=True,apply_unit_scale=True,apply_scale_options='FBX_SCALE_UNITS',axis_forward='-Z',axis_up='Y',bake_space_transform=True,object_types={'MESH'},bake_anim=False,mesh_smooth_type='OFF'); print('CONTROLE baie','OK' if ok else 'ECART')
