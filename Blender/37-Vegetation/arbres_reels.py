"""Trois arbres de rue (port du caïlcédrat et du neem : fût court, houppier rond et dense), 8 à 10 m à l'échelle 1 (hypothèse). Tronc et branches en tubes, feuillage en cartes. LOD0, LOD1."""
import bpy, math, random
from mathutils import Vector, Matrix
S='E:/IST_Network_Lab/Blender/37-Vegetation/arbres.fbx'; bpy.ops.wm.read_factory_settings(use_empty=True); me_=bpy.data.materials.new('ecorce'); mf=bpy.data.materials.new('feuillage'); MA={n:bpy.data.materials.new(n) for n in ('flamboyant','palme','bougainvillier','fleurs')}
import numpy as np
P='E:/IST_Network_Lab/Telechargements/polyhaven/jacaranda_tree/jacaranda_tree.gltf'; CACHE='E:/IST_Network_Lab/Blender/37-Vegetation/squelette.npz'; import os
mt=bpy.data.materials.new('tronc'); mb=bpy.data.materials.new('branche')
def squelette():
    """Tronc et branches du jacaranda scanné, allégés en deux niveaux, et la place réelle de ses touffes de feuilles."""
    if os.path.exists(CACHE): return np.load(CACHE)
    bpy.ops.import_scene.gltf(filepath=P); o=[x for x in bpy.context.scene.objects if x.type=='MESH'][0]; bpy.context.view_layer.objects.active=o; o.select_set(True); bpy.ops.object.transform_apply(); me=o.data; n=len(me.polygons); mi=np.empty(n,'i'); me.polygons.foreach_get('material_index',mi); ce=np.empty(n*3,'f'); me.polygons.foreach_get('center',ce); ce=ce.reshape(-1,3); f=ce[mi==2]; out={}
    g=np.floor(f/.55).astype(int); u,inv,co=np.unique(g,axis=0,return_inverse=True,return_counts=True); inv=inv.ravel(); c=np.stack([np.bincount(inv,f[:,k])/co for k in range(3)],1); out['touffes']=c; out['nb']=co
    import bmesh, heapq
    bm=bmesh.new(); bm.from_mesh(me); bmesh.ops.delete(bm,geom=[q for q in bm.faces if q.material_index!=1],context='FACES'); bmesh.ops.remove_doubles(bm,verts=bm.verts,dist=.0005); m2=bpy.data.meshes.new('t'); bm.to_mesh(m2); bm.free()
    for l,cible in enumerate((3200,800)):
        ob=bpy.data.objects.new('t'+str(l),m2.copy()); bpy.context.scene.collection.objects.link(ob); mo=ob.modifiers.new('d','DECIMATE'); mo.ratio=min(1,cible/len(m2.polygons)); mo.use_collapse_triangulate=True; r=ob.evaluated_get(bpy.context.evaluated_depsgraph_get()).to_mesh(); q=len(r.polygons); vi=np.empty(q*3,'i'); r.loops.foreach_get('vertex_index',vi); vv=np.empty(len(r.vertices)*3,'f'); r.vertices.foreach_get('co',vv); nn=np.empty(len(r.vertices)*3,'f'); r.vertices.foreach_get('normal',nn); uv=np.empty(q*6,'f'); r.uv_layers[0].data.foreach_get('uv',uv); print('LOD t',l,q)
        out[f't{l}v'],out[f't{l}f'],out[f't{l}n'],out[f't{l}u']=vv.reshape(-1,3),vi.reshape(-1,3),nn.reshape(-1,3),uv.reshape(-1,2)
    # chaque branche devient une ligne de 6 points avec son épaisseur
    bm=bmesh.new(); bm.from_mesh(me); bmesh.ops.delete(bm,geom=[q for q in bm.faces if q.material_index!=0],context='FACES'); bmesh.ops.remove_doubles(bm,verts=bm.verts,dist=.0005); vu=set(); L=[]; n_=0; tailles=[]
    for v in bm.verts:
        if v in vu: continue
        pile=[v]; vu.add(v); ile=[]
        while pile:
            w=pile.pop(); ile.append(w)
            for e in w.link_edges:
                x=e.other_vert(w)
                if x not in vu: vu.add(x); pile.append(x)
        n_+=1; c=np.array([tuple(q.co) for q in ile]); lo=float(np.linalg.norm(np.ptp(c,axis=0)))
        tailles.append(lo)
        if lo<.45 or lo>4 or len(ile)<12: continue
        k=int(np.argmax(np.linalg.norm(c-c.mean(0),axis=1))); D={ile[k]:0.}; tas=[(0.,0,ile[k])]; j=1
        while tas:
            d,_,w=heapq.heappop(tas)
            if d>D[w]: continue
            for e in w.link_edges:
                x=e.other_vert(w); nd_=d+(x.co-w.co).length
                if nd_<D.get(x,1e9): D[x]=nd_; heapq.heappush(tas,(nd_,j,x)); j+=1
        g=np.array([D.get(q,0) for q in ile]); b_=np.minimum((g/g.max()*6).astype(int),5); ligne=[]
        for i in range(6):
            q=c[b_==i]
            if len(q)>2: m=q.mean(0); ax=np.linalg.svd(q-m,full_matrices=False)[2][0]; h=(q-m)-np.outer((q-m)@ax,ax); ligne.append([*m,min(float(np.median(np.linalg.norm(h,axis=1))),.022*lo)])
        if len(ligne)>3: L.append((lo,ligne+[ligne[-1]]*(6-len(ligne))))
    bm.free(); L.sort(key=lambda q:-q[0]*np.mean([p[3] for p in q[1]])); print('PART tailles',np.percentile(tailles,[50,90,97,99,99.9,100]).round(2)); print('PART branches',n_,'gardées',len(L)); out['branches']=np.array([q[1] for q in L])
    for x in list(bpy.data.objects): bpy.data.objects.remove(x)
    np.savez_compressed(CACHE,**out); return np.load(CACHE)
