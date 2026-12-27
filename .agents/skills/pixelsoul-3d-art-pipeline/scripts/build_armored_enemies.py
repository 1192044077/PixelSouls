"""Headless Blender build for the two armoured enemy art kits. Uses the shared male manifest."""
import sys
from pathlib import Path
from tempfile import TemporaryDirectory
from math import cos, sin, tau
import bpy
import bmesh
from mathutils import Vector
sys.dont_write_bytecode = True
sys.path.insert(0, str(Path(__file__).resolve().parent))
import build_pixel_art_assets as p

ROOT = 'Assets/_Project/Art/Models/Enemies/'


class Plate:
    def __init__(self):
        self.vertices, self.faces, self.ids, self.weights = [], [], [], []

    def row(self, points, bone, color, previous=None, wrap=True):
        row = []
        for pt in points:
            row.append(len(self.vertices))
            self.vertices.append(pt)
            self.weights.append(bone)
        if previous:
            for i in range(0 if wrap else 1, len(row)):
                self.faces.append((previous[i-1],previous[i],row[i],row[i-1]))
                self.ids.append(color(i) if callable(color) else color)
        return row

    def shell(self, bone, x, y, profile, n=12):
        prev = None
        for z,rx,ry,col in profile:
            points = [(x+rx*sin(tau*i/n),y-ry*cos(tau*i/n),z) for i in range(n)]
            row = self.row(points, bone, col, prev)
            if prev is None:
                self.faces.append(tuple(reversed(row)))
                self.ids.append(13)
            prev = row
        self.faces.append(tuple(prev))
        self.ids.append(12)

    def rigid(self, name):
        return p.prop(dict(name=name,fbxPath=ROOT+name+'.fbx'),self.vertices,self.faces,self.ids)

    def attach(self, obj):
        bm = bmesh.new()
        bm.from_mesh(obj.data)
        uv = bm.loops.layers.uv.active
        deform = bm.verts.layers.deform.verify()
        inv = obj.matrix_world.inverted()
        verts = []
        for pos, bone in zip(self.vertices, self.weights):
            group = obj.vertex_groups.get(bone) or obj.vertex_groups.new(name=bone)
            v = bm.verts.new(inv@Vector(pos))
            v[deform][group.index] = 1
            verts.append(v)
        for indices, color in zip(self.faces, self.ids):
            face = bm.faces.new([verts[i] for i in indices])
            for loop in face.loops:
                loop[uv].uv = ((color-.5)/39,.5)
        bm.to_mesh(obj.data)
        bm.free()


def helm(role, boss):
    h = Plate()
    metal, light, edge = (12,18,1) if boss else (19,20,22)
    # Relative to HeadSocket. Negative Y points along the visor.
    def slit(i):
        return (38 if boss else 15) if min(i,17-i)<=4 else 13
    h.shell(None,0,-.016,[
        (.003,.107,.145,13),(.028,.109,.155,edge),
        (.075,.117,.166,lambda i: 13 if i in (2,4,13,15) else metal),
        (.086,.122,.17,light),(.114,.121,.162,slit),
        (.128,.13,.174,edge),(.139,.123,.154,13),
        (.184,.112,.129,metal),(.208,.078,.094,light),(.217,.035,.051,metal)],16)
    # Leave the underside open at the neck.
    h.faces.pop(0)
    h.ids.pop(0)
    if boss:
        for j in range(9):
            a=tau*j/9
            x,y=.109*sin(a),-.016-.132*cos(a)
            top=.305 if j in (2,7) else .257 if j%2 else .233
            h.shell(None,x,y,[(.136,.025,.023,2),(.182,.032,.027,1),(top,.003,.004,25)],5)
    else:
        prev=None
        for y,z,r in [(.018,.222,.01),(.043,.259,.049),(.154,.232,.04),(.245,.165,.027),(.28,.121,.003)]:
            prev=h.row([(.042*sin(tau*i/8),y,z+r*cos(tau*i/8)) for i in range(8)],None,
                       lambda i: 4 if i<4 else 7,prev)
    return h.rigid(role+'Helm')


