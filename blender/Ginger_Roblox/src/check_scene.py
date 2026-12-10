import bpy, os
sc = bpy.context.scene
print('WORLD', sc.world and sc.world.name, 'LIGHTS', [o.name for o in bpy.data.objects if o.type=='LIGHT'], 'CAM', sc.camera and sc.camera.name)
sc.render.resolution_x, sc.render.resolution_y = 480, 400
sc.render.filepath = os.path.join(os.path.dirname(bpy.data.filepath), 'renders', 'scene_check.png')
bpy.ops.render.render(write_still=True)
