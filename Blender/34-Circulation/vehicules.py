"""Véhicules de rue vus de loin : berline (4,5 x 1,74 x 1,44 m), 4x4 (4,8 x 1,86 x 1,82 m), moto 110 cm3 (1,95 m) et son conducteur casqué. Formes génériques, aucune marque ; cotes : ordres de grandeur, hypothèses. Avant du véhicule vers +Y. LOD0, LOD1.
blender -b --python vehicules.py"""
import bpy, math
from mathutils import Vector as V
bpy.ops.wm.read_factory_settings(use_empty=True); COL=dict(carrosserie=(.55,.56,.58),glace=(.02,.025,.03),pneu=(.02,.02,.02),jante=(.45,.45,.47),phare=(.95,.93,.85),feu=(.45,.02,.02),plastique_noir=(.03,.03,.035),chrome=(.6,.6,.62),casque=(.6,.05,.04),veste=(.10,.16,.30),pantalon=(.06,.07,.09),peau=(.10,.05,.03),selle=(.03,.03,.03)); MM={}
def mat(n):
    if n not in MM: m=MM[n]=bpy.data.materials.new(n); m.use_nodes=True; b=m.node_tree.nodes['Principled BSDF']; b.inputs['Base Color'].default_value=(*COL[n],1); b.inputs['Roughness'].default_value={'carrosserie':.28,'glace':.08,'casque':.2,'chrome':.25}.get(n,.7); b.inputs['Metallic'].default_value={'chrome':1,'jante':.8}.get(n,0)
    return MM[n]
class M:
    def __init__(s): s.v=[];s.f=[];s.m=[]
    def face(s,p,m): i=len(s.v); s.v+=[V(q) for q in p]; s.f.append(tuple(range(i,i+len(p)))); s.m.append(m)
    def grille(s,L,m,ferme=True):                                                            # nappe entre anneaux ; m : matière ou fonction (i,j)
        n=len(L[0]); i0=len(s.v); [s.v.extend(V(q) for q in r) for r in L]
        for i in range(len(L)-1):
            for j in range(n if ferme else n-1): k=(j+1)%n; s.f.append((i0+i*n+j,i0+i*n+k,i0+(i+1)*n+k,i0+(i+1)*n+j)); s.m.append(m(i,j) if callable(m) else m)
    def bout(s,r,m): i=len(s.v); s.v+=[V(q) for q in r]; s.f.append(tuple(range(i,i+len(r)))); s.m.append(m)
    def tube(s,a,b,r0,r1,m,n=10):
        a,b=V(a),V(b); d=(b-a).normalized(); u=d.orthogonal().normalized(); w=d.cross(u); an=lambda c,r:[c+(u*math.cos(t)+w*math.sin(t))*r for t in [2*math.pi*i/n for i in range(n)]]; s.grille([an(a,r0),an(b,r1)],m); s.bout(an(a,r0),m); s.bout(an(b,r1),m)
    def boule(s,c,r,m,n=12,k=8):                                                             # r : rayon ou trois rayons
        r=(r,r,r) if not isinstance(r,tuple) else r; s.grille([[(c[0]+r[0]*math.sin(p)*math.cos(t),c[1]+r[1]*math.sin(p)*math.sin(t),c[2]+r[2]*math.cos(p)) for t in [2*math.pi*i/n for i in range(n)]] for p in [max(.02,min(math.pi-.02,math.pi*j/k)) for j in range(k+1)]],m)
    def boite(s,x0,x1,y0,y1,z0,z1,m): c=lambda x,y,z:(x,y,z); [s.face(q,m) for q in ([c(x0,y0,z0),c(x1,y0,z0),c(x1,y0,z1),c(x0,y0,z1)],[c(x0,y1,z0),c(x0,y1,z1),c(x1,y1,z1),c(x1,y1,z0)],[c(x0,y0,z0),c(x0,y0,z1),c(x0,y1,z1),c(x0,y1,z0)],[c(x1,y0,z0),c(x1,y1,z0),c(x1,y1,z1),c(x1,y0,z1)],[c(x0,y0,z1),c(x1,y0,z1),c(x1,y1,z1),c(x0,y1,z1)],[c(x0,y0,z0),c(x0,y1,z0),c(x1,y1,z0),c(x1,y0,z0)])]
    def roue(s,x,y,r,l,n,moto=False):
        T=[2*math.pi*i/n for i in range(n)]; an=lambda dx,q:[(x+dx,y+q*math.cos(t),r+q*math.sin(t)) for t in T]; s.grille([an(-l/2,r*(.80 if moto else .66)),an(-l/2,r*.94),an(-l*.3,r),an(l*.3,r),an(l/2,r*.94),an(l/2,r*(.80 if moto else .66))],'pneu')
        if moto: s.grille([an(-l/2,r*.8),an(l/2,r*.8)],'jante'); [s.tube((x,y,r),(x,y+r*.8*math.cos(t),r+r*.8*math.sin(t)),.008,.008,'jante',4) for t in T[::2]]; s.tube((x-l*.7,y,r),(x+l*.7,y,r),.05,.05,'jante',8)
        else: [s.bout(an(e*l*.42,r*.67),'jante') for e in (-1,1)]
    def objet(s,n,sub=0):
        me=bpy.data.meshes.new(n); me.from_pydata([tuple(q) for q in s.v],[],s.f); ns=list(dict.fromkeys(s.m)); [me.materials.append(mat(k)) for k in ns]; me.polygons.foreach_set('material_index',[ns.index(k) for k in s.m]); o=bpy.data.objects.new(n,me); bpy.context.scene.collection.objects.link(o); bpy.context.view_layer.objects.active=o; o.select_set(True)
        bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT'); bpy.ops.mesh.remove_doubles(threshold=.0004); bpy.ops.mesh.normals_make_consistent(inside=False); bpy.ops.object.mode_set(mode='OBJECT')
        me.polygons.foreach_set('use_smooth',[True]*len(me.polygons)); bpy.ops.object.shade_smooth_by_angle(angle=math.radians(38)); bpy.ops.object.convert(target='MESH'); o.select_set(False); print('VEHICULE',n,sum(len(p.vertices)-2 for p in o.data.polygons),'triangles'); return o
