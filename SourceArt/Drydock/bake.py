"""Cold Strait hard-surface collection. Blender 5.3, repeatable export to Unity and editable .blend."""
import os,sys,struct,io,time,zlib
from pathlib import Path
BASE=Path(__file__).resolve().parent
sys.dont_write_bytecode=True
sys.path.insert(0,str(BASE))
import bpy
from mathutils.bvhtree import BVHTree
from forge import *
import armour, docks, works, gear
args=sys.argv[sys.argv.index('--')+1:]
out=Path(args[0]).resolve()
out.mkdir(parents=True,exist_ok=True)
fast='--fast' in args
full='--pack' in args
icons='--icons' in args
review='--review' in args
target=[s[7:].split(',') for s in args if s.startswith('--only=')]
t0=time.monotonic()
bpy.ops.wm.read_factory_settings(use_empty=True)
scene=bpy.context.scene
scene.world=bpy.data.worlds.new('Overcast sky')
scene.world.color=(.49,.555,.635)
scene.render.engine='CYCLES'
scene.cycles.samples=6 if fast else 14
scene.cycles.max_bounces=3
scene.cycles.use_denoising=True
scene.render.resolution_percentage=100
scene.render.image_settings.file_format='PNG'
scene.render.image_settings.color_mode='RGBA'
scene.view_settings.view_transform='AgX'
scene.view_settings.look='AgX - Medium High Contrast'
def look(o,at):
    o.rotation_euler=(V(at)-o.location).to_track_quat('-Z','Y').to_euler()
def lamp(name,p,power,tint,size):
    lamp=bpy.data.lights.new(name,'AREA');lamp.energy=power;lamp.color=tint;lamp.shape='DISK';lamp.size=size
    item=bpy.data.objects.new(name,lamp);scene.collection.objects.link(item);item.location=p;look(item,(0,0,1.5))
lamp('Winter sun',(-5,4,11),1800,(1,.853,.683),5.5)
lamp('Quayside',(5,-6,8),1360,(.97,.928,.858),5)
lamp('Horizon',(-6,-5,5),610,(.695,.839,1),6)
cam=bpy.data.cameras.new('Plan')
camera=bpy.data.objects.new('Isometric camera',cam);scene.collection.objects.link(camera)
scene.camera=camera;cam.type='ORTHO';cam.clip_end=300
mats=[]
for i,(name,h,rough,metal,emit) in enumerate(colours):
    mat=bpy.data.materials.new(name);mats.append(mat)
    if mat.node_tree is None:mat.use_nodes=True
    nodes=mat.node_tree.nodes;wire=mat.node_tree.links.new
    q=nodes.get('Principled BSDF')
    tint=tuple((int(h[j:j+2],16)/255)**2.2 for j in (0,2,4))+(1,)
    mat.diffuse_color=tint
    q.inputs['Base Color'].default_value=tint
    q.inputs['Metallic'].default_value=metal;q.inputs['Roughness'].default_value=rough
    if emit:
        q.inputs['Emission Color'].default_value=tint;q.inputs['Emission Strength'].default_value=emit
    elif not fast:
        uv=nodes.new('ShaderNodeTexCoord');uv.location=(-890,110)
        noise=nodes.new('ShaderNodeTexNoise');noise.location=(-685,110)
        noise.inputs['Scale'].default_value=17.5;noise.inputs['Detail'].default_value=5.2
        noise.inputs['Roughness'].default_value=.64;wire(uv.outputs["Object"],noise.inputs[0])
        ramp=nodes.new('ShaderNodeValToRGB');ramp.location=(-429,298)
        for a,k,t in zip(ramp.color_ramp.elements,(.54,1.34),(.246,.736)):
            a.position=t;a.color=tuple(z*k for z in tint[:3])+(1,)
        wire(noise.outputs['Fac'],ramp.inputs[0])
        wear=nodes.new('ShaderNodeAttribute');wear.attribute_name="EdgeWear";wear.location=(-930,593)
        speck=nodes.new('ShaderNodeTexNoise');speck.location=(-918,-268)
        speck.inputs['Scale'].default_value=67;speck.inputs['Detail'].default_value=2.1
        wire(uv.outputs["Object"],speck.inputs[0])
        mask=nodes.new('ShaderNodeMath');mask.operation='MULTIPLY';mask.location=(-640,529)
        wire(wear.outputs['Fac'],mask.inputs[0]);wire(speck.outputs[0],mask.inputs[1])
        chip=nodes.new('ShaderNodeValToRGB');chip.location=(-437,629)
        chip.color_ramp.elements[0].position=.488
        chip.color_ramp.elements[1].position=.637
        wire(mask.outputs[0],chip.inputs[0])
        mix=nodes.new('ShaderNodeMixRGB');mix.location=(-99,336)
        wire(ramp.outputs[0],mix.inputs[1]);wire(chip.outputs[0],mix.inputs[0])
        mix.inputs[2].default_value=(.461,.352,.224,1) if metal>.1 else (.361,.279,.191,1)
        shade=nodes.new('ShaderNodeAmbientOcclusion');shade.location=(102,458);shade.samples=3
        shade.inputs['Distance'].default_value=.44
        wire(mix.outputs[0],shade.inputs['Color']);wire(shade.outputs['Color'],q.inputs['Base Color'])
        q.location=(401,182);nodes.get('Material Output').location=(802,153)
        bump=nodes.new('ShaderNodeBump');bump.location=(-420,-167)
        bump.inputs['Strength'].default_value=.137;bump.inputs['Distance'].default_value=.018
        wire(noise.outputs['Fac'],bump.inputs['Height']);wire(bump.outputs['Normal'],q.inputs['Normal'])
