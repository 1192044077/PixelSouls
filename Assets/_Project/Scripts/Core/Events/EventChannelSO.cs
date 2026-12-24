using System;
using UnityEngine;

namespace PixelSoul.Core.Events
{
    /// <summary>
    /// 泛型跨系统事件通道基类。
    /// </summary>
    public abstract class EventChannelSO<T> : ScriptableObject
    {
        public event Action<T> OnEventRaised;

        public void Raise(T payload)
        {
            OnEventRaised?.Invoke(payload);
        }
    }
}
