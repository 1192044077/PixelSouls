using PixelSoul.Core;
using PixelSoul.Gameplay.Combat;
using PixelSoul.Gameplay.Enemy;
using PixelSoul.Gameplay.Input;
using PixelSoul.UI.Palette;
using UnityEngine;

namespace PixelSoul.UI.DebugHud
{
    [DefaultExecutionOrder(30)]
    public sealed class CombatDebugHud : MonoBehaviour
    {
        [SerializeField] private PlayerCombatController player = null;
        [SerializeField] private UnityInputSource input = null;
        [SerializeField] private EnemyCombatController[] enemies = null;

        private readonly System.Collections.Generic.Dictionary<string, GUIContent> _labels = new();
        private readonly string[] _digits = { "0","1","2","3","4","5","6","7","8","9" };
        private readonly string[] _states = System.Enum.GetNames(typeof(CombatStateId));
        private readonly string[] _enemyStates = System.Enum.GetNames(typeof(EnemyStateId));
        private readonly string[] _tiers = System.Enum.GetNames(typeof(PixelSoul.Core.Combat.LoadTier));
        private GUIStyle _label, _gold, _banner, _prompt, _controls;
        private Texture2D _panel, _ink, _red, _teal, _ochre;
        private Vector3 _spawn;
        private Vector3[] _enemySpawns;
        private float _bannerUntil;
        private string _bannerText = string.Empty;
        private const string Controls = "A/D Move | S Crouch | W/K Jump | S+W Drop | LMB Light/Air | Shift+LMB Heavy/Plunge | RMB Guard/Parry | Space Roll | Q Swap | E Exec/Stairs | R Heal | F1-F4";

        private void Awake()
        {
            _spawn = player.transform.position;
            _enemySpawns = new Vector3[enemies.Length];
            for (int i = 0; i < enemies.Length; i++)
            {
                _enemySpawns[i] = enemies[i].transform.position;
                // Apply serialized initial facing (supports stealth back-turned sentinels).
                enemies[i].ResetForSandbox(_enemySpawns[i], enemies[i].InitialFacingSign);
            }
            _panel = Swatch(WaldgeistColors.PanelBackground);
            _ink = Swatch(WaldgeistColors.OutlineAndFog);
            _red = Swatch(WaldgeistColors.BloodAccent);
            _teal = Swatch(WaldgeistColors.SoulFireAccent);
            _ochre = Swatch(WaldgeistColors.GoldAccent);
        }

        private static Texture2D Swatch(Color color)
        {
            var tex = new Texture2D(1, 1, TextureFormat.RGBA32, false)
                { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            tex.SetPixel(0, 0, color);
            tex.Apply(false, true);
            return tex;
        }

        private void OnEnable()
        {
            player.OnParrySucceeded += Parry;
            player.OnBackstabLanded += Backstab;
            player.OnExecutionStarted += Execution;
        }
        private void OnDisable()
        {
            player.OnParrySucceeded -= Parry;
            player.OnBackstabLanded -= Backstab;
            player.OnExecutionStarted -= Execution;
        }
        private void ShowBanner(string text, float duration) { _bannerText = text; _bannerUntil = Time.time + duration; }
        private void Parry() => ShowBanner("PARRY! 1.5x VULNERABLE", 1f);
        private void Backstab() => ShowBanner("BACKSTAB! 1.75x", .9f);
        private void Execution()
        {
            float mult = PixelSoul.Gameplay.Combat.States.ExecuteState.GetDamageMultiplier(player?.Equipment?.ActiveWeapon);
            ShowBanner($"EXECUTE! {mult:0.0}x", 1f);
        }

        private void Update()
        {
            if (input.DebugResetPressed)
            {
                _bannerUntil = 0;
                _bannerText = string.Empty;
                player.TeleportTo(_spawn);
                player.ResetForSandbox(1);
                for (int i = 0; i < enemies.Length; i++) enemies[i].ResetForSandbox(_enemySpawns[i], enemies[i].InitialFacingSign);
            }
            else if (input.DebugCycleLoadPressed) player.CycleDebugBagWeight();
            else if (input.DebugCycleRollPressed && player.CurrentStateId != CombatStateId.Roll)
                player.Equipment.CycleRollPreview();
        }

        private void OnGUI()
        {
            if (Event.current.type != EventType.Repaint) return;
            if (_label == null)
            {
                _label = new GUIStyle { fontSize = 12, alignment = TextAnchor.MiddleLeft };
                _label.normal.textColor = WaldgeistColors.PrimaryText;
                _gold = new GUIStyle(_label);
                _gold.normal.textColor = WaldgeistColors.GoldAccent;
                _prompt = new GUIStyle(_gold) { fontSize = 14, alignment = TextAnchor.MiddleCenter };
                _controls = new GUIStyle(_label) { fontSize = 10, alignment = TextAnchor.MiddleCenter };
                _banner = new GUIStyle(_label) { fontSize = 16, alignment = TextAnchor.MiddleCenter };
            }

            Matrix4x4 old = GUI.matrix;
            float scale = Mathf.Min(Screen.width / (float)PixelConstants.VirtualWidth,
                Screen.height / (float)PixelConstants.VirtualHeight);
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1));
            PlayerPanel();
            for (int i = 0; i < enemies.Length; i++) EnemyPanel(enemies[i], 12 + i * 86);
            if (Time.time < _bannerUntil && !string.IsNullOrEmpty(_bannerText))
            {
                GUI.DrawTexture(new Rect(350, 16, 260, 30), _ink);
                Label(350, 22, _bannerText, _banner, 260);
            }
            if (!string.IsNullOrEmpty(player.CurrentInteractPrompt))
            {
                GUI.DrawTexture(new Rect(360, 463, 240, 32), _ink);
                Label(360, 470, player.CurrentInteractPrompt, _prompt, 240);
            }
            GUI.DrawTexture(new Rect(12, 506, 936, 24), _ink);
            Label(20, 509, Controls, _controls, 920);
            GUI.matrix = old;
        }

