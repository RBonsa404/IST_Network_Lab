import bpy, os
from mathutils import Vector
OUT='E:/IST_Network_Lab/Rendus/27-Module-SFP-GLC-T/'; os.makedirs(OUT,exist_ok=True); S=bpy.context.scene; S.render.engine='CYCLES'; S.cycles.samples=64; S.cycles.use_denoising=True; S.render.resolution_x=1200; S.render.resolution_y=800; S.view_settings.view_transform='AgX'
m=bpy.data.objects['Deco_etiquette'].data.materials[0]; m.use_nodes=True; q=m.node_tree; b=next(x for x in q.nodes if x.type=='BSDF_PRINCIPLED'); t=q.nodes.new('ShaderNodeTexImage'); t.image=bpy.data.images.load('E:/IST_Network_Lab/Textures/27-Module-SFP-GLC-T/etiquette_sfp.png'); q.links.new(t.outputs[0],b.inputs['Base Color'])
w=bpy.data.worlds.new('w'); S.world=w; w.use_nodes=True; w.node_tree.nodes['Background'].inputs[0].default_value=(.8,.83,.88,1); w.node_tree.nodes['Background'].inputs[1].default_value=.7
me=bpy.data.meshes.new('sol'); me.from_pydata([(-1,-1,-.0029),(1,-1,-.0029),(1,1,-.0029),(-1,1,-.0029)],[],[(0,1,2,3)]); o=bpy.data.objects.new('sol',me); S.collection.objects.link(o)
for l,e,z in (((-.15,-.2,.25),2.2,.15),((.2,.1,.2),1.4,.12)): d=bpy.data.lights.new('a','AREA'); d.energy=e; d.size=z; a=bpy.data.objects.new('a',d); S.collection.objects.link(a); a.location=l; a.rotation_euler=(-Vector(l)).to_track_quat('-Z','Y').to_euler()
c=bpy.data.cameras.new('c'); c.clip_start=.001; cam=bpy.data.objects.new('c',c); S.collection.objects.link(cam); S.camera=cam
for n,pos,v,f in (('photo',(-.075,-.10,.075),(0,.008,.004),62),('face',(.012,-.09,.022),(0,-.02,.004),85),('dessous',(.07,.10,.05),(0,.012,.004),60)): cam.location=pos; cam.rotation_euler=(Vector(v)-Vector(pos)).to_track_quat('-Z','Y').to_euler(); c.lens=f; S.render.filepath=OUT+n+'.png'; bpy.ops.render.render(write_still=True)