def plate(role, boss, meshes):
    metal, edge, bevel = (12,1,18) if boss else (19,22,20)
    swatches = dict(Bracer=bevel,Arms=13,Body=12 if boss else 5,Belts=2,
                    Boots=12,Legs=30,Pauldron=metal,KneePads=bevel)
    for obj in meshes:
        if not obj.name.startswith('Male_Ranger'): continue
        c = swatches[obj.name.split('_')[-1]]
        for f in obj.data.polygons:
            for i in f.loop_indices:
                obj.data.uv_layers.active.data[i].uv = (((13 if f.normal.z<-.5 else c)-.5)/39,.5)
    g = Plate()
    g.shell('spine_03',0,-.01,[(1.076,.167,.147,12),(1.104,.175,.159,edge),
        (1.215,.218,.195,metal),(1.267,.216,.191,bevel),(1.33,.162,.148,metal),
        (1.349,.143,.14,edge),(1.389,.129,.128,13)])
    g.shell('pelvis',0,-.018,[(.785,.208,.17,13),(.808,.211,.176,edge),
        (.914,.177,.155,metal),(.932,.185,.159,bevel),(.994,.15,.142,13),
        (1.016,.16,.152,edge),(1.048,.156,.148,8)])
    for side,x in [('l',-1),('r',1)]:
        w=.172 if boss else .137
        g.shell('upperarm_'+side,x*.225,-.052,[(1.172,w,.142,13),(1.194,w+.01,.165,edge),
            (1.257,w-.01,.151,metal),(1.274,w+.01,.172,bevel),
            (1.3,w+.012,.177,edge),(1.401,w*.73,.114,metal),(1.435,w*.32,.064,bevel)])
        g.shell('calf_'+side,x*.1,-.022,[(.107,.074,.085,12),(.147,.076,.093,bevel),(.168,.078,.095,edge),
            (.367,.082,.109,metal),(.39,.089,.116,edge),(.44,.093,.122,13),
            (.492,.086,.112,metal),(.522,.056,.087,bevel)])
        g.shell('thigh_'+side,x*.1,-.014,[(.555,.089,.108,12),(.625,.093,.114,edge),
            (.802,.108,.146,metal),(.85,.106,.126,bevel)])
    # Pleated, double-sided mantle. Keep the free edge clear of the rear leg.
    prev=inner=None
    for j,(z,y,w) in enumerate([(1.365,-.068,.161),(1.25,-.214,.231),
                                  (1.02,-.267,.236),(.804,-.308,.25),
                                  (.571,-.416,.272),(.38,-.52,.313)]):
        if j>3 and not boss: break
        points=[]
        for i in range(17):
            u=i/8-1
            hem = (.047*(i%5)+.065*(i%2)-.085) if j==(5 if boss else 3) else 0
            points.append((w*u,y+.105*u*u-.035*(i%2),z+hem-.065*u*u))
        anchor=['spine_03','spine_03','spine_02','spine_01','pelvis','pelvis'][j]
        row=g.row(points,anchor,lambda i: edge if i in (1,16) else
                  (7 if i%2 else 5) if boss else (4 if i%2 else 6),prev,False)
        inner=g.row([(x,y+.003,z) for x,y,z in reversed(points)],anchor,11 if boss else 5,inner,False)
        prev=row
    g.attach(next(o for o in meshes if o.name.endswith('_Body')))

def kite():
    g=Plate()
    path=[(0,-.546),(.201,-.287),(.296,.153),(.283,.355),
          (0,.464),(-.283,.355),(-.296,.153),(-.201,-.287)]
    prev=None
    for size,y,c in [(1,-.085,8),(1,-.132,12),(.94,-.157,22),(.89,-.164,2),
                     (.83,-.159,13),(.27,-.217,lambda i: 4 if i in (0,1,4,5) else 18),
                     (.22,-.229,1),(.12,-.246,13),(.032,-.26,22)]:
        row=g.row([(x*size,y,z*size) for x,z in path],None,c,prev)
        if prev is None:
            g.faces.append(tuple(reversed(row)))
            g.ids.append(8)
        prev=row
    g.faces.append(tuple(prev))
    g.ids.append(1)
    g.shell(None,0,-.048,[(-.102,.028,.065,8),(.111,.028,.065,8)],8)
    # Rotate the pointed shield into the calibrated forearm frame.
    g.vertices=[(z,y,-x) for x,y,z in g.vertices]
    return g.rigid('IronKite')


def greatblade():
    g=Plate()
    g.shell(None,0,0,[(-.35,.019,.019,2),(-.312,.046,.046,1),(-.28,.023,.023,2),
        (.101,.022,.022,8),(.12,.035,.035,1),(.154,.029,.029,12)],8)
    g.shell(None,0,0,[(.106,.185,.025,2),(.139,.179,.046,1),(.174,.119,.026,12)],8)
    prev=None
    for z,w,d in [(.15,.11,.037),(.24,.122,.048),(.29,.104,.046),
                  (.99,.083,.035),(1.07,.061,.018),(1.19,.001,.001)]:
        prev=g.row([(w*x,d*y,z) for x,y in [(0,-1),(.67,-.75),(1,0),(.67,.75),
            (0,1),(-.67,.75),(-1,0),(-.67,-.75)]],None,
            lambda i: 22 if i in (2,3,6,7) else 2 if z<=.24 else 18 if i in (0,5) else 12,prev)
    return g.rigid('CinderBlade')


with TemporaryDirectory() as temp:
    p.staging=Path(temp)
    p.paint()
    clips=p.audit()
    for role,boss in [('IronWarden',False),('CinderKnight',True)]:
        p.reset()
        p.character['outputFbxPath']=ROOT+role+'.fbx'
        arm,meshes,skull=p.hero()
        assert len(arm.data.bones)==65
        plate(role,boss,meshes)
        hat=helm(role,boss)
        p.export(p.stage(p.character['outputFbxPath']),[arm,*meshes],False)
        shield=kite() if not boss else None
        sword=greatblade() if boss else p.load(p.destination(p.props['Weapon_StraightSword']['fbxPath']))[0]
        actions={k:v for k,v in clips.items() if k[0]==('override' if boss else 'base')
                 and k[1] in ('Idle','Run','Guard_Shield','Attack_Light_01','Attack_Heavy','Stagger','Dead')}
        p.validate(arm,meshes,actions,hat,shield,sword)
    p.pending={k:v for k,v in p.pending.items() if k.parent==Path(ROOT).resolve()}
    assert len(p.pending)==6
    p.publish()