bpy.ops.mesh.primitive_plane_add(size=200,location=(0,0,-.008))
floorObj=bpy.context.object;floorObj.name='Review ground'
mat=bpy.data.materials.new('Limestone');mat.diffuse_color=(.59,.533,.46,1);floorObj.data.materials.append(mat)
floorObj.hide_render=True
groups={}
def to_blender(name):
    group=bpy.data.collections.new(name)
    scene.collection.children.link(group);groups[name]=group
    links={}
    for path,node in B.parts.items():
        if not node.faces:continue
        geo=bpy.data.meshes.new(name+' '+path)
        geo.from_pydata(node.points,[],node.faces);geo.update()
        geo.transform(M.Translation(-node.pivot))
        if geo.validate(verbose=False):
            raise ValueError('Invalid faces in '+name+'/'+path)
        for m in mats:geo.materials.append(m)
        geo.polygons.foreach_set('material_index',node.mats)
        if not fast:
            attribute=geo.attributes.new(name="EdgeWear",type="FLOAT",domain="POINT")
            attribute.data.foreach_set('value',[w/255.0 for w in node.wear])
        geo.polygons.foreach_set('use_smooth',[True]*len(node.mats))
        geo.set_sharp_from_angle(angle=rad(36))
        geo.update();geo.calc_loop_triangles()
        item=bpy.data.objects.new(name+' '+path,geo);group.objects.link(item)
        item.location=node.pivot
        node.obj=item;links[path]=item
        if '/' in path:
            parent=path.rsplit('/',1)[0]
            item.parent=links[parent]
            item.location=node.pivot-B.parts[parent].pivot
    bpy.context.view_layer.update()
    return group
def to_unity(v):return (v[0],v[2],v[1])
def vec(b,v):b.write(struct.pack('<3f',*to_unity(v)))
def token(b,name):
    n=name.encode('ascii')
    assert len(n)<=127
    b.write(bytes([len(n)])+n)
def build_bvh():
    points=[];faces=[]
    for part in B.parts.values():
        size=len(points);points.extend(part.points)
        faces.extend(tuple(i+size for i in face) for face in part.faces)
    return BVHTree.FromPolygons(points,faces)
directions=[]
for i in range(12):
    t=(i+.5)/12
    directions.append(V((sqrt(t)*cos(i*2.4),sqrt(t)*sin(i*2.4),sqrt(1-t))))