Q=squelette(); T=Q['touffes']; bas,sommet=float(np.percentile(T[:,2],1)),float(T[:,2].max()); large=float(np.percentile(np.hypot(T[:,0],T[:,1]),97))
def arbre(n,gr,haut,fut,ray,fleur=None,plat=1,cartes=1500,tour=0):
    ca,sa=math.cos(tour),math.sin(tour)
    def pl(p): # du scan à l'arbre voulu : tronc jusqu'à fut, houppier de rayon ray
        p=np.atleast_2d(p); z=p[:,2]; k=ray/large; g=k*np.clip(.55+.45*z/bas,.55,1); zz=np.where(z<bas,z/bas*fut,fut+(z-bas)/(sommet-bas)*(haut-fut-.35)); x,y=p[:,0]*g,p[:,1]*g; return np.stack([x*ca-y*sa,x*sa+y*ca,zz],1)
    cen=np.array([0,0,fut+(haut-fut)*.45]); demi=np.array([ray,ray,(haut-fut)*.55]); t=pl(T)
    for lod,(nc,tc) in enumerate(((cartes,.98),(cartes//4,1.75))):
        V=[];F=[];U=[];N=[];I=[]
        for part,mat in (('t',0),):
            v=pl(Q[f'{part}{lod}v']); nn=Q[f'{part}{lod}n']; nn=np.stack([nn[:,0]*ca-nn[:,1]*sa,nn[:,0]*sa+nn[:,1]*ca,nn[:,2]],1); f=Q[f'{part}{lod}f']; uv=Q[f'{part}{lod}u']; b=len(V)
            for i,tri in enumerate(f): V+=[Vector(v[a]) for a in tri]; N+=[tuple(nn[a]) for a in tri]; U+=[tuple(uv[i*3+a]) for a in range(3)]; F.append((b+i*3,b+i*3+1,b+i*3+2)); I.append(mat)
        ns=4 if lod==0 else 3
        for li in Q['branches'][:(230 if lod==0 else 60)]:
            pts=[Vector(x) for x in pl(li[:,:3])]; ra=li[:,3]*ray/large*1.15; no_=[Vector((0,0,1))]*0; anneaux=[]; lon=0
            for i in range(0,6,1 if lod==0 else 5):
                d=(pts[min(5,i+1)]-pts[max(0,i-1)]); d=d.normalized() if d.length>1e-5 else Vector((0,0,1)); u=d.orthogonal().normalized() if not anneaux else (anneaux[-1][1]-d*anneaux[-1][1].dot(d)).normalized(); lon+=0 if not anneaux else (pts[i]-anneaux[-1][0]).length; anneaux.append((pts[i],u,d.cross(u),max(.006,ra[i]),lon))
            for (p0,u0,w0,r0,l0),(p1,u1,w1,r1,l1) in zip(anneaux,anneaux[1:]):
                for i in range(ns):
                    t0,t1=2*math.pi*i/ns,2*math.pi*(i+1)/ns; c0=lambda t:u0*math.cos(t)+w0*math.sin(t); c1=lambda t:u1*math.cos(t)+w1*math.sin(t); b=len(V); F.append((b,b+1,b+2,b+3)); V+=[p0+c0(t0)*r0,p0+c0(t1)*r0,p1+c1(t1)*r1,p1+c1(t0)*r1]; N+=[tuple(c0(t0)),tuple(c0(t1)),tuple(c1(t1)),tuple(c1(t0))]; U+=[(i/ns,l0),((i+1)/ns,l0),((i+1)/ns,l1),(i/ns,l1)]; I.append(1)
        rg=np.random.default_rng(gr+lod); w=np.sqrt(Q['nb'].astype(float)); idx=rg.choice(len(t),nc,replace=len(t)<nc,p=w/w.sum()); R2=random.Random(gr+lod)
        for q in idx:
            p=Vector(t[q])+Vector((R2.gauss(0,.12),R2.gauss(0,.12),R2.gauss(0,.10))); h=(p.z-fut)/(haut-fut); rose=bool(fleur) and h>.42 and R2.random()<.62; s=tc*R2.uniform(.75,1.2)/2; no=Vector((R2.gauss(0,.8),R2.gauss(0,.8),R2.gauss(.75,.5))).normalized(); u=Matrix.Rotation(R2.uniform(0,6.3),3,no)@no.orthogonal().normalized(); w_=no.cross(u); b=len(V); F.append((b,b+1,b+2,b+3)); K=[p-u*s-w_*s,p+u*s-w_*s,p+u*s+w_*s,p-u*s+w_*s]; V+=K; U+=[(0,0),(1,0),(1,1),(0,1)]; I.append(3 if rose else 2); N+=[tuple(Vector(((k.x-cen[0])/demi[0],(k.y-cen[1])/demi[1],(k.z-cen[2])/demi[2]+.25)).normalized()) for k in K]
        me=bpy.data.meshes.new(n); me.from_pydata(V,[],F); [me.materials.append(m) for m in ([mt,me_,mf]+([MA[fleur]] if fleur else []))]; ul=me.uv_layers.new(name='UVMap'); ul.data.foreach_set('uv',[c for p in U for c in p]); me.polygons.foreach_set('material_index',I); me.polygons.foreach_set('use_smooth',[True]*len(F)); me.normals_split_custom_set(N); o=bpy.data.objects.new(f'{n}_LOD{lod}',me); bpy.context.scene.collection.objects.link(o); print('ARBRE',o.name,sum(len(f)-2 for f in F),'triangles',nc,'cartes')
arbre('Arbre_0',3,9.5,2.7,4.6); arbre('Arbre_1',8,8.4,2.4,4.8,tour=2.1); arbre('Arbre_2',15,10.2,3.0,4.1,tour=4.0)
arbre('Arbre_3',21,6.8,2.6,5.0,'flamboyant',tour=1.1,cartes=1400)
def maille(n,lod,V,F,U,N,I,mats):
    me=bpy.data.meshes.new(n); me.from_pydata(V,[],F); [me.materials.append(m) for m in mats]; u=me.uv_layers.new(name='UVMap'); u.data.foreach_set('uv',[c for p in U for c in p]); me.polygons.foreach_set('material_index',I); me.polygons.foreach_set('use_smooth',[True]*len(F)); me.normals_split_custom_set([tuple(x) for x in N]); o=bpy.data.objects.new(f'{n}_LOD{lod}',me); bpy.context.scene.collection.objects.link(o); print('ARBRE',o.name,2*len(F),'triangles')
def palmier(n,gr,haut):                                                                     # palmier royal : stipe gris lisse un peu renflé, une vingtaine de palmes arquées
    for lod,(ns,np_,sg) in enumerate(((12,22,6),(6,13,3))):
        R=random.Random(gr); V=[];F=[];U=[];N=[];I=[]; H=[(-.2,.27),(.5,.24),(haut*.45,.26),(haut*.85,.17),(haut,.13)]
        for (z0,r0),(z1,r1) in zip(H,H[1:]):
            for i in range(ns):
                c=lambda t:Vector((math.cos(t),math.sin(t),0)); t0,t1=2*math.pi*i/ns,2*math.pi*(i+1)/ns; F.append(tuple(range(len(V),len(V)+4))); V+=[c(t0)*r0+Vector((0,0,z0)),c(t1)*r0+Vector((0,0,z0)),c(t1)*r1+Vector((0,0,z1)),c(t0)*r1+Vector((0,0,z1))]; N+=[c(t0),c(t1),c(t1),c(t0)]; U+=[(i/ns,z0),((i+1)/ns,z0),((i+1)/ns,z1),(i/ns,z1)]; I.append(0)
        for k in range(np_):
            a=2.4*k+R.uniform(-.2,.2); e=1.25-1.75*k/np_; L=R.uniform(2.7,3.4); la=.62; q=Vector((0,0,haut-.05)); h=Vector((math.cos(a),math.sin(a),0)); w=Vector((-math.sin(a),math.cos(a),0)); P=[]
            for i in range(sg+1): P.append((q.copy(),e)); q+=(h*math.cos(e)+Vector((0,0,1))*math.sin(e))*L/sg; e-=1.35/sg
            for i in range(sg):
                (p0,e0),(p1,e1)=P[i],P[i+1]; F.append(tuple(range(len(V),len(V)+4))); V+=[p0-w*la,p0+w*la,p1+w*la,p1-w*la]; U+=[(0,i/sg),(1,i/sg),(1,(i+1)/sg),(0,(i+1)/sg)]; I.append(1); no=lambda e:(Vector((0,0,1))*math.cos(e)-h*math.sin(e)+Vector((0,0,.35))).normalized(); N+=[no(e0),no(e0),no(e1),no(e1)]
        maille(n,lod,V,F,U,N,I,[me_,MA['palme']])
def buisson(n,gr,rx,ry,h,nb,t,m,droit=False):
    for lod,(q,g) in enumerate(((1,1),(.36,1.6))):
        R=random.Random(gr); V=[];F=[];U=[];N=[];I=[]
        for _ in range(int(nb*q)):
            a=R.uniform(0,6.283); b=R.uniform(.35,1); z=0 if droit else h*(.12+.82*R.random()); f=1 if droit else math.sqrt(max(.08,1-(z/h-.42)**2*2.6)); p=Vector((math.cos(a)*rx*b*f,math.sin(a)*ry*b*f,z)); s=t*g*R.uniform(.8,1.2)/2; c=R.uniform(0,6.283)
            if droit: u_=Vector((math.cos(c),math.sin(c),0)); w=Vector((R.uniform(-.15,.15),R.uniform(-.15,.15),1)).normalized(); K=[p-u_*s,p+u_*s,p+u_*s+w*h*g**.4*R.uniform(.8,1.1),p-u_*s+w*h*g**.4]
            else: no=Vector((R.gauss(0,1),R.gauss(0,1),R.gauss(.4,.8))).normalized(); u_=Matrix.Rotation(c,3,no)@no.orthogonal().normalized(); w=no.cross(u_); K=[p-u_*s-w*s,p+u_*s-w*s,p+u_*s+w*s,p-u_*s+w*s]
            F.append(tuple(range(len(V),len(V)+4))); V+=K; U+=[(0,0),(1,0),(1,1),(0,1)]; I.append(0); N+=[Vector((k.x/rx,k.y/ry,k.z/h+.3)).normalized() for k in K]
        maille(n,lod,V,F,U,N,I,[MA[m]])
palmier('Arbre_4',5,7.2); buisson('Arbre_5',9,1.0,.8,1.7,170,.52,'bougainvillier'); buisson('Arbre_6',12,.55,.28,.42,34,.34,'fleurs',True)
bpy.ops.wm.save_as_mainfile(filepath='E:/IST_Network_Lab/Blender/37-Vegetation/arbres.blend'); bpy.ops.export_scene.fbx(filepath=S,object_types={'MESH'},apply_scale_options='FBX_SCALE_ALL',axis_forward='-Z',axis_up='Y',bake_anim=False,mesh_smooth_type='OFF')
