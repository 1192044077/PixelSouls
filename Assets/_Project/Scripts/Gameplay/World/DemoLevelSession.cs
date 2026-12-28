using System;
using System.Collections.Generic;
using UnityEngine;

namespace PixelSoul.Gameplay.World
{
    /// <summary>
    /// Demo 关卡纯逻辑状态机（篝火重生点、捷径解锁、Boss 房雾门状态），供 EditMode 覆测。
    /// </summary>
    public sealed class DemoLevelSession
    {
        private readonly HashSet<string> _litCheckpoints = new(StringComparer.Ordinal);

        public string ActiveCheckpointId { get; private set; } = string.Empty;
        public Vector2 RespawnPosition { get; private set; }
        public bool BossEncounterActive { get; private set; }
        public bool BossDefeated { get; private set; }
        private readonly HashSet<string> _shortcuts = new(StringComparer.Ordinal);
        public bool ShortcutUnlocked => _shortcuts.Count > 0;
        public bool IsOpen(string id) => _shortcuts.Contains(id);

        public DemoLevelSession(string initialCheckpointId, Vector2 initialSpawn)
        {
            ResetFullRun(initialCheckpointId, initialSpawn);
        }

        public bool IsCheckpointLit(string checkpointId)
            => !string.IsNullOrEmpty(checkpointId) && _litCheckpoints.Contains(checkpointId);

        public bool ActivateCheckpoint(string checkpointId, Vector2 spawnPosition)
        {
            if (string.IsNullOrWhiteSpace(checkpointId)) return false;
            bool firstLit = _litCheckpoints.Add(checkpointId);
            ActiveCheckpointId = checkpointId;
            RespawnPosition = spawnPosition;
            return firstLit;
        }

        public bool MarkShortcutUnlocked(string id = "CourtShortcut")
            => !string.IsNullOrWhiteSpace(id) && _shortcuts.Add(id);

        public bool TryEnterBossArena()
        {
            if (BossEncounterActive || BossDefeated) return false;
            BossEncounterActive = true;
            return true;
        }

        public void MarkBossDefeated()
        {
            BossEncounterActive = false;
            BossDefeated = true;
        }

        /// <summary>
        /// 篝火重生：保留已点亮篝火与已开捷径，解封雾门并重置未击败 Boss。
        /// </summary>
        public void PrepareRespawnAtCheckpoint()
        {
            BossEncounterActive = false;
        }

        public void ResetFullRun(string initialCheckpointId, Vector2 initialSpawn)
        {
            _litCheckpoints.Clear();
            ActiveCheckpointId = initialCheckpointId ?? string.Empty;
            if (!string.IsNullOrEmpty(ActiveCheckpointId)) _litCheckpoints.Add(ActiveCheckpointId);
            RespawnPosition = initialSpawn;
            BossEncounterActive = false;
            BossDefeated = false;
            _shortcuts.Clear();
        }
    }
}
