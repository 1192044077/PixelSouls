using System;
using System.Collections.Generic;
using PixelSoul.Gameplay.Enemy;

namespace PixelSoul.UI.GameHud
{
    public enum HudBannerAccent { Gold = 0, Blood = 1, SoulFire = 2 }
    public enum EndScreenKind { None = 0, Death = 1, Victory = 2 }

    /// <summary>
    /// 平滑受伤残影血条模型：回血瞬时跟进，扣血短暂停顿后缓降。
    /// </summary>
    public sealed class HpTrailModel
    {
        private const float HoldSeconds = 0.28f;
        private const float DecayRate = 0.55f;

        public float DisplayedRatio { get; private set; }
        private float _holdRemaining;

        public HpTrailModel(float initialRatio = 1f)
        {
            DisplayedRatio = Clamp01(initialRatio);
        }

        public void Snap(float ratio)
        {
            DisplayedRatio = Clamp01(ratio);
            _holdRemaining = 0f;
        }

        public void Tick(float currentRatio, float deltaTime)
        {
            float target = Clamp01(currentRatio);
            float dt = deltaTime > 0f ? deltaTime : 0f;
            if (target >= DisplayedRatio)
            {
                DisplayedRatio = target;
                _holdRemaining = 0f;
                return;
            }

            if (_holdRemaining <= 0f && DisplayedRatio - target > 0.0001f && dt == 0f)
            {
                _holdRemaining = HoldSeconds;
                return;
            }

            if (_holdRemaining > 0f)
            {
                _holdRemaining = Math.Max(0f, _holdRemaining - dt);
                return;
            }

            DisplayedRatio = Math.Max(target, DisplayedRatio - DecayRate * dt);
        }

        public void NotifyDamageDrop(float previousRatio, float newRatio)
        {
            float prev = Clamp01(previousRatio);
            float next = Clamp01(newRatio);
            if (next < prev)
            {
                if (DisplayedRatio < prev) DisplayedRatio = prev;
                _holdRemaining = HoldSeconds;
            }
        }

        private static float Clamp01(float v) => v < 0f ? 0f : v > 1f ? 1f : v;
    }

    public struct EnemyBarSlot
    {
        public int Index;
        public float CenterX;
        public float TopY;
        public float Width;
        public float Height;
        public bool IsElite;
    }

    /// <summary>
    /// 正式 HUD 纯逻辑状态（无 Unity UI 依赖，供 EditMode 全量单测）。
    /// </summary>
    public sealed class GameHudStateModel
    {
        private const float CurtainFadeDuration = 0.85f;

        public bool ShowDebugOverlay { get; private set; }
        public HpTrailModel PlayerHpTrail { get; } = new HpTrailModel(1f);
        public HpTrailModel BossHpTrail { get; } = new HpTrailModel(1f);
        public EndScreenKind EndScreen { get; private set; }
        public float EndScreenAlpha { get; private set; }
        public string BannerText { get; private set; } = string.Empty;
        public HudBannerAccent BannerAccent { get; private set; } = HudBannerAccent.Gold;
        public float BannerRemaining { get; private set; }

        private readonly Dictionary<int, HpTrailModel> _enemyTrails = new();
        private readonly Dictionary<int, float> _enemyPrevHp = new();
        private float _playerPrevHp = 1f;
        private float _bossPrevHp = 1f;

        public void ToggleDebugOverlay() => ShowDebugOverlay = !ShowDebugOverlay;
        public void SetDebugOverlay(bool visible) => ShowDebugOverlay = visible;

        public void ShowBanner(string text, float duration, HudBannerAccent accent = HudBannerAccent.Gold)
        {
            BannerText = text ?? string.Empty;
            BannerAccent = accent;
            BannerRemaining = duration > 0f ? duration : 0f;
        }

        public void ResetAll(float playerHpRatio = 1f, float bossHpRatio = 1f)
        {
            PlayerHpTrail.Snap(playerHpRatio);
            BossHpTrail.Snap(bossHpRatio);
            _playerPrevHp = Clamp01(playerHpRatio);
            _bossPrevHp = Clamp01(bossHpRatio);
            _enemyTrails.Clear();
            _enemyPrevHp.Clear();
            EndScreen = EndScreenKind.None;
            EndScreenAlpha = 0f;
            BannerText = string.Empty;
            BannerRemaining = 0f;
        }

