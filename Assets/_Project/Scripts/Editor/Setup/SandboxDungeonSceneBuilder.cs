using System.IO;
using System.Linq;
using PixelSoul.Core;
using PixelSoul.Presentation.Cameras;
using PixelSoul.Presentation.Environment;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;
using Object = UnityEngine.Object;
using PixelPerfectCamera = UnityEngine.Experimental.Rendering.Universal.PixelPerfectCamera;

namespace PixelSoul.Editor.Setup
{
    public static class SandboxDungeonSceneBuilder
    {
        public const string ScenePath = "Assets/_Project/Scenes/Sandbox_Dungeon.scene";
        private const string Materials = "Packages/com.unity.render-pipelines.universal/Runtime/Materials/";
        private static T Get<T>(string path) where T:Object =>
            AssetDatabase.LoadAssetAtPath<T>(path) ?? throw new FileNotFoundException(path);
        private static Sprite Art(string name) => Get<Sprite>(DungeonArtImporter.Art+name+".png");
        private static Material Material(bool lit) => Get<Material>(Materials+(lit?"Sprite-Lit-Default.mat":"Sprite-Unlit-Default.mat"));

        [MenuItem("PixelSoul/Phase 1C/Rebuild Dungeon Art and Sandbox")]
        private static void Rebuild()
        {
            if (File.Exists(ScenePath) && !EditorUtility.DisplayDialog("Dungeon","Rebuild "+ScenePath+"?", "Rebuild","Cancel")) return;
            Build();
        }

        // The committed scene is self-contained. Only a fresh art bake needs Pixel Crawler.
        public static void Build()
        {
            // Defer past the current inspector/Game view event. Replacing renderers
            // during that event can leave URP culling with stale transform data.
            EditorApplication.update -= BuildOnUpdate;
            EditorApplication.update += BuildOnUpdate;
        }

