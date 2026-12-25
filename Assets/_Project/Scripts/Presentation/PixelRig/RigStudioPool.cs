using System.Collections.Generic;
using PixelSoul.Core;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering.Universal;

namespace PixelSoul.Presentation.PixelRig
{
    public sealed class RigSlotHandle
    {
        private readonly RigStudioPool _owner;
        public GameObject SlotRoot { get; }
        public RenderTexture RenderTexture { get; internal set; }
        public Material QuadMaterial { get; internal set; }
        public Animator Animator { get; internal set; }
        public PixelAnimatorStepper Stepper { get; internal set; }
        public WeaponVisualEquiper Equiper { get; internal set; }
        internal Camera Camera { get; set; }

        internal RigSlotHandle(RigStudioPool owner, GameObject root)
        {
            _owner = owner;
            SlotRoot = root;
        }

        public void Release()
        {
            if (_owner) _owner.ReleaseSlot(this);
        }
    }

    public sealed class RigStudioPool : MonoBehaviour
    {
        [SerializeField] private int rigRendererIndex = 1;
        [SerializeField] private Material quadOutlineTemplateMat = null;
        [SerializeField] private Vector3 basePosition = new(0, -500, 0);
        private readonly List<RigSlotHandle> _slots = new();
        private Light _sharedDirectionalLight;

        private void EnsureSharedLight(int rigLayer)
        {
            if (_sharedDirectionalLight != null) return;
            var lightGo = new GameObject("RigDirectionalLight3D_Shared");
            lightGo.transform.SetParent(transform, false);
            lightGo.transform.localRotation = Quaternion.Euler(35, -35, 0);
            lightGo.layer = rigLayer;
            _sharedDirectionalLight = lightGo.AddComponent<Light>();
            _sharedDirectionalLight.type = LightType.Directional;
            _sharedDirectionalLight.color = PixelConstants.ParseHex(PixelConstants.HexBoneWhiteHighlight);
            _sharedDirectionalLight.intensity = 1.25f;
            _sharedDirectionalLight.cullingMask = 1 << rigLayer;
        }

        public RigSlotHandle AcquireSlot(GameObject rigPrefab, bool isPlayerSlot, Color? rigTintOverride = null)
        {
            int layer = LayerMask.NameToLayer(PixelConstants.LayerPixelRig);
            if (!rigPrefab || !quadOutlineTemplateMat || layer < 0)
                throw new System.InvalidOperationException("Missing rig, outline material or PixelRig layer.");

            int index = _slots.IndexOf(null);
            if (index < 0) index = _slots.Count;
            var root = new GameObject((isPlayerSlot ? "PlayerStudio_" : "EnemyStudio_") + index);
            root.transform.SetParent(transform, false);
            root.transform.position = basePosition + Vector3.right * (index * 10f);
            root.SetActive(false); // Configure before the stepper's Awake disables automatic updates.
            var slot = new RigSlotHandle(this, root);
            if (index == _slots.Count) _slots.Add(slot);
            else _slots[index] = slot;
            try
            {
                const int size = PixelConstants.RigRenderTextureSize;
                slot.RenderTexture = new RenderTexture(size, size, 16, GraphicsFormat.R8G8B8A8_UNorm)
                {
                    name = root.name, filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp,
                    antiAliasing = 1, useMipMap = false, autoGenerateMips = false
                };
                slot.RenderTexture.Create();
                slot.QuadMaterial = new Material(quadOutlineTemplateMat);
                slot.QuadMaterial.SetTexture("_BaseMap", slot.RenderTexture);

                var rig = Instantiate(rigPrefab, root.transform, false);
                rig.transform.localPosition = Vector3.zero;
                slot.Animator = rig.GetComponentInChildren<Animator>(true);
                if (!slot.Animator) throw new System.InvalidOperationException("Missing rig Animator.");
                slot.Animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                if (rigTintOverride.HasValue)
                {
                    var block = new MaterialPropertyBlock();
                    block.SetColor("_BaseColor", rigTintOverride.Value);
                    foreach (var mesh in rig.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                        mesh.SetPropertyBlock(block);
                }

                var cam = slot.Camera = new GameObject("RigCamera").AddComponent<Camera>();
                cam.transform.SetParent(root.transform, false);
                cam.transform.localPosition = new Vector3(.15f, 1.0625f, -5);
                cam.orthographic = true;
                cam.orthographicSize = PixelConstants.RigOrthoSize;
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = Color.clear;
                cam.allowMSAA = cam.allowHDR = cam.enabled = false;
                cam.cullingMask = 1 << layer;
                cam.targetTexture = slot.RenderTexture;
                cam.GetUniversalAdditionalCameraData().SetRenderer(rigRendererIndex);
                EnsureSharedLight(layer);

                Transform weapon = null, shield = null;
                foreach (var child in root.GetComponentsInChildren<Transform>(true))
                {
                    child.gameObject.layer = layer;
                    if (child.name == "WeaponSocket_R") weapon = child;
                    if (child.name == "ShieldSocket_L") shield = child;
                }
                slot.Stepper = root.AddComponent<PixelAnimatorStepper>();
                slot.Stepper.Configure(slot.Animator, cam, PixelConstants.CombatTargetFps);
                slot.Equiper = root.AddComponent<WeaponVisualEquiper>();
                slot.Equiper.Configure(weapon, slot.Animator, slot.Stepper);
                slot.Equiper.ConfigureOffhand(shield);
                root.SetActive(true);
                return slot;
            }
            catch
            {
                ReleaseSlot(slot);
                throw;
            }
        }

        public void ReleaseSlot(RigSlotHandle slot)
        {
            int index = _slots.IndexOf(slot);
            if (slot == null || index < 0) return;
            _slots[index] = null;
            if (slot.SlotRoot) slot.SlotRoot.SetActive(false);
            if (slot.Camera) slot.Camera.targetTexture = null;
            if (slot.RenderTexture) slot.RenderTexture.Release();
            Destroy(slot.QuadMaterial);
            Destroy(slot.RenderTexture);
            Destroy(slot.SlotRoot);
        }

        private void OnDestroy()
        {
            for (int i = 0; i < _slots.Count; i++) ReleaseSlot(_slots[i]);
        }
    }
}
