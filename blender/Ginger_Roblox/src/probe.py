import bpy
props = bpy.ops.export_scene.gltf.get_rna_type().properties
for p in props:
    if any(k in p.identifier for k in ("color","anim","action","nla","skin","bake","yup","apply","merge","export_def","optimize","force_sampling","frame")):
        e = [i.identifier for i in p.enum_items] if p.type=='ENUM' else ''
        print(p.identifier, p.type, getattr(p,'default',None), e)
try:
    bpy.context.scene.render.engine='XX'
except TypeError as ex: print(ex)
