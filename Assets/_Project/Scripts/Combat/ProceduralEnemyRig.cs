using UnityEngine;

namespace ProjectAether.Combat
{
    public enum EnemyVisualStyle
    {
        Slime,
        ElementalMage,
        ShieldBruiser,
        PyroGuardianBoss
    }

    /// <summary>
    /// Lightweight procedural idle/movement animation rig for stylized 3D monsters and bosses:
    /// bouncy squash-and-stretch Slimes, levitating Mages with spinning orbs,
    /// heavy Shield Bruisers, and hovering-halo Pyro Guardian Bosses.
    /// </summary>
    public class ProceduralEnemyRig : MonoBehaviour
    {
        public EnemyVisualStyle Style = EnemyVisualStyle.Slime;
        public Transform BodyPivot;
        public Transform FloatingOrb;
        public Transform HaloRing;
        public Transform LeftArm;
        public Transform RightArm;

        private Vector3 _baseBodyPos;
        private Vector3 _baseBodyScale = Vector3.one;
        private float _phaseOffset;

        private void Awake()
        {
            _phaseOffset = (transform.position.x * 0.37f + transform.position.z * 0.53f) % 6.28f;
            if (BodyPivot != null)
            {
                _baseBodyPos = BodyPivot.localPosition;
                _baseBodyScale = BodyPivot.localScale;
            }
        }

        private void Update()
        {
            float t = Time.time + _phaseOffset;

            switch (Style)
            {
                case EnemyVisualStyle.Slime:
                    if (BodyPivot != null)
                    {
                        float hop = Mathf.Abs(Mathf.Sin(t * 3.4f));
                        float stretch = 1f + (hop - 0.5f) * 0.22f;
                        float squash = 1f / Mathf.Sqrt(stretch);
                        BodyPivot.localPosition = _baseBodyPos + new Vector3(0f, hop * 0.28f, 0f);
                        BodyPivot.localScale = new Vector3(_baseBodyScale.x * squash, _baseBodyScale.y * stretch, _baseBodyScale.z * squash);
                    }
                    break;

                case EnemyVisualStyle.ElementalMage:
                    if (BodyPivot != null)
                        BodyPivot.localPosition = _baseBodyPos + new Vector3(0f, Mathf.Sin(t * 2.6f) * 0.14f, 0f);
                    if (FloatingOrb != null)
                    {
                        FloatingOrb.Rotate(Vector3.up, 130f * Time.deltaTime, Space.Self);
                        FloatingOrb.localPosition = new Vector3(0.62f, 1.35f + Mathf.Sin(t * 4.2f) * 0.10f, 0.28f);
                    }
                    if (RightArm != null)
                        RightArm.localRotation = Quaternion.Euler(Mathf.Sin(t * 2.2f) * 8f, 0f, 12f);
                    break;

                case EnemyVisualStyle.ShieldBruiser:
                    if (BodyPivot != null)
                        BodyPivot.localPosition = _baseBodyPos + new Vector3(0f, Mathf.Sin(t * 2.0f) * 0.05f, 0f);
                    if (LeftArm != null)
                        LeftArm.localRotation = Quaternion.Euler(-12f + Mathf.Sin(t * 2.0f) * 4f, 18f, 0f);
                    if (RightArm != null)
                        RightArm.localRotation = Quaternion.Euler(10f - Mathf.Sin(t * 2.0f) * 5f, 0f, -10f);
                    break;

                case EnemyVisualStyle.PyroGuardianBoss:
                    if (BodyPivot != null)
                        BodyPivot.localPosition = _baseBodyPos + new Vector3(0f, Mathf.Sin(t * 1.9f) * 0.12f, 0f);
                    if (HaloRing != null)
                        HaloRing.Rotate(Vector3.forward, 65f * Time.deltaTime, Space.Self);
                    if (FloatingOrb != null)
                        FloatingOrb.Rotate(Vector3.up, 95f * Time.deltaTime, Space.Self);
                    if (LeftArm != null)
                        LeftArm.localRotation = Quaternion.Euler(Mathf.Sin(t * 1.9f) * 10f, 0f, 14f);
                    if (RightArm != null)
                        RightArm.localRotation = Quaternion.Euler(-Mathf.Sin(t * 1.9f) * 10f, 0f, -14f);
                    break;
            }
        }
    }
}
