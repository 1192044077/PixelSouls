using System;
using System.Collections.Generic;
using PixelSoul.Core;
using PixelSoul.Data.Combat;
using PixelSoul.Gameplay.Combat;
using PixelSoul.Gameplay.Enemy;
using PixelSoul.UI.Palette;
using UnityEngine;

namespace PixelSoul.UI.GameHud
{
    /// <summary>
    /// 暗黑中世纪像素风正式 HUD 绘制器（严格遵循 960x540 栅格与 Waldgeist 39 色）。
    /// </summary>
    public sealed partial class GameHudRenderer : IDisposable
    {
        private readonly GameHudAssets _assets;
        private readonly Dictionary<string, GUIContent> _contentCache = new();
        private readonly List<EnemyBarSlot> _visibleSlots = new(16);
        private readonly List<EnemyCombatController> _visibleEnemies = new(16);
        private readonly Texture2D _ink, _panel, _ironMid, _ironEdge, _ironLight;
        private readonly Texture2D _gold, _goldDark, _bloodBright, _bloodMid, _bloodDark;
        private readonly Texture2D _trail, _soul, _soulDark, _exhausted, _bone;
        private GUIStyle _bossName, _prompt, _badge, _count, _banner, _curtainTitle, _curtainSub, _micro;

        public GameHudRenderer(GameHudAssets assets)
        {
            _assets = assets;
            _ink = Swatch(WaldgeistColors.OutlineAndFog);
            _panel = Swatch(WaldgeistColors.PanelBackground);
            _ironMid = Swatch(WaldgeistColors.IronMid);
            _ironEdge = Swatch(WaldgeistColors.IronEdge);
            _ironLight = Swatch(WaldgeistColors.IronLight);
            _gold = Swatch(WaldgeistColors.GoldAccent);
            _goldDark = Swatch(WaldgeistColors.GoldDark);
            _bloodBright = Swatch(WaldgeistColors.BloodAccent);
            _bloodMid = Swatch(WaldgeistColors.BloodMid);
            _bloodDark = Swatch(WaldgeistColors.BloodDark);
            _trail = Swatch(WaldgeistColors.TrailGhost);
            _soul = Swatch(WaldgeistColors.SoulFireAccent);
            _soulDark = Swatch(WaldgeistColors.SoulFireDark);
            _exhausted = Swatch(WaldgeistColors.ExhaustedAccent);
            _bone = Swatch(WaldgeistColors.PrimaryText);
        }

        private void EnsureStyles()
        {
            if (_bossName != null) return;
            _bossName = Style(13, TextAnchor.MiddleCenter, WaldgeistColors.PrimaryText, FontStyle.Bold);
            _prompt = Style(13, TextAnchor.MiddleCenter, WaldgeistColors.PrimaryText, FontStyle.Bold);
            _badge = Style(9, TextAnchor.UpperLeft, WaldgeistColors.SecondaryText, FontStyle.Bold);
            _count = Style(12, TextAnchor.LowerRight, WaldgeistColors.PrimaryText, FontStyle.Bold);
            _banner = Style(15, TextAnchor.MiddleCenter, WaldgeistColors.PrimaryText, FontStyle.Bold);
            _curtainTitle = Style(28, TextAnchor.MiddleCenter, WaldgeistColors.PrimaryText, FontStyle.Bold);
            _curtainSub = Style(12, TextAnchor.MiddleCenter, WaldgeistColors.SecondaryText, FontStyle.Normal);
            _micro = Style(10, TextAnchor.MiddleCenter, WaldgeistColors.GoldAccent, FontStyle.Bold);
        }

