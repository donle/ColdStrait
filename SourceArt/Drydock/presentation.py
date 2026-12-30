"""Produce stills directly from the saved NorthCape.blend. Never modifies the source file."""
import bpy,sys,math
from pathlib import Path
from mathutils import Vector as V,Matrix as M
sc=bpy.context.scene
out=Path(sys.argv[sys.argv.index('--')+1])
out.mkdir(exist_ok=True,parents=True)
cam=sc.camera
def expose(p,aim):
    cam.location=p
    cam.rotation_euler=(V(aim)-cam.location).to_track_quat('-Z','Y').to_euler()
    bpy.context.view_layer.update()
def render(asset,size,alpha):
    sc.render.resolution_x,sc.render.resolution_y=size
    sc.render.film_transparent=alpha
    sc.render.filepath=str(out/asset)
    bpy.ops.render.render(write_still=True)
if '--parade' in sys.argv:
    for name in ('Flight','InfantryKit'):
        bpy.data.collections[name].hide_render=True
    for group in bpy.data.collections:
        p=bpy.data.objects.get(group.name+' assembly')
        if not p or group.name in ('Flight','InfantryKit'):continue
        p.rotation_euler.z-=.22
        if p.location.y>4:p.location.y+=3.65
        elif p.location.y< -4:p.location.y-=1.43
        else:p.location.y+=.12
        if group.name=='Beacon':p.location.y-=.97
    expose((10,-57,45),(0,1.66,1.76))
    cam.data.ortho_scale=40.65
    render('Parade.png',(2448,1728),False)
if '--icon' in sys.argv:
    for group in bpy.data.collections:
        group.hide_render=group.name!='Lancer'
    bpy.data.objects['Review ground'].hide_render=True
    anchor=bpy.data.objects['Lancer assembly']
    anchor.location=(0,0,0);anchor.rotation_euler.z=math.pi
    expose((9,-13,12),(0,0,.85))
    verts=[cam.matrix_world.inverted()@o.matrix_world@v.co for o in bpy.data.collections['Lancer'].objects if o.type=='MESH' for v in o.data.vertices]
    u,v=[(min(p[i] for p in verts),max(p[i] for p in verts)) for i in range(2)]
    cam.location+=cam.matrix_world.to_3x3()@V((sum(u)*.5,sum(v)*.5,0))
    cam.data.ortho_scale=max(u[1]-u[0],v[1]-v[0])/.765
    bpy.context.view_layer.update()
    def plate(radius,fillet,depth,rgba):
        points=[]
        for j in range(4):
            a=(j+.5)*math.pi*.5
            x=(radius-fillet)*math.copysign(1,math.cos(a))
            y=(radius-fillet)*math.copysign(1,math.sin(a))
            for h in range(25):
                angle=(j+h/24)*math.pi*.5
                p=V((x+fillet*math.cos(angle),y+fillet*math.sin(angle),0))*cam.data.ortho_scale
                points.append(cam.matrix_world@(p-V((0,0,depth))))
        geo=bpy.data.meshes.new('Face')
        geo.from_pydata(points,[],[list(range(len(points)))])
        item=bpy.data.objects.new('Badge',geo);sc.collection.objects.link(item)
        mat=bpy.data.materials.new('Tint')
        if mat.node_tree is None:mat.use_nodes=True
        shade=mat.node_tree.nodes.get('Principled BSDF')
        shade.inputs['Base Color'].default_value=rgba
        shade.inputs['Roughness'].default_value=.76
        mat.diffuse_color=rgba
        item.data.materials.append(mat)
    plate(.435,.112,26,(.029,.041,.065,1))
    plate(.424,.105,25.85,(.847,.389,.049,1))
    plate(.404,.089,25.78,(.017,.038,.063,1))
    sc.cycles.samples=24
    render('FleetMark.png',(1024,1024),True)