def exposure(n,p,bvh,reach):
    if bvh is None:return 255
    frame=Z.rotation_difference(n);p=p+n*(.0035*reach+.0006);dim=0
    for ray in directions:
        dist=bvh.ray_cast(p,frame@ray,reach)[3]
        if dist is not None:dim+=1-.75*dist/reach
    return round(255-170*dim/len(directions))
def pack_lod(b):
    bvh=build_bvh() if not fast else None
    scale=.111 if B.model=='InfantryKit' else .62 if B.model in armour.designs else .95
    parts=[p for p in B.parts.values() if p.faces]
    b.write(struct.pack('<H',len(parts)))
    total=0
    for part in parts:
        geo=part.obj.data
        token(b,part.name);vec(b,part.pivot)
        track=any(row[0] or row[1] or row[2] for row in part.next)
        # Split only at hard edges and changes of substrate. No cracks at UV seams.
        normals=[n.vector.copy() for n in geo.corner_normals]
        coords=[v.co.copy() for v in geo.vertices]
        packed=io.BytesIO()
        ids=[];memo={};shade={}
        for tri in geo.loop_triangles:
            if tri.area<1e-10:continue
            chip=part.mats[tri.polygon_index]
            for k in (0,2,1):
                j=tri.vertices[k]
                n=normals[tri.loops[k]]
                if n.length_squared<.9:n=tri.normal
                nx,ny,nz=(max(-32767,min(32767,round(x*32767))) for x in to_unity(n))
                tag=(j,nx,ny,nz,chip)
                if tag not in memo:
                    memo[tag]=len(memo)
                    sh=(j,nx//1400,ny//1400,nz//1400)
                    if sh not in shade:shade[sh]=exposure(n,part.points[j],bvh,scale)
                    vec(packed,coords[j])
                    packed.write(struct.pack('<hhhBBB',nx,ny,nz,chip,shade[sh],part.wear[j]))
                    if track:vec(packed,part.next[j])
                ids.append(memo[tag])
        total+=len(ids)//3
        b.write(struct.pack('<ii?',len(memo),len(ids),track))
        b.write(packed.getvalue())
        fmt='I' if len(memo)>65535 else 'H'
        b.write(struct.pack('<%d%s'%(len(ids),fmt),*ids))
    return total
def render(group,vehicle,small,name):
    for g in groups.values():g.hide_render=g!=group
    floorObj.hide_render=small
    scene.render.film_transparent=small
    bpy.context.view_layer.update()
    if name in ('Shipyard','Battery'):vehicle=True
    placement=V((-5.3,8,5.1) if vehicle else (5.7,-8,5.45))
    camera.location=placement*2;look(camera,(0,0,0))
    bpy.context.view_layer.update()
    limits=[]
    for o in group.objects:
        mat=camera.matrix_world.inverted()@o.matrix_world
        limits.extend(mat@v.co for v in o.data.vertices)
    left,right=min(v.x for v in limits),max(v.x for v in limits)
    low,high=min(v.y for v in limits),max(v.y for v in limits)
    camera.location+=camera.matrix_world.to_3x3()@V(((left+right)*.5,(low+high)*.5,0))
    cam.ortho_scale=max(right-left,(high-low)*(1.5 if small else 1.17))*(1.055 if small else 1.135)
    scene.render.resolution_x=480 if small else (702 if fast else 1170)
    scene.render.resolution_y=320 if small else (600 if fast else 1000)
    scene.render.filepath=str(out/(name+('.png' if small else '_proof.png')))
    bpy.ops.render.render(write_still=True)
def remove_group(g):
    for o in list(g.objects):
        mesh=o.data;bpy.data.objects.remove(o,do_unlink=True);bpy.data.meshes.remove(mesh)
    bpy.data.collections.remove(g)
def write_model(name,fn):
    b=io.BytesIO();b.write(b'FJ02')
    counts=[]
    for far in [False,True]:
        B.reset(name,far)
        fn()
        group=to_blender(name+('_LO' if far else ''))
        if not far:
            b.write(bytes([len(B.markers)]))
            for label,p in B.markers.items():token(b,label);vec(b,p)
        counts.append(pack_lod(b))
        print('EXPORTED',name,'LOW' if far else 'HIGH',counts[-1],round(time.monotonic()-t0,1),flush=True)
        if not far and name not in ('InfantryKit','Flight'):
            if review:render(group,name in armour.designs or name=='Sentry',False,name)
            if icons:render(group,name in armour.designs or name=='Sentry',True,name)
        if far or not full:
            del groups[group.name];remove_group(group)
    (out/(name+'.fjmesh')).write_bytes(zlib.compress(b.getvalue(),5)[2:-4])
    return counts
models={**armour.designs,**docks.designs,**works.designs,**gear.designs}
tide='--tide' in args
if tide:
    sys.path.insert(0,str(BASE.parent/'Tide'))
    import shipwright
    models=shipwright.designs
    armour.designs.update({name:models[name] for name in shipwright.boats})
delta='--estuary' in args
expedition='--whiteout' in args
if expedition:
    import whiteout
    models=whiteout.designs
    armour.designs.update({n:models[n] for n in ('Boreal','Skua')})
if delta:
    import estuary
    models=estuary.designs
stats={}
for name,fn in models.items():
    if target and name not in target[0]:continue
    stats[name]=write_model(name,fn)
if not stats:raise ValueError('No matching models')
(out/'counts.json').write_text(json.dumps(stats,indent=2))
(out/'enamel.json').write_text(json.dumps({'chips':[dict(name=d[0],colour=d[1],enemy=enemy.get(i,d[1]),rough=d[2],metal=d[3],emit=d[4]) for i,d in enumerate(colours)]},indent=2))
if full:
    # Arrange the editable high meshes on a separate display grid after exporting.
    # Each local datum and all animated pivots stay intact under an assembly root.
    floorObj.hide_render=False;floorObj.hide_set(True)
    scene.render.film_transparent=False
    grid=['Bastion','Relay','Foundry','Smelter','Barracks','Dynamo','Sentry','Beacon',
          'Lancer','Kite','Volley','Mule','InfantryKit','Flight']
    if expedition or delta or tide:grid=list(models)
    for group in groups.values():
        i=grid.index(group.name)
        group.hide_render=False
        stand=bpy.data.objects.new(group.name+' assembly',None)
        stand.empty_display_size=.24
        for o in group.objects:
            if not o.parent:o.parent=stand
        group.objects.link(stand)
        stand.location=(((i%4)-1.5)*8.1,8.6-(i//4)*8.4,0) if i<12 else ((i-12)*2.2-1.1,-12.33,0)
        if tide:stand.location=(((i%4)-1.5)*9,5.2-(i//4)*10.4,.35)
        if expedition:stand.location=((i%2-.5)*12,10-(i//2)*17,0)
        if delta:stand.location=((i%2-.5)*24,11-(i//2)*24,0)
        if group.name in armour.designs or group.name=='Sentry':stand.rotation_euler.z=pi
    for lampObj in [ob for ob in scene.objects if ob.type=='LIGHT']:
        lampObj.location*=3.1
        lampObj.data.energy*=8.15
        lampObj.data.size*=3.04
    camera.location=(14,-49,35);look(camera,(0,0,1.66));cam.ortho_scale=39
    if delta:cam.ortho_scale=66
    bpy.context.view_layer.update()
    # Present coloured parts on opening the file, without a forest of light wires.
    for screen in bpy.data.screens:
        for area in screen.areas:
            if area.type!='VIEW_3D':continue
            space=area.spaces.active
            space.overlay.show_extras=False
            space.overlay.show_relationship_lines=False
            space.shading.type='SOLID'
            space.shading.color_type='MATERIAL'
            space.shading.show_cavity=True
            view=space.region_3d
            view.view_rotation=camera.rotation_euler.to_quaternion()
            view.view_perspective='ORTHO'
            view.view_location=(0,0,1.45)
            view.view_distance=28.1
    scene.render.resolution_x=2500;scene.render.resolution_y=2000
    if tide:bpy.context.preferences.filepaths.file_preview_type='NONE'
    bpy.ops.wm.save_as_mainfile(filepath=str(out/('Tidemouth.blend' if tide else 'Estuary.blend' if delta else 'Whiteout.blend' if expedition else 'NorthCape.blend')),compress=True)