def interp(P,y):
    for (a,*p),(b,*q) in zip(P,P[1:]):
        if a<=y<=b: t=(y-a)/(b-a); return [u+(v-u)*t for u,v in zip(p,q)]
    return list(P[0][1:] if y<P[0][0] else P[-1][1:])
def voiture(n,lod,P,G,roues,r,lr,bas,vit):                                                    # P : y, demi-largeur, dessous, ceinture ; G : y, demi-largeur bas, demi-largeur haut, hauteur
    o=M(); Y=[P[0][0]+(P[-1][0]-P[0][0])*i/(34 if lod==0 else 14) for i in range((34 if lod==0 else 14)+1)]; L=[]
    for y in Y:
        w,z0,z1=interp(P,y); zc=z0+(z1-z0)*.55
        for ry in roues:                                                                     # passage de roue
            d=abs(y-ry)
            if d<r*1.14: z0=max(z0,r+math.sqrt((r*1.14)**2-d*d)*.98)
        zc=max(zc,z0+.02); L.append([(-w*.90,y,z0),(-w*.985,y,z0+.05*(z1-z0)),(-w,y,zc),(-w*.975,y,z1-.05),(-w*.88,y,z1),(0,y,z1+.025),(w*.88,y,z1),(w*.975,y,z1-.05),(w,y,zc),(w*.985,y,z0+.05*(z1-z0)),(w*.90,y,z0)])
    o.grille(L,'carrosserie',False); o.bout(L[0],'carrosserie'); o.bout(L[-1],'carrosserie'); w=max(p[1] for p in P); o.boite(-w*.80,w*.80,P[0][0]+.12,P[-1][0]-.12,bas,bas+.32,'plastique_noir')
    K=[[(-a,y,z0),(-b*1.0,y,z0+(h-z0)*.86),(-b*.86,y,h),(0,y,h+.02),(b*.86,y,h),(b,y,z0+(h-z0)*.86),(a,y,z0)] for y,a,b,z0,h in G]; nk=len(K)-1
    o.grille(K,lambda i,j:'glace' if (i in (0,nk-1) and 0<j<5) or (j in (0,5) and i not in vit) else 'carrosserie',False)
    for ry in roues: [o.roue(e*(w-lr/2-.01),ry,r,lr,20 if lod==0 else 10) for e in (-1,1)]
    ya,yb=P[-1][0],P[0][0]; wa,za0,za1=interp(P,ya-.1); wb,zb0,zb1=interp(P,yb+.1)
    for e in (-1,1): o.boite(*sorted((e*wa*.58,e*wa*.93)),ya-.16,ya+.008,za1-.21,za1-.07,'phare'); o.boite(*sorted((e*wb*.66,e*wb*.95)),yb-.008,yb+.14,zb1-.26,zb1-.08,'feu')
    o.boite(-wa*.5,wa*.5,ya-.1,ya+.01,za1-.22,za1-.10,'plastique_noir'); o.boite(-wa*.94,wa*.94,ya-.14,ya+.03,za0+.04,za0+.17,'plastique_noir'); o.boite(-wb*.94,wb*.94,yb-.03,yb+.14,zb0+.04,zb0+.17,'plastique_noir'); o.boite(-.26,.26,ya-.05,ya+.036,za0+.2,za0+.31,'phare'); o.boite(-.26,.26,yb-.036,yb+.05,zb0+.24,zb0+.35,'phare')
    if lod==0: [o.boite(*sorted((e*(w-.02),e*(w+.17))),G[1][0]-.1 if False else G[-2][0]+.12,G[-2][0]+.24,G[0][3]+.02,G[0][3]+.17,'plastique_noir') for e in (-1,1)]
    return o.objet(f'{n}_LOD{lod}')
