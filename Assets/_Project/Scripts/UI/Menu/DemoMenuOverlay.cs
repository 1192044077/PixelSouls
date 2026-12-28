using PixelSoul.Core;
using PixelSoul.Gameplay.World;
using PixelSoul.UI.DebugHud;
using PixelSoul.UI.Palette;
using UnityEngine;
using UnityEngine.InputSystem;

namespace PixelSoul.UI.Menu
{
    /// <summary>
    /// 暗黑中世纪像素风标题画面与 Esc 暂停菜单（严格锚定 960x540 像素视口与 Waldgeist 39 色）。
    /// </summary>
    [DefaultExecutionOrder(40)]
    public sealed class DemoMenuOverlay : MonoBehaviour
    {
        [SerializeField] private CombatDebugHud hud = null;
        [SerializeField] private DemoLevelCoordinator coordinator = null;
        [SerializeField] private bool startAtTitle = true;

        private DemoMenuStateModel _model;
        private Texture2D _ink, _panel, _ironEdge, _gold, _goldDark, _soul;
        private GUIStyle _title, _subtitle, _item, _itemSelected, _section, _help, _footer;

        private static readonly string[] TitleItems = { "开 始 探 索", "操 作 说 明", "退 出 游 戏" };
        private static readonly string[] PauseItems = { "继 续 游 戏", "魂 火 重 生", "操 作 说 明", "返 回 标 题", "退 出 游 戏" };
        private static readonly (string Key, string Desc)[] ControlRows =
        {
            ("A / D", "左右移动"),
            ("按住 S", "蹲行潜入（背后偷袭触发背刺）"),
            ("W / K", "跳跃（S + 跳 下穿单向木桥）"),
            ("鼠标左键 / RB", "轻攻击 / 空中斩击（每跳限一次）"),
            ("Shift + 左键 / RT", "重攻击 / 空中下落劈斩"),
            ("鼠标右键 / LB", "举盾格挡 / 起手 2 帧精准弹反"),
            ("Space / B", "翻滚（受负重三档影响）"),
            ("Q / Y", "切换直剑与双手大剑"),
            ("E / 方向键上", "处决（优先） / 魂火 / 捷径 / 雾门"),
            ("R / X", "饮用血瓶恢复生命"),
            ("F1 ~ F5", "重生 / 切负重 / 卸盾 / 滚档预览 / 调试层")
        };

        public DemoMenuStateModel Model => _model;

        private void Awake()
        {
            _model = new DemoMenuStateModel(startAtTitle);
            _ink = Swatch(WaldgeistColors.OutlineAndFog);
            _panel = Swatch(WaldgeistColors.PanelBackground);
            _ironEdge = Swatch(WaldgeistColors.IronEdge);
            _gold = Swatch(WaldgeistColors.GoldAccent);
            _goldDark = Swatch(WaldgeistColors.GoldDark);
            _soul = Swatch(WaldgeistColors.SoulFireAccent);
            ApplyRuntimeState();
        }

        private void OnDisable()
        {
            Time.timeScale = 1f;
            if (hud) hud.SuppressGameplayHud = false;
        }

        private void Update()
        {
            var keys = Keyboard.current;
            var pad = Gamepad.current;
            bool cancel = keys?.escapeKey.wasPressedThisFrame == true ||
                          pad?.startButton.wasPressedThisFrame == true;
            if (cancel)
            {
                _model.HandleCancelOrPause();
                ApplyRuntimeState();
                return;
            }

            if (_model.CurrentScreen == DemoMenuScreen.Playing) return;

            bool up = keys?.upArrowKey.wasPressedThisFrame == true || keys?.wKey.wasPressedThisFrame == true ||
                      pad?.dpad.up.wasPressedThisFrame == true;
            bool down = keys?.downArrowKey.wasPressedThisFrame == true || keys?.sKey.wasPressedThisFrame == true ||
                        pad?.dpad.down.wasPressedThisFrame == true;
            bool confirm = keys?.enterKey.wasPressedThisFrame == true || keys?.numpadEnterKey.wasPressedThisFrame == true ||
                           keys?.spaceKey.wasPressedThisFrame == true || pad?.buttonSouth.wasPressedThisFrame == true;

            if (up) _model.MoveSelection(-1);
            else if (down) _model.MoveSelection(1);
            if (confirm) ActivateCurrentOption();
        }

