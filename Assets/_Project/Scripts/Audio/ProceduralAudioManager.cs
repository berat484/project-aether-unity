using ProjectAether.Elements;
using UnityEngine;

namespace ProjectAether.Audio
{
    public enum MusicState
    {
        None = 0,
        ExplorationDay = 1,
        ExplorationNight = 2,
        Combat = 3,
        Boss = 4
    }

    /// <summary>
    /// Zero-asset procedural SFX + adaptive dual-deck BGM engine.
    /// Supports optional studio AudioClip overrides so real .wav/.ogg tracks can be dropped in
    /// without changing any gameplay code.
    /// </summary>
    public class ProceduralAudioManager : MonoBehaviour
    {
        public static ProceduralAudioManager Instance { get; private set; }

        [Header("Volumes")]
        [Range(0f, 1f)] [SerializeField] private float _masterVolume = 0.7f;
        [Range(0f, 1f)] [SerializeField] private float _sfxVolume = 0.85f;
        [Range(0f, 1f)] [SerializeField] private float _musicVolume = 0.35f;
        [SerializeField] private float _musicCrossfadeSeconds = 1.4f;
        [SerializeField] private bool _playExplorationOnStart = true;

        [Header("Optional Real BGM Overrides (.wav/.ogg)")]
        [SerializeField] private AudioClip _bgmDayOverride;
        [SerializeField] private AudioClip _bgmNightOverride;
        [SerializeField] private AudioClip _bgmCombatOverride;
        [SerializeField] private AudioClip _bgmBossOverride;

        [Header("Optional Real SFX Overrides")]
        [SerializeField] private AudioClip _footstepOverride;
        [SerializeField] private AudioClip _dashOverride;
        [SerializeField] private AudioClip _jumpOverride;
        [SerializeField] private AudioClip _critOverride;

        private AudioSource _sfxSource;
        private AudioSource _bgmA;
        private AudioSource _bgmB;
        private bool _usingDeckA = true;
        private float _crossfadeProgress = 1f;
        private MusicState _currentMusic = MusicState.None;

        private AudioClip _swingClip;
        private AudioClip _hitLightClip;
        private AudioClip _hitHeavyClip;
        private AudioClip _critClip;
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
        private AudioClip _footstepClip;
        private AudioClip _jumpClip;
        private AudioClip _dashClip;
        private AudioClip _swapClip;
        private AudioClip _uiClickClip;
        private AudioClip _questCompleteClip;
        private AudioClip _levelUpClip;

        private AudioClip _bgmDay;
        private AudioClip _bgmNight;
        private AudioClip _bgmCombat;
        private AudioClip _bgmBoss;

        private const int SAMPLE_RATE = 22050;

        public MusicState CurrentMusicState => _currentMusic;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            _sfxSource = GetComponent<AudioSource>();
            if (_sfxSource == null) _sfxSource = gameObject.AddComponent<AudioSource>();
            _sfxSource.playOnAwake = false;
            _sfxSource.spatialBlend = 0f;

            _bgmA = CreateMusicDeck("BGM_DeckA");
            _bgmB = CreateMusicDeck("BGM_DeckB");

            BuildAllClips();
        }

        private void Start()
        {
            if (_playExplorationOnStart && _currentMusic == MusicState.None)
                SetMusicState(MusicState.ExplorationDay);
        }

