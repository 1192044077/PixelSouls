using PixelSoul.Core;
using PixelSoul.Gameplay.Enemy;
using PixelSoul.Presentation.PixelRig;
using UnityEngine;

namespace PixelSoul.Presentation.Vfx
{
    // A single actor-local pixel layer sampled at combat cadence. The travelling crest
    // uses a separate sprite because it can move several body lengths from the blade.
    internal sealed class CinderFire
    {
        private const int W = 352, H = 256, Ppu = PixelConstants.PixelsPerUnit;
        private readonly Color32[] _pixels = new Color32[W*H];
        private readonly Color32 _dark = PixelConstants.ParseHex("#32534A");
        private readonly Color32 _teal = PixelConstants.ParseHex(PixelConstants.HexSoulFireTeal);
        private readonly Color32 _bone = PixelConstants.ParseHex(PixelConstants.HexBoneWhiteHighlight);
        private readonly SpriteRenderer _body, _wave;
        private int _tick = -1, _frame = -1;
        private string _action;

        public CinderFire(SpriteRenderer arc)
        {
            SpriteRenderer Layer(string name, int w, int h, int baseline)
            {
                var r = new GameObject(name).AddComponent<SpriteRenderer>();
                r.transform.SetParent(arc.transform.parent, false);
                r.sharedMaterial = arc.sharedMaterial;
                r.sortingLayerID = arc.sortingLayerID;
                r.sortingOrder = arc.sortingOrder + 1;
                var tex = new Texture2D(w,h,TextureFormat.RGBA32,false)
                    { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
                r.sprite = Sprite.Create(tex, new Rect(0,0,w,h), new Vector2(.5f,(float)baseline/h),
                    Ppu, 0, SpriteMeshType.FullRect);
                return r;
            }
            _body = Layer("Soul fire", W, H, 24);
            _wave = Layer("Shockwave", 80, 48, 4);
            var crest = new Color32[80*48];
            for (int x = 2; x < 62; x++)
            {
                int peak = Mathf.RoundToInt(28 * Mathf.Pow(x/62f, 2) + 4 * Mathf.Sin(x*.68f));
                for (int y = 0; y <= peak; y++)
                {
                    int u = x - y/2;
                    if (u < 0) continue;
                    crest[(4+y)*80+u] = y >= peak-1 || x > 58 ? _bone : y > peak/2 ? _teal : _dark;
                }
            }
            _wave.sprite.texture.SetPixels32(crest);
            _wave.sprite.texture.Apply(false,true);
        }

        public void Hide()
        {
            _body.enabled = _wave.enabled = false;
            _tick = -1;
        }

        public void Tick(EnemyCombatController boss, Rig3DPixelPresenter rig)
        {
            var step = boss.ActiveAttackStep;
            string action = step?.AnimationStateName;
            int frame = boss.CurrentStateFrame;
            int tick = Mathf.FloorToInt(Time.time * PixelConstants.CombatTargetFps);
            int sign = boss.FacingSign;
            var pos = boss.transform.position;
            pos.x = Mathf.Round(pos.x*Ppu)/Ppu;
            pos.y = Mathf.Round(pos.y*Ppu)/Ppu;
            _body.transform.position = pos;
            _body.enabled = true;
            _body.flipX = _wave.flipX = sign < 0;
            _wave.enabled = boss.WaveDistance > 0;
            if (_wave.enabled) _wave.transform.position = pos + Vector3.right * (sign*boss.WaveDistance);
            if (tick == _tick && frame == _frame && action == _action) return;
            _tick = tick;
            _frame = frame;
            _action = action;
            System.Array.Clear(_pixels,0,_pixels.Length);
            if (action != "Cinder_Awaken" || frame >= step.ActiveStartFrame)
            {
                var eye = rig.ProjectBone(HumanBodyBones.Head) * Ppu;
                var spine = rig.ProjectBone(HumanBodyBones.Spine) * Ppu;
                for (int j = 1; j <= 10; j++)
                {
                    Pixel((int)eye.x+j,(int)eye.y+6,j > 6 ? _bone : _teal);
                    Pixel((int)eye.x+j,(int)eye.y+5,_teal);
                }
                var shoulder = rig.ProjectBone(HumanBodyBones.LeftUpperArm) * Ppu;
                for (int i = 0; i < 9; i++)
                {
                    float t = i/9f;
                    var edge = Vector2.Lerp(shoulder,spine,t) + new Vector2(-7-9*t,4-8*t);
                    Wisp(edge,i+19,18);
                }
                for (int i = 0; i < 18; i++)
                    Wisp(rig.BladePoint(.22f+.042f*i)*Ppu,i,10);
            }
            if (action == "Cinder_Awaken")
                Pulse(rig.ProjectBone(HumanBodyBones.Spine)*Ppu,frame-step.ActiveStartFrame,
                    Mathf.RoundToInt(step.HitboxSize.x*Ppu*.5f));
            _body.sprite.texture.SetPixels32(_pixels);
            _body.sprite.texture.Apply(false);
        }

        // Sparks contract into the armour, then scatter out from the torso.
        private void Pulse(Vector2 origin, int age, int radius)
        {
            if (age > 6) return;
            float t = age < 0 ? Mathf.Clamp01(-age / 18f) : Mathf.Min(1f,(age+1)*.5f);
            for (int i = 0; i < 54; i++)
            {
                float angle = i*2.39996f;
                var dir = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)*.52f);
                float dist = age < 0 ? 12 + t*(48+i*13%75) : t*(radius-i*19%46);
                int length = age < 0 ? 4 : (7-age)*(3+i%6);
                for (int j = 0; j < length; j++)
                {
                    var p = origin + dir*(dist-j);
                    if (p.y < 6) continue;
                    Pixel((int)p.x,(int)p.y,j < 3 ? _bone : _teal);
                    if (j > 3) Pixel((int)p.x,(int)p.y+1,_dark);
                }
            }
        }

        private void Wisp(Vector2 point, int seed, int height)
        {
            if (point.y < 4) return;
            int phase = (_tick + seed*7) % 13;
            int size = 3 + height*(6-Mathf.Abs(phase-6))/6;
            for (int i = 0; i < size; i++)
            {
                float t = (float)i/size;
                int x = (int)point.x + Mathf.RoundToInt(t*(3*Mathf.Sin(seed + _tick*.63f + 4*t)-3));
                int y = (int)point.y+i;
                Pixel(x,y,i == 0 ? _bone : _teal);
                if (t < .64f) Pixel(x-1,y,_dark);
                if (t < .32f) Pixel(x+1,y,_teal);
            }
            if (phase > 8) Pixel((int)point.x-phase/2,(int)point.y+phase+5,_teal);
        }

        private void Pixel(int x, int y, Color32 color)
        {
            x += W/2;
            y += 24;
            if (x >= 0 && x < W && y >= 24 && y < H) _pixels[y*W+x] = color;
        }

        public void Dispose()
        {
            foreach (var layer in new[] { _body, _wave })
            {
                if (!layer) continue;
                Object.Destroy(layer.sprite.texture);
                Object.Destroy(layer.sprite);
                Object.Destroy(layer.gameObject);
            }
        }
    }
}
