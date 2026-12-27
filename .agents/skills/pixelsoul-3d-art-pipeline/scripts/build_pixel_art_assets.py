import argparse
import json
import sys
from pathlib import Path
from shutil import copyfile
from tempfile import TemporaryDirectory
from math import cos, sin, radians, pi, tau

import bpy
import bmesh
import numpy as np
from mathutils import Vector, Matrix

parser = argparse.ArgumentParser()
parser.add_argument('--manifest', type=Path, default=Path(__file__).resolve().parents[1]/'examples/male_knight_manifest.json')
parser.add_argument('--preview-dir', type=Path)
args = parser.parse_args(sys.argv[sys.argv.index('--')+1:] if '--' in sys.argv else [])
manifest = json.loads(args.manifest.resolve().read_text(encoding='utf-8'))
if manifest['version'] != 1:
    raise ValueError('Unsupported manifest version')
raw = Path(manifest['rawRoot']).resolve()
character = manifest['character']
sockets = {s['name']: s for s in character['sockets']}
props = {p['name']: p for p in manifest['props']}
helmet = next(p for p in props.values() if p['kind']=='procedural_knight_helm')
shield_spec = next(p for p in props.values() if p['kind']=='blend_shield')
preview = args.preview_dir
if preview:
    preview = preview.resolve()
    if preview.is_relative_to(raw):
        raise ValueError('Read-only preview destination')
    preview.mkdir(parents=True, exist_ok=True)

def swatches(spec):
    return {x['material']:x['swatch'] for x in spec['swatches']}

CFG = dict(height=character['heightM'], diameter=shield_spec['sizeM'], texture=256, ppu=64, rt=256,
           skin=character['skinSwatches'], wood=swatches(shield_spec))
palette = Path(manifest['paletteHexPath']).resolve()
pending = {}

def destination(path):
    target = Path(path).resolve()
    if not target.is_relative_to(Path('Assets/_Project/Art').resolve()) or target.is_relative_to(raw):
        raise ValueError(target)
    return target

def stage(path):
    target = destination(path)
    pending[target] = staging/target.relative_to(Path.cwd())
    pending[target].parent.mkdir(parents=True,exist_ok=True)
    return pending[target]

def canonical_fbx(path):
    # Blender generates process-specific numeric object IDs. Preserve link topology.
    from io_scene_fbx import parse_fbx
    root,version=parse_fbx.parse(str(path))
    objects=next(n for n in root.elems if n.id==b'Objects')
    ids={n.props[0]:i for i,n in enumerate(objects.elems,1)}
    def normalize(node):
        values=[]
        for tag,value in zip(node.props_type,node.props):
            if tag==ord('L') and (value in ids or node.id==b'Document'):
                value=ids.get(value,-1)
            values.append(value)
        return node.id,node.props_type,values,[normalize(n) for n in node.elems if n.id!=b'CreationTimeStamp']
    return version,normalize(root)

def publish():
    for target, source in pending.items():
        data = source.read_bytes()
        if not data:
            raise ValueError(source)
        old = target.read_bytes() if target.exists() else b''
        if old == data:
            continue
        # Blender stamps the binary FBX header with the current creation time.
        if old and source.is_relative_to(staging) and source.suffix=='.fbx':
            if canonical_fbx(target)==canonical_fbx(source):
                continue
        target.parent.mkdir(parents=True,exist_ok=True)
        copyfile(source,target)
        if target.read_bytes()!=data:
            raise IOError(target)
        print('Updated',target.name)
    print('Verified',len(pending),'managed outputs')

def load(path):
    bpy.ops.import_scene.fbx(filepath=str(path),use_image_search=False)
    return list(bpy.context.selected_objects)
def reset():
    bpy.ops.wm.read_factory_settings(use_empty=True)
def bounds(o):
    a=np.array([o.matrix_world@v.co for v in o.data.vertices])
    return a.min(0).round(4),a.max(0).round(4)
def shield():
    with bpy.data.libraries.load(str(raw/shield_spec['source'])) as (a,b):
        b.objects=a.objects
    return [o for o in b.objects if o.type=='MESH']