        private void PlayerPanel()
        {
            GUI.DrawTexture(new Rect(12, 12, 264, 132), _panel);
            Bar(20, 16, "HP", player.Health.Normalized, _red);
            Bar(20, 31, "STA", player.Stamina.CurrentStamina / player.Stamina.MaxStamina, _teal);
            Bar(20, 46, "POISE", player.Poise.CurrentPoise / player.Poise.MaxPoise, _ochre);
            var equipment = player.Equipment;
            Label(20, 66, equipment.ActiveWeapon?.DisplayName ?? "Unarmed", _gold);
            Label(142, 66, equipment.OffhandShield == null ? "[Shield: NONE]" :
                equipment.IsOffhandActive ? "[Shield: ON]" : "[Shield: STOWED]");
            Label(20, 84, "Load");
            Number(76, 84, Mathf.RoundToInt(equipment.TotalLoadWeight));
            Label(80, 84, "/");
            Number(108, 84, Mathf.RoundToInt(equipment.MaxCarryWeight));
            Label(142, 84, _tiers[(int)equipment.CurrentLoadTier], _gold);
            Label(20, 102, "Flasks [R]");
            Number(108, 102, player.RemainingFlasks);
            if (equipment.RollPreview.HasValue)
            {
                Label(142, 102, "F4 Roll");
                Label(208, 102, _tiers[(int)equipment.RollPreview.Value], _gold);
            }
            else Label(226, 102, "12 FPS");
            Label(20, 120, _states[(int)player.CurrentStateId]);
            bool hidden = player.IsCrouching && AllEnemiesIdle();
            string stance = player.IsCrouching ? (hidden ? "STEALTH" : "CROUCH") :
                player.IsOnOneWayPlatform ? "1-WAY" : player.IsGrounded ? "GROUND" : "AIR";
            Label(110, 120, stance, _gold);
            // Leave ten 8px digits for long-running states.
            int frameLeft = Number(268, 120, player.CurrentStateFrame);
            Label(frameLeft - 12, 120, "F");
        }

        private bool AllEnemiesIdle()
        {
            if (enemies == null) return true;
            for (int i = 0; i < enemies.Length; i++)
                if (enemies[i] && enemies[i].CurrentStateId != EnemyStateId.Idle && enemies[i].CurrentStateId != EnemyStateId.Dead)
                    return false;
            return true;
        }

