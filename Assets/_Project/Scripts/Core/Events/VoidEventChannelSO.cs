using System;
using UnityEngine;

namespace PixelSoul.Core.Events
{
    /// <summary>
    /// 跨场景/跨系统无参事件通道基类（无持久化运行时状态，仅作订阅转发）。
    /// </summary>
    [CreateAssetMenu(fileName = "Evt_NewVoidChannel", menuName = "PixelSoul/Events/Void Event Channel")]
    public sealed class VoidEventChannelSO : ScriptableObject
    {
        public event Action OnEventRaised;

        public void Raise()
        {
            OnEventRaised?.Invoke();
        }
    }
}
