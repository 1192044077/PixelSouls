using System;
using PixelSoul.Gameplay.Combat;
using PixelSoul.Gameplay.Enemy;
using UnityEngine;

namespace PixelSoul.Gameplay.World
{
    public readonly struct CameraZoneSettings
    {
        public readonly bool InBossArena;
        public readonly float MinX, MaxX, MinY, MaxY, OffsetY;
        public readonly bool FollowY;

        public CameraZoneSettings(bool inBossArena, float minX, float maxX, float minY, float maxY, float offsetY, bool followY)
        {
            InBossArena = inBossArena;
            MinX = minX; MaxX = maxX;
            MinY = minY; MaxY = maxY;
            OffsetY = offsetY;
            FollowY = followY;
        }
    }

    /// <summary>
    /// Demo_RuinKeep 关卡流程协调器：管理魂火篝火重生、单向捷径、Boss 雾门与相机区段切换。
    /// </summary>
    [DefaultExecutionOrder(25)]
    public sealed class DemoLevelCoordinator : MonoBehaviour
    {
        [SerializeField] private PlayerCombatController player = null;
        [SerializeField] private EnemyCombatController[] fieldEnemies = Array.Empty<EnemyCombatController>();
        [SerializeField] private EnemyCombatController arenaBoss = null;
        [SerializeField] private BonfireCheckpointInteractable[] bonfires = Array.Empty<BonfireCheckpointInteractable>();
        [SerializeField] private ClimbRoute[] shortcuts = Array.Empty<ClimbRoute>();
        [SerializeField] private BossArenaGateInteractable bossGate = null;
        [SerializeField] private KeepPortcullis portcullis = null;
        [SerializeField] private Vector2 exploreBoundsX = new(-7f, 30.5f);
        [SerializeField] private Vector2 exploreBoundsY = new(2.25f, 7.25f);
        [SerializeField] private float exploreOffsetY = 2.25f;
        [SerializeField] private float bossArenaCenterX = 46f;
        [SerializeField] private float bossArenaY = 1.75f;

        private DemoLevelSession _session;
        private Vector3[] _fieldSpawns;
        private Vector3 _bossSpawn;
        private Vector2 _initialSpawn;
        private string _initialCheckpointId = "bonfire.entry";

        public DemoLevelSession Session => _session;
        public bool IsBossEncounterActive => _session != null && _session.BossEncounterActive;
        public bool IsBossDefeated => _session != null && _session.BossDefeated;
        public event Action<string, int> OnBannerRequested; // int maps cleanly without referencing UI assembly
        public event Action<CameraZoneSettings> OnCameraZoneChanged;

        private void Awake()
        {
            _initialSpawn = player ? (Vector2)player.transform.position : Vector2.zero;
            if (bonfires != null && bonfires.Length > 0 && bonfires[0])
            {
                _initialCheckpointId = bonfires[0].CheckpointId;
                _initialSpawn = bonfires[0].RespawnPosition;
            }
            _session = new DemoLevelSession(_initialCheckpointId, _initialSpawn);

            _fieldSpawns = new Vector3[fieldEnemies.Length];
            for (int i = 0; i < fieldEnemies.Length; i++)
                if (fieldEnemies[i]) _fieldSpawns[i] = fieldEnemies[i].transform.position;
            if (arenaBoss) _bossSpawn = arenaBoss.transform.position;
        }

        private void OnEnable()
        {
            if (bonfires != null)
                foreach (var b in bonfires) if (b) b.OnActivated += HandleBonfireActivated;
            if (shortcuts != null)
                foreach (var s in shortcuts)
                {
                    if (!s) continue;
                    s.Opened += HandleShortcutUnlocked;
                }
            if (portcullis) portcullis.Opened += HandleGateOpened;
            if (bossGate) bossGate.OnTraversed += HandleBossGateTraversed;
        }

        private void OnDisable()
        {
            if (bonfires != null)
                foreach (var b in bonfires) if (b) b.OnActivated -= HandleBonfireActivated;
            if (shortcuts != null)
                foreach (var s in shortcuts)
                {
                    if (!s) continue;
                    s.Opened -= HandleShortcutUnlocked;
                }
            if (portcullis) portcullis.Opened -= HandleGateOpened;
            if (bossGate) bossGate.OnTraversed -= HandleBossGateTraversed;
        }