        public void Draw(PlayerCombatController player, EnemyCombatController[] enemies,
            GameHudStateModel state, bool isUsingGamepad, float scale, float offsetX, float offsetY)
        {
            EnsureStyles();
            if (!player) return;

            DrawPlayerVitals(player, state);
            DrawEquipmentSlots(player, isUsingGamepad);

            DrawWorldEnemyBars(enemies, state, scale, offsetX, offsetY, out EnemyCombatController boss);
            bool showBossBar = boss != null && boss.IsEncounterActive && (!boss.Health.IsDead || state.EndScreenAlpha < 0.95f);
            if (showBossBar)
                DrawBossBar(boss, state);

            if (!string.IsNullOrEmpty(player.CurrentInteractPrompt) && state.EndScreen == EndScreenKind.None)
                DrawInteractPrompt(GameHudStateModel.FormatInteractPrompt(player.CurrentInteractPrompt, isUsingGamepad), showBossBar);

            if (state.BannerRemaining > 0f && !string.IsNullOrEmpty(state.BannerText))
                DrawCombatBanner(state.BannerText, state.BannerAccent);

            if (state.EndScreen != EndScreenKind.None && state.EndScreenAlpha > 0.01f)
                DrawEndCurtain(state.EndScreen, state.EndScreenAlpha, boss != null);
        }

        private void DrawPlayerVitals(PlayerCombatController player, GameHudStateModel state)
        {
            const int x = 20, y = 14;
            DrawOrnateBar(x, y, 196, 11, player.Health.Normalized, state.PlayerHpTrail.DisplayedRatio,
                _bloodMid, _bloodBright, _bloodDark, goldTrim: true);
            DrawCrest(x - 5, y + 2, soulFire: false);

            float spNorm = player.Stamina.MaxStamina > 0f
                ? Mathf.Clamp01(player.Stamina.CurrentStamina / player.Stamina.MaxStamina) : 0f;
            bool exhausted = player.Stamina.CurrentStamina <= 0f;
            DrawOrnateBar(x + 4, y + 16, 158, 8, spNorm, spNorm,
                _soul, _soul, _soulDark, goldTrim: false, exhaustedOutline: exhausted);
            if (exhausted && Mathf.FloorToInt(Time.unscaledTime * 6f) % 2 == 0)
                ShadowLabel(x + 168, y + 12, 68, 16, "精力耗尽", _micro, WaldgeistColors.BloodAccent);

            float poiseNorm = player.Poise.MaxPoise > 0f
                ? Mathf.Clamp01(player.Poise.CurrentPoise / player.Poise.MaxPoise) : 0f;
            DrawOrnateBar(x + 4, y + 29, 110, 5, poiseNorm, poiseNorm,
                _gold, _gold, _goldDark, goldTrim: false);

            if (player.IsCrouching)
                ShadowLabel(x + 120, y + 23, 44, 16, "潜行", _micro, WaldgeistColors.SoulFireAccent);
        }

        private void DrawEquipmentSlots(PlayerCombatController player, bool isUsingGamepad)
        {
            const int y = 490;
            const int size = 34;
            var equip = player.Equipment;

            DrawSlotBox(16, y, size);
            bool isGreatsword = equip.ActiveWeapon?.Archetype == WeaponArchetype.Greatsword;
            Texture2D weaponTex = _assets
                ? (isGreatsword ? _assets.GreatswordIcon : _assets.StraightSwordIcon) : null;
            DrawSlotIcon(16, y, size, weaponTex, 1f);
            ShadowLabel(19, y + 2, 18, 12, isUsingGamepad ? "Y" : "Q", _badge, WaldgeistColors.SecondaryText);

            int sx = 16 + size + 6;
            DrawSlotBox(sx, y, size);
            if (equip.OffhandShield != null)
            {
                float alpha = equip.IsOffhandActive ? 1f : 0.35f;
                DrawSlotIcon(sx, y, size, _assets ? _assets.WoodenShieldIcon : null, alpha);
                if (!equip.IsOffhandActive)
                    ShadowLabel(sx + 4, y + 19, 26, 12, "收", _micro, WaldgeistColors.SecondaryText);
            }

            int fx = sx + size + 6;
            DrawSlotBox(fx, y, size);
            int flasks = player.RemainingFlasks;
            Texture2D flaskTex = _assets ? (flasks > 0 ? _assets.FlaskFullIcon : _assets.FlaskEmptyIcon) : null;
            DrawSlotIcon(fx, y, size, flaskTex, flasks > 0 ? 1f : 0.65f);
            ShadowLabel(fx + 3, y + 2, 18, 12, isUsingGamepad ? "X" : "R", _badge, WaldgeistColors.SecondaryText);
            ShadowLabel(fx + 6, y + 16, 24, 15, flasks.ToString(), _count,
                flasks > 0 ? WaldgeistColors.PrimaryText : WaldgeistColors.BloodAccent);
        }

