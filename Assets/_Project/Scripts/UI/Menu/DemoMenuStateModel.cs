using System;

namespace PixelSoul.UI.Menu
{
    public enum DemoMenuScreen { Title = 0, Playing = 1, Paused = 2, Controls = 3 }

    /// <summary>
    /// 标题主菜单与暂停菜单纯 C# 状态机（无 Unity 依赖，供 EditMode 全量单测）。
    /// </summary>
    public sealed class DemoMenuStateModel
    {
        public DemoMenuScreen CurrentScreen { get; private set; }
        public DemoMenuScreen ReturnScreen { get; private set; }
        public int SelectedIndex { get; private set; }

        public bool IsTimePaused => CurrentScreen != DemoMenuScreen.Playing;
        public bool HideGameplayHud => CurrentScreen == DemoMenuScreen.Title ||
            (CurrentScreen == DemoMenuScreen.Controls && ReturnScreen == DemoMenuScreen.Title);

        public DemoMenuStateModel(bool startAtTitle = true)
        {
            CurrentScreen = startAtTitle ? DemoMenuScreen.Title : DemoMenuScreen.Playing;
            ReturnScreen = DemoMenuScreen.Title;
            SelectedIndex = 0;
        }

        public int CurrentOptionCount => CurrentScreen switch
        {
            DemoMenuScreen.Title => 3,    // 开始探索 / 操作说明 / 退出游戏
            DemoMenuScreen.Paused => 5,   // 继续游戏 / 魂火重生 / 操作说明 / 返回标题 / 退出游戏
            DemoMenuScreen.Controls => 1, // 返回
            _ => 0
        };

        public void MoveSelection(int delta)
        {
            int count = CurrentOptionCount;
            if (count <= 0) return;
            SelectedIndex = ((SelectedIndex + delta) % count + count) % count;
        }

        public void SetSelection(int index)
        {
            int count = CurrentOptionCount;
            if (count <= 0) return;
            SelectedIndex = Math.Max(0, Math.Min(count - 1, index));
        }

        public void StartGame()
        {
            CurrentScreen = DemoMenuScreen.Playing;
            SelectedIndex = 0;
        }

        public void ReturnToTitle()
        {
            CurrentScreen = DemoMenuScreen.Title;
            ReturnScreen = DemoMenuScreen.Title;
            SelectedIndex = 0;
        }

        public void OpenControls()
        {
            ReturnScreen = CurrentScreen == DemoMenuScreen.Paused ? DemoMenuScreen.Paused : DemoMenuScreen.Title;
            CurrentScreen = DemoMenuScreen.Controls;
            SelectedIndex = 0;
        }

        public void HandleCancelOrPause()
        {
            switch (CurrentScreen)
            {
                case DemoMenuScreen.Playing:
                    CurrentScreen = DemoMenuScreen.Paused;
                    SelectedIndex = 0;
                    break;
                case DemoMenuScreen.Paused:
                    CurrentScreen = DemoMenuScreen.Playing;
                    SelectedIndex = 0;
                    break;
                case DemoMenuScreen.Controls:
                    CurrentScreen = ReturnScreen;
                    SelectedIndex = 0;
                    break;
            }
        }
    }
}
