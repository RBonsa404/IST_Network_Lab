"""Trois rendus d'un appareil. Arguments : dossier, json {images:{objet:png}, vues:[[nom,pos,vers,focale]]} en mm."""
import bpy, os, sys, json
from mathutils import Vector
A=sys.argv[sys.argv.index('--')+1:]; D=A[0]; G=json.loads(open(A[1],encoding='utf8').read()); OUT='E:/IST_Network_Lab/Rendus/'+D+'/'; os.makedirs(OUT,exist_ok=True); S=bpy.context.scene; S.render.engine='CYCLES'; S.cycles.samples=48; S.cycles.use_denoising=True; S.render.resolution_x=1200; S.render.resolution_y=800; S.view_settings.view_transform='AgX'
for n,i in G['images'].items():
    m=bpy.data.materials.new(n); m.use_nodes=True; q=m.node_tree; b=next(x for x in q.nodes if x.type=='BSDF_PRINCIPLED'); t=q.nodes.new('ShaderNodeTexImage'); t.image=bpy.data.images.load(f'E:/IST_Network_Lab/Textures/{D}/{i}.png'); q.links.new(t.outputs[0],b.inputs['Base Color']); q.links.new(t.outputs[1],b.inputs['Alpha']); o=bpy.data.objects[n]; o.data.materials.clear(); o.data.materials.append(m)
w=bpy.data.worlds.new('w'); S.world=w; w.use_nodes=True; w.node_tree.nodes['Background'].inputs[0].default_value=(.8,.83,.88,1); w.node_tree.nodes['Background'].inputs[1].default_value=.7
z=min((o.matrix_world@Vector(c)).z for o in bpy.data.objects if o.type=='MESH' for c in o.bound_box)-.0003; me=bpy.data.meshes.new('sol'); me.from_pydata([(-3,-3,z),(3,-3,z),(3,3,z),(-3,3,z)],[],[(0,1,2,3)]); o=bpy.data.objects.new('sol',me); S.collection.objects.link(o)
for l,e in (((-.7,-1,1),38),((.8,.9,1),28)): d=bpy.data.lights.new('a','AREA'); d.energy=e; d.size=.7; a=bpy.data.objects.new('a',d); S.collection.objects.link(a); a.location=l; a.rotation_euler=(-Vector(l)).to_track_quat('-Z','Y').to_euler()
c=bpy.data.cameras.new('c'); c.clip_start=.005; cam=bpy.data.objects.new('c',c); S.collection.objects.link(cam); S.camera=cam
for n,pos,v,f in G['vues']: pos=Vector(pos)*.001; v=Vector(v)*.001; cam.location=pos; cam.rotation_euler=(v-pos).to_track_quat('-Z','Y').to_euler(); c.lens=f; S.render.filepath=OUT+n+'.png'; bpy.ops.render.render(write_still=True)
