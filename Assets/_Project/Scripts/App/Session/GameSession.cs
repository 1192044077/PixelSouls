using System.Collections.Generic;
using PixelSoul.Core.Combat;
using System;
using PixelSoul.Core.Session;

namespace PixelSoul.App.Session
{
    /// <summary>
    /// 双层状态隔离管理器：永久层与局内风险层严格分离。
    /// 阵亡仅保留魂匣并推进营地日期，仅撤离成功时原子提交战利品至 PermanentProfileData。
    /// </summary>
    public sealed class GameSession
    {
        public PermanentProfileData PermanentProfile { get; private set; }
        public ActiveRunState ActiveRun { get; private set; }
        public bool IsInRun => ActiveRun != null;

        public GameSession(PermanentProfileData initialProfile = null)
        {
            PermanentProfile = initialProfile ?? new PermanentProfileData();
        }

        public ActiveRunState StartNewRun(int startingFlasks = 3, int bagCapacitySlots = 6, float maxCarryWeight = 100f,
            float equippedWeaponsWeight = 0f)
        {
            if (IsInRun)
                throw new InvalidOperationException("Settle the active run first.");

            ActiveRun = new ActiveRunState
            {
                CurrentDepth = 1,
                ValueMultiplier = 1f,
                RemainingFlasks = startingFlasks,
                MaxFlasks = startingFlasks,
                BagCapacitySlots = bagCapacitySlots,
                EquippedWeaponsWeight = LoadTierCalculator.ComputeTotalLoadWeight(equippedWeaponsWeight, 0f),
                MaxCarryWeight = maxCarryWeight
            };
            return ActiveRun;
        }

        /// <summary>
        /// 贪婪下潜：不回复血瓶，深度 +1，战利品价值倍率翻倍。
        /// </summary>
        public void DescendDeeper()
        {
            if (ActiveRun == null)
                throw new InvalidOperationException("Cannot descend when no active run exists.");

            ActiveRun.CurrentDepth += 1;
            ActiveRun.ValueMultiplier *= 2f;
        }

        /// <summary>
        /// 成功撤离：原子提交本局背包遗物、魂匣与未提纯魂至永久层，随后销毁风险层。
        /// </summary>
        public void CompleteExtraction() => Settle(true);

        public void FailRun() => Settle(false);

        private void Settle(bool extracted)
        {
            if (!IsInRun)
                return;

            var profile = PermanentProfile;
            if (profile.DayIndex == int.MaxValue)
                throw new InvalidOperationException("Day index overflow.");

            long souls = (long)profile.PurifiedSouls + ActiveRun.UnpurifiedSouls;
            if (extracted && (profile.PurifiedSouls < 0 || ActiveRun.UnpurifiedSouls < 0 || souls > int.MaxValue))
                throw new InvalidOperationException("Invalid soul balance.");

            var pending = new List<RelicInstance>();
            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var item in profile.CampStash)
                if (item != null)
                    ids.Add(item.InstanceGuid);

            void Stage(RelicInstance item)
            {
                if (item == null)
                    return;
                if (string.IsNullOrWhiteSpace(item.InstanceGuid) || !ids.Add(item.InstanceGuid))
                    throw new InvalidOperationException($"Missing or duplicate relic ID: {item.InstanceGuid}");
                pending.Add(item.Clone());
            }

            if (extracted)
                foreach (var item in ActiveRun.BagItems)
                    Stage(item);
            Stage(ActiveRun.SafeBoxItem);

            if (pending.Count > 0)
                profile.CampStash.AddRange(pending);
            if (extracted)
                profile.PurifiedSouls = (int)souls;
            profile.DayIndex++;
            ActiveRun = null;
        }
    }
}