        public void TickPlayerAndEndState(float deltaTime, float playerHpRatio, bool playerDead,
            bool hasBoss, float bossHpRatio, bool bossDead, bool allEnemiesDead)
        {
            float dt = deltaTime > 0f ? deltaTime : 0f;
            if (BannerRemaining > 0f)
            {
                BannerRemaining = Math.Max(0f, BannerRemaining - dt);
                if (BannerRemaining <= 0f) BannerText = string.Empty;
            }

            float pHp = Clamp01(playerHpRatio);
            if (pHp < _playerPrevHp - 0.0001f) PlayerHpTrail.NotifyDamageDrop(_playerPrevHp, pHp);
            PlayerHpTrail.Tick(pHp, dt);
            _playerPrevHp = pHp;

            if (hasBoss)
            {
                float bHp = Clamp01(bossHpRatio);
                if (bHp < _bossPrevHp - 0.0001f) BossHpTrail.NotifyDamageDrop(_bossPrevHp, bHp);
                BossHpTrail.Tick(bHp, dt);
                _bossPrevHp = bHp;
            }

            EndScreenKind desired = playerDead ? EndScreenKind.Death
                : (hasBoss ? bossDead : allEnemiesDead) ? EndScreenKind.Victory
                : EndScreenKind.None;

            if (desired == EndScreenKind.None)
            {
                EndScreen = EndScreenKind.None;
                EndScreenAlpha = 0f;
            }
            else
            {
                if (EndScreen != desired)
                {
                    EndScreen = desired;
                    EndScreenAlpha = 0f;
                }
                EndScreenAlpha = Clamp01(EndScreenAlpha + dt / CurtainFadeDuration);
            }
        }

        public float TickEnemyTrail(int enemyKey, float currentHpRatio, float deltaTime)
        {
            float hp = Clamp01(currentHpRatio);
            if (!_enemyTrails.TryGetValue(enemyKey, out var trail))
            {
                trail = new HpTrailModel(hp);
                _enemyTrails[enemyKey] = trail;
                _enemyPrevHp[enemyKey] = hp;
                return trail.DisplayedRatio;
            }

            float prev = _enemyPrevHp[enemyKey];
            if (hp < prev - 0.0001f) trail.NotifyDamageDrop(prev, hp);
            trail.Tick(hp, deltaTime);
            _enemyPrevHp[enemyKey] = hp;
            return trail.DisplayedRatio;
        }

        public static bool IsEliteEnemy(string enemyId)
            => string.Equals(enemyId, "enemy.iron_warden", StringComparison.Ordinal) ||
               string.Equals(enemyId, "enemy.ash_duelist", StringComparison.Ordinal);

        public static bool ShouldShowWorldBar(EnemyStateId state, float hpNorm, float poiseNorm,
            bool isDead, bool isArenaBoss)
        {
            if (isArenaBoss || isDead) return false;
            bool fullVitals = hpNorm >= 0.999f && poiseNorm >= 0.999f;
            if (state == EnemyStateId.Idle && fullVitals) return false;
            return true;
        }

        public static string FormatInteractPrompt(string rawPrompt, bool isUsingGamepad)
        {
            if (string.IsNullOrWhiteSpace(rawPrompt)) return string.Empty;
            string key = isUsingGamepad ? "[↑]" : "[E]";
            if (rawPrompt.IndexOf("EXECUTE", StringComparison.OrdinalIgnoreCase) >= 0 ||
                rawPrompt.Contains("处决"))
                return key + " 处决";
            if (rawPrompt.IndexOf("Light Bonfire", StringComparison.OrdinalIgnoreCase) >= 0)
                return key + " 点亮魂火";
            if (rawPrompt.IndexOf("Rest at Bonfire", StringComparison.OrdinalIgnoreCase) >= 0)
                return key + " 于魂火休整";
            if (rawPrompt.IndexOf("Traverse Fog", StringComparison.OrdinalIgnoreCase) >= 0)
                return key + " 穿过雾门";
            if (rawPrompt.IndexOf("Locked Shortcut", StringComparison.OrdinalIgnoreCase) >= 0)
                return key + " 捷径从上层锁住";
            if (rawPrompt.IndexOf("Stair", StringComparison.OrdinalIgnoreCase) >= 0 ||
                rawPrompt.Contains("楼梯"))
                return key + " 上下楼梯";
            return isUsingGamepad ? rawPrompt.Replace("[E]", "[↑]") : rawPrompt;
        }

        public static void ResolveVerticalOverlap(IList<EnemyBarSlot> slots, float minTopY = 54f)
        {
            if (slots == null || slots.Count <= 1) return;
            // Deterministic separation: sort bottom-most first so upper bars lift cleanly without jitter.
            for (int i = 0; i < slots.Count; i++)
            {
                for (int j = i + 1; j < slots.Count; j++)
                {
                    var a = slots[i];
                    var b = slots[j];
                    float halfW = (a.Width + b.Width) * 0.5f + 4f;
                    if (Math.Abs(a.CenterX - b.CenterX) >= halfW) continue;
                    float minGap = Math.Max(a.Height, b.Height) + 5f;
                    if (Math.Abs(a.TopY - b.TopY) < minGap)
                    {
                        b.TopY = Math.Max(minTopY, a.TopY - minGap);
                        slots[j] = b;
                    }
                }
            }
        }

        private static float Clamp01(float v) => v < 0f ? 0f : v > 1f ? 1f : v;
    }
}
