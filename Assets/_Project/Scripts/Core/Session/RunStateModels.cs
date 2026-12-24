using PixelSoul.Core.Combat;
using System;
using System.Collections.Generic;

namespace PixelSoul.Core.Session
{
    [Serializable]
    public sealed class RelicInstance
    {
        public string InstanceGuid;
        public string ItemId;
        public float Weight;
        public int BaseValue;
        public bool IsCursed;
        public float AcquiredDepthMultiplier = 1f;

        // All fields are value types or immutable strings.
        public RelicInstance Clone() => (RelicInstance)MemberwiseClone();
    }

    [Serializable]
    public sealed class WeaponUpgradeRecord
    {
        public string WeaponId;
        public int UpgradeLevel;
    }

    /// <summary>
    /// 永久绑定层（永不因局内阵亡掉落，序列化写入版本化 JSON 存档）。
    /// </summary>
    [Serializable]
    public sealed class PermanentProfileData
    {
        public int SchemaVersion = 1;
        public int Gold;
        public int PurifiedSouls;
        public int DayIndex = 1;
        public string PrimaryWeaponId = "weapon.straight_sword";
        public string SecondaryWeaponId = string.Empty;
        public List<WeaponUpgradeRecord> Weapons = new();
        public List<string> UnlockedTalentIds = new();
        public List<RelicInstance> CampStash = new();
    }

    /// <summary>
    /// 本局风险层（阵亡只保留魂匣，撤离时原子提交背包、魂匣和魂）。
    /// </summary>
    public sealed class ActiveRunState
    {
        public int CurrentDepth = 1;
        public float ValueMultiplier = 1f;
        public int RemainingFlasks = 3;
        public int MaxFlasks = 3;
        public int UnpurifiedSouls;
        public int BagCapacitySlots = 6;
        public float MaxCarryWeight = 100f;
        public List<RelicInstance> BagItems = new();
        public RelicInstance SafeBoxItem;
        public HashSet<string> RevealedRoomIds = new();

        public float EquippedWeaponsWeight;

        public float ComputeTotalLoadWeight()
            => LoadTierCalculator.ComputeTotalLoadWeight(EquippedWeaponsWeight, ComputeTotalBagWeight());

        public float ComputeTotalBagWeight()
        {
            float sum = 0f;
            for (int i = 0; i < BagItems.Count; i++)
            {
                if (BagItems[i] != null)
                    sum = LoadTierCalculator.ComputeTotalLoadWeight(sum, BagItems[i].Weight);
            }

            return sum;
        }
    }
}
