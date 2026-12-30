"""Simplified copies of the project's CC0 coastal rocks for broad overhead views."""
from pathlib import Path
import bpy, sys
src=Path(__file__).resolve().parents[2]/'Assets/Art/Coast'
out=Path(sys.argv[sys.argv.index('--')+1])
out.mkdir(exist_ok=True,parents=True)
for stem in ['Cliff1']+['Moss'+str(i) for i in range(1,7)]:
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=str(src/(stem+'.fbx')),use_custom_normals=True)
    rock=next(o for o in bpy.context.scene.objects if o.type=='MESH')
    bpy.context.view_layer.objects.active=rock
    rock.select_set(True)
    bpy.ops.object.transform_apply(location=True,rotation=True,scale=True)
    rock.name=rock.data.name=stem+'Far'
    dec=rock.modifiers.new('Tactical silhouette','DECIMATE')
    dec.ratio=.22 if stem.startswith('Moss') else .15
    dec.use_collapse_triangulate=True
    bpy.ops.object.modifier_apply(modifier=dec.name)
    print('Rock',stem,rock.dimensions,len(rock.data.polygons))
    bpy.ops.export_scene.fbx(filepath=str(out/(rock.name+'.fbx')),use_selection=True,object_types={'MESH'},
        bake_anim=False,path_mode='STRIP',add_leaf_bones=False,axis_forward='-Z',axis_up='Y',bake_space_transform=True)