pal=np.array([list(bytes.fromhex(x)) for x in palette.read_text().split()])
assert pal.shape==(39,3)
images={}
def read(path,size=None):
    im=bpy.data.images.load(str(path))
    im.colorspace_settings.name='Non-Color'
    if size: im.scale(size,size)
    a=np.empty(im.size[0]*im.size[1]*4,np.float32)
    im.pixels.foreach_get(a)
    a=a.reshape(im.size[1],-1,4)[:,:,:3]*255
    bpy.data.images.remove(im)
    return a

def save(path,rgb):
    h,w,_=rgb.shape
    im=bpy.data.images.new(path.stem,w,h,alpha=False)
    im.colorspace_settings.name='Non-Color'
    a=np.ones((h,w,4),np.float32)
    a[:,:,:3]=rgb/255
    im.pixels.foreach_set(a.ravel())
    im.file_format='PNG'
    im.filepath_raw=str(path)
    im.save()
    bpy.data.images.remove(im)
    assert np.array_equal(read(path).round(),rgb),path
    print(path.name,w,h,path.stat().st_size)

def paint():
    n=CFG['texture']
    strip=read(Path(manifest['palettePngPath']).resolve())
    assert np.array_equal(strip[16,16::32].round(),pal)
    images['palette']=strip.round()
    eyes=read(raw/character['eyesTextureSource'],64)
    images['eyes']=pal[((eyes[:,:,None]-pal)**2).sum(3).argmin(2)]
    save(stage(character['eyesTexturePath']),images['eyes'])
    skin=read(raw/character['skinTextureSource'],n)
    skin=.95*(.70*skin+.30*skin.mean(2,keepdims=True))
    colors=pal[np.array(CFG['skin'])-1]
    images['skin']=colors[((skin[:,:,None]-colors)**2).sum(3).argmin(2)]
    save(stage(character['skinTexturePath']),images['skin'])
    candidates=[]
    for f in sorted((raw/character['outfitTextureDirSource']).glob('*BaseColor.png')):
        rgb=read(f,n)
        score=np.mean(rgb[:,:,1]>rgb[:,:,0]*1.25)
        print(f.name,'green mask',score,'luma',np.percentile(rgb.mean(2),[10,50,90]))
        candidates.append((score,rgb))
    rgb=max(candidates,key=lambda x:x[0])[1]
    r,g,b=rgb.transpose(2,0,1)
    # Distinct green dye in v1 makes a useful cloth mask. Keep four independent
    # UV quadrants because bracers and cloth share the original brown ramp.
    def ramp(ids):
        return np.array(ids)[np.digitize(rgb.mean(2),[32,56,89,130])]
    iron=ramp(character['iron'])
    cloth=np.where(g>r*1.1,ramp(character['cloth']),iron)
    leather=ramp(character['leather'])
    trim=(r>130)&(g>b*1.35)
    atlas=np.block([[iron[::2,::2],cloth[::2,::2]],
                    [leather[::2,::2],np.where(trim,character["trim"],ramp(character['legs']))[::2,::2]]])
    images['armor']=pal[atlas-1]
    save(stage(character['outfitTexturePath']),images['armor'])

def export(path,objs,rigid=True):
    bpy.ops.object.select_all(action='DESELECT')
    for o in objs: o.select_set(True)
    bpy.ops.export_scene.fbx(filepath=str(path),use_selection=True,axis_forward='-Z',
        axis_up='Y',bake_space_transform=rigid,apply_scale_options='FBX_SCALE_ALL',
        add_leaf_bones=False,bake_anim=False,use_custom_props=False)
    assert path.stat().st_size>1000

def prop(spec,verts,faces,ids):
    name=spec['name']
    mesh=bpy.data.meshes.new(name)
    mesh.from_pydata(verts,[],faces)
    mesh.materials.append(bpy.data.materials.get('Mat_Waldgeist_Palette') or
                          bpy.data.materials.new('Mat_Waldgeist_Palette'))
    uv=mesh.uv_layers.new()
    for p,i in zip(mesh.polygons,ids,strict=True):
        for j in p.loop_indices: uv.data[j].uv=((i-.5)/39,.5)
    o=bpy.data.objects.new(name,mesh)
    bpy.context.collection.objects.link(o)
    export(stage(spec['fbxPath']),[o])
    return o

