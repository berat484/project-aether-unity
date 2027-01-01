using ProjectAether.Character;
using UnityEngine;

namespace ProjectAether.World
{
    /// <summary>
    /// Anemo wind current updraft column: lifts gliding players upward so they can
    /// traverse cliffs, waterfalls, and the 120m Ancient Watchtower smoothly.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class WindCurrentUpdraft : MonoBehaviour
    {
        [SerializeField] private float _upwardLiftSpeed = 11f;
        [SerializeField] private float _autoGlideEntryBoost = 6f;

        private void Reset()
        {
            var col = GetComponent<Collider>();
            if (col != null) col.isTrigger = true;
        }

        private void OnTriggerStay(Collider other)
        {
            if (!other.TryGetComponent(out ThirdPersonMovementController movement)) return;

            if (movement.IsGliding)
            {
                movement.ApplyUpdraftLift(_upwardLiftSpeed);
            }
            else
            {
                movement.ApplyUpdraftLift(_autoGlideEntryBoost);
            }
        }
    }
}
