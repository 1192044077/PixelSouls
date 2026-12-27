"""Run in headless Blender at the project root. Shared rig/export conventions live in build_pixel_art_assets."""
import sys
from pathlib import Path
from tempfile import TemporaryDirectory
import bpy
import bmesh
from math import tau, cos, sin
from mathutils import Vector

sys.dont_write_bytecode = True
sys.path.insert(0, str(Path(__file__).resolve().parent))
duelist_only = '--duelist-only' in sys.argv
if duelist_only: sys.argv.remove('--duelist-only')
import build_pixel_art_assets as pipeline

ROOT = 'Assets/_Project/Art/Models/Enemies/'
PACK = pipeline.raw / 'Animation/Pro Longbow Pack'
CLIPS = {
    'Idle': 'standing idle 01', 'Run': 'standing walk forward',
    'Bow_Back': 'standing walk back', 'Bow_Draw': 'standing draw arrow',
    'Bow_Aim': 'standing aim overdraw', 'Bow_Release': 'standing aim recoil',
    'Stagger': 'standing react small from front', 'Dead': 'standing death backward 01',
}

def bone_mask(skull):
    lo, hi = skull.min(0), skull.max(0)
    cx, cy, _ = (lo + hi) / 2
    rx, ry, _ = (hi - lo) / 2 + .016
    top = hi[2]+.012
    verts, faces, colors = [], [], []
    # Bone jaw, hollow eye sockets, broken crown. Wrap the rear in dark cloth.
    rings = [(.004,.90),(.045,1),(.071,1.06),(.084,1.03),(.102,1.1),
             (.118,1.07),(top-.02,1),(top,.68),(top+.008,.3)]
    for j,(z,r) in enumerate(rings):
        for i in range(16):
            a = tau*(i+.5)/16
            verts.append((-cx-rx*r*sin(a),-cy-ry*r*cos(a),z))
            if j:
                k = (j-1)*16+i
                n = (j-1)*16+(i+1)%16
                faces.append((k,k+16,n+16,n))
                front = cos(a+tau/32)>.25
                color = [0,24,22,15,15,21,22,24,13][j] if front else 12
                if j==1 and i%2: color=13
                if j==3 and i in (0,1,13,14): color=20
                if j==5 and not front: color=7
                colors.append(color)
    faces.append(tuple(reversed(range(128,144))))
    colors.append(12)
    for sign in (-1,1):
        k=len(verts)
        for z,x,y in [(top-.063,.086,.016),(top-.015,.105,-.045),(top+.057,.114,-.109)]:
            radius=.003 if z>top else .032
            for i in range(6):
                a=tau*i/6
                verts.append((-cx+sign*x+radius*cos(a),-cy-y+radius*sin(a),z))
        for j in range(2):
            for i in range(6):
                u=k+6*j+i
                v=k+6*j+(i+1)%6
                faces.append((u,v,v+6,u+6))
                colors.append(25 if j else 29)
    pipeline.prop(dict(name='BoneMask',fbxPath=ROOT+'BoneMask.fbx'),verts,faces,colors)

def mantle(meshes):
    obj=next(m for m in meshes if m.name.endswith('Pauldron'))
    group=obj.vertex_groups.get('spine_03') or obj.vertex_groups.new(name='spine_03')
    bm=bmesh.new()
    bm.from_mesh(obj.data)
    uv=bm.loops.layers.uv.active
    deform=bm.verts.layers.deform.verify()
    last=[]
    for j,(height,depth,width) in enumerate([(1.37,-.04,.145),(1.27,-.164,.219),(1.13,-.287,.20),(.92,-.422,.184)]):
        row=[]
        for i in range(13):
            x=i/6-1
            z=height-(.075*x*x if j<2 else 0)
            if j==3: z+=[.09,.01,.07,-.062,.085,.02,.055,-.09,.025,-.014,.096,.02,.1][i]
            pos=Vector((width*x,depth+.10*x*x-.033*(i%2),z))
            v=bm.verts.new(obj.matrix_world.inverted()@pos)
            v[deform][group.index]=1.
            row.append(v)
            if j and i:
                f=bm.faces.new((last[i-1],row[i-1],row[i],last[i]))
                for l in f.loops: l[uv].uv=(((4 if i%2 else 7)-.5)/39,.5)
        last=row
    bm.to_mesh(obj.data)
    bm.free()

