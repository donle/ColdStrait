"""Blender batch tool. Convert the four Poly Haven glTF 1K downloads to scale-matched FBX props.
Run with Blender -b --factory-startup -P SourceArt/coast.py -- /path/to/unpacked/models.
The source directory layout is <slug>/<slug>_1k.gltf with its bin and textures subfolder.
"""
import sys, pathlib, shutil, bpy
from mathutils import Vector
sources=pathlib.Path(sys.argv[sys.argv.index('--')+1])
out=pathlib.Path(__file__).resolve().parent.parent/'Assets/Art/Coast'
out.mkdir(exist_ok=True,parents=True)
for slug, name, budget, target in [
    ('rock_moss_set_01','Moss',1350,2.24),
    ('wooden_crate_01','Crate',7600,1.96),
    ('pine_sapling_small','Pine',11500,4.1),
    ('coast_rocks_03','Cliff',3950,2.92)]:
    bpy.ops.wm.read_factory_settings(use_empty=True)
    folder=sources/slug
    bpy.ops.import_scene.gltf(filepath=str(folder/(slug+'_1k.gltf')),merge_vertices=True)
    objects=sorted([o for o in bpy.context.scene.objects if o.type=='MESH'],key=lambda o:o.name)
    for src in (folder/'textures').glob('*.jpg'):
        if '_diff_' in src.name or '_nor_gl_' in src.name:shutil.copy2(src,out/src.name)
    if name=='Crate':
        bpy.ops.object.select_all(action='SELECT')
        bpy.context.view_layer.objects.active=objects[0]
        bpy.ops.object.join()
        objects=[bpy.context.object]
    for idx,obj in enumerate(objects):
        bpy.ops.object.select_all(action='DESELECT')
        obj.select_set(True)
        bpy.context.view_layer.objects.active=obj
        obj.name=obj.data.name=name+str(idx+1)
        bpy.ops.object.transform_apply(location=True,rotation=True,scale=True)
        mesh=obj.data
        initial=len(mesh.polygons)
        if initial>budget:
            mod=obj.modifiers.new('Simplify for tactical view','DECIMATE')
            mod.ratio=budget/initial
            mod.use_collapse_triangulate=True
            bpy.ops.object.modifier_apply(modifier=mod.name)
        mn=Vector([min(v.co[d] for v in mesh.vertices) for d in range(3)])
        mx=Vector([max(v.co[d] for v in mesh.vertices) for d in range(3)])
        span=mx-mn
        origin=(mx+mn)*.5
        origin.z=mn.z+span.z*(.03 if name=='Pine' else .008 if name=='Crate' else .16)
        factor=target/(span.z if name=='Pine' else max(span.x,span.y))
        for v in mesh.vertices:v.co=(v.co-origin)*factor
        mesh.update()
        # Keep only geometry and material-slot names in FBX. Unity supplies the lit materials.
        for m in mesh.materials:
            if m and m.node_tree:
                for node in list(m.node_tree.nodes):
                    if node.type=='TEX_IMAGE':m.node_tree.nodes.remove(node)
        print('EXPORT',obj.name,initial,len(mesh.polygons),span*factor,[m.name for m in mesh.materials],flush=True)
        bpy.ops.export_scene.fbx(filepath=str(out/(obj.name+'.fbx')),use_selection=True,object_types={'MESH'},bake_anim=False,
            path_mode='STRIP',add_leaf_bones=False,axis_forward='-Z',axis_up='Y',bake_space_transform=True)
