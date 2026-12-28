import bpy, math, sys, os
from mathutils import Vector
ICI=os.path.dirname(bpy.data.filepath); OUT='E:/IST_Network_Lab/Rendus/26-Baie-APC-AR3100/'; TX='E:/IST_Network_Lab/Textures/26-Baie-APC-AR3100/'; os.makedirs(OUT,exist_ok=True)
S=bpy.context.scene; S.render.engine='CYCLES'; S.cycles.samples=48; S.cycles.use_denoising=True; S.cycles.transparent_max_bounces=24; S.render.resolution_x=900; S.render.resolution_y=1200; S.view_settings.view_transform='AgX'
p=bpy.context.preferences.addons['cycles'].preferences
for t in ('OPTIX','CUDA'):
    try: p.compute_device_type=t; p.get_devices(); [setattr(d,'use',True) for d in p.devices]; S.cycles.device='GPU'; break
    except Exception: pass
w=bpy.data.worlds.new('w'); S.world=w; w.use_nodes=True; w.node_tree.nodes['Background'].inputs[0].default_value=(.75,.78,.82,1); w.node_tree.nodes['Background'].inputs[1].default_value=.55
def tex(m,f,alpha,uv,nc=False):
    m.use_nodes=True; q=m.node_tree; b=next(x for x in q.nodes if x.type=='BSDF_PRINCIPLED'); t=q.nodes.new('ShaderNodeTexImage'); t.image=bpy.data.images.load(TX+f); q.links.new(t.outputs[0],b.inputs['Base Color'])
    if alpha: q.links.new(t.outputs[1],b.inputs['Alpha'])
    b.inputs['Roughness'].default_value=.55; return q,b,t
for n,f in (('Perforation','perforation.png'),('Numeros','numeros.png'),('Plaque','plaque.png')): tex(bpy.data.materials[n],f,True,'palette')
q,b,t=tex(bpy.data.materials['Baie_opaque'],'baie_couleur.png',False,'palette'); t.interpolation='Closest'; k=q.nodes.new('ShaderNodeTexImage'); k.image=bpy.data.images.load(TX+'baie_masque.png'); k.image.colorspace_settings.name='Non-Color'; k.interpolation='Closest'; s=q.nodes.new('ShaderNodeSeparateColor'); q.links.new(k.outputs[0],s.inputs[0]); q.links.new(s.outputs[0],b.inputs['Metallic'])
me=bpy.data.meshes.new('sol'); me.from_pydata([(-6,-6,0),(6,-6,0),(6,6,0),(-6,6,0)],[],[(0,1,2,3)]); o=bpy.data.objects.new('sol',me); S.collection.objects.link(o)
for l,e,z in (((-2.2,-2.6,3.2),260,2),((2.6,-1.8,2.2),120,1.5),((1.5,3,3),160,2)):
    d=bpy.data.lights.new('a','AREA'); d.energy=e; d.size=z; a=bpy.data.objects.new('a',d); S.collection.objects.link(a); a.location=l; a.rotation_euler=(Vector((0,0,1))-Vector(l)).to_track_quat('-Z','Y').to_euler()
c=bpy.data.cameras.new('c'); cam=bpy.data.objects.new('c',c); S.collection.objects.link(cam); S.camera=cam
def vue(n,pos,vers,f,lod=0,cache=()):
    for o in bpy.data.objects:
        if '_LOD' in o.name: o.hide_render=not o.name.endswith(f'LOD{lod}') or any(o.name.startswith(x) for x in cache)
    cam.location=pos; cam.rotation_euler=(Vector(vers)-Vector(pos)).to_track_quat('-Z','Y').to_euler(); c.lens=f; S.render.filepath=OUT+n+'.png'; bpy.ops.render.render(write_still=True); print('RENDU',n)
AV=('Porte_avant','Perfo_avant','Plaque'); AR=('Porte_arriere','Perfo_arriere')
vue('photo',(-1.7,-3.3,1.75),(0,0,.98),50); vue('ouverte',(-1.5,-3.2,1.6),(0,0,.98),50,0,AV); vue('arriere',(1.7,3.3,1.75),(0,0,.98),50); vue('montant',(-.02,-1.05,1.42),(.23,-.44,1.3),60,0,AV); vue('perforation',(-.05,-.95,1.72),(0,-.53,1.62),60); vue('toit',(-1.2,-1.6,2.9),(0,0,1.95),50); vue('photo_lod1',(-1.7,-3.3,1.75),(0,0,.98),50,1); vue('photo_lod2',(-1.7,-3.3,1.75),(0,0,.98),50,2)