def outfit(role, source, colors):
    pipeline.reset()
    spec = pipeline.character
    spec['outfitFbxSource'] = str(Path(spec['outfitFbxSource']).with_name('Male_'+source+'.fbx'))
    spec['outputFbxPath'] = ROOT+role+'.fbx'
    spec['excludeMeshes'] = ['Male_Ranger_Head_Hood'] if role=='AshDuelist' else []
    arm, meshes, skull = pipeline.hero()
    assert len(arm.data.bones) == 65
    for obj in meshes:
        if not obj.name.startswith('Male_'):
            continue
        # Palette-map clothing directly on the skinned mesh, retaining the native hood weights.
        swatch = colors[obj.name.split('_')[-1]]
        for face in obj.data.polygons:
            c = swatch if face.normal.z > -.45 else 13
            for k in face.loop_indices:
                obj.data.uv_layers.active.data[k].uv = ((c-.5)/39, .5)
    if role == 'AshDuelist':
        bone_mask(skull)
        mantle(meshes)
    elif role == 'HollowGuard':
        # Wide-brimmed iron kettle hat, shaped around the same head pivot as the player helm.
        centre = (skull.max(0)+skull.min(0))*.5
        high = skull.max(0)[2]
        verts, faces, ids = [], [], []
        rings = [(.088,.125,13),(.069,.222,29),(.08,.224,28),(.13,.136,3),
                 (.15,.128,28),(high+.015,.092,27),(high+.034,.04,28)]
        for j,(z,r,col) in enumerate(rings):
            for i in range(20):
                a = i*tau/20
                verts.append((-centre[0]+r*cos(a),-centre[1]+r*sin(a),z))
                if j:
                    k = (j-1)*20+i
                    n = (j-1)*20+(i+1)%20
                    faces.append((k,n,n+20,k+20))
                    ids.append(col)
        faces.append(tuple(range(120,140)))
        ids.append(28)
        pipeline.prop(dict(name='GuardHelm',fbxPath=ROOT+'GuardHelm.fbx'),verts,faces,ids)
    else:
        # Skin the tube and fletchings to the back, separate from the left-hand bow.
        obj=next(m for m in meshes if m.name.endswith('Belts'))
        group=obj.vertex_groups.get('spine_03') or obj.vertex_groups.new(name='spine_03')
        bm=bmesh.new()
        bm.from_mesh(obj.data)
        uv=bm.loops.layers.uv.active
        deform=bm.verts.layers.deform.verify()
        def tube(x, start, end, radius, color):
            rows=[]
            for z in (start,end):
                row=[]
                for k in range(8):
                    a=tau*k/8
                    pos=Vector((x+radius*cos(a),-.155-(z-1)*.32+radius*sin(a),z))
                    v=bm.verts.new(obj.matrix_world.inverted()@pos)
                    v[deform][group.index]=1.
                    row.append(v)
                rows.append(row)
            for k in range(8):
                f=bm.faces.new((rows[0][k], rows[0][(k+1)%8],rows[1][(k+1)%8],rows[1][k]))
                for l in f.loops: l[uv].uv=((color-.5)/39,.5)
        tube(0,.88,1.31,.079,8)
        tube(0,1.265,1.31,.084,2)
        for i,z in enumerate((1.49,1.56,1.52)):
            tube(i*.04-.04,1.26,z,.011,1)
            tube(i*.04-.04,z-.065,z,.019,22)
        bm.to_mesh(obj.data)
        bm.free()
    pipeline.export(pipeline.stage(spec['outputFbxPath']), [arm,*meshes], False)
    print(role, [m.name for m in meshes])

def longbow():
    pipeline.reset()
    with bpy.data.libraries.load(str(pipeline.raw/'Weapons/Blends/Bow_Wooden.blend')) as (src, dst):
        dst.objects = src.objects
    bow, = dst.objects
    bpy.context.collection.objects.link(bow)
    # The hand drives the centre of the string at runtime. Remove the rigid source string.
    bm = bmesh.new()
    bm.from_mesh(bow.data)
    bmesh.ops.delete(bm, geom=[f for f in bm.faces if f.material_index == 2], context='FACES')
    bm.to_mesh(bow.data)
    bm.free()
    vertices = [tuple(v.co * .24) for v in bow.data.vertices]
    faces = [list(f.vertices) for f in bow.data.polygons]
    ids = [1 if f.material_index else 3 for f in bow.data.polygons]
    pipeline.prop(dict(name='Longbow', fbxPath=ROOT+'Longbow.fbx'), vertices, faces, ids)

with TemporaryDirectory() as temp:
    pipeline.staging = Path(temp)
    outfit('AshDuelist','Ranger',dict(Body=10, Hood=12, Arms=13, Bracer=19, Belts=2,
            Boots=12, Legs=30, Pauldron=18, KneePads=19))
    if not duelist_only:
        outfit('HollowGuard', 'Peasant', dict(Arms=3,Body=4,Feet=8,Legs=28))
        outfit('KeepArcher', 'Ranger', dict(Body=39, Hood=38, Arms=12, Bracer=28, Belts=3,
                Boots=8, Legs=12, Pauldron=27, KneePads=27))
        longbow()
        for state, clip in CLIPS.items():
            pipeline.pending[pipeline.destination(ROOT+'Longbow/'+state+'.fbx')] = PACK/(clip+'.fbx')
        pipeline.pending[pipeline.destination(ROOT+'Longbow/Arissa.fbx')] = PACK/'Arissa.fbx'
        pipeline.pending[pipeline.destination(ROOT+'GuardWalk.fbx')] = pipeline.raw/'Animation/Pro Sword and Shield Pack/sword and shield walk.fbx'
    pipeline.publish()
