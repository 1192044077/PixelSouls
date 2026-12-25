using UnityEngine;

namespace PixelSoul.Data.Combat
{
    [CreateAssetMenu(fileName = "Shield_New", menuName = "PixelSoul/Combat/Shield Data")]
    public sealed class ShieldDataSO : ScriptableObject
    {
        [SerializeField] private string id = string.Empty;
        [SerializeField] private string displayName = "木盾";
        [SerializeField, Min(0f)] private float equipWeight = 4f;
        [SerializeField, Range(0f, 1f)] private float guardDamageReduction = .95f;
        [SerializeField, Min(0f)] private float guardStaminaDrainMultiplier = .7f;
        [SerializeField] private GameObject shield3DPrefab = null;

        public string Id => id;
        public bool HasValidId => !string.IsNullOrWhiteSpace(id);
        public string DisplayName => displayName;
        public float EquipWeight => equipWeight;
        public float GuardDamageReduction => guardDamageReduction;
        public float GuardStaminaDrainMultiplier => guardStaminaDrainMultiplier;
        public GameObject Shield3DPrefab => shield3DPrefab;

        private static float NonNegative(float value) => value >= 0f && value <= float.MaxValue ? value : 0f;

        private void OnValidate()
        {
            equipWeight = NonNegative(equipWeight);
            guardDamageReduction = Mathf.Clamp01(NonNegative(guardDamageReduction));
            guardStaminaDrainMultiplier = NonNegative(guardStaminaDrainMultiplier);
        }
    }
}
