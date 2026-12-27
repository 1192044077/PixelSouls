using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Tilemaps;
using Object = UnityEngine.Object;

namespace PixelSoul.Editor.Setup
{
    // Pixel coordinates start at the lower left. All drawing operations take Waldgeist indices.
    internal sealed partial class DungeonArtImporter
    {
        internal const string Art = "Assets/_Project/Art/Environment/Dungeon/";
        internal const string Tiles = "Assets/_Project/Art/Tilemaps/Dungeon/";
        private const string Source = @"D:\UnityProjects\美术素材\新建文件夹\Pixel Crawler - Free Pack\Environment\Tilesets\Dungeon_Tiles.png";
        private readonly Color32[] palette = File.ReadAllLines("Assets/Art/Palettes/waldgeist.hex")
            .Where(x => x.Length == 6).Select(x => (Color32)PixelSoul.Core.PixelConstants.ParseHex("#" + x)).ToArray();
        private readonly System.Random random = new System.Random(1731);
        private int R(int n) => random.Next(n);
        private int width, height;
        private Color32[] pixels;
        private void Begin(int w, int h)
        {
            width = w;
            height = h;
            pixels = new Color32[w * h];
        }
        private void Dot(int x, int y, int c)
        {
            if ((uint)x < width && (uint)y < height) pixels[y * width + x] = palette[c];
        }
        private void Box(int x, int y, int w, int h, int c)
        {
            for (int j = Mathf.Max(0,y); j < Mathf.Min(height,y+h); j++)
                for (int i = Mathf.Max(0,x); i < Mathf.Min(width,x+w); i++) pixels[j*width+i] = palette[c];
        }
        private void Disc(int x, int y, int radius, int c)
        {
            for (int j = -radius; j <= radius; j++)
            {
                int dx = (int)Math.Sqrt(radius*radius-j*j);
                Box(x-dx,y+j,dx*2+1,1,c);
            }
        }
        private void Beam(int x, int y, int u, int v, int w, int c)
        {
            int n = Math.Max(Math.Abs(x-u), Math.Abs(y-v));
            for (int i=0; i<=n; i++) Box(x+(u-x)*i/Math.Max(1,n),y+(v-y)*i/Math.Max(1,n),w,w,c);
        }

        // Nearest palette match for the supplied torn pennant and carved iron tracery.
        private void Stamp(Texture2D src, int sx, int sy, int w, int h, int x, int y, int scale)
        {
            for (int i=0; i<w; i++)
            for (int j=0; j<h; j++)
            {
                Color32 s = src.GetPixel(sx+i,src.height-1-sy-j);
                if (s.a<128) continue;
                int best=0, distance=int.MaxValue;
                for (int k=0; k<palette.Length; k++)
                {
                    Color32 p=palette[k];
                    int r=s.r-p.r, g=s.g-p.g, b=s.b-p.b;
                    int d=2*r*r+3*g*g+b*b;
                    if (d<distance) { distance=d; best=k; }
                }
                Box(x+i*scale,y+(h-1-j)*scale,scale,scale,best);
            }
        }

        internal void Generate()
        {
            if (palette.Length!=39) throw new InvalidDataException("Expected 39 Waldgeist colors.");
            Directory.CreateDirectory(Art);
            Directory.CreateDirectory(Tiles);
            var source = new Texture2D(2,2,TextureFormat.RGBA32,false);
            try
            {
                if (!source.LoadImage(File.ReadAllBytes(Source))) throw new InvalidDataException(Source);
                Begin(1920,960);
                Box(0,0,width,height,14);
                Vista(192,true);
                Vista(512,false);
                Save("Valley");
                Begin(1920,960);
                Arcade(192,source);
                Arcade(512,source);
                Foundation();
                BrokenGallery();
                for (int x=0; x<width; x+=41+R(77)) Rubble(x,192);
                for (int x=512; x<1600; x+=58+R(108)) Rubble(x,512);
                Save("Arcade");
            }
            finally { Object.DestroyImmediate(source); }
            for (int i=0; i<4; i++) { Stone(i); Save("Stone"+i,true); }
            Bridge(230); Save("BridgeWest");
            Bridge(218); Save("BridgeEast");
            Stair(); Save("Stair");
            for (int i=0; i<4; i++) { Flame(i); Save("Fire"+i); }
            Begin(1,1); Dot(0,0,20); Save("Mote");
            Begin(64,64);
            Box(0,0,64,64,14);
            for(int i=0;i<4;i++)
            {
                Box(1,i*16+1,62,15,13);
                Box(1,i*16+1,7,15,12);
                Box(56,i*16+1,7,15,12);
                Box(1,i*16+15,62,1,11);
            }
            Save("Buttress");
            AssetDatabase.SaveAssets();
        }

