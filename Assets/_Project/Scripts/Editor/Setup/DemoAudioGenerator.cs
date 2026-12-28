using System;
using System.IO;
using System.Linq;
using PixelSoul.Gameplay.Enemy;
using PixelSoul.Gameplay.World;
using PixelSoul.Presentation.Audio;
using PixelSoul.UI.DebugHud;
using PixelSoul.UI.Menu;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace PixelSoul.Editor.Setup
{
    /// <summary>
    /// 合成余烬骑士二阶段咆哮（BossRoar.wav）与废墟夜风循环底噪（DungeonAmbience.wav），并绑定至 Demo 场景。
    /// </summary>
    public static class DemoAudioGenerator
    {
        public const string BossRoarPath = "Assets/_Project/Audio/SFX/BossRoar.wav";
        public const string AmbiencePath = "Assets/_Project/Audio/Ambience/DungeonAmbience.wav";
        private const int SampleRate = 22050;

        [MenuItem("PixelSoul/Phase 1C/Generate Demo Audio and Bind Menus", priority = 72)]
        public static void GenerateAndBindAll()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Exit Play Mode before generating Demo audio.");

            Directory.CreateDirectory(Path.GetDirectoryName(BossRoarPath));
            Directory.CreateDirectory(Path.GetDirectoryName(AmbiencePath));

            WriteWav16(BossRoarPath, SynthesizeBossRoar(1.55f));
            WriteWav16(AmbiencePath, SynthesizeDungeonAmbience(8.0f));
            AssetDatabase.Refresh();
            ConfigureAudioImport(BossRoarPath, streaming: false);
            ConfigureAudioImport(AmbiencePath, streaming: true);

            string prev = UnityEngine.SceneManagement.SceneManager.GetActiveScene().path;
            BindScene(DemoRuinKeepSceneBuilder.ScenePath, attachMenuAndAmbience: true);
            BindScene(PixelArtPipelineTool.CinderScene, attachMenuAndAmbience: false);
            if (!string.IsNullOrEmpty(prev) && File.Exists(prev))
                EditorSceneManager.OpenScene(prev, OpenSceneMode.Single);
            Debug.Log("[Phase 1C-6E] Generated BossRoar.wav & DungeonAmbience.wav and bound Demo menus.");
        }

        internal static void AttachAudioAndMenuInActiveScene()
        {
            var roar = AssetDatabase.LoadAssetAtPath<AudioClip>(BossRoarPath);
            var amb = AssetDatabase.LoadAssetAtPath<AudioClip>(AmbiencePath);
            if (!roar || !amb) return;

            var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            var roots = scene.GetRootGameObjects();
            var coordinator = roots.SelectMany(r => r.GetComponentsInChildren<DemoLevelCoordinator>(true)).FirstOrDefault();
            var hud = roots.SelectMany(r => r.GetComponentsInChildren<CombatDebugHud>(true)).FirstOrDefault();

            foreach (var enemy in roots.SelectMany(r => r.GetComponentsInChildren<EnemyCombatController>(true)))
            {
                if (!enemy.IsArenaBoss) continue;
                var audio = enemy.GetComponent<CombatAudioPresenter>();
                if (audio)
                {
                    Phase1ACombatDataGenerator.Set(audio, ("bossRoarClip", roar));
                    EditorUtility.SetDirty(audio);
                }
            }

            if (coordinator)
            {
                var ambPlayer = coordinator.GetComponent<DungeonAmbiencePlayer>() ??
                                coordinator.gameObject.AddComponent<DungeonAmbiencePlayer>();
                Phase1ACombatDataGenerator.Set(ambPlayer, ("ambienceClip", amb), ("coordinator", coordinator));
                EditorUtility.SetDirty(ambPlayer);
            }

            if (hud)
            {
                var menu = hud.GetComponent<DemoMenuOverlay>() ?? hud.gameObject.AddComponent<DemoMenuOverlay>();
                Phase1ACombatDataGenerator.Set(menu, ("hud", hud), ("coordinator", coordinator), ("startAtTitle", true));
                EditorUtility.SetDirty(menu);
            }
        }

        private static void BindScene(string scenePath, bool attachMenuAndAmbience)
        {
            if (!File.Exists(scenePath)) return;
            var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            if (attachMenuAndAmbience) AttachAudioAndMenuInActiveScene();
            else
            {
                var roar = AssetDatabase.LoadAssetAtPath<AudioClip>(BossRoarPath);
                foreach (var enemy in scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<EnemyCombatController>(true)))
                {
                    if (!enemy.IsArenaBoss) continue;
                    var audio = enemy.GetComponent<CombatAudioPresenter>();
                    if (audio && roar)
                    {
                        Phase1ACombatDataGenerator.Set(audio, ("bossRoarClip", roar));
                        EditorUtility.SetDirty(audio);
                    }
                }
            }
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        private static float[] SynthesizeBossRoar(float duration)
        {
            int count = Mathf.RoundToInt(SampleRate * duration);
            var samples = new float[count];
            var rng = new System.Random(65041);
            float lp1 = 0f, lp2 = 0f, phaseA = 0f, phaseB = 0f, phaseMetal = 0f;

            for (int i = 0; i < count; i++)
            {
                float t = i / (float)SampleRate;
                float u = t / duration;
                float env = u < 0.08f ? (u / 0.08f) : Mathf.Pow(1f - (u - 0.08f) / 0.92f, 1.55f);

                // Descending armoured throat formant + metallic resonance + soul-fire rush
                float fBase = Mathf.Lerp(118f, 54f, Mathf.Pow(u, 0.7f)) + Mathf.Sin(t * 26f) * 6f;
                phaseA += 2f * Mathf.PI * fBase / SampleRate;
                phaseB += 2f * Mathf.PI * (fBase * 1.49f) / SampleRate;
                phaseMetal += 2f * Mathf.PI * Mathf.Lerp(320f, 180f, u) / SampleRate;

                float growl = (float)Math.Tanh((Mathf.Sin(phaseA) * 0.7f + Mathf.Sin(phaseB) * 0.45f) * 2.4f);
                float noise = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp1 += 0.14f * (noise - lp1);
                lp2 += 0.045f * (lp1 - lp2);
                float flame = (lp1 - lp2) * 1.8f + lp2 * 2.2f;
                float ring = Mathf.Sin(phaseMetal) * Mathf.Exp(-t * 2.8f) * 0.25f;

                samples[i] = Mathf.Clamp((growl * 0.46f + flame * 0.48f + ring) * env * 0.92f, -0.96f, 0.96f);
            }
            return samples;
        }

        private static float[] SynthesizeDungeonAmbience(float duration)
        {
            int count = Mathf.RoundToInt(SampleRate * duration);
            var raw = new float[count];
            var rng = new System.Random(19847);
            float lpWind = 0f, lpSub = 0f;
            int crackleLeft = 0;
            float crackleAmp = 0f;

            for (int i = 0; i < count; i++)
            {
                float u = i / (float)count;
                float twoPiU = 2f * Mathf.PI * u;
                float swell = 0.55f + 0.25f * Mathf.Sin(twoPiU) + 0.20f * Mathf.Sin(twoPiU * 2f + 1.1f);
                float white = (float)(rng.NextDouble() * 2.0 - 1.0);
                lpWind += 0.025f * (white - lpWind);
                lpSub += 0.006f * (lpWind - lpSub);
                float wind = (lpWind * 0.7f + lpSub * 1.4f) * swell;

                // Subtle periodic distant torch embers
                if (crackleLeft <= 0 && rng.NextDouble() < 0.00055)
                {
                    crackleLeft = rng.Next(45, 130);
                    crackleAmp = (float)(0.05 + rng.NextDouble() * 0.08);
                }
                float ember = 0f;
                if (crackleLeft > 0)
                {
                    ember = white * crackleAmp * (crackleLeft / 130f);
                    crackleLeft--;
                }

                float drone = Mathf.Sin(twoPiU * 48f * duration) * 0.035f + Mathf.Sin(twoPiU * 72f * duration) * 0.02f;
                raw[i] = wind * 0.55f + drone + ember;
            }

            // Crossfade last 0.35s into start for a click-free seamless loop
            int fade = Mathf.RoundToInt(SampleRate * 0.35f);
            for (int i = 0; i < fade; i++)
            {
                float w = i / (float)fade;
                raw[i] = raw[i] * w + raw[count - fade + i] * (1f - w);
            }
            for (int i = 0; i < count; i++) raw[i] = Mathf.Clamp(raw[i], -0.85f, 0.85f);
            return raw;
        }

        private static void ConfigureAudioImport(string path, bool streaming)
        {
            var importer = AssetImporter.GetAtPath(path) as AudioImporter;
            if (!importer) return;
            importer.forceToMono = true;
            var settings = importer.defaultSampleSettings;
            settings.loadType = streaming ? AudioClipLoadType.Streaming : AudioClipLoadType.DecompressOnLoad;
            settings.compressionFormat = AudioCompressionFormat.PCM;
            importer.defaultSampleSettings = settings;
            importer.SaveAndReimport();
        }

        private static void WriteWav16(string path, float[] samples)
        {
            using var fs = new FileStream(path, FileMode.Create, FileAccess.Write);
            using var bw = new BinaryWriter(fs);
            int dataBytes = samples.Length * 2;
            bw.Write(System.Text.Encoding.ASCII.GetBytes("RIFF"));
            bw.Write(36 + dataBytes);
            bw.Write(System.Text.Encoding.ASCII.GetBytes("WAVE"));
            bw.Write(System.Text.Encoding.ASCII.GetBytes("fmt "));
            bw.Write(16);
            bw.Write((short)1); // PCM
            bw.Write((short)1); // Mono
            bw.Write(SampleRate);
            bw.Write(SampleRate * 2);
            bw.Write((short)2);
            bw.Write((short)16);
            bw.Write(System.Text.Encoding.ASCII.GetBytes("data"));
            bw.Write(dataBytes);
            for (int i = 0; i < samples.Length; i++)
                bw.Write((short)Mathf.RoundToInt(Mathf.Clamp(samples[i], -1f, 1f) * 32767f));
        }
    }
}