        private void Start()
        {
            if (bossGate) bossGate.SetGateState(false, false);
            if (arenaBoss) arenaBoss.SetEncounterActive(false);
            EmitExploreCamera();
        }

        private void Update()
        {
            UpdateEncounters();
            if (arenaBoss && _session != null && _session.BossEncounterActive && arenaBoss.Health.IsDead)
            {
                _session.MarkBossDefeated();
                if (bossGate) bossGate.SetGateState(false, true);
                EmitExploreCamera();
            }
        }

        private void HandleBonfireActivated(BonfireCheckpointInteractable bonfire, bool firstLit)
        {
            _session.ActivateCheckpoint(bonfire.CheckpointId, bonfire.RespawnPosition);
            if (player) player.ResetForSandbox(player.FacingSign);
            ResetFieldEnemies();
            EmitExploreCamera();
            OnBannerRequested?.Invoke(firstLit ? "魂 火 已 点 亮" : "于 魂 火 休 整", 2);
        }

        private void HandleGateOpened()
        {
            _session.MarkShortcutUnlocked("courtyard");
            OnBannerRequested?.Invoke("铁 闸 已 开 启", 0);
        }

        private void HandleShortcutUnlocked(string id)
        {
            _session.MarkShortcutUnlocked(id);
            OnBannerRequested?.Invoke("捷 径 已 开 启", 0);
        }

        private void HandleBossGateTraversed(BossArenaGateInteractable gate)
        {
            if (!_session.TryEnterBossArena()) return;
            if (arenaBoss) arenaBoss.SetEncounterActive(true);
            OnCameraZoneChanged?.Invoke(new CameraZoneSettings(
                true, bossArenaCenterX, bossArenaCenterX, bossArenaY, bossArenaY, bossArenaY, false));
            OnBannerRequested?.Invoke("灰 烬 大 厅", 0);
        }

        /// <summary>
        /// 响应 F1：击败 Boss 后执行整关重开；其余情况在最近激活的魂火篝火重生。
        /// </summary>
        public void RespawnOrRestart()
        {
            if (_session.BossDefeated)
            {
                ResetEntireDemo();
                return;
            }
            _session.PrepareRespawnAtCheckpoint();
            if (player)
            {
                player.TeleportTo(_session.RespawnPosition);
                player.ResetForSandbox(1);
            }
            ResetFieldEnemies();
            if (arenaBoss) arenaBoss.ResetForSandbox(_bossSpawn, arenaBoss.InitialFacingSign);
            if (bossGate) bossGate.SetGateState(false, false);
            EmitExploreCamera();
        }

        public void ResetEntireDemo()
        {
            _session.ResetFullRun(_initialCheckpointId, _initialSpawn);
            if (bonfires != null)
                foreach (var b in bonfires) if (b) b.ResetToInitial();
            if (shortcuts != null)
                foreach (var s in shortcuts) if (s) s.ResetRoute();
            if (portcullis) portcullis.ResetGate();
            if (player)
            {
                player.TeleportTo(_initialSpawn);
                player.ResetForSandbox(1);
            }
            ResetFieldEnemies();
            if (arenaBoss) arenaBoss.ResetForSandbox(_bossSpawn, arenaBoss.InitialFacingSign);
            if (bossGate) bossGate.SetGateState(false, false);
            EmitExploreCamera();
        }

        private void ResetFieldEnemies()
        {
            for (int i = 0; i < fieldEnemies.Length; i++)
                if (fieldEnemies[i]) fieldEnemies[i].ResetForSandbox(_fieldSpawns[i], fieldEnemies[i].InitialFacingSign);
        }

        private void UpdateEncounters()
        {
            if (!player) return;
            foreach (var enemy in fieldEnemies)
                if (enemy) enemy.SetEncounterActive(!IsBossEncounterActive &&
                    Mathf.Abs(player.transform.position.y - enemy.transform.position.y) < 2.9f);
        }

        private void EmitExploreCamera()
        {
            UpdateEncounters();
            OnCameraZoneChanged?.Invoke(new CameraZoneSettings(false, exploreBoundsX.x,
                _session.BossDefeated ? bossArenaCenterX : exploreBoundsX.y,
                exploreBoundsY.x, exploreBoundsY.y, exploreOffsetY, true));
        }
    }
}