        private void DrawWorldEnemyBars(EnemyCombatController[] enemies, GameHudStateModel state,
            float scale, float offsetX, float offsetY, out EnemyCombatController boss)
        {
            boss = null;
            if (enemies == null || enemies.Length == 0) return;
            var cam = Camera.main;
            _visibleSlots.Clear();
            _visibleEnemies.Clear();

            for (int i = 0; i < enemies.Length; i++)
            {
                var enemy = enemies[i];
                if (!enemy) continue;
                if (enemy.IsArenaBoss)
                {
                    boss = enemy;
                    continue;
                }

                float hpNorm = enemy.Health.Normalized;
                float poiseNorm = enemy.Poise.MaxPoise > 0f ? enemy.Poise.CurrentPoise / enemy.Poise.MaxPoise : 1f;
                if (!GameHudStateModel.ShouldShowWorldBar(enemy.CurrentStateId, hpNorm, poiseNorm,
                    enemy.Health.IsDead, false))
                    continue;
                if (!cam) continue;

                var col = enemy.GetComponent<Collider2D>();
                float topYWorld = col ? col.bounds.max.y + 0.36f : enemy.transform.position.y + 2.05f;
                Vector3 sp = cam.WorldToScreenPoint(new Vector3(enemy.transform.position.x, topYWorld, 0f));
                if (sp.z <= 0f) continue;

                float vx = (sp.x - offsetX) / scale;
                float vy = (Screen.height - sp.y - offsetY) / scale;
                if (vx < -40f || vx > PixelConstants.VirtualWidth + 40f ||
                    vy < -20f || vy > PixelConstants.VirtualHeight + 20f)
                    continue;

                bool elite = GameHudStateModel.IsEliteEnemy(enemy.EnemyId);
                float w = elite ? 62f : 48f;
                float h = elite ? 14f : 11f;
                _visibleSlots.Add(new EnemyBarSlot
                {
                    Index = _visibleEnemies.Count,
                    CenterX = Mathf.Clamp(vx, w * 0.5f + 6f, PixelConstants.VirtualWidth - w * 0.5f - 6f),
                    TopY = Mathf.Clamp(vy - h, 52f, 430f),
                    Width = w,
                    Height = h,
                    IsElite = elite
                });
                _visibleEnemies.Add(enemy);
            }

            GameHudStateModel.ResolveVerticalOverlap(_visibleSlots);
            for (int i = 0; i < _visibleSlots.Count; i++)
            {
                var slot = _visibleSlots[i];
                var enemy = _visibleEnemies[i];
                int bx = Mathf.RoundToInt(slot.CenterX - slot.Width * 0.5f);
                int by = Mathf.RoundToInt(slot.TopY);
                int bw = Mathf.RoundToInt(slot.Width);
                float trail = state.TickEnemyTrail(enemy.GetInstanceID(), enemy.Health.Normalized, 0f);
                int hpH = slot.IsElite ? 6 : 5;
                DrawOrnateBar(bx, by, bw, hpH, enemy.Health.Normalized, trail,
                    _bloodMid, _bloodBright, _bloodDark, goldTrim: slot.IsElite);

                float poiseNorm = enemy.Poise.MaxPoise > 0f
                    ? Mathf.Clamp01(enemy.Poise.CurrentPoise / enemy.Poise.MaxPoise) : 0f;
                bool broken = enemy.IsExecutable;
                DrawCompactPoiseBar(bx, by + hpH + 2, bw, 3, broken ? 0f : poiseNorm, broken);

                if (broken)
                    ShadowLabel(bx - 12, by - 14, bw + 24, 14, "破绽", _micro, WaldgeistColors.GoldAccent);
            }
        }

