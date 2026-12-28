"""Trois arbres de rue (port du caïlcédrat et du neem : fût court, houppier rond et dense), 8 à 10 m à l'échelle 1 (hypothèse). Tronc et branches en tubes, feuillage en cartes. LOD0, LOD1."""
import bpy, math, random
from mathutils import Vector, Matrix
S='E:/IST_Network_Lab/Blender/21-Quartier/export/arbres.fbx'; bpy.ops.wm.read_factory_settings(use_empty=True); me_=bpy.data.materials.new('ecorce'); mf=bpy.data.materials.new('feuillage'); MA={n:bpy.data.materials.new(n) for n in ('flamboyant','palme','bougainvillier','fleurs')}
def arbre(n,gr,haut,fut,ray,fleur=None):
    R=random.Random(gr); br=[]; bouts=[]; cen=Vector((0,0,fut+(haut-fut)*.5)); rz=(haut-fut)*.5
    def pousse(p,d,l,r,k):
        q=p
        for i in range(3): d=(d+Vector((R.gauss(0,.12),R.gauss(0,.12),R.gauss(.03,.08)))).normalized(); q2=q+d*l/3; br.append((q,q2,r*(1-.12*i),r*(1-.12*(i+1)),k)); q=q2; bouts.append((q,d)) if k>=2 else None
        if k>=4 or r<.012: return
        for i in range(R.choice([3,4]) if k==0 else R.choice([2,3])):
            a=2*math.pi*(i+R.random()*.6)/3; t=d.orthogonal().normalized(); t=Matrix.Rotation(a,3,d)@t; e=R.uniform(.5,.95); pousse(q,(d*math.cos(e)+t*math.sin(e)).normalized(),l*R.uniform(.62,.8),r*.62,k+1)
    pousse(Vector((0,0,-.2)),Vector((0,0,1)),fut+.2,.2,0)
    m=max(math.hypot(b[0].x,b[0].y) for b in bouts); mz=max(b[0].z for b in bouts); f=lambda p:Vector((p.x*(ray/m if p.z>fut else 1+(ray/m-1)*max(0,p.z/fut)**3),p.y*(ray/m if p.z>fut else 1+(ray/m-1)*max(0,p.z/fut)**3),p.z if p.z<fut else fut+(p.z-fut)*(haut-.5-fut)/(mz-fut)))
    for lod,(sg,nb,tc) in enumerate(((8,2.3,1.05),(5,.40,2.3))):
        V=[];F=[];U=[];I=[];N=[]
        for a,b,r0,r1,k in br:
            if lod and k>2: continue
            a,b=f(a),f(b); d=(b-a).normalized(); u=d.orthogonal().normalized(); w=d.cross(u); L=(b-a).length; ns=max(3,sg-k)
            for i in range(ns):
                t0,t1=2*math.pi*i/ns,2*math.pi*(i+1)/ns; c=lambda t:u*math.cos(t)+w*math.sin(t); F.append(tuple(range(len(V),len(V)+4))); V+=[a+c(t0)*r0,a+c(t1)*r0,b+c(t1)*r1,b+c(t0)*r1]; N+=[c(t0),c(t1),c(t1),c(t0)]; U+=[(i/ns,0),((i+1)/ns,0),((i+1)/ns,L),(i/ns,L)]; I.append(0)
        R2=random.Random(gr+lod)
        for p,d in bouts*(4 if lod==0 else 1):
            if R2.random()>nb*620/len(bouts)/(4 if lod==0 else 1): continue
            p=f(p)+Vector((R2.gauss(0,.42),R2.gauss(0,.42),R2.gauss(0,.3))); rose=bool(fleur) and p.z>fut+(haut-fut)*.38 and R2.random()<.72; s=tc*R2.uniform(.75,1.2)/2*(.62 if rose else 1); no=Vector((R2.gauss(0,1),R2.gauss(0,1),R2.gauss(.5,.8))).normalized(); u=no.orthogonal().normalized(); u=Matrix.Rotation(R2.uniform(0,6.3),3,no)@u; w=no.cross(u); F.append(tuple(range(len(V),len(V)+4))); Q=[p-u*s-w*s,p+u*s-w*s,p+u*s+w*s,p-u*s+w*s]; V+=Q; U+=[(0,0),(1,0),(1,1),(0,1)]; I.append(2 if rose else 1); N+=[Vector(((q.x-cen.x)/ray,(q.y-cen.y)/ray,(q.z-cen.z)/rz+.25)).normalized() for q in Q]
        me=bpy.data.meshes.new(n); me.from_pydata(V,[],F); me.materials.append(me_); me.materials.append(mf); me.materials.append(MA[fleur]) if fleur else None; u=me.uv_layers.new(name='UVMap'); u.data.foreach_set('uv',[c for p in U for c in p]); me.polygons.foreach_set('material_index',I); me.polygons.foreach_set('use_smooth',[True]*len(F)); me.normals_split_custom_set([tuple(x) for x in N]); o=bpy.data.objects.new(f'{n}_LOD{lod}',me); bpy.context.scene.collection.objects.link(o); print('ARBRE',o.name,2*len(F),'triangles',sum(I),'cartes')
arbre('Arbre_0',3,9.5,2.9,4.2); arbre('Arbre_1',8,8.4,2.6,4.6); arbre('Arbre_2',15,10.2,3.1,3.7)
arbre('Arbre_3',21,6.6,2.3,4.4,'flamboyant')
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
bpy.ops.wm.save_as_mainfile(filepath='E:/IST_Network_Lab/Blender/21-Quartier/arbres.blend'); bpy.ops.export_scene.fbx(filepath=S,object_types={'MESH'},apply_scale_options='FBX_SCALE_ALL',axis_forward='-Z',axis_up='Y',bake_anim=False,mesh_smooth_type='OFF')