        private static void BuildOnUpdate()
        {
            EditorApplication.update -= BuildOnUpdate;
            if (EditorApplication.isPlayingOrWillChangePlaymode || SceneManager.sceneCount != 1 ||
                SceneManager.GetActiveScene().isDirty) throw new System.InvalidOperationException("Save and close other scenes before rebuilding.");
            new DungeonArtImporter().Generate();
            var scene=EditorSceneManager.OpenScene(SandboxVerticalSceneBuilder.ScenePath);
            if (!EditorSceneManager.SaveScene(scene,ScenePath)) throw new IOException(ScenePath);
            var roots=scene.GetRootGameObjects();
            var arena=roots.Single(x=>x.name=="Environment2D").transform;
            // Leave the sentinel outside the opening frame and beyond detection range.
            var guard=roots.Single(x=>x.name=="Enemy_RuinSentinel_Throw");
            var archer=roots.Single(x=>x.name=="Enemy_RuinSentinel_Retreat");
            guard.transform.position=new Vector3(3.875f,0,0);
            archer.transform.position=new Vector3(9.5f,0,0);
            PixelArtPipelineTool.BindDungeonEnemy(guard,false);
            PixelArtPipelineTool.BindDungeonEnemy(archer,true);
            PixelArtPipelineTool.PlaceDuelist(guard,archer);
            PixelArtPipelineTool.PlaceWarden(guard);
            var camera=roots.Single(x=>x.name=="Main Camera").transform;
            camera.GetComponent<PixelPerfectCamera>().cropFrame=PixelPerfectCamera.CropFrame.Windowbox;
            var follow=new SerializedObject(camera.GetComponent<PixelCameraFollow2D>());
            follow.FindProperty("offsetY").floatValue=2.25f;
            follow.FindProperty("minY").floatValue=2.25f;
            follow.FindProperty("maxY").floatValue=7.25f;
            follow.ApplyModifiedPropertiesWithoutUndo();
            camera.position=new Vector3(camera.position.x,2.25f,-10);

            foreach(var sr in arena.GetComponentsInChildren<SpriteRenderer>()) Object.DestroyImmediate(sr);
            foreach(var light in arena.GetComponentsInChildren<Light2D>())
            {
                if(light.lightType!=Light2D.LightType.Global) Object.DestroyImmediate(light.gameObject);
                else { light.color=PixelConstants.ParseHex("#879EA3"); light.intensity=1.36f; }
            }
            foreach(var t in arena.GetComponentsInChildren<Transform>().Reverse())
                if(t!=arena && t.childCount==0 && t.GetComponents<Component>().Length==1) Object.DestroyImmediate(t.gameObject);

            Place(arena,Art("Valley"),-960,-192,-50);
            Place(arena,Art("Arcade"),-960,-192,-40,true);
            var grid=Child(arena,"Walkable stone",0,0).AddComponent<Grid>();
            var map=Child(grid.transform,"Deck",0,0).AddComponent<Tilemap>();
            map.tileAnchor=Vector3.zero;
            var renderer=map.gameObject.AddComponent<TilemapRenderer>();
            renderer.sharedMaterial=Material(true);
            renderer.sortingOrder=-5;
            var blocks=Enumerable.Range(0,4).Select(i=>Get<Tile>(DungeonArtImporter.Tiles+"Stone"+i+".asset")).ToArray();
            for(int x=-15;x<15;x++) map.SetTile(new Vector3Int(x,-1,0),blocks[(x+15)%4]);
            for(int x=-7;x<10;x++) map.SetTile(new Vector3Int(x,4,0),blocks[(x+9)%4]);
            map.CompressBounds();
            foreach(int x in new[]{-824,760})
            {
                var wall=Place(arena,Art("Buttress"),x,0,3,true);
                wall.drawMode=SpriteDrawMode.Tiled;
                wall.size=new Vector2(1,12);
            }

            // Same solid floors, triggers and one-way platform effectors as Sandbox_Vertical.
            foreach(var west in new[]{true,false})
            {
                var platform=arena.Find(west?"Platform_OneWay_Throw":"Platform_OneWay_Retreat");
                var bridge=Art(west?"BridgeWest":"BridgeEast");
                int w=(int)bridge.rect.width;
                var box=platform.GetComponent<BoxCollider2D>();
                if(Mathf.Abs(w-box.size.x*64)>.51f) throw new System.InvalidOperationException(platform.name);
                Place(platform,bridge,-w/2,-56,2);
                var stairs=arena.Find(west?"StairPortal_Lower":"StairPortal_Upper");
                stairs.localPosition=new Vector3(Mathf.Round(stairs.localPosition.x*64)/64,stairs.localPosition.y,0);
                Place(stairs,Art("Stair"),-80,0,-14,true);
                Lamp(stairs,0,146,"#3B6D62",2.5f,.36f);
            }

            var frames=Enumerable.Range(0,4).Select(i=>Art("Fire"+i)).ToArray();
            var mote=Art("Mote");
            int phase=0;
            foreach(int y in new[]{0,320})
            foreach(int x in new[]{-720,-432,-144,144,432,720})
            {
                var light=Lamp(arena,x,y+149,"#A6884A",2.1f,.32f);
                var fire=Place(light.transform,frames[0],-18,-33,-10);
                var particles=new SpriteRenderer[14];
                for(int j=0;j<particles.Length;j++)
                {
                    var particle=Place(light.transform,mote,0,0,-8);
                    particle.color=PixelConstants.ParseHex(j<4?"#A6884A":"#879EA3");
                    particles[j]=particle;
                }
                light.gameObject.AddComponent<DungeonHearth>().Configure(light,fire,frames,particles,phase);
                phase+=13;
            }
            if (!EditorSceneManager.SaveScene(scene,ScenePath)) throw new IOException(ScenePath);
            // Reload serialized tile chunks and renderer bounds before the first Game view repaint.
            EditorSceneManager.OpenScene(ScenePath);
            EditorApplication.QueuePlayerLoopUpdate();
        }

        private static GameObject Child(Transform parent,string name,int px,int py)
        {
            var obj=new GameObject(name);
            obj.transform.SetParent(parent,false);
            obj.transform.localPosition=new Vector3(px,py,0)/PixelConstants.PixelsPerUnit;
            return obj;
        }

        private static SpriteRenderer Place(Transform parent,Sprite sprite,int x,int y,int order,bool lit=false)
        {
            var sr=Child(parent,sprite.name,x,y).AddComponent<SpriteRenderer>();
            sr.sprite=sprite;
            sr.sharedMaterial=Material(lit);
            sr.sortingOrder=order;
            return sr;
        }

        private static Light2D Lamp(Transform parent,int x,int y,string hex,float radius,float intensity)
        {
            var light=Child(parent,"Sconce",x,y).AddComponent<Light2D>();
            light.lightType=Light2D.LightType.Point;
            light.color=PixelConstants.ParseHex(hex);
            light.blendStyleIndex=1; // Renderer2D additive light over the cold multiply pass.
            light.intensity=intensity;
            light.pointLightInnerRadius=.28f;
            light.pointLightOuterRadius=radius;
            return light;
        }
    }
}
