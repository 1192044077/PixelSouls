using System.Collections.Generic;
using PixelSoul.Core;
using PixelSoul.Gameplay.Enemy;
using UnityEngine;

namespace PixelSoul.Presentation.Vfx
{
    public sealed class ProjectileVisualBridge : MonoBehaviour
    {
        [SerializeField] private EnemyCombatController[] enemies = System.Array.Empty<EnemyCombatController>();
        [SerializeField] private Material spriteMaterial = null;
        private readonly List<Transform> _stones = new();
        private Sprite _sprite, _arrow;
        private Texture2D _arrowTexture;
        private Texture2D _texture;

        private void OnEnable()
        {
            foreach (var enemy in enemies)
                if (enemy) enemy.OnProjectileSpawned += Attach;
        }

        private void OnDisable()
        {
            foreach (var enemy in enemies)
                if (enemy) enemy.OnProjectileSpawned -= Attach;
        }

        private void Attach(EnemyProjectile2D projectile)
        {
            if (projectile.IsArrow)
            {
                if (!_arrow) BuildArrow();
                var arrow = new GameObject("Arrow").AddComponent<SpriteRenderer>();
                arrow.transform.SetParent(projectile.transform, false);
                arrow.sprite = _arrow;
                arrow.sortingOrder = 32;
                if (spriteMaterial) arrow.sharedMaterial = spriteMaterial;
                AlignArrow(projectile);
                _arrows.Add(projectile);
                return;
            }
            if (!_sprite) BuildSprite();
            var stone = new GameObject("Stone").AddComponent<SpriteRenderer>();
            stone.transform.SetParent(projectile.transform, false);
            stone.sprite = _sprite;
            stone.sortingOrder = 32;
            if (spriteMaterial) stone.sharedMaterial = spriteMaterial;
            _stones.Add(stone.transform);
        }

        private readonly List<EnemyProjectile2D> _arrows = new();

        // Keep the sprite local rotation at identity. Only the root follows the trajectory.
        private static void AlignArrow(EnemyProjectile2D projectile)
        {
            Vector2 v = projectile.Velocity;
            projectile.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(v.y, v.x) * Mathf.Rad2Deg);
        }

        private void BuildArrow()
        {
            _arrowTexture = new Texture2D(44, 8, TextureFormat.RGBA32, false)
                { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            _arrowTexture.SetPixels(new Color[44 * 8]);
            for (int x = 0; x < 44; x++)
            {
                int w = x < 8 ? 2 - x / 3 : x >= 37 ? (43 - x) / 2 : 0;
                for (int y = 3 - w; y <= 4 + w; y++)
                    _arrowTexture.SetPixel(x, y, PixelConstants.ParseHex(x >= 37 || x < 8
                        ? "#E3DDD1" : y == 4 ? "#A6884A" : "#46332C"));
            }
            _arrowTexture.Apply(false, true);
            _arrow = Sprite.Create(_arrowTexture, new Rect(0,0,44,8), new Vector2(.96f,.5f),
                PixelConstants.PixelsPerUnit, 0, SpriteMeshType.FullRect);
        }

        private void LateUpdate()
        {
            for (int i = _arrows.Count - 1; i >= 0; i--)
            {
                if (!_arrows[i]) _arrows.RemoveAt(i);
                else AlignArrow(_arrows[i]);
            }
            for (int i = _stones.Count - 1; i >= 0; i--)
            {
                if (!_stones[i]) _stones.RemoveAt(i);
                else _stones[i].Rotate(0, 0, 135f * Time.deltaTime);
            }
        }

        private void BuildSprite()
        {
            _texture = new Texture2D(16, 16, TextureFormat.RGBA32, false)
                { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            Color[] colors = { Color.clear, PixelConstants.ParseHex("#0B1016"), PixelConstants.ParseHex("#4F493B"),
                PixelConstants.ParseHex("#78735D"), PixelConstants.ParseHex("#E3DDD1") };
            string[] rows =
            {
                "0000001111100000", "0000114443310000", "0001433333331000", "0014333333333100",
                "0014333333322210", "0133333333222210", "0133333333222221", "0133333332222221",
                "1322333322222221", "1222222222222210", "0122222222233310", "0122222233333100",
                "0012222333331000", "0001222222210000", "0000112221100000", "0000001110000000"
            };
            for (int y = 0; y < 16; y++)
                for (int x = 0; x < 16; x++)
                    _texture.SetPixel(x, 15 - y, colors[rows[y][x] - '0']);
            _texture.Apply(false, true);
            _sprite = Sprite.Create(_texture, new Rect(0, 0, 16, 16), new Vector2(.5f, .5f),
                PixelConstants.PixelsPerUnit, 0, SpriteMeshType.FullRect);
        }

        private void OnDestroy()
        {
            if (_arrow) Destroy(_arrow);
            if (_arrowTexture) Destroy(_arrowTexture);
            if (_sprite) Destroy(_sprite);
            if (_texture) Destroy(_texture);
        }
    }
}
