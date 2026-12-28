using PixelSoul.Core;
using PixelSoul.Core.Combat;
using PixelSoul.Gameplay.Combat;
using PixelSoul.Gameplay.Enemy;
using PixelSoul.Gameplay.Input;
using PixelSoul.Gameplay.World;
using PixelSoul.UI.GameHud;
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
        [SerializeField] private GameHudAssets hudAssets = null;
        [SerializeField] private DemoLevelCoordinator demoCoordinator = null;

        private readonly System.Collections.Generic.Dictionary<string, GUIContent> _labels = new();
        private readonly string[] _digits = { "0","1","2","3","4","5","6","7","8","9" };
        private readonly string[] _states = System.Enum.GetNames(typeof(CombatStateId));
        private readonly string[] _enemyStates = System.Enum.GetNames(typeof(EnemyStateId));
        private readonly string[] _tiers = System.Enum.GetNames(typeof(LoadTier));
        private readonly GameHudStateModel _state = new();
        private GameHudRenderer _renderer;
        private GUIStyle _label, _gold, _controls;
        private Texture2D _panel, _ink, _red, _teal, _ochre;
        private Vector3 _spawn;
        private Vector3[] _enemySpawns;
        private bool[] _wasPoiseBroken;
        private const string Controls = "A/D Move | S Crouch | W/K Jump | S+W Drop | LMB Light/Air | Shift+LMB Heavy/Plunge | RMB Guard/Parry | Space Roll | Q Swap | E Exec/Stairs | R Heal | F1-F4 | F5 Debug";

        public bool ShowDebugOverlay => _state.ShowDebugOverlay;
        public bool SuppressGameplayHud { get; set; }
        public void SetDebugOverlayVisible(bool visible) => _state.SetDebugOverlay(visible);

        private void Awake()
        {
            _spawn = player.transform.position;
            _enemySpawns = new Vector3[enemies.Length];
            _wasPoiseBroken = new bool[enemies.Length];
            for (int i = 0; i < enemies.Length; i++)
            {
                _enemySpawns[i] = enemies[i].transform.position;
                enemies[i].ResetForSandbox(_enemySpawns[i], enemies[i].InitialFacingSign);
            }
            _renderer = new GameHudRenderer(hudAssets);
            _panel = Swatch(WaldgeistColors.PanelBackground);
            _ink = Swatch(WaldgeistColors.OutlineAndFog);
            _red = Swatch(WaldgeistColors.BloodAccent);
            _teal = Swatch(WaldgeistColors.SoulFireAccent);
            _ochre = Swatch(WaldgeistColors.GoldAccent);
            _state.ResetAll(1f, 1f);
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
            if (demoCoordinator) demoCoordinator.OnBannerRequested += OnDemoBanner;
        }

        private void OnDisable()
        {
            player.OnParrySucceeded -= Parry;
            player.OnBackstabLanded -= Backstab;
            player.OnExecutionStarted -= Execution;
            if (demoCoordinator) demoCoordinator.OnBannerRequested -= OnDemoBanner;
        }

        private void OnDemoBanner(string text, int accent)
            => _state.ShowBanner(text, 1.35f, (HudBannerAccent)Mathf.Clamp(accent, 0, 2));

        private void Parry() => _state.ShowBanner("弹 反 成 功", 0.95f, HudBannerAccent.SoulFire);
        private void Backstab() => _state.ShowBanner("潜 行 背 刺", 0.90f, HudBannerAccent.Blood);
        private void Execution() => _state.ShowBanner("致 命 处 决", 1.00f, HudBannerAccent.Gold);

        private void Update()
        {
            if (input.DebugToggleHudPressed) _state.ToggleDebugOverlay();

            if (input.DebugResetPressed)
            {
                if (demoCoordinator)
                {
                    demoCoordinator.RespawnOrRestart();
                    for (int i = 0; i < _wasPoiseBroken.Length; i++) _wasPoiseBroken[i] = false;
                    _state.ResetAll(1f, 1f);
                    return;
                }
                player.TeleportTo(_spawn);
                player.ResetForSandbox(1);
                for (int i = 0; i < enemies.Length; i++)
                {
                    enemies[i].ResetForSandbox(_enemySpawns[i], enemies[i].InitialFacingSign);
                    _wasPoiseBroken[i] = false;
                }
                _state.ResetAll(1f, 1f);
                return;
            }
            if (input.DebugCycleLoadPressed) player.CycleDebugBagWeight();
            else if (input.DebugCycleRollPressed && player.CurrentStateId != CombatStateId.Roll)
                player.Equipment.CycleRollPreview();

            bool hasBoss = false, bossDead = false, allDead = enemies.Length > 0;
            float bossHp = 1f;
            float dt = Time.unscaledDeltaTime;
            for (int i = 0; i < enemies.Length; i++)
            {
                var enemy = enemies[i];
                if (!enemy) continue;
                if (!enemy.Health.IsDead) allDead = false;
                if (enemy.IsArenaBoss)
                {
                    hasBoss = true;
                    bossHp = enemy.Health.Normalized;
                    bossDead = enemy.Health.IsDead;
                }
                else _state.TickEnemyTrail(enemy.GetInstanceID(), enemy.Health.Normalized, dt);

                bool brokenNow = enemy.IsPoiseBroken;
                if (brokenNow && !_wasPoiseBroken[i])
                    _state.ShowBanner("破 韧 崩 解", 0.85f, HudBannerAccent.Gold);
                _wasPoiseBroken[i] = brokenNow;
            }

            _state.TickPlayerAndEndState(dt, player.Health.Normalized, player.Health.IsDead,
                hasBoss, bossHp, bossDead, allDead);
        }

        private void OnGUI()
        {
            if (Event.current.type != EventType.Repaint || SuppressGameplayHud) return;
            Matrix4x4 old = GUI.matrix;
            var cam = Camera.main;
            Rect vp = cam && cam.pixelWidth > 0 && cam.pixelHeight > 0
                ? cam.pixelRect
                : new Rect(0f, 0f, Screen.width, Screen.height);
            float scale = Mathf.Min(vp.width / PixelConstants.VirtualWidth,
                vp.height / PixelConstants.VirtualHeight);
            float offsetX = Mathf.Floor(vp.x + (vp.width - PixelConstants.VirtualWidth * scale) * 0.5f);
            float guiTop = Screen.height - (vp.y + vp.height);
            float offsetY = Mathf.Floor(guiTop + (vp.height - PixelConstants.VirtualHeight * scale) * 0.5f);
            GUI.matrix = Matrix4x4.TRS(new Vector3(offsetX, offsetY, 0f), Quaternion.identity,
                new Vector3(scale, scale, 1f));

            _renderer.Draw(player, enemies, _state, input && input.IsUsingGamepad, scale, offsetX, offsetY);
            if (_state.ShowDebugOverlay) DrawDebugTelemetry();

            GUI.matrix = old;
        }

        private void DrawDebugTelemetry()
        {
            if (_label == null)
            {
                _label = new GUIStyle { fontSize = 11, alignment = TextAnchor.MiddleLeft };
                _label.normal.textColor = WaldgeistColors.PrimaryText;
                _gold = new GUIStyle(_label);
                _gold.normal.textColor = WaldgeistColors.GoldAccent;
                _controls = new GUIStyle(_label) { fontSize = 10, alignment = TextAnchor.MiddleCenter };
            }

            PlayerDebugPanel();
            for (int i = 0; i < enemies.Length; i++) EnemyDebugPanel(enemies[i], 12 + i * 82);
            GUI.DrawTexture(new Rect(12, 514, 936, 20), _ink);
            Label(20, 515, Controls, _controls, 920);
        }

        private void PlayerDebugPanel()
        {
            GUI.DrawTexture(new Rect(16, 56, 260, 108), _panel);
            var equipment = player.Equipment;
            Label(24, 60, equipment.ActiveWeapon?.DisplayName ?? "Unarmed", _gold);
            Label(144, 60, equipment.OffhandShield == null ? "[Shield: NONE]" :
                equipment.IsOffhandActive ? "[Shield: ON]" : "[Shield: STOWED]");
            Label(24, 78, "Load");
            Number(80, 78, Mathf.RoundToInt(equipment.TotalLoadWeight));
            Label(84, 78, "/");
            Number(112, 78, Mathf.RoundToInt(equipment.MaxCarryWeight));
            Label(144, 78, _tiers[(int)equipment.CurrentLoadTier], _gold);
            Label(24, 96, "HP/SP");
            Number(112, 96, Mathf.CeilToInt(player.Health.CurrentHealth));
            Label(116, 96, "/");
            Number(146, 96, Mathf.CeilToInt(player.Stamina.CurrentStamina));
            if (equipment.RollPreview.HasValue)
                Label(156, 96, "F4 " + _tiers[(int)equipment.RollPreview.Value], _gold);
            else Label(216, 96, "12 FPS");
            Label(24, 114, _states[(int)player.CurrentStateId]);
            bool hidden = player.IsCrouching && AllEnemiesIdle();
            string stance = player.IsCrouching ? (hidden ? "STEALTH" : "CROUCH") :
                player.IsOnOneWayPlatform ? "1-WAY" : player.IsGrounded ? "GROUND" : "AIR";
            Label(114, 114, stance, _gold);
            int frameLeft = Number(266, 114, player.CurrentStateFrame);
            Label(frameLeft - 12, 114, "F");
            Label(24, 134, "Poise");
            Number(102, 134, Mathf.CeilToInt(player.Poise.CurrentPoise));
            Label(144, 134, "F5 Hide Debug", _gold);
        }

        private bool AllEnemiesIdle()
        {
            if (enemies == null) return true;
            for (int i = 0; i < enemies.Length; i++)
                if (enemies[i] && enemies[i].CurrentStateId != EnemyStateId.Idle && enemies[i].CurrentStateId != EnemyStateId.Dead)
                    return false;
            return true;
        }

        private void EnemyDebugPanel(EnemyCombatController enemy, int y)
        {
            GUI.DrawTexture(new Rect(684, y, 264, 76), _panel);
            Label(692, y + 4, enemy.DisplayName, _gold);
            Number(938, y + 4, Mathf.CeilToInt(enemy.Health.CurrentHealth));
            Bar(692, y + 22, "HP", enemy.Health.Normalized, _red);
            Bar(692, y + 36, "POISE", enemy.Poise.CurrentPoise / enemy.Poise.MaxPoise, _ochre);
            string detail = enemy.CurrentStateId == EnemyStateId.Executed ? "DOWNED (PROTECTED)"
                : enemy.CurrentStateId == EnemyStateId.GetUp ? "GETTING UP (PROTECTED)"
                : enemy.IsParriedStagger ? "PARRIED! [E] EXECUTE"
                : enemy.IsPoiseBroken ? "BROKEN! [E] EXECUTE"
                : enemy.IsArenaBoss && enemy.ActiveAttackStep != null ? enemy.ActiveAttackStep.AnimationStateName
                : _enemyStates[(int)enemy.CurrentStateId];
            Label(692, y + 53, detail, _gold, 240);
        }

        private void Bar(int x, int y, string name, float fraction, Texture2D fill)
        {
            Label(x, y, name);
            GUI.DrawTexture(new Rect(x + 48, y + 4, 200, 9), _ink);
            int width = Mathf.RoundToInt(Mathf.Clamp01(fraction) * 198);
            if (width > 0) GUI.DrawTexture(new Rect(x + 49, y + 5, width, 7), fill);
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
            (style ?? _label).Draw(new Rect(x, y, width, 16), content, false, false, false, false);
        }

        private void OnDestroy()
        {
            _renderer?.Dispose();
            Destroy(_panel);
            Destroy(_ink);
            Destroy(_red);
            Destroy(_teal);
            Destroy(_ochre);
        }
    }
}
