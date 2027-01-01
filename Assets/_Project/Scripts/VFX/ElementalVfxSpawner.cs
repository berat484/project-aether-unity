using ProjectAether.Elements;
using UnityEngine;

namespace ProjectAether.VFX
{
    /// <summary>
    /// Mobile-budgeted procedural elemental burst VFX (max 32 particles per burst, zero overdraw bloat).
    /// Subscribes to ElementalCombatResolver so reactions immediately burst with element-colored particles.
    /// </summary>
    public class ElementalVfxSpawner : MonoBehaviour
    {
        [SerializeField] private ElementalCombatResolver _combatResolver;
        [SerializeField] private int _particlesPerBurst = 24;

        private Material _sharedParticleMat;

        private void Awake()
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Particles/Unlit")
                            ?? Shader.Find("Sprites/Default");
            if (shader != null) _sharedParticleMat = new Material(shader);
        }

        private void OnEnable()
        {
            if (_combatResolver != null)
                _combatResolver.OnReactionResolved += HandleReaction;
        }

        private void OnDisable()
        {
            if (_combatResolver != null)
                _combatResolver.OnReactionResolved -= HandleReaction;
        }

        public void SpawnBurst(Vector3 position, Color color, float radius = 1.2f)
        {
            var go = new GameObject("ElementBurstVFX");
            go.transform.position = position + Vector3.up * 0.9f;

            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.duration = 0.4f;
            main.loop = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.28f, 0.55f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(2.5f * radius, 5.5f * radius);
            main.startSize = new ParticleSystem.MinMaxCurve(0.14f, 0.30f);
            main.startColor = color;
            main.maxParticles = _particlesPerBurst;
            main.stopAction = ParticleSystemStopAction.Destroy;

            var emission = ps.emission;
            emission.enabled = true;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)_particlesPerBurst) });

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.25f;

            var sizeOverLifetime = ps.sizeOverLifetime;
            sizeOverLifetime.enabled = true;
            sizeOverLifetime.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 1f, 1f, 0f));

            var renderer = ps.GetComponent<ParticleSystemRenderer>();
            if (_sharedParticleMat != null) renderer.sharedMaterial = _sharedParticleMat;

            ps.Play();
        }

        public static Color GetElementColor(ElementType element) => element switch
        {
            ElementType.Pyro => new Color(1.0f, 0.38f, 0.18f, 1f),
            ElementType.Hydro => new Color(0.22f, 0.68f, 1.0f, 1f),
            ElementType.Electro => new Color(0.75f, 0.38f, 1.0f, 1f),
            ElementType.Anemo => new Color(0.30f, 0.92f, 0.75f, 1f),
            _ => Color.white
        };

        private void HandleReaction(Vector3 worldPos, ElementalHitResult result)
        {
            if (result.TriggeredReaction == null) return;
            ProjectAether.Audio.ProceduralAudioManager.PlayReaction();
            ProjectAether.Combat.CombatJuiceController.TriggerHitImpact(isHeavy: true, isCrit: false, isReaction: true);
            SpawnBurst(worldPos, result.TriggeredReaction.FloatingTextColor, 1.5f);
        }
    }
}
