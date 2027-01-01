using ProjectAether.VFX;
using UnityEngine;

namespace ProjectAether.Combat
{
    /// <summary>
    /// Lightweight elemental orb projectile fired by ElementalMage enemies.
    /// </summary>
    public class ElementalProjectile : MonoBehaviour
    {
        private Vector3 _direction;
        private float _speed;
        private float _damage;
        private float _lifetime;
        private Color _color;
        private LayerMask _targetMask;

        public void Initialize(Vector3 direction, float speed, float damage, Color color, LayerMask targetMask, float lifetime = 4f)
        {
            _direction = direction.normalized;
            _speed = speed;
            _damage = damage;
            _color = color;
            _targetMask = targetMask;
            _lifetime = lifetime;
        }

        private void Update()
        {
            _lifetime -= Time.deltaTime;
            if (_lifetime <= 0f)
            {
                Destroy(gameObject);
                return;
            }

            float step = _speed * Time.deltaTime;
            if (Physics.SphereCast(transform.position, 0.35f, _direction, out RaycastHit hit, step, _targetMask))
            {
                if (hit.collider.TryGetComponent(out IDamageable dmg))
                    dmg.ApplyDamage(_damage, transform.position);
                Destroy(gameObject);
                return;
            }

            transform.position += _direction * step;
        }
    }
}
