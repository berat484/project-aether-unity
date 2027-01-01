using ProjectAether.Elements;
using UnityEngine;

namespace ProjectAether.Audio
{
    /// <summary>
    /// Zero-asset procedural SFX synthesizer that generates lightweight PCM AudioClips at startup
    /// for sword swings, hits, elemental skills/bursts, reactions, chest unlocks, and gacha chimes.
    /// </summary>
    public class ProceduralAudioManager : MonoBehaviour
    {
        public static ProceduralAudioManager Instance { get; private set; }

        [SerializeField] private float _masterVolume = 0.65f;

        private AudioSource _source;
        private AudioClip _swingClip;
        private AudioClip _hitLightClip;
        private AudioClip _hitHeavyClip;
        private AudioClip _pyroClip;
        private AudioClip _hydroClip;
        private AudioClip _electroClip;
        private AudioClip _anemoClip;
        private AudioClip _burstClip;
        private AudioClip _reactionClip;
        private AudioClip _wish5Clip;
        private AudioClip _wish4Clip;
        private AudioClip _wish3Clip;
        private AudioClip _chestClip;

        private const int SAMPLE_RATE = 22050;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            _source = GetComponent<AudioSource>() ?? gameObject.AddComponent<AudioSource>();
            _source.playOnAwake = false;
            _source.spatialBlend = 0f;

            BuildAllClips();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public static void PlaySwing(int comboIndex)
        {
            if (Instance == null || Instance._swingClip == null) return;
            Instance._source.pitch = 0.92f + comboIndex * 0.14f;
            Instance._source.PlayOneShot(Instance._swingClip, Instance._masterVolume * 0.55f);
        }

        public static void PlayHit(bool heavy)
        {
            if (Instance == null) return;
            Instance._source.pitch = Random.Range(0.94f, 1.08f);
            Instance._source.PlayOneShot(heavy ? Instance._hitHeavyClip : Instance._hitLightClip, Instance._masterVolume * (heavy ? 0.85f : 0.6f));
        }

        public static void PlaySkill(ElementType element)
        {
            if (Instance == null) return;
            AudioClip clip = element switch
            {
                ElementType.Pyro => Instance._pyroClip,
                ElementType.Hydro => Instance._hydroClip,
                ElementType.Electro => Instance._electroClip,
                ElementType.Anemo => Instance._anemoClip,
                _ => Instance._swingClip
            };
            Instance._source.pitch = 1f;
            Instance._source.PlayOneShot(clip, Instance._masterVolume * 0.85f);
        }

        public static void PlayBurst(ElementType element)
        {
            if (Instance == null) return;
            Instance._source.pitch = 1f;
            Instance._source.PlayOneShot(Instance._burstClip, Instance._masterVolume);
            PlaySkill(element);
        }

        public static void PlayReaction()
        {
            if (Instance == null || Instance._reactionClip == null) return;
            Instance._source.pitch = 1f;
            Instance._source.PlayOneShot(Instance._reactionClip, Instance._masterVolume * 0.8f);
        }

        public static void PlayWish(int rarityStars)
        {
            if (Instance == null) return;
            Instance._source.pitch = 1f;
            AudioClip clip = rarityStars >= 5 ? Instance._wish5Clip : (rarityStars == 4 ? Instance._wish4Clip : Instance._wish3Clip);
            Instance._source.PlayOneShot(clip, Instance._masterVolume * 0.9f);
        }

        public static void PlayChestUnlock()
        {
            if (Instance == null || Instance._chestClip == null) return;
            Instance._source.pitch = 1f;
            Instance._source.PlayOneShot(Instance._chestClip, Instance._masterVolume * 0.85f);
        }