        private void ApplyRuntimeState()
        {
            Time.timeScale = _model.IsTimePaused ? 0f : 1f;
            if (hud) hud.SuppressGameplayHud = _model.HideGameplayHud;
        }

        private void ActivateCurrentOption()
        {
            switch (_model.CurrentScreen)
            {
                case DemoMenuScreen.Title:
                    if (_model.SelectedIndex == 0)
                    {
                        if (coordinator) coordinator.ResetEntireDemo();
                        _model.StartGame();
                    }
                    else if (_model.SelectedIndex == 1) _model.OpenControls();
                    else QuitDemo();
                    break;
                case DemoMenuScreen.Paused:
                    if (_model.SelectedIndex == 0) _model.StartGame();
                    else if (_model.SelectedIndex == 1)
                    {
                        if (coordinator) coordinator.RespawnOrRestart();
                        _model.StartGame();
                    }
                    else if (_model.SelectedIndex == 2) _model.OpenControls();
                    else if (_model.SelectedIndex == 3)
                    {
                        if (coordinator) coordinator.ResetEntireDemo();
                        _model.ReturnToTitle();
                    }
                    else QuitDemo();
                    break;
                case DemoMenuScreen.Controls:
                    _model.HandleCancelOrPause();
                    break;
            }
            ApplyRuntimeState();
        }

        private static void QuitDemo()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        private void OnGUI()
        {
            if (_model == null || _model.CurrentScreen == DemoMenuScreen.Playing) return;
            EnsureStyles();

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

            DrawVeil(_model.CurrentScreen == DemoMenuScreen.Title ? 0.52f : 0.72f);
            if (_model.CurrentScreen == DemoMenuScreen.Title) DrawTitleScreen();
            else if (_model.CurrentScreen == DemoMenuScreen.Paused) DrawPauseScreen();
            else DrawControlsScreen();

            GUI.matrix = old;
        }

        private void DrawTitleScreen()
        {
            ShadowLabel(180, 96, 600, 52, "P I X E L S O U L", _title, WaldgeistColors.PrimaryText);
            DrawRect(310, 152, 340, 1, _gold);
            DrawRect(350, 155, 260, 1, _soul);
            ShadowLabel(240, 162, 480, 22, "废 墟 要 塞  ·  2D 类魂试玩版", _subtitle, WaldgeistColors.GoldAccent);

            DrawMenuButtons(TitleItems, 236, 220, 34, 10);
            ShadowLabel(180, 494, 600, 18, "W/S 或方向键选择  ·  Enter/Space 确认  ·  局内按 Esc 暂停",
                _footer, WaldgeistColors.SecondaryText);
        }

        private void DrawPauseScreen()
        {
            DrawFramedBox(332, 118, 296, 298);
            ShadowLabel(332, 134, 296, 28, "暂  停", _section, WaldgeistColors.GoldAccent);
            DrawRect(368, 168, 224, 1, _goldDark);
            DrawMenuButtons(PauseItems, 184, 210, 32, 8);
            ShadowLabel(332, 392, 296, 18, "Esc 继续游戏", _footer, WaldgeistColors.SecondaryText);
        }

        private void DrawControlsScreen()
        {
            DrawFramedBox(190, 56, 580, 428);
            ShadowLabel(190, 70, 580, 26, "操  作  说  明", _section, WaldgeistColors.GoldAccent);
            DrawRect(240, 100, 480, 1, _goldDark);

            for (int i = 0; i < ControlRows.Length; i++)
            {
                int y = 112 + i * 26;
                ShadowLabel(218, y, 164, 22, ControlRows[i].Key, _help, WaldgeistColors.GoldAccent);
                ShadowLabel(388, y, 360, 22, ControlRows[i].Desc, _help, WaldgeistColors.PrimaryText);
            }

            DrawMenuButtons(new[] { "返  回" }, 424, 180, 32, 0);
        }