def moto(lod):
    o=M(); n=18 if lod==0 else 9; k=10 if lod==0 else 6; r=.285; o.roue(0,.62,r,.075,n,True); o.roue(0,-.62,r,.085,n,True); t=lambda a,b,r0,r1,m:o.tube(a,b,r0,r1,m,k)
    for e in (-1,1): t((e*.07,.62,r),(e*.07,.40,.86),.02,.024,'chrome'); t((e*.09,-.62,r),(e*.10,-.42,.66),.025,.025,'chrome'); t((e*.02,.36,.98),(e*.32,.28,1.03),.013,.013,'plastique_noir'); t((e*.31,.283,1.028),(e*.40,.26,1.03),.02,.02,'selle'); t((e*.27,.30,1.03),(e*.31,.34,1.17),.006,.006,'chrome'); o.boule((e*.33,.345,1.21),(.055,.012,.036),'plastique_noir',k,5)
    o.grille([[(x*w,y,z+h*q) for x,q in ((-1,0),(-1.1,.5),(-.7,1),(.7,1),(1.1,.5),(1,0))] for y,z,w,h in ((-.92,.70,.05,.09),(-.70,.62,.11,.17),(-.30,.50,.12,.24),(.02,.36,.11,.24),(.26,.44,.10,.36),(.42,.74,.09,.26),(.50,.86,.06,.10))],'carrosserie'); o.boule((0,.44,.95),(.11,.10,.12),'carrosserie',k,6); o.boule((0,.525,.94),(.075,.04,.075),'phare',k,6)
    o.grille([[(x*w,y,z+h*q) for x,q in ((-1,0),(-1,.7),(-.6,1),(.6,1),(1,.7),(1,0))] for y,z,w,h in ((-.78,.80,.10,.07),(-.45,.76,.13,.08),(-.05,.72,.12,.08),(.10,.72,.07,.05))],'selle'); o.boite(-.07,.07,-.965,-.90,.70,.79,'feu'); o.boite(-.09,.09,-.955,-.945,.50,.62,'phare'); t((0,-.05,.30),(0,.14,.40),.12,.10,'chrome'); t((.13,-.05,.28),(.14,-.80,.36),.03,.045,'chrome'); o.boite(-.24,.24,.02,.07,.30,.325,'plastique_noir')
    for y0,y1 in ((.35,.90),(-.90,-.38)): o.grille([[(x,(y0+y1)/2+(r+.045)*math.cos(a),r+(r+.045)*math.sin(a)) for x in (-.055,.055)] for a in [math.radians(q) for q in range(25,156,26)]],'carrosserie',False)
    # conducteur : assis, bras tendus vers le guidon, casque intégral
    b=lambda c,r_,m:o.boule(c,r_,m,n if n<13 else 14,8 if lod==0 else 5); o.grille([[(rx*math.cos(a),y+ry*math.sin(a),z) for a in [2*math.pi*i/n for i in range(n)]] for y,z,rx,ry in ((-.25,.78,.13,.11),(-.25,.86,.175,.135),(-.24,1.00,.160,.115),(-.20,1.16,.185,.125),(-.16,1.30,.205,.12),(-.145,1.37,.16,.09),(-.14,1.41,.07,.07))],lambda i,j:'pantalon' if i<1 else 'veste'); t((0,-.14,1.38),(0,-.12,1.47),.058,.055,'peau')
    b((0,-.10,1.575),(.128,.150,.142),'casque'); o.grille([[(.131*math.sin(a),-.10+.153*math.cos(a),z) for a in [math.radians(q) for q in range(-72,73,18)]] for z in (1.535,1.575,1.625)],'glace',False)
    for e in (-1,1): t((e*.18,-.155,1.32),(e*.265,.00,1.13),.056,.046,'veste'); b((e*.265,.00,1.13),.047,'veste'); t((e*.265,.00,1.13),(e*.345,.245,1.05),.045,.034,'veste'); b((e*.35,.265,1.045),(.04,.05,.035),'peau'); b((e*.18,-.155,1.32),.062,'veste'); b((e*.10,-.22,.83),.088,'pantalon'); t((e*.10,-.22,.83),(e*.165,.16,.72),.085,.062,'pantalon'); b((e*.165,.16,.72),.063,'pantalon'); t((e*.165,.16,.72),(e*.17,.02,.40),.060,.045,'pantalon'); o.grille([[(e*.17+x*.045,y,.33+z) for x,z in ((-1,0),(-1,h),(0,h+.02),(1,h),(1,0))] for y,h in ((-.06,.07),(.04,.08),(.12,.05),(.17,.03))],'selle')
    return o.objet(f'Moto_LOD{lod}')
