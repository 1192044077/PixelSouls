using PixelSoul.Data.Combat;

namespace PixelSoul.Presentation.PixelRig
{
    /// <summary>
    /// 表现层统一驱动契约：屏蔽离屏 3D Rig 与纯 2D Aseprite 精灵差异。
    /// 仅由 Presentation 层持有并通过订阅 Gameplay 事件驱动，Gameplay 层严禁引用此接口。
    /// </summary>
    public interface IActorVisual
    {
        void SetFacing(int facingSign);
        void PlayAction(string stateName, bool forceImmediateRefresh, float targetDurationSeconds = 0f);
        void SetOffhandVisual(UnityEngine.GameObject offhandPrefab, bool visible);
        void TriggerHitstop(float duration);
        void TriggerHitFlash(float duration);
        void EquipWeaponVisual(WeaponDataSO weapon);
    }
}
