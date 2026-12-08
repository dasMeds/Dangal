using UnityEngine;

namespace Dangal.Audio
{
    public enum SfxType
    {
        Click,
        CardFlip,
        Move,
        MeleeHit,
        RifleShot,
        CannonBlast,
        CaptureBaryo,
        Victory,
        Defeat
    }

    /// <summary>
    /// Procedural Web/Desktop-safe AudioManager providing immediate tactile SFX and ambient wind/rain.
    /// </summary>
    public class AudioManager : MonoBehaviour
    {
        public static AudioManager Instance { get; private set; }

        [Range(0f, 1f)] public float MasterVolume = 0.8f;
        [Range(0f, 1f)] public float SfxVolume = 0.85f;
        [Range(0f, 1f)] public float MusicVolume = 0.55f;

        private AudioSource _sfxSource;
        private AudioSource _ambientSource;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);

            _sfxSource = gameObject.AddComponent<AudioSource>();
            _ambientSource = gameObject.AddComponent<AudioSource>();
            _ambientSource.loop = true;
            _ambientSource.volume = 0.14f * MasterVolume * MusicVolume;
            _ambientSource.clip = GenerateAmbientClip();
            _ambientSource.Play();
        }

        public void SetVolumes(float master, float sfx, float music)
        {
            MasterVolume = Mathf.Clamp01(master);
            SfxVolume = Mathf.Clamp01(sfx);
            MusicVolume = Mathf.Clamp01(music);
            if (_ambientSource != null)
                _ambientSource.volume = 0.14f * MasterVolume * MusicVolume;
        }

        public void PlaySfx(SfxType type)
        {
            if (_sfxSource == null) return;
            AudioClip clip = GenerateSfxClip(type);
            _sfxSource.PlayOneShot(clip, MasterVolume * SfxVolume);
        }

        private AudioClip GenerateSfxClip(SfxType type)
        {
            int sampleRate = 22050;
            float duration = type switch
            {
                SfxType.Click => 0.06f,
                SfxType.CardFlip => 0.12f,
                SfxType.Move => 0.14f,
                SfxType.MeleeHit => 0.18f,
                SfxType.RifleShot => 0.22f,
                SfxType.CannonBlast => 0.45f,
                SfxType.CaptureBaryo => 0.35f,
                SfxType.Victory => 0.65f,
                _ => 0.40f
            };

            int samples = Mathf.CeilToInt(sampleRate * duration);
            float[] data = new float[samples];

            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / sampleRate;
                float env = 1f - (t / duration);
                float wave = type switch
                {
                    SfxType.Click => Mathf.Sin(2 * Mathf.PI * 660f * t) * env * 0.4f,
                    SfxType.CardFlip => Mathf.Sin(2 * Mathf.PI * (320f + t * 900f) * t) * env * 0.3f,
                    SfxType.Move => Mathf.Sin(2 * Mathf.PI * (200f + t * 250f) * t) * env * 0.35f,
                    SfxType.MeleeHit => (Random.Range(-1f, 1f) * 0.5f + Mathf.Sin(2 * Mathf.PI * 140f * t) * 0.5f) * env * 0.6f,
                    SfxType.RifleShot => Random.Range(-1f, 1f) * Mathf.Exp(-t * 18f) * 0.65f,
                    SfxType.CannonBlast => (Random.Range(-1f, 1f) * 0.6f + Mathf.Sin(2 * Mathf.PI * 65f * t) * 0.7f) * Mathf.Exp(-t * 6f),
                    SfxType.CaptureBaryo => (Mathf.Sin(2 * Mathf.PI * 440f * t) + Mathf.Sin(2 * Mathf.PI * 554f * t)) * 0.25f * env,
                    SfxType.Victory => (Mathf.Sin(2 * Mathf.PI * 523f * t) + Mathf.Sin(2 * Mathf.PI * 659f * t) + Mathf.Sin(2 * Mathf.PI * 784f * t)) * 0.22f * env,
                    _ => Mathf.Sin(2 * Mathf.PI * (240f - t * 180f) * t) * 0.35f * env
                };
                data[i] = Mathf.Clamp(wave, -1f, 1f);
            }

            var clip = AudioClip.Create($"SFX_{type}", samples, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private AudioClip GenerateAmbientClip()
        {
            int sampleRate = 22050;
            int samples = sampleRate * 2;
            float[] data = new float[samples];
            float prev = 0f;
            for (int i = 0; i < samples; i++)
            {
                float white = Random.Range(-1f, 1f);
                prev = prev * 0.94f + white * 0.06f; // Soft tropical breeze low-pass
                data[i] = prev * 0.5f;
            }
            var clip = AudioClip.Create("AmbientBreeze", samples, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