        private void Save(string name, bool tile=false)
        {
            string path=Art+name+".png";
            var t=new Texture2D(width,height,TextureFormat.RGBA32,false);
            t.SetPixels32(pixels);
            t.Apply();
            byte[] bytes=t.EncodeToPNG();
            Object.DestroyImmediate(t);
            if (!File.Exists(path) || !File.ReadAllBytes(path).SequenceEqual(bytes))
            {
                File.WriteAllBytes(path,bytes);
                AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
            }
            var imp=(TextureImporter)AssetImporter.GetAtPath(path);
            imp.textureType=TextureImporterType.Sprite;
            imp.spriteImportMode=SpriteImportMode.Single;
            imp.spritePixelsPerUnit=64;
            imp.filterMode=FilterMode.Point;
            imp.mipmapEnabled=false;
            imp.alphaIsTransparency=false;
            imp.textureCompression=TextureImporterCompression.Uncompressed;
            imp.wrapMode=TextureWrapMode.Clamp;
            imp.npotScale=TextureImporterNPOTScale.None;
            var settings=new TextureImporterSettings();
            imp.ReadTextureSettings(settings);
            settings.spriteMeshType=SpriteMeshType.FullRect;
            settings.spriteAlignment=(int)SpriteAlignment.BottomLeft;
            imp.SetTextureSettings(settings);
            imp.SaveAndReimport();
            if (!tile) return;
            string asset=Tiles+name+".asset";
            var block=AssetDatabase.LoadAssetAtPath<Tile>(asset);
            if (!block) { block=ScriptableObject.CreateInstance<Tile>(); AssetDatabase.CreateAsset(block,asset); }
            block.sprite=AssetDatabase.LoadAssetAtPath<Sprite>(path);
            block.colliderType=Tile.ColliderType.None;
            EditorUtility.SetDirty(block);
        }

        private void Vista(int y,bool moon)
        {
            Box(0,y,width,320,12);
            // Broken cloud banks and receding blue ridges.
            for (int i=0;i<width;i++)
            {
                int z=(int)(12*Math.Sin(i*.016)+6*Math.Cos(i*.047))+R(3);
                Box(i,y,1,220+z,15);
                Box(i,y,1,155+z,17);
            }
            for(int k=0;k<220;k++) Dot(R(width),y+160+R(110),R(3)==0?19:17);
            if (moon)
            {
                Disc(635,y+171,35,16);
                Disc(635,y+171,29,18);
                Disc(635,y+171,25,21);
                Disc(635,y+171,23,20);
                for(int j=0;j<26;j++) Box(613+R(32),y+154+R(27),R(8),1,21);
            }
            for (int i=0;i<105;i++)
            {
                int x=R(width),h=y+118+R(107);
                if (moon && h>y+158 && h<y+184 && x<670 && x>470) continue;
                for(int j=0;j<7;j++) Box(x+R(65),h+R(7),R(54),1+R(2),j%2==0?17:16);
            }
            for(int l=0;l<3;l++)
            {
                int z=0;
                for(int x=0;x<width;x++)
                {
                    z=Mathf.Clamp(z+R(5)-2,-9,9);
                    int h=115-23*l+(int)(Math.Sin(x*.024+l)*17+Math.Cos(x*.049)*8)+z;
                    Box(x,y,1,h,l==0?16:l==1?15:11);
                    if(l==2 && R(7)==0) Pine(x,y+h-8,12+R(27),11);
                }
            }
            for(int x=40;x<width;x+=288)
            {
                if (x!=616 && x!=1192) continue;
                int baseX=x+106;
                for(int n=-2;n<=2;n++)
                {
                    int cx=baseX+n*23, h=94+R(35)+(2-Math.Abs(n))*18;
                    if (x==1192) h-=31;
                    int w=n==0?14:8;
                    Box(cx-w,y,2*w,h,12);
                    Box(cx-w,y,3,h,11);
                    Box(cx-w-2,y+h-4,2*w+4,5,12);
                    for(int u=0;u<2*w;u++) Box(cx-w+u,y+h,1,2+(w-Math.Abs(w-u))*3,12);
                    Box(cx,y+h+3*w,1,11,12);
                    for(int u=0;u<4;u++) Box(cx-4+R(8),y+h-12-R(38),1,3,R(5)==0?0:13);
                }
            }
            for(int x=0;x<width;x+=6+R(12)) Pine(x,y,30+R(44),12);
            for(int i=0;i<120;i++) Box(R(width),y+R(64),20+R(66),1,11);
        }

        private void Pine(int x,int y,int h,int c)
        {
            for(int i=0;i<h;i++)
            {
                int w=(h-i)/5+R(2)-(i%6)/3;
                Box(x-w,y+i,1+2*w,1,c);
            }
        }

    }
}
