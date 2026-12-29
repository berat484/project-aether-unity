using System.Collections.Generic;
using UnityEngine;

namespace ProjectAether.Elements
{
    /// <summary>
    /// Lookup catalog mapping (ExistingAura, TriggerElement) -> ElementReactionData in O(1).
    /// </summary>
    [CreateAssetMenu(menuName = "Project Aether/Elements/Reaction Database")]
    public class ElementReactionDatabase : ScriptableObject
    {
        [SerializeField] private List<ElementReactionData> _reactions = new();

        private Dictionary<(ElementType, ElementType), ElementReactionData> _lookup;

        public bool TryGetReaction(ElementType aura, ElementType trigger, out ElementReactionData data)
        {
            if (aura == ElementType.None || trigger == ElementType.None || aura == trigger)
            {
                data = null;
                return false;
            }

            BuildLookupIfNeeded();
            return _lookup.TryGetValue((aura, trigger), out data);
        }

        private void BuildLookupIfNeeded()
        {
            if (_lookup != null) return;
            _lookup = new Dictionary<(ElementType, ElementType), ElementReactionData>(_reactions.Count);

            foreach (var reaction in _reactions)
            {
                if (reaction == null) continue;
                _lookup[(reaction.ExistingAura, reaction.TriggerElement)] = reaction;
            }
        }

        private void OnValidate() => _lookup = null;
    }
}
