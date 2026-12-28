"""Mobilier et plantes d'intérieur scannés (Poly Haven, CC0), allégés en deux niveaux de détail, une seule matière par modèle quand c'est possible."""
import bpy, sys, glob, os, json, shutil
import numpy as np
P='E:/IST_Network_Lab/Telechargements/polyhaven/'; T='E:/IST_Network_Lab/Textures/38-Mobilier-salles/'; S='E:/IST_Network_Lab/Blender/38-Mobilier-salles/'
BUD=json.loads(sys.argv[-1]); bpy.ops.wm.read_factory_settings(use_empty=True); fiche={}
for slug,v_ in BUD.items():
    b0,b1=v_[:2]; VAR=v_[2] if len(v_)>2 else ''
    f=glob.glob(P+slug+'/*.gltf'); 
    if not f: print('ABSENT',slug); continue
    avant=set(bpy.data.objects); bpy.ops.import_scene.gltf(filepath=f[0]); os_=[o for o in bpy.data.objects if o not in avant and o.type=='MESH']; tous=[o for o in bpy.data.objects if o not in avant]
    # un seul exemplaire si le fichier présente des variantes côte à côte
    bpy.ops.object.select_all(action='DESELECT'); [o.select_set(True) for o in os_]; bpy.context.view_layer.objects.active=os_[0]; bpy.ops.object.make_single_user(object=True,obdata=True); bpy.ops.object.parent_clear(type='CLEAR_KEEP_TRANSFORM'); bpy.ops.object.transform_apply(); print('PIECES',slug,[(o.name.replace(slug,''),len(o.data.polygons)) for o in os_])
    if VAR: # plusieurs plants dans le fichier : on ne garde que celui choisi
        pire=[x for x in os_ if not x.name.endswith(VAR)]; os_=[x for x in os_ if x.name.endswith(VAR)]; [bpy.data.objects.remove(x) for x in pire]
    if len(os_)>1: # le budget va surtout aux feuilles, pas aux cailloux
        w=[len(x.data.polygons)**.5*(.35 if 'pebble' in x.name or 'dirt' in x.name or 'soil' in x.name else 1.6 if 'lea' in x.name else 1) for x in os_]
        for x,k in zip(os_,w):
            c=2.0*b0*k/sum(w); n=len(x.data.polygons)
            if n>c: mo=x.modifiers.new('d','DECIMATE'); mo.ratio=c/n; bpy.ops.object.select_all(action='DESELECT'); x.select_set(True); bpy.context.view_layer.objects.active=x; bpy.ops.object.modifier_apply(modifier='d')
        [x.select_set(True) for x in os_]; bpy.context.view_layer.objects.active=os_[0]; bpy.ops.object.join()
    o=bpy.context.view_layer.objects.active; me=o.data; co=np.empty(len(me.vertices)*3,'f'); me.vertices.foreach_get('co',co); co=co.reshape(-1,3); mi,ma=co.min(0),co.max(0); d=np.array([(mi[0]+ma[0])/2,(mi[1]+ma[1])/2,mi[2]]); me.vertices.foreach_set('co',(co-d).ravel()); me.update(); tri=sum(len(p.vertices)-2 for p in me.polygons)
    mats=[]
    for i,m in enumerate(me.materials):
        n=slug if len(me.materials)==1 else f'{slug}_{i}'; im={}
        if m and m.use_nodes:
            for l in m.node_tree.links:
                if l.to_node.type=='BSDF_PRINCIPLED' or l.to_node.type in('NORMAL_MAP','SEPARATE_COLOR','MIX','MATH'):
                    x=l.from_node
                    if x.type=='TEX_IMAGE' and x.image: im.setdefault(l.to_socket.name,bpy.path.abspath(x.image.filepath))
        m.name=n; mats.append((n,im,m.blend_method if hasattr(m,'blend_method') else ''))
    o.name=slug+'_LOD0'; me.name=slug
    for l,b in ((0,b0),(1,b1)):
        q=o if l==0 else o.copy()
        if l: q.data=orig.copy(); bpy.context.scene.collection.objects.link(q); q.name=slug+'_LOD1'
        else: orig=me.copy()
        if tri>b:
            mo=q.modifiers.new('d','DECIMATE'); mo.ratio=b/tri; mo.use_collapse_triangulate=True; bpy.ops.object.select_all(action='DESELECT'); q.select_set(True); bpy.context.view_layer.objects.active=q; bpy.ops.object.modifier_apply(modifier='d')
        print('MEUBLE',q.name,tri,'->',sum(len(p.vertices)-2 for p in q.data.polygons))
    fiche[slug]={'taille':[round(float(v),3) for v in ma-mi],'mats':mats}; bpy.ops.object.select_all(action='DESELECT'); bpy.data.objects[slug+'_LOD0'].select_set(True); bpy.data.objects[slug+'_LOD1'].select_set(True); bpy.ops.export_scene.fbx(filepath=S+slug+'.fbx',use_selection=True,object_types={'MESH'},apply_scale_options='FBX_SCALE_ALL',axis_forward='-Z',axis_up='Y',bake_anim=False); print('FICHE',slug,json.dumps(fiche[slug]))
    for x in list(bpy.data.objects): bpy.data.objects.remove(x)