def wooden():
    o,=shield()
    print('shield',bounds(o))
    d=o.data
    ids=[CFG['wood'][d.materials[p.material_index].name] for p in d.polygons]
    # Negative Y = front boss. Centre between the two raised back straps.
    pivot=Vector((-.0085,.301,-.083))
    verts=[(v.co-pivot)*CFG['diameter']/2 for v in d.vertices]
    faces=[p.vertices[:] for p in d.polygons]
    # Small faceted boss over the central plank.
    start=len(verts)
    for radius,depth in [(.079,-.173),(.06,-.201),(.025,-.22)]:
        for j in range(12):
            a=tau*j/12
            verts.append((radius*cos(a),depth,radius*sin(a)+.026))
    for i in range(24):
        a=start+i
        b=a+1 if i%12!=11 else a-11
        faces.append((a,b,b+12,a+12))
        ids.append(CFG['wood']['Steel' if i<12 else 'LightSteel'])
    faces.append(tuple(range(start+24,start+36)))
    ids.append(CFG['wood']['LightSteel'])
    return prop(shield_spec,verts,faces,ids)

def hero():
    objects=load(raw/character['baseFbxSource'])
    arm=next(o for o in objects if o.type=='ARMATURE')
    body=next(o for o in objects if o.name==character['bodyMesh'])
    clothes=load(raw/character['outfitFbxSource'])
    for o in clothes:
        if o.type!='MESH' or o.name in character['excludeMeshes']: continue
        if o.data.shape_keys: o.shape_key_clear()
        o.parent=arm
        o.matrix_parent_inverse=Matrix.Identity(4)
        o.location=o.rotation_euler=(0,0,0)
        o.scale=(1,1,1)
        for mod in o.modifiers:
            if mod.type=='ARMATURE': mod.object=arm
        tile={'Body':1,'Belts':2,'Boots':2,'Legs':3}.get(o.name.split('_')[-1],0)
        for l in o.data.uv_layers.active.data:
            l.uv=(l.uv+Vector((tile%2,tile//2)))*.5
        objects.append(o)
    bpy.context.view_layer.update()
    # Preserve neck and both hand subtrees, including mixed wrist seam faces.
    bones=arm.data.bones
    keep={b.name for key in character['protectedBones'] for b in [bones[key],*bones[key].children_recursive]}
    protected={v.index for v in body.data.vertices if
        sum(g.weight for g in v.groups if body.vertex_groups[g.group].name in keep)>.23}
    bm=bmesh.new()
    bm.from_mesh(body.data)
    bm.verts.index_update()
    bmesh.ops.delete(bm,geom=[f for f in bm.faces if not any(v.index in protected for v in f.verts)],context='FACES')
    bmesh.ops.delete(bm,geom=[v for v in bm.verts if not v.link_faces],context='VERTS')
    print('skin',len(body.data.vertices),'->',len(bm.verts),'protected',len(protected))
    bm.to_mesh(body.data)
    bm.free()
    meshes=[o for o in objects if o!=arm]
    zs=[v.co.z for o in meshes for v in o.data.vertices]
    k=CFG['height']/(max(zs)-min(zs))
    tr=Matrix.Scale(k,4)@Matrix.Translation((0,0,-min(zs)))
    for o in objects: o.data.transform(tr)
    bpy.context.view_layer.update()
    export(stage(character['outputFbxPath']),objects,False)
    pivot=arm.matrix_world@bones['Head'].head_local
    skull=np.array([arm.matrix_world@v.co-pivot for o in meshes if o in [body] or 'Eye' in o.name
                    for v in o.data.vertices if v.co.z>=pivot.z-.005 and abs(v.co.x)<.14])
    print('head pivot',pivot,'bounds',skull.min(0),skull.max(0))
    return arm,meshes,skull

def helm(skull):
    lo,hi=skull.min(0),skull.max(0)
    cx,cy,_=(lo+hi)/2
    rx,ry,_=(hi-lo)/2+.019
    top=hi[2]+.019
    verts,faces,ids=[],[],[]
    edge,steel,visor,gold,light=(swatches(helmet)[k] for k in ('edge','steel','visor','gold','light'))
    N=16
    # Rings from chin to crown. Front is +Y before rigid export.
    rings=[(.001,1.22,edge),(.022,1,steel),(.064,1,steel),(.077,1.035,visor),
           (.098,1.035,gold),(.109,1.06,light),(.12,1,steel),(top-.035,1,steel),
           (top-.009,.79,light),(top,.42,edge)]
    for j,(z,r,col) in enumerate(rings):
        for i in range(N):
            a=tau*(i+.5)/N
            x,y=rx*r*sin(a),ry*r*cos(a)
            # Raise the rear lip over the flexing nape in the deep sword bind.
            lip=0
            if j==0:
                lip=.022 if abs(sin(a))>.65 else (.01 if y<0 else 0)
            elif j==1 and abs(sin(a))>.65:
                lip=.012
            verts.append((-cx-x,-cy-y,z+lip))
            if j:
                u=(j-1)*N+i
                v=(j-1)*N+(i+1)%N
                faces.append((u,u+N,v+N,v))
                c=rings[j-1][2]
                if j==4 and cos(a+pi/N)<.25: c=edge
                if j in (2,3) and i==N-1: c=visor
                if j==3 and i in (0,N-2): c=edge
                if j in (8,9) and i==N-1: c=gold
                ids.append(c)
    faces.append(tuple(reversed(range(len(verts)-N,len(verts)))))
    ids.append(light)
    h=prop(helmet,verts,faces,ids)
    print('helm tris',len(h.data.loop_triangles))
    return h

MAP=dict(pelvis='Hips',spine_01='Spine',spine_02='Spine1',spine_03='Spine2',neck_01='Neck',Head='Head')
for side,label in [('l','Left'),('r','Right')]:
    for key,suffix in zip('clavicle upperarm lowerarm hand thigh calf foot ball'.split(),
                          'Shoulder Arm ForeArm Hand UpLeg Leg Foot ToeBase'.split()):
        MAP[key+'_'+side]=label+suffix
    for finger in ['index','middle','pinky','ring','thumb']:
        for i in range(1,4): MAP[f'{finger}_0{i}_{side}']=label+'Hand'+finger.title()+str(i)

def poses(path,kind,limit,idle_hips_z=None,start_offset=0,end_offset=0):
    objs=load(path)
    a=next(o for o in objs if o.type=='ARMATURE')
    bones={p.name.split(':')[-1]:p for p in a.pose.bones}
    def point(key): return a.matrix_world@bones[key].head
    start,end=map(int,a.animation_data.action.frame_range)
    start+=start_offset
    end-=end_offset
    if start_offset<0 or end_offset<0 or end<=start:
        raise ValueError(f'Invalid frame range for {path}')
    flip=Matrix.Rotation(pi,3,'Z')
    samples=[]
    track=[]
    for f in range(start,end+1):
        bpy.context.scene.frame_set(f)
        track.append([point(k) for k in ('Hips','RightHand','LeftHand','RightFoot','LeftFoot')])
        if f not in (start,(start+end)//2,end):
            continue
        rotations={}
        for name,key in MAP.items():
            p=bones[key]
            delta=(a.matrix_world@p.matrix).to_3x3()@(a.matrix_world@p.bone.matrix_local).to_3x3().inverted()
            rotations[name]=flip@delta@flip
        samples.append(rotations)
    t=np.array(track)
    hips=t[:,0]
    start_z,end_z=float(hips[0,2]),float(hips[-1,2])
    dy=hips[-1,1]-hips[0,1]
    jump=hips[:,2].max()-hips[0,2]
    lift=np.ptp(t[:,3:,2].min(axis=1))
    arc=np.linalg.norm(np.diff(t[:,1],axis=0),axis=1).sum()
    wrists=t[:,1:3]-hips[:,None]
    raised=wrists[:,1,2]
    delta=np.linalg.norm(wrists[-1]-wrists[0])
    standing_ok=idle_hips_z is None or (abs(start_z-idle_hips_z)<=.12 and abs(end_z-idle_hips_z)<=.12)
    braced_ok=start_z>=.65 and end_z>=.65
    print(f'QA {path.name} {kind} frames={len(t)} hipsZ={start_z:.3f}->{end_z:.3f} dY={dy:.3f} hipsJump={jump:.3f} '
          f'bothFeetLift={lift:.3f} handArc={arc:.3f} midLeft={raised[len(t)//2]:.3f} delta={delta:.3f}')
    checks={
        'run':dy<-.05 and standing_ok,
        'grounded_attack':lift<=limit and jump<=limit and arc>=3 and standing_ok,
        'attack':arc>0,
        'guard_hold':raised.min()>.25 and delta<.10 and braced_ok,
        'parry_onset':raised[-1]>.25 and raised[-1]-raised[0]>.15 and delta>.2,
        'other':True
    }
    if len(samples)!=3 or not checks[kind]:
        raise ValueError(f'{kind} QA failed for {path} (standing_ok={standing_ok}, idleHipsZ={idle_hips_z})')
    for o in objs: bpy.data.objects.remove(o,do_unlink=True)
    return samples,start_z

def audit():
    actions={}
    idle_hips_z={}
    pending[destination(manifest['sharedAvatarFbxPath'])]=raw/manifest['sharedAvatarFbxSource']
    for clip in manifest['clips']:
        for side in ('base','override'):
            src=raw/clip[side+'Source']
            dst=destination(clip[side+'FbxPath'])
            if dst in pending and pending[dst]!=src:
                raise ValueError(f'Conflicting sources for {dst}')
            pending[dst]=src
            kind=clip['qaKind']
            if side=='override':
                kind=clip.get('overrideQaKind') or kind
            samples,start_z=poses(src,kind,clip['maxJumpM'],idle_hips_z.get(side),
                                  clip.get('startOffset',0),clip.get('endOffset',0))
            if clip['state']=='Idle':
                idle_hips_z[side]=start_z
            actions[side,clip['state']]=samples
    return actions

def pose(arm,rotations):
    # Global rest-to-pose rotation transfer, retaining target bone lengths.
    for p in arm.pose.bones:
        if p.name not in rotations: continue
        parent=rotations.get(p.parent.name,Matrix.Identity(3))
        rest=(arm.matrix_world@p.bone.matrix_local).to_3x3()
        p.rotation_mode='QUATERNION'
        p.rotation_quaternion=(rest.inverted()@parent.inverted()@rotations[p.name]@rest).to_quaternion()
    bpy.context.view_layer.update()
    return {n:arm.matrix_world@arm.pose.bones[n].matrix for n in [s['bone'] for s in sockets.values()]}

def geometry(obj,transform,tex='palette'):
    mesh=obj.evaluated_get(bpy.context.evaluated_depsgraph_get()).data
    coords=np.array([transform@v.co for v in mesh.vertices])
    tris=np.array([t.vertices[:] for t in mesh.loop_triangles])
    loops=np.array([t.loops[:] for t in mesh.loop_triangles])
    uv=np.array([l.uv[:] for l in mesh.uv_layers.active.data])
    return coords[tris],uv[loops],images[tex]

def parts(meshes):
    def texture(o):
        slot=next((r['slot'] for r in character['meshMaterialRules'] if r['match'] in o.name),'base')
        return {'eyes':'eyes','outfit':'armor','base':'skin'}[slot]
    return [geometry(o,o.matrix_world,texture(o)) for o in meshes]

def equipped(bones,hat,sword,buckler=None,guard=False):
    rot=lambda deg,axis: Matrix.Rotation(radians(deg),4,axis)
    def socket(name):
        spec=sockets[name]
        x,y,z=spec['localPos']
        a,b,c=spec['localEuler']
        # Mirror X to convert Unity handedness, then undo the FBX axis conversion.
        return (bones[spec['bone']]@Matrix.Translation((-x,y,z))@
                rot(-b,'Y')@rot(a,'X')@rot(-c,'Z')@rot(-90,'X'))
    right=socket('WeaponSocket_R')
    if guard: right=right@rot(-35,'X')
    items=[geometry(hat,socket('HeadSocket')),geometry(sword,right@sword.matrix_world)]
    if buckler:
        items.append(geometry(buckler,socket('ShieldSocket_L')))
    return items

def raster(objects,w,h,scale,center,view=(1,0,0)):
    # Orthographic pixel-centre sampling with a z buffer and point UVs.
    front=np.array(view,dtype=float)
    front/=np.linalg.norm(front)
    right=np.cross([0,0,1],front)
    viewmat=np.stack([right,[0,0,1],front],axis=1)
    depth=np.full(h*w,-np.inf)
    rgb=np.tile(pal[13],(h*w,1))
    for verts,uv,tex in objects:
        v=(verts-center)@viewmat*scale+[w/2,h/2,0]
        normal=np.cross(v[:,1]-v[:,0],v[:,2]-v[:,0])
        light=(normal@[-.35,.68,.65])/np.maximum(np.linalg.norm(normal,axis=1),1e-8)
        lo=np.maximum(0,np.floor(v[:,:,:2].min(1)).astype(int))
        hi=np.minimum([w,h],np.ceil(v[:,:,:2].max(1)).astype(int))
        dx,dy=np.maximum(0,hi-lo).T
        counts=dx*dy
        ix=np.repeat(np.arange(len(v)),counts)
        k=np.arange(len(ix))-np.repeat(np.cumsum(counts)-counts,counts)
        x=lo[ix,0]+k%dx[ix]
        y=lo[ix,1]+k//dx[ix]
        a,b,c=v[ix].transpose(1,0,2)
        u,vv=(b-a).T[:2],(c-a).T[:2]
        px,py=x+.5-a[:,0],y+.5-a[:,1]
        det=u[0]*vv[1]-u[1]*vv[0]
        det[abs(det)<1e-9]=np.nan
        s=(px*vv[1]-py*vv[0])/det
        t=(py*u[0]-px*u[1])/det
        ok=(s>=0)&(t>=0)&(s+t<=1)
        weights=np.stack((1-s-t,s,t),1)
        z=(weights*np.stack([a[:,2],b[:,2],c[:,2]],1)).sum(1)
        dest=y*w+x
        np.maximum.at(depth,dest[ok],z[ok])
        hit=ok&(depth[dest]==z)
        i=ix[hit]
        st=(weights[hit,:,None]*uv[i]).sum(1)
        tx,ty=(np.clip(st,0,.999999)*tex.shape[1::-1]).astype(int).T
        col=tex[ty,tx]
        shade=np.select([light[i]<-.12,light[i]<.43,light[i]>.88],[.54,.79,1.24],default=1.)
        color=col*shade[:,None]
        rgb[dest[hit]]=pal[((color[:,None]-pal)**2).sum(2).argmin(1)]
    mask=np.isfinite(depth.reshape(h,w))
    edge=np.zeros_like(mask)
    for axis in (0,1):
        for sign in (-1,1): edge|=np.roll(mask,sign,axis)
    if w==h==CFG['rt']:
        assert not (mask[:2].any() or mask[-2:].any() or mask[:,:2].any() or mask[:,-2:].any())
        print('RT coverage',int(mask.sum()),'pixels')
    rgb=rgb.reshape(h,w,3)
    rgb[edge&~mask]=pal[14]
    return rgb

def parts_after_rest(arm,meshes):
    for p in arm.pose.bones: p.matrix_basis=Matrix.Identity(4)
    for side,angle in [('l',-72),('r',72)]:
        p=arm.pose.bones['upperarm_'+side]
        rest=(arm.matrix_world@p.bone.matrix_local).to_3x3()
        p.rotation_quaternion=(rest.inverted()@Matrix.Rotation(radians(angle),3,'Y')@rest).to_quaternion()
    bpy.context.view_layer.update()
    return parts(meshes)

def validate(arm,meshes,actions,hat,buckler,sword):
    from mathutils.bvhtree import BVHTree
    def tree(v):
        return BVHTree.FromPolygons(v.reshape(-1,3),np.arange(v.size//3).reshape(-1,3),all_triangles=True)
    body=next(o for o in meshes if o.name==character['bodyMesh'])
    torso=next(o for o in meshes if o.name==character['torsoMesh'])
    lower=[o for o in meshes if 'Legs' in o.name or 'Boots' in o.name]
    head_vgs={vg.index for vg in body.vertex_groups if 'head' in vg.name.lower()}
    head_tris=np.array([any(g.group in head_vgs and g.weight>.5 for vi in t.vertices for g in body.data.vertices[vi].groups)
                        for t in body.data.loop_triangles],dtype=bool)
    for (side,name),samples in actions.items():
        # The rig suppresses the left-hand prop for rolls, flask use, and execution/knockdown clips.
        shielded=side=='base' and name not in ('Guard','Parry','Sheath','Draw','Roll','Heal','Execute','Stagger_Break','Executed','GetUp')
        results=[]
        for rotations in samples:
            bones=pose(arm,rotations)
            gear=equipped(bones,hat,sword,buckler)
            skin=geometry(body,body.matrix_world)[0]
            head_skin=skin[head_tris]
            chest=geometry(torso,torso.matrix_world)[0]
            helmet=tree(gear[0][0])
            # Count intersecting triangle pairs, not rendered pixels (exclude hands reaching over shoulder).
            hits=helmet.overlap(tree(head_skin))
            if hits:
                pts=head_skin[[j for i,j in hits]].reshape(-1,3)
                local=(pts-np.array(bones['Head'].translation))@np.array(bones['Head'].to_3x3())
                print('hits',local.min(0),local.max(0))
            results.append((len(hits),
                len(tree(gear[-1][0]).overlap(tree(chest))) if shielded else 0,
                0 if name in ('Executed','GetUp') else sum(len(tree(geometry(o,o.matrix_world)[0]).overlap(tree(skin))) for o in lower)))
        print('QA',side,name,'helm/skin, shield/torso, lower/skin',results)
        if np.any(results): raise ValueError((side,name,results))

def render():
    reset()
    paint()
    actions=audit()
    arm,meshes,skull=hero()
    hat=helm(skull)
    buckler=wooden()
    def blade(name):
        o,=load(destination(props['Weapon_'+name]['fbxPath']))
        print(name,bounds(o))
        return o
    sword,great=blade('StraightSword'),blade('Greatsword')
    validate(arm,meshes,actions,hat,buckler,sword)
    if preview: previews(arm,meshes,actions,hat,buckler,sword,great)
    verify()

def previews(arm,meshes,actions,hat,buckler,sword,great):
    panels=[]
    for name in [('base','Idle'),('base','Guard_Shield'),('base','Guard'),('override','Idle')]:
        bones=pose(arm,actions[name][1])
        body=parts(meshes)
        shielded=name in (('base','Idle'),('base','Guard_Shield'))
        gear=equipped(bones,hat,great if name==('override','Idle') else sword,buckler if shielded else None,name==('base','Guard'))
        # Root XZ is removed. Place the lowest boot on the studio floor.
        floor=min(v[:,:,2].min() for v,_,_ in body)
        for v,_,_ in body+gear: v[:,:,2]-=floor
        if name==('base','Idle'):
            front=raster(parts_after_rest(arm,meshes),245,540,264,(0,0,.82),(0,1,0))

        else:
            if shielded: side=raster(body+gear,319,540,198,(0,.055,.83))
            panels.append(raster(body+gear,CFG["rt"],CFG["rt"],CFG["ppu"],(0,.15,1.0625)))
    props=[]
    for o,x,z,angle in [(sword,-.65,-.47,0),(great,.65,-.47,0),
                          (buckler,0,.38,0),(buckler,0,-.36,137)]:
        tr=Matrix.Translation((x,0,z))@Matrix.Rotation(radians(angle),4,'Z')
        props.append(geometry(o,tr@o.matrix_world))
    board=raster(props,396,540,240,(0,0,.14),(0,-1,0))
    save(preview/'knight_assets_preview.png',np.hstack([front,side,board]))
    save(preview/'knight_pixel256_preview.png',np.hstack(panels).repeat(2,0).repeat(2,1))

def verify():
    reset()
    objs=load(pending[destination(character['outputFbxPath'])])
    limits=np.array([bounds(o) for o in objs if o.type=='MESH'])
    height=limits[:,1,2].max()-limits[:,0,2].min()
    assert abs(height-CFG['height'])<.0001
    print('FBX reimport',height,len(limits),'meshes')
    for spec in [shield_spec,helmet]:
        path=pending[destination(spec['fbxPath'])]
        o,=load(path)
        print(path,bounds(o))
        assert o.data.uv_layers.active and len(o.data.materials)==1

if __name__=='__main__':
    with TemporaryDirectory() as temp:
        staging=Path(temp)
        render()
        publish()