        private void Update()
        {
            if (_bgmA == null || _bgmB == null) return;
            if (_crossfadeProgress < 1f)
            {
                float step = _musicCrossfadeSeconds > 0.01f ? Time.unscaledDeltaTime / _musicCrossfadeSeconds : 1f;
                _crossfadeProgress = Mathf.Clamp01(_crossfadeProgress + step);
            }

            float targetVol = _masterVolume * _musicVolume;
            float fadeIn = _crossfadeProgress;
            float fadeOut = 1f - _crossfadeProgress;

            AudioSource active = _usingDeckA ? _bgmA : _bgmB;
            AudioSource previous = _usingDeckA ? _bgmB : _bgmA;
            active.volume = targetVol * fadeIn;
            previous.volume = targetVol * fadeOut;

            if (_crossfadeProgress >= 1f && previous.isPlaying)
                previous.Stop();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public static void SetVolumes(float master, float sfx, float music)
        {
            if (Instance == null) return;
            Instance._masterVolume = Mathf.Clamp01(master);
            Instance._sfxVolume = Mathf.Clamp01(sfx);
            Instance._musicVolume = Mathf.Clamp01(music);
        }

        public static void SetMusicState(MusicState state)
        {
            if (Instance == null || Instance._currentMusic == state) return;
            Instance._currentMusic = state;

            AudioClip nextClip = state switch
            {
                MusicState.ExplorationDay => Instance._bgmDayOverride != null ? Instance._bgmDayOverride : Instance._bgmDay,
                MusicState.ExplorationNight => Instance._bgmNightOverride != null ? Instance._bgmNightOverride : Instance._bgmNight,
                MusicState.Combat => Instance._bgmCombatOverride != null ? Instance._bgmCombatOverride : Instance._bgmCombat,
                MusicState.Boss => Instance._bgmBossOverride != null ? Instance._bgmBossOverride : Instance._bgmBoss,
                _ => null
            };

            Instance._usingDeckA = !Instance._usingDeckA;
            AudioSource nextDeck = Instance._usingDeckA ? Instance._bgmA : Instance._bgmB;
            nextDeck.clip = nextClip;
            if (nextClip != null) nextDeck.Play();
            Instance._crossfadeProgress = 0f;
        }

        private float EffectiveSfxVol(float scale) => _masterVolume * _sfxVolume * scale;

        public static void PlaySwing(int comboIndex)
        {
            if (Instance == null || Instance._swingClip == null) return;
            Instance._sfxSource.pitch = 0.92f + comboIndex * 0.14f;
            Instance._sfxSource.PlayOneShot(Instance._swingClip, Instance.EffectiveSfxVol(0.55f));
        }

        public static void PlayHit(bool heavy, bool isCrit = false)
        {
            if (Instance == null) return;
            Instance._sfxSource.pitch = Random.Range(0.94f, 1.08f);
            Instance._sfxSource.PlayOneShot(heavy ? Instance._hitHeavyClip : Instance._hitLightClip, Instance.EffectiveSfxVol(heavy ? 0.85f : 0.6f));
            if (isCrit)
            {
                AudioClip crit = Instance._critOverride != null ? Instance._critOverride : Instance._critClip;
                if (crit != null) Instance._sfxSource.PlayOneShot(crit, Instance.EffectiveSfxVol(0.65f));
            }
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
            Instance._sfxSource.pitch = 1f;
            Instance._sfxSource.PlayOneShot(clip, Instance.EffectiveSfxVol(0.85f));
        }

        public static void PlayBurst(ElementType element)
        {
            if (Instance == null) return;
            Instance._sfxSource.pitch = 1f;
            Instance._sfxSource.PlayOneShot(Instance._burstClip, Instance.EffectiveSfxVol(1f));
            PlaySkill(element);
        }

        public static void PlayReaction()
        {
            if (Instance == null || Instance._reactionClip == null) return;
            Instance._sfxSource.pitch = 1f;
            Instance._sfxSource.PlayOneShot(Instance._reactionClip, Instance.EffectiveSfxVol(0.8f));
        }

        public static void PlayWish(int rarityStars)
        {
            if (Instance == null) return;
            Instance._sfxSource.pitch = 1f;
            AudioClip clip = rarityStars >= 5 ? Instance._wish5Clip : (rarityStars == 4 ? Instance._wish4Clip : Instance._wish3Clip);
            Instance._sfxSource.PlayOneShot(clip, Instance.EffectiveSfxVol(0.9f));
        }

        public static void PlayChestUnlock()
        {
            if (Instance == null || Instance._chestClip == null) return;
            Instance._sfxSource.pitch = 1f;
            Instance._sfxSource.PlayOneShot(Instance._chestClip, Instance.EffectiveSfxVol(0.85f));
        }

        public static void PlayFootstep()
        {
            if (Instance == null) return;
            AudioClip clip = Instance._footstepOverride != null ? Instance._footstepOverride : Instance._footstepClip;
            if (clip == null) return;
            Instance._sfxSource.pitch = Random.Range(0.88f, 1.16f);
            Instance._sfxSource.PlayOneShot(clip, Instance.EffectiveSfxVol(0.28f));
        }

        public static void PlayJump()
        {
            if (Instance == null) return;
            AudioClip clip = Instance._jumpOverride != null ? Instance._jumpOverride : Instance._jumpClip;
            if (clip == null) return;
            Instance._sfxSource.pitch = Random.Range(0.95f, 1.08f);
            Instance._sfxSource.PlayOneShot(clip, Instance.EffectiveSfxVol(0.45f));
        }

        public static void PlayDash()
        {
            if (Instance == null) return;
            AudioClip clip = Instance._dashOverride != null ? Instance._dashOverride : Instance._dashClip;
            if (clip == null) return;
            Instance._sfxSource.pitch = Random.Range(0.96f, 1.12f);
            Instance._sfxSource.PlayOneShot(clip, Instance.EffectiveSfxVol(0.55f));
        }

        public static void PlaySwap()
        {
            if (Instance == null || Instance._swapClip == null) return;
            Instance._sfxSource.pitch = 1f;
            Instance._sfxSource.PlayOneShot(Instance._swapClip, Instance.EffectiveSfxVol(0.42f));
        }

        public static void PlayUiClick()
        {
            if (Instance == null || Instance._uiClickClip == null) return;
            Instance._sfxSource.pitch = 1f;
            Instance._sfxSource.PlayOneShot(Instance._uiClickClip, Instance.EffectiveSfxVol(0.35f));
        }

        public static void PlayQuestComplete()
        {
            if (Instance == null || Instance._questCompleteClip == null) return;
            Instance._sfxSource.pitch = 1f;
            Instance._sfxSource.PlayOneShot(Instance._questCompleteClip, Instance.EffectiveSfxVol(0.85f));
        }

        public static void PlayLevelUp()
        {
            if (Instance == null || Instance._levelUpClip == null) return;
            Instance._sfxSource.pitch = 1f;
            Instance._sfxSource.PlayOneShot(Instance._levelUpClip, Instance.EffectiveSfxVol(0.85f));
        }

        private AudioSource CreateMusicDeck(string deckName)
        {
            var go = new GameObject(deckName);
            go.transform.SetParent(transform, false);
            var src = go.AddComponent<AudioSource>();
            src.loop = true;
            src.playOnAwake = false;
            src.spatialBlend = 0f;
            src.volume = 0f;
            return src;
        }

        private void BuildAllClips()
        {
            _swingClip = CreateSweepClip("SFX_Swing", 0.14f, 680f, 190f, noiseMix: 0.45f);
            _hitLightClip = CreateSweepClip("SFX_HitLight", 0.11f, 240f, 75f, noiseMix: 0.35f);
            _hitHeavyClip = CreateSweepClip("SFX_HitHeavy", 0.22f, 180f, 42f, noiseMix: 0.55f);
            _critClip = CreateArpeggioClip("SFX_Crit", new[] { 987.77f, 1318.51f }, 0.055f);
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
            _footstepClip = CreateSweepClip("SFX_Footstep", 0.06f, 160f, 65f, noiseMix: 0.72f);
            _jumpClip = CreateSweepClip("SFX_Jump", 0.15f, 220f, 480f, noiseMix: 0.25f);
            _dashClip = CreateSweepClip("SFX_Dash", 0.18f, 520f, 140f, noiseMix: 0.78f);
            _swapClip = CreateArpeggioClip("SFX_Swap", new[] { 493.88f, 659.25f }, 0.06f);
            _uiClickClip = CreateSweepClip("SFX_UiClick", 0.045f, 920f, 620f, noiseMix: 0.08f);
            _questCompleteClip = CreateArpeggioClip("SFX_QuestDone", new[] { 392f, 493.88f, 587.33f, 783.99f }, 0.12f);
            _levelUpClip = CreateArpeggioClip("SFX_LevelUp", new[] { 523.25f, 659.25f, 783.99f, 1046.5f }, 0.10f);

            // Adaptive ambient & combat PCM loops (compact 8-second loops for low memory footprint)
            _bgmDay = CreateAmbientLoop("BGM_Day", new[] { 261.63f, 329.63f, 392f, 493.88f }, 8.0f, tempoBpm: 72f, pulseIntensity: 0.08f);
            _bgmNight = CreateAmbientLoop("BGM_Night", new[] { 220f, 261.63f, 329.63f, 392f }, 8.0f, tempoBpm: 58f, pulseIntensity: 0.05f);
            _bgmCombat = CreateAmbientLoop("BGM_Combat", new[] { 146.83f, 220f, 293.66f, 349.23f }, 6.0f, tempoBpm: 128f, pulseIntensity: 0.34f);
            _bgmBoss = CreateAmbientLoop("BGM_Boss", new[] { 110f, 164.81f, 220f, 261.63f }, 6.0f, tempoBpm: 144f, pulseIntensity: 0.45f);
        }

        private static AudioClip CreateAmbientLoop(string name, float[] chordFreqs, float duration, float tempoBpm, float pulseIntensity)
        {
            int samples = Mathf.Max(1, Mathf.RoundToInt(SAMPLE_RATE * duration));
            var data = new float[samples];
            float beatFreq = tempoBpm / 60f;
            float invScale = 0.28f / Mathf.Max(1, chordFreqs.Length);

            for (int i = 0; i < samples; i++)
            {
                float t = i / (float)SAMPLE_RATE;
                float norm = i / (float)samples;
                // Smooth loop crossfade envelope at edges to prevent clicking
                float edgeFade = Mathf.Min(1f, Mathf.Min(norm * 20f, (1f - norm) * 20f));
                float pulse = 1f - pulseIntensity + pulseIntensity * Mathf.Pow(Mathf.Abs(Mathf.Sin(t * beatFreq * Mathf.PI)), 2f);

                float pad = 0f;
                for (int f = 0; f < chordFreqs.Length; f++)
                {
                    float freq = chordFreqs[f];
                    float slowLfo = 0.85f + 0.15f * Mathf.Sin(2f * Mathf.PI * (0.25f + f * 0.07f) * t);
                    pad += Mathf.Sin(2f * Mathf.PI * freq * t) * slowLfo;
                }

                // Gentle bass pulse for combat/boss
                float bass = pulseIntensity > 0.2f
                    ? Mathf.Sin(2f * Mathf.PI * (chordFreqs[0] * 0.5f) * t) * pulseIntensity * 0.35f * Mathf.Exp(-((t * beatFreq) % 1f) * 4.5f)
                    : 0f;

                data[i] = (pad * invScale * pulse + bass) * edgeFade;
            }

            var clip = AudioClip.Create(name, samples, 1, SAMPLE_RATE, false);
            clip.SetData(data, 0);
            return clip;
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
