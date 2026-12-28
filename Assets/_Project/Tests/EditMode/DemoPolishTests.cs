using NUnit.Framework;
using PixelSoul.UI.Menu;
using UnityEditor;
using UnityEngine;

namespace PixelSoul.Tests.EditMode
{
    [TestFixture]
    public sealed class DemoPolishTests
    {
        [Test]
        public void MenuStateModelTransitionsBetweenTitlePlayingPausedAndControls()
        {
            var menu = new DemoMenuStateModel(startAtTitle: true);
            Assert.AreEqual(DemoMenuScreen.Title, menu.CurrentScreen);
            Assert.IsTrue(menu.IsTimePaused);
            Assert.IsTrue(menu.HideGameplayHud);

            menu.MoveSelection(-1);
            Assert.AreEqual(2, menu.SelectedIndex);
            menu.MoveSelection(1);
            Assert.AreEqual(0, menu.SelectedIndex);

            menu.OpenControls();
            Assert.AreEqual(DemoMenuScreen.Controls, menu.CurrentScreen);
            Assert.IsTrue(menu.HideGameplayHud);
            menu.HandleCancelOrPause();
            Assert.AreEqual(DemoMenuScreen.Title, menu.CurrentScreen);

            menu.StartGame();
            Assert.AreEqual(DemoMenuScreen.Playing, menu.CurrentScreen);
            Assert.IsFalse(menu.IsTimePaused);
            Assert.IsFalse(menu.HideGameplayHud);

            menu.HandleCancelOrPause();
            Assert.AreEqual(DemoMenuScreen.Paused, menu.CurrentScreen);
            Assert.IsTrue(menu.IsTimePaused);
            Assert.IsFalse(menu.HideGameplayHud);

            menu.OpenControls();
            Assert.AreEqual(DemoMenuScreen.Controls, menu.CurrentScreen);
            Assert.IsFalse(menu.HideGameplayHud);
            menu.HandleCancelOrPause();
            Assert.AreEqual(DemoMenuScreen.Paused, menu.CurrentScreen);

            menu.HandleCancelOrPause();
            Assert.AreEqual(DemoMenuScreen.Playing, menu.CurrentScreen);

            menu.ReturnToTitle();
            Assert.AreEqual(DemoMenuScreen.Title, menu.CurrentScreen);
            Assert.IsTrue(menu.IsTimePaused);
            Assert.IsTrue(menu.HideGameplayHud);
        }

        [Test]
        public void DemoAudioClipsExistAndHaveValidDuration()
        {
            var roar = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Project/Audio/SFX/BossRoar.wav");
            var amb = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Project/Audio/Ambience/DungeonAmbience.wav");
            Assert.NotNull(roar, "Run PixelSoul/Phase 1C/Generate Demo Audio and Bind Menus.");
            Assert.NotNull(amb, "Run PixelSoul/Phase 1C/Generate Demo Audio and Bind Menus.");
            Assert.Greater(roar.length, 1.0f);
            Assert.Greater(amb.length, 5.0f);
        }

        [Test]
        public void BuildSettingsStartsWithDemoRuinKeep()
        {
            Assert.GreaterOrEqual(EditorBuildSettings.scenes.Length, 1);
            Assert.IsTrue(EditorBuildSettings.scenes[0].enabled);
            Assert.AreEqual("Assets/_Project/Scenes/Demo_RuinKeep.scene", EditorBuildSettings.scenes[0].path);
        }
    }
}