        private void DrawBossBar(EnemyCombatController boss, GameHudStateModel state)
        {
            const int barW = 508;
            const int barX = (PixelConstants.VirtualWidth - barW) / 2;
            const int barY = 486;
            bool phase2 = boss.IsAwakened;

            ShadowLabel(barX, barY - 21, barW, 18, boss.DisplayName, _bossName,
                phase2 ? WaldgeistColors.PrimaryText : WaldgeistColors.GoldAccent);

            if (phase2)
                DrawRect(barX - 3, barY - 3, barW + 6, 20, _soulDark);

            DrawOrnateBar(barX, barY, barW, 10, boss.Health.Normalized, state.BossHpTrail.DisplayedRatio,
                _bloodMid, _bloodBright, _bloodDark, goldTrim: !phase2, soulTrim: phase2);

            float poiseNorm = boss.Poise.MaxPoise > 0f
                ? Mathf.Clamp01(boss.Poise.CurrentPoise / boss.Poise.MaxPoise) : 0f;
            DrawCompactPoiseBar(barX + 12, barY + 13, barW - 24, 4,
                boss.Health.IsDead || boss.IsExecutable ? 0f : poiseNorm, boss.IsExecutable);

            DrawCrest(barX - 7, barY + 2, soulFire: phase2);
            DrawCrest(barX + barW - 4, barY + 2, soulFire: phase2);
        }

        private void DrawInteractPrompt(string text, bool hasBossBar)
        {
            int w = text.Length > 7 ? 172 : 136, h = 24;
            int x = (PixelConstants.VirtualWidth - w) / 2;
            int y = hasBossBar ? 430 : 464;
            DrawFrame(x, y, w, h, goldTrim: true);
            ShadowLabel(x, y + 3, w, 18, text, _prompt, WaldgeistColors.GoldAccent);
        }

        private void DrawCombatBanner(string text, HudBannerAccent accent)
        {
            int w = 176, h = 26;
            int x = (PixelConstants.VirtualWidth - w) / 2;
            int y = 26;
            DrawFrame(x, y, w, h, goldTrim: accent == HudBannerAccent.Gold, soulTrim: accent == HudBannerAccent.SoulFire);
            Color fg = accent == HudBannerAccent.Blood ? WaldgeistColors.BloodAccent
                : accent == HudBannerAccent.SoulFire ? WaldgeistColors.SoulFireAccent
                : WaldgeistColors.GoldAccent;
            ShadowLabel(x, y + 4, w, 18, text, _banner, fg);
        }

        private void DrawEndCurtain(EndScreenKind kind, float alpha, bool isBossArena)
        {
            Color old = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, alpha * 0.78f);
            GUI.DrawTexture(new Rect(0, 0, PixelConstants.VirtualWidth, PixelConstants.VirtualHeight), _ink);

            GUI.color = new Color(1f, 1f, 1f, alpha);
            int lineW = 340, lineX = (PixelConstants.VirtualWidth - lineW) / 2;
            Texture2D lineTex = kind == EndScreenKind.Death ? _bloodMid : _gold;
            DrawRect(lineX, 224, lineW, 1, lineTex);
            DrawRect(lineX + 24, 227, lineW - 48, 1, _ironEdge);
            DrawRect(lineX + 24, 293, lineW - 48, 1, _ironEdge);
            DrawRect(lineX, 296, lineW, 1, lineTex);

            string title = kind == EndScreenKind.Death ? "已 阵 亡"
                : isBossArena ? "灰 烬 熄 灭" : "战 斗 胜 利";
            Color titleColor = kind == EndScreenKind.Death ? WaldgeistColors.BloodAccent : WaldgeistColors.GoldAccent;
            ShadowLabel(200, 236, 560, 46, title, _curtainTitle, titleColor);
            ShadowLabel(240, 308, 480, 22, "按 F1 重新挑战", _curtainSub, WaldgeistColors.SecondaryText);
            GUI.color = old;
        }
    }
}