        private void DrawMenuButtons(string[] labels, int startY, int width, int height, int gap)
        {
            int x = (PixelConstants.VirtualWidth - width) / 2;
            for (int i = 0; i < labels.Length; i++)
            {
                int y = startY + i * (height + gap);
                var rect = new Rect(x, y, width, height);
                bool hovered = rect.Contains(Event.current.mousePosition);
                if (hovered && Event.current.type == EventType.MouseMove) _model.SetSelection(i);
                bool selected = _model.SelectedIndex == i;

                DrawRect(x, y, width, height, _ink);
                DrawRect(x + 1, y + 1, width - 2, height - 2, selected ? _gold : _ironEdge);
                DrawRect(x + 2, y + 2, width - 4, height - 4, _panel);
                if (selected)
                {
                    DrawRect(x + 5, y + height / 2 - 2, 4, 4, _soul);
                    DrawRect(x + width - 9, y + height / 2 - 2, 4, 4, _soul);
                }

                ShadowLabel(x, y + 2, width, height - 4, labels[i], selected ? _itemSelected : _item,
                    selected ? WaldgeistColors.PrimaryText : WaldgeistColors.SecondaryText);

                if (Event.current.type == EventType.MouseDown && Event.current.button == 0 && hovered)
                {
                    _model.SetSelection(i);
                    ActivateCurrentOption();
                    Event.current.Use();
                }
            }
        }

        private void DrawVeil(float alpha)
        {
            Color old = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, alpha);
            GUI.DrawTexture(new Rect(0, 0, PixelConstants.VirtualWidth, PixelConstants.VirtualHeight), _ink);
            GUI.color = old;
        }

        private void DrawFramedBox(int x, int y, int w, int h)
        {
            DrawRect(x, y, w, h, _ink);
            DrawRect(x + 1, y + 1, w - 2, h - 2, _gold);
            DrawRect(x + 2, y + 2, w - 4, h - 4, _panel);
        }

        private void DrawRect(int x, int y, int w, int h, Texture2D tex)
        {
            if (w > 0 && h > 0) GUI.DrawTexture(new Rect(x, y, w, h), tex);
        }

        private void ShadowLabel(int x, int y, int w, int h, string text, GUIStyle style, Color color)
        {
            style.normal.textColor = WaldgeistColors.OutlineAndFog;
            GUI.Label(new Rect(x + 1, y + 1, w, h), text, style);
            style.normal.textColor = color;
            GUI.Label(new Rect(x, y, w, h), text, style);
        }

        private void EnsureStyles()
        {
            if (_title != null) return;
            _title = Style(34, TextAnchor.MiddleCenter, FontStyle.Bold);
            _subtitle = Style(13, TextAnchor.MiddleCenter, FontStyle.Bold);
            _section = Style(18, TextAnchor.MiddleCenter, FontStyle.Bold);
            _item = Style(14, TextAnchor.MiddleCenter, FontStyle.Normal);
            _itemSelected = Style(15, TextAnchor.MiddleCenter, FontStyle.Bold);
            _help = Style(12, TextAnchor.MiddleLeft, FontStyle.Normal);
            _footer = Style(11, TextAnchor.MiddleCenter, FontStyle.Normal);
        }

        private static GUIStyle Style(int size, TextAnchor align, FontStyle fontStyle)
            => new GUIStyle { fontSize = size, alignment = align, fontStyle = fontStyle };

        private static Texture2D Swatch(Color c)
        {
            var t = new Texture2D(1, 1, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            t.SetPixel(0, 0, c);
            t.Apply(false, true);
            return t;
        }

        private void OnDestroy()
        {
            Destroy(_ink);
            Destroy(_panel);
            Destroy(_ironEdge);
            Destroy(_gold);
            Destroy(_goldDark);
            Destroy(_soul);
        }
    }
}