        private void BossPanel(EnemyCombatController boss)
        {
            GUI.DrawTexture(new Rect(198, 439, 564, 56), _panel);
            Label(214, 443, boss.DisplayName, _gold);
            string hint = boss.Health.IsDead ? "胜利    F1 重新挑战" :
                player.Health.IsDead ? "阵亡    F1 重试" :
                boss.IsExecutable ? "破绽    E 处决" : "";
            var step = boss.ActiveAttackStep;
            if (hint.Length == 0 && step?.AnimationStateName == "Cinder_Slam")
            {
                if (boss.WaveDistance > 0) hint = "冲击波    跳跃";
                else if (boss.CurrentStateFrame < step.ActiveStartFrame) hint = "重砸    不可弹反";
                else if (boss.CurrentStateFrame >= step.ActiveEndFrameExclusive) hint = "收招";
            }
            if (hint.Length == 0 && boss.IsAwakened)
                hint = step?.AnimationStateName switch
                {
                    "Cinder_Awaken" => boss.CurrentStateFrame < step.ActiveStartFrame
                        ? "魂火蓄力    远离" : "魂火觉醒",
                    "Cinder_Forward" => "前斩",
                    "Cinder_Counter" => "回身斩",
                    "Cinder_Rise" => "上挑",
                    _ => "魂火"
                };
            Label(500, 443, hint, _gold, 200);
            Number(741, 443, Mathf.CeilToInt(boss.Health.CurrentHealth));
            GUI.DrawTexture(new Rect(212, 465, 536, 13), _ink);
            int hp = Mathf.RoundToInt(532 * boss.Health.Normalized);
            if (hp > 0) GUI.DrawTexture(new Rect(214, 467, hp, 9), _red);
            GUI.DrawTexture(new Rect(212, 480, 536, 7), _ink);
            int poise = Mathf.RoundToInt(532 * boss.Poise.CurrentPoise / boss.Poise.MaxPoise);
            if (poise > 0 && !boss.Health.IsDead && !boss.IsExecutable)
                GUI.DrawTexture(new Rect(214, 482, poise, 3), _ochre);
        }

        private void EnemyPanel(EnemyCombatController enemy, int y)
        {
            if (enemy.IsArenaBoss)
            {
                BossPanel(enemy);
                return;
            }
            GUI.DrawTexture(new Rect(684, y, 264, 78), _panel);
            Label(692, y + 4, enemy.DisplayName, _gold);
            Bar(692, y + 22, "HP", enemy.Health.Normalized, _red);
            Bar(692, y + 37, "POISE", enemy.Poise.CurrentPoise / enemy.Poise.MaxPoise, _ochre);
            if (enemy.CurrentStateId == EnemyStateId.Executed) Label(692, y + 55, "DOWNED (PROTECTED)", _gold);
            else if (enemy.CurrentStateId == EnemyStateId.GetUp) Label(692, y + 55, "GETTING UP (PROTECTED)", _gold);
            else if (enemy.IsParriedStagger) Label(692, y + 55, "PARRIED! [E] EXECUTE", _gold);
            else if (enemy.IsPoiseBroken) Label(692, y + 55, "BROKEN! [E] EXECUTE", _gold);
            else Label(692, y + 55, _enemyStates[(int)enemy.CurrentStateId]);
        }

        private void Bar(int x, int y, string name, float fraction, Texture2D fill)
        {
            Label(x, y, name);
            GUI.DrawTexture(new Rect(x + 48, y + 4, 200, 10), _ink);
            int width = Mathf.RoundToInt(Mathf.Clamp01(fraction) * 198);
            if (width > 0) GUI.DrawTexture(new Rect(x + 49, y + 5, width, 8), fill);
        }

        private int Number(int right, int y, int value)
        {
            value = Mathf.Max(0, value);
            do
            {
                right -= 8;
                Label(right, y, _digits[value % 10]);
                value /= 10;
            } while (value > 0);
            return right;
        }

        private void Label(int x, int y, string text, GUIStyle style = null, int width = 160)
        {
            if (!_labels.TryGetValue(text, out var content))
                _labels.Add(text, content = new GUIContent(text));
            (style ?? _label).Draw(new Rect(x, y, width, 18), content, false, false, false, false);
        }

        private void OnDestroy()
        {
            Destroy(_panel);
            Destroy(_ink);
            Destroy(_red);
            Destroy(_teal);
            Destroy(_ochre);
        }
    }
}
