using PixelSoul.Gameplay.World;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace PixelSoul.Presentation.Environment
{
    /// <summary>
    /// 控制魂火篝火的点亮/熄灭视觉（火光与粒子随 Gameplay 状态实时切换）。
    /// </summary>
    public sealed class BonfireVisualPresenter : MonoBehaviour
    {
        [SerializeField] private BonfireCheckpointInteractable checkpoint = null;
        [SerializeField] private GameObject litFlameRoot = null;
        [SerializeField] private Light2D soulLight = null;
        [SerializeField] private float unlitIntensity = 0.08f;
        [SerializeField] private float litIntensity = 0.55f;

        private void OnEnable()
        {
            if (checkpoint)
            {
                checkpoint.OnLitStateChanged += ApplyLit;
                ApplyLit(checkpoint.IsLit);
            }
        }

        private void OnDisable()
        {
            if (checkpoint) checkpoint.OnLitStateChanged -= ApplyLit;
        }

        public void Configure(BonfireCheckpointInteractable target, GameObject flameRoot, Light2D light2D)
        {
            checkpoint = target;
            litFlameRoot = flameRoot;
            soulLight = light2D;
            ApplyLit(target && target.IsLit);
        }

        private void ApplyLit(bool lit)
        {
            if (litFlameRoot) litFlameRoot.SetActive(lit);
            if (soulLight) soulLight.intensity = lit ? litIntensity : unlitIntensity;
        }
    }
}