        private void BuildAllClips()
        {
            _swingClip = CreateSweepClip("SFX_Swing", 0.14f, 680f, 190f, noiseMix: 0.45f);
            _hitLightClip = CreateSweepClip("SFX_HitLight", 0.11f, 240f, 75f, noiseMix: 0.35f);
            _hitHeavyClip = CreateSweepClip("SFX_HitHeavy", 0.22f, 180f, 42f, noiseMix: 0.55f);
            _pyroClip = CreateSweepClip("SFX_Pyro", 0.32f, 320f, 95f, noiseMix: 0.65f);
            _hydroClip = CreateChordClip("SFX_Hydro", 0.35f, new[] { 392f, 523.25f, 784f });
            _electroClip = CreateSweepClip("SFX_Electro", 0.24f, 1450f, 380f, noiseMix: 0.50f);
            _anemoClip = CreateSweepClip("SFX_Anemo", 0.34f, 420f, 980f, noiseMix: 0.55f);
            _burstClip = CreateChordClip("SFX_Burst", 0.65f, new[] { 130.81f, 196f, 261.63f, 523.25f });
            _reactionClip = CreateChordClip("SFX_Reaction", 0.38f, new[] { 587.33f, 880f, 1174.66f });
            _wish5Clip = CreateArpeggioClip("SFX_Wish5", new[] { 523.25f, 659.25f, 783.99f, 1046.5f, 1318.5f }, 0.11f);
            _wish4Clip = CreateArpeggioClip("SFX_Wish4", new[] { 440f, 554.37f, 659.25f, 880f }, 0.10f);
            _wish3Clip = CreateChordClip("SFX_Wish3", 0.25f, new[] { 440f, 659.25f });
            _chestClip = CreateArpeggioClip("SFX_Chest", new[] { 523.25f, 659.25f, 783.99f, 1046.5f }, 0.09f);
        }

        private static AudioClip CreateSweepClip(string name, float duration, float startHz, float endHz, float noiseMix)
        {
            int samples = Mathf.Max(1, Mathf.RoundToInt(SAMPLE_RATE * duration));
            var data = new float[samples];
            float phase = 0f;
            var rng = new System.Random(name.GetHashCode());

            for (int i = 0; i < samples; i++)
            {
                float t = i / (float)samples;
                float env = Mathf.Sin(t * Mathf.PI) * (1f - t * 0.5f);
                float freq = Mathf.Lerp(startHz, endHz, t);
                phase += 2f * Mathf.PI * freq / SAMPLE_RATE;
                float tone = Mathf.Sin(phase);
                float noise = (float)(rng.NextDouble() * 2.0 - 1.0);
                data[i] = (tone * (1f - noiseMix) + noise * noiseMix) * env * 0.65f;
            }

            var clip = AudioClip.Create(name, samples, 1, SAMPLE_RATE, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip CreateChordClip(string name, float duration, float[] freqs)
        {
            int samples = Mathf.Max(1, Mathf.RoundToInt(SAMPLE_RATE * duration));
            var data = new float[samples];
            float scale = 0.6f / Mathf.Max(1, freqs.Length);

            for (int i = 0; i < samples; i++)
            {
                float t = i / (float)samples;
                float env = Mathf.Pow(1f - t, 1.4f) * Mathf.Min(1f, t * 25f);
                float sum = 0f;
                for (int f = 0; f < freqs.Length; f++)
                {
                    sum += Mathf.Sin(2f * Mathf.PI * freqs[f] * i / SAMPLE_RATE);
                }
                data[i] = sum * scale * env;
            }

            var clip = AudioClip.Create(name, samples, 1, SAMPLE_RATE, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip CreateArpeggioClip(string name, float[] notes, float noteDuration)
        {
            int noteSamples = Mathf.Max(1, Mathf.RoundToInt(SAMPLE_RATE * noteDuration));
            int totalSamples = noteSamples * notes.Length;
            var data = new float[totalSamples];

            for (int n = 0; n < notes.Length; n++)
            {
                float freq = notes[n];
                int offset = n * noteSamples;
                for (int i = 0; i < noteSamples; i++)
                {
                    float t = i / (float)noteSamples;
                    float env = Mathf.Pow(1f - t, 1.1f) * Mathf.Min(1f, t * 30f);
                    data[offset + i] = (Mathf.Sin(2f * Mathf.PI * freq * i / SAMPLE_RATE) * 0.7f +
                                        Mathf.Sin(4f * Mathf.PI * freq * i / SAMPLE_RATE) * 0.3f) * env * 0.55f;
                }
            }

            var clip = AudioClip.Create(name, totalSamples, 1, SAMPLE_RATE, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
