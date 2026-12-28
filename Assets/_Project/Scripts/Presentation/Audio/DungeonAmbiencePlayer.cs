using PixelSoul.Gameplay.World;
using UnityEngine;

namespace PixelSoul.Presentation.Audio
{
    /// <summary>
    /// 废墟城堡环境底噪播放器（循环夜风与远距火炬声，进入 Boss 房略微加重低频氛围）。
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class DungeonAmbiencePlayer : MonoBehaviour
    {
        [SerializeField] private AudioClip ambienceClip = null;
        [SerializeField] private DemoLevelCoordinator coordinator = null;
        [SerializeField, Range(0f, 1f)] private float exploreVolume = 0.28f;
        [SerializeField, Range(0f, 1f)] private float bossVolume = 0.36f;
        [SerializeField, Range(0f, 1f)] private float pausedVolume = 0.10f;
        private AudioSource _source;

        private void Awake()
        {
            _source = gameObject.AddComponent<AudioSource>();
            _source.clip = ambienceClip;
            _source.loop = true;
            _source.playOnAwake = false;
            _source.spatialBlend = 0f;
            _source.volume = exploreVolume;
        }

        private void OnEnable()
        {
            if (_source && ambienceClip && !_source.isPlaying) _source.Play();
        }

        private void Update()
        {
            if (!_source || !ambienceClip) return;
            bool paused = Time.timeScale <= 0.001f;
            bool inBoss = coordinator && coordinator.IsBossEncounterActive;
            float targetVol = paused ? pausedVolume : inBoss ? bossVolume : exploreVolume;
            float targetPitch = inBoss ? 0.90f : 1.0f;
            _source.volume = Mathf.MoveTowards(_source.volume, targetVol, Time.unscaledDeltaTime * 0.45f);
            _source.pitch = Mathf.MoveTowards(_source.pitch, targetPitch, Time.unscaledDeltaTime * 0.35f);
        }

        private void OnDisable()
        {
            if (_source) _source.Stop();
        }
    }
}
