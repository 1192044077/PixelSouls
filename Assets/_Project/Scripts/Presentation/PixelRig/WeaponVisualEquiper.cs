using PixelSoul.Core;
using UnityEngine;

namespace PixelSoul.Presentation.PixelRig
{
    /// <summary>
    /// 离屏 3D 武器挂点换装与动作模组切换器。
    /// 切换武器时挂载至右手 Socket、递归设置 PixelRig 图层、替换 AnimatorOverrideController 并立即重拍一帧。
    /// </summary>
    public sealed class WeaponVisualEquiper : MonoBehaviour
    {
        [SerializeField] private Transform weaponSocket;
        [SerializeField] private Transform offhandSocket;
        private GameObject _currentOffhandObj;
        private bool _offhandSuppressed;
        [SerializeField] private Animator rigAnimator;
        [SerializeField] private PixelAnimatorStepper stepper;
        [SerializeField] private string rigLayerName = PixelConstants.LayerPixelRig;

        private GameObject _currentWeaponObj;
        private RuntimeAnimatorController _baseController;

        private void Awake()
        {
            _baseController = rigAnimator != null ? rigAnimator.runtimeAnimatorController : null;
        }

        public GameObject CurrentWeaponObject => _currentWeaponObj;

        public void Configure(
            Transform socket,
            Animator animator,
            PixelAnimatorStepper animatorStepper,
            string layerName = PixelConstants.LayerPixelRig)
        {
            weaponSocket = socket;
            if (rigAnimator != animator || _currentWeaponObj == null)
                _baseController = animator != null ? animator.runtimeAnimatorController : null;
            rigAnimator = animator;
            stepper = animatorStepper;
            rigLayerName = layerName;
        }

        public GameObject CurrentOffhandObject => _currentOffhandObj;
        public bool HasOffhandEquipped => _currentOffhandObj != null;
        public bool IsOffhandVisible => HasOffhandEquipped && !_offhandSuppressed && _currentOffhandObj.activeSelf;

        public void ConfigureOffhand(Transform socket) => offhandSocket = socket;
        public void ClearOffhand() => EquipOffhand(null);

        public void SetOffhandSuppressed(bool suppressed)
        {
            _offhandSuppressed = suppressed;
            if (!HasOffhandEquipped) return;
            _currentOffhandObj.SetActive(!suppressed);
            stepper?.ForceRefresh(0f);
        }

        public void EquipOffhand(GameObject offhandPrefab)
        {
            if (offhandPrefab != null && offhandSocket == null)
            {
                Debug.LogWarning("Missing offhand socket.", this);
                return;
            }
            if (HasOffhandEquipped)
            {
                _currentOffhandObj.SetActive(false);
                if (Application.isPlaying) Destroy(_currentOffhandObj);
                else DestroyImmediate(_currentOffhandObj);
                _currentOffhandObj = null;
            }
            if (offhandPrefab != null)
            {
                _currentOffhandObj = Instantiate(offhandPrefab, offhandSocket);
                Transform t = _currentOffhandObj.transform;
                t.localPosition = Vector3.zero;
                t.localRotation = Quaternion.identity;
                t.localScale = Vector3.one;
                int layer = LayerMask.NameToLayer(rigLayerName);
                if (layer >= 0) SetLayerRecursively(_currentOffhandObj, layer);
                _currentOffhandObj.SetActive(!_offhandSuppressed);
            }
            stepper?.ForceRefresh(0f);
        }

        public void Equip(GameObject weaponPrefab, AnimatorOverrideController overrideController)
        {
            if (weaponPrefab != null && weaponSocket == null)
            {
                Debug.LogWarning("Weapon socket missing. Keeping current weapon.", this);
                return;
            }

            if (_currentWeaponObj != null)
            {
                _currentWeaponObj.SetActive(false);
                if (Application.isPlaying)
                    Destroy(_currentWeaponObj);
                else
                    DestroyImmediate(_currentWeaponObj);

                _currentWeaponObj = null;
            }

            if (weaponPrefab != null && weaponSocket != null)
            {
                _currentWeaponObj = Instantiate(weaponPrefab, weaponSocket);
                _currentWeaponObj.transform.localPosition = Vector3.zero;
                _currentWeaponObj.transform.localRotation = Quaternion.identity;
                _currentWeaponObj.transform.localScale = Vector3.one;

                int layer = LayerMask.NameToLayer(rigLayerName);
                if (layer >= 0)
                    SetLayerRecursively(_currentWeaponObj, layer);
            }

            if (rigAnimator != null)
                rigAnimator.runtimeAnimatorController = overrideController != null ? overrideController : _baseController;

            if (stepper != null)
                stepper.ForceRefresh(0f);
        }

        private static void SetLayerRecursively(GameObject obj, int layer)
        {
            obj.layer = layer;
            Transform parent = obj.transform;
            for (int i = 0; i < parent.childCount; i++)
                SetLayerRecursively(parent.GetChild(i).gameObject, layer);
        }
    }
}