B=[(-2.25,.70,.42,.80),(-2.05,.82,.30,.97),(-1.4,.865,.24,1.00),(0,.87,.22,.95),(1.0,.87,.22,.93),(1.75,.84,.24,.80),(2.12,.76,.30,.69),(2.25,.62,.40,.62)]; Q=[(-1.72,.74,.66,.97,.99),(-1.02,.77,.60,.96,1.40),(-.32,.78,.61,.95,1.442),(-.22,.78,.61,.95,1.444),(.42,.78,.60,.94,1.40),(1.20,.76,.68,.91,.93)]
W=[(-2.40,.80,.50,1.02),(-2.25,.90,.40,1.12),(-1.4,.93,.34,1.13),(0,.93,.32,1.11),(1.2,.93,.32,1.09),(2.0,.90,.36,1.03),(2.32,.82,.44,.92),(2.40,.70,.52,.82)]; U=[(-2.26,.84,.72,1.11,1.14),(-2.02,.85,.70,1.11,1.76),(-1.18,.86,.71,1.105,1.80),(-1.08,.86,.71,1.105,1.805),(-.18,.86,.71,1.10,1.82),(-.08,.86,.71,1.10,1.818),(.38,.86,.70,1.09,1.77),(1.02,.84,.76,1.08,1.10)]
for l in (0,1): voiture('Berline',l,B,Q,(-1.32,1.36),.315,.20,.20,(2,)); voiture('Quatre_quatre',l,W,U,(-1.42,1.46),.385,.25,.30,(2,4)); moto(l)
E='E:/IST_Network_Lab/Blender/34-Circulation/'; bpy.ops.wm.save_as_mainfile(filepath=E+'vehicules.blend'); bpy.ops.export_scene.fbx(filepath=E+'export/vehicules.fbx',object_types={'MESH'},apply_scale_options='FBX_SCALE_ALL',axis_forward='-Z',axis_up='Y',bake_anim=False,mesh_smooth_type='FACE')
S=bpy.context.scene
for o in bpy.data.objects: o.hide_render='LOD1' in o.name; o.location.x={'B':-2.6,'Q':0,'M':2.3}[o.name[0]]
g=bpy.data.meshes.new('s'); g.from_pydata([(-20,-20,0),(20,-20,0),(20,20,0),(-20,20,0)],[],[(0,1,2,3)]); S.collection.objects.link(bpy.data.objects.new('s',g)); l=bpy.data.lights.new('l','SUN'); l.energy=3; o=bpy.data.objects.new('l',l); o.rotation_euler=(.8,.2,.6); S.collection.objects.link(o); w=bpy.data.worlds.new('w'); S.world=w; w.use_nodes=True; w.node_tree.nodes['Background'].inputs[0].default_value=(.6,.75,.95,1)
S.render.engine=[e for e in ('BLENDER_EEVEE_NEXT','BLENDER_EEVEE') if e in S.render.bl_rna.properties['engine'].enum_items][0]; S.eevee.taa_render_samples=24; S.render.resolution_x,S.render.resolution_y=1280,560; c=bpy.data.cameras.new('c'); c.lens=40; co=bpy.data.objects.new('c',c); S.collection.objects.link(co); S.camera=co; S.render.image_settings.file_format='JPEG'
for n,p in (('avant',(4.6,7.5,2.2)),('arriere',(-6.5,-7,2.4))): co.location=p; co.rotation_euler=(V((-.2,0,.7))-V(p)).to_track_quat('-Z','Y').to_euler(); S.render.filepath='E:/IST_Network_Lab/Rendus/34-Circulation/'+n+'.jpg'; bpy.ops.render.render(write_still=True)
