using System;
using UnityEngine;

namespace ProjectAether.Core.Events
{
    /// <summary>
    /// Parameterless ScriptableObject event channel for cross-system messaging.
    /// </summary>
    [CreateAssetMenu(menuName = "Project Aether/Events/Game Event")]
    public class GameEvent : ScriptableObject
    {
        private event Action _listeners;

        public void Raise() => _listeners?.Invoke();
        public void Subscribe(Action listener) => _listeners += listener;
        public void Unsubscribe(Action listener) => _listeners -= listener;
    }

    /// <summary>
    /// Generic base for typed ScriptableObject event channels.
    /// </summary>
    public abstract class GameEvent<T> : ScriptableObject
    {
        private event Action<T> _listeners;

        public void Raise(T payload) => _listeners?.Invoke(payload);
        public void Subscribe(Action<T> listener) => _listeners += listener;
        public void Unsubscribe(Action<T> listener) => _listeners -= listener;
    }
}
