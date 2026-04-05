// ============================================================
// AudioManager.cs
// Audio/AudioManager.cs
//
// Centralized audio system with object pooling.
// Handles music, ambience, and SFX independently.
// Music and ambience crossfade. SFX use pooled AudioSources.
//
// DESIGN PHILOSOPHY:
//   Fixer's audio is a gameplay tool, not just atmosphere.
//   Silence is deliberate. Volume of footsteps communicates
//   danger. Ambience shifts communicate location changes.
//   The audio system must be responsive and precise.
//
// USAGE:
//   AudioManager.Instance.PlaySFX(clip);
//   AudioManager.Instance.PlaySFX(clip, position, volume);
//   AudioManager.Instance.PlayMusic(clip, fadeTime);
//   AudioManager.Instance.PlayAmbience(clip, fadeTime);
//
// ATTACH TO: Persistent manager GameObject.
//
// CLAUDE CODE NOTE:
//   SFX pool size defaults to 20. Increase if audio cuts out
//   during complex scenes. Music and ambience each have their
//   own dedicated AudioSource for clean crossfading.
// ============================================================

using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Fixer.Utilities;

namespace Fixer.Audio
{
    public class AudioManager : Singleton<AudioManager>
    {
        // ── Inspector Fields ──────────────────────────────────
        [Header("Volume Controls")]
        [Range(0f, 1f)] [SerializeField] private float _masterVolume = 1f;
        [Range(0f, 1f)] [SerializeField] private float _musicVolume = 0.6f;
        [Range(0f, 1f)] [SerializeField] private float _ambienceVolume = 0.5f;
        [Range(0f, 1f)] [SerializeField] private float _sfxVolume = 1f;

        [Header("Pool")]
        [SerializeField] private int _sfxPoolSize = 20;
        [SerializeField] private Transform _sfxPoolParent;

        [Header("Dedicated Sources")]
        [SerializeField] private AudioSource _musicSource;
        [SerializeField] private AudioSource _musicSourceB;     // For crossfading
        [SerializeField] private AudioSource _ambienceSource;
        [SerializeField] private AudioSource _ambienceSourceB;  // For crossfading

        // ── State ─────────────────────────────────────────────
        private List<AudioSource> _sfxPool = new List<AudioSource>();
        private bool _musicOnA = true;
        private bool _ambienceOnA = true;

        // ── Persistent Settings ───────────────────────────────
        private const string PREF_MASTER = "Vol_Master";
        private const string PREF_MUSIC  = "Vol_Music";
        private const string PREF_AMB    = "Vol_Ambience";
        private const string PREF_SFX    = "Vol_SFX";

        // ── Unity Lifecycle ───────────────────────────────────
        protected override void Awake()
        {
            base.Awake();
            LoadVolumeSettings();
            BuildSFXPool();
        }

        private void OnEnable()
        {
            EventBus.Subscribe<MissionStartedEvent>(OnMissionStarted);
            EventBus.Subscribe<ComplicationTriggeredEvent>(OnComplicationTriggered);
            EventBus.Subscribe<ComplicationResolvedEvent>(OnComplicationResolved);
            EventBus.Subscribe<HeatChangedEvent>(OnHeatChanged);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<MissionStartedEvent>(OnMissionStarted);
            EventBus.Unsubscribe<ComplicationTriggeredEvent>(OnComplicationTriggered);
            EventBus.Unsubscribe<ComplicationResolvedEvent>(OnComplicationResolved);
            EventBus.Unsubscribe<HeatChangedEvent>(OnHeatChanged);
        }

        // ── SFX Pool ──────────────────────────────────────────
        private void BuildSFXPool()
        {
            Transform parent = _sfxPoolParent != null ? _sfxPoolParent : transform;
            for (int i = 0; i < _sfxPoolSize; i++)
            {
                GameObject obj = new GameObject($"SFX_Pool_{i}");
                obj.transform.SetParent(parent);
                AudioSource src = obj.AddComponent<AudioSource>();
                src.playOnAwake = false;
                src.spatialBlend = 0f; // 2D by default; override per call
                _sfxPool.Add(src);
            }
        }

        private AudioSource GetPooledSource()
        {
            foreach (AudioSource src in _sfxPool)
            {
                if (!src.isPlaying) return src;
            }

            // All sources busy — expand pool
            Debug.LogWarning("[AudioManager] SFX pool exhausted. Expanding.");
            GameObject obj = new GameObject($"SFX_Pool_overflow");
            obj.transform.SetParent(_sfxPoolParent != null ? _sfxPoolParent : transform);
            AudioSource newSrc = obj.AddComponent<AudioSource>();
            newSrc.playOnAwake = false;
            _sfxPool.Add(newSrc);
            return newSrc;
        }

        // ── SFX Playback ──────────────────────────────────────
        public void PlaySFX(AudioClip clip, float volume = 1f)
        {
            if (clip == null) return;
            AudioSource src = GetPooledSource();
            src.spatialBlend = 0f;
            src.volume = volume * _sfxVolume * _masterVolume;
            src.clip = clip;
            src.Play();
        }

        public void PlaySFX(AudioClip clip, Vector3 worldPosition, float volume = 1f, float spatialBlend = 1f)
        {
            if (clip == null) return;
            AudioSource src = GetPooledSource();
            src.transform.position = worldPosition;
            src.spatialBlend = spatialBlend;
            src.volume = volume * _sfxVolume * _masterVolume;
            src.clip = clip;
            src.Play();
        }

        public void PlaySFXRandom(AudioClip[] clips, float volume = 1f)
        {
            if (clips == null || clips.Length == 0) return;
            PlaySFX(clips[Random.Range(0, clips.Length)], volume);
        }

        // ── Music Playback ────────────────────────────────────
        public void PlayMusic(AudioClip clip, float fadeTime = 1f, bool loop = true)
        {
            if (clip == null) return;

            AudioSource activeSource = _musicOnA ? _musicSource : _musicSourceB;
            AudioSource inactiveSource = _musicOnA ? _musicSourceB : _musicSource;

            inactiveSource.clip = clip;
            inactiveSource.loop = loop;
            inactiveSource.volume = 0f;
            inactiveSource.Play();

            StartCoroutine(CrossfadeAudio(activeSource, inactiveSource, fadeTime, _musicVolume * _masterVolume));
            _musicOnA = !_musicOnA;
        }

        public void StopMusic(float fadeTime = 1f)
        {
            AudioSource activeSource = _musicOnA ? _musicSource : _musicSourceB;
            StartCoroutine(FadeOut(activeSource, fadeTime));
        }

        // ── Ambience ──────────────────────────────────────────
        public void PlayAmbience(AudioClip clip, float fadeTime = 2f, bool loop = true)
        {
            if (clip == null) return;

            AudioSource activeSource = _ambienceOnA ? _ambienceSource : _ambienceSourceB;
            AudioSource inactiveSource = _ambienceOnA ? _ambienceSourceB : _ambienceSource;

            inactiveSource.clip = clip;
            inactiveSource.loop = loop;
            inactiveSource.volume = 0f;
            inactiveSource.Play();

            StartCoroutine(CrossfadeAudio(activeSource, inactiveSource, fadeTime, _ambienceVolume * _masterVolume));
            _ambienceOnA = !_ambienceOnA;
        }

        public void StopAmbience(float fadeTime = 2f)
        {
            AudioSource activeSource = _ambienceOnA ? _ambienceSource : _ambienceSourceB;
            StartCoroutine(FadeOut(activeSource, fadeTime));
        }

        // ── Coroutines ────────────────────────────────────────
        private IEnumerator CrossfadeAudio(AudioSource from, AudioSource to, float duration, float targetVolume)
        {
            float elapsed = 0f;
            float startVolume = from.volume;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = elapsed / duration;
                from.volume = Mathf.Lerp(startVolume, 0f, t);
                to.volume = Mathf.Lerp(0f, targetVolume, t);
                yield return null;
            }

            from.Stop();
            from.volume = 0f;
            to.volume = targetVolume;
        }

        private IEnumerator FadeOut(AudioSource source, float duration)
        {
            float startVolume = source.volume;
            float elapsed = 0f;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                source.volume = Mathf.Lerp(startVolume, 0f, elapsed / duration);
                yield return null;
            }

            source.Stop();
            source.volume = 0f;
        }

        // ── Volume Settings ───────────────────────────────────
        public void SetMasterVolume(float value)
        {
            _masterVolume = Mathf.Clamp01(value);
            PlayerPrefs.SetFloat(PREF_MASTER, _masterVolume);
            RefreshAllVolumes();
        }

        public void SetMusicVolume(float value)
        {
            _musicVolume = Mathf.Clamp01(value);
            PlayerPrefs.SetFloat(PREF_MUSIC, _musicVolume);
            RefreshAllVolumes();
        }

        public void SetAmbienceVolume(float value)
        {
            _ambienceVolume = Mathf.Clamp01(value);
            PlayerPrefs.SetFloat(PREF_AMB, _ambienceVolume);
            RefreshAllVolumes();
        }

        public void SetSFXVolume(float value)
        {
            _sfxVolume = Mathf.Clamp01(value);
            PlayerPrefs.SetFloat(PREF_SFX, _sfxVolume);
        }

        private void LoadVolumeSettings()
        {
            _masterVolume  = PlayerPrefs.GetFloat(PREF_MASTER, 1f);
            _musicVolume   = PlayerPrefs.GetFloat(PREF_MUSIC, 0.6f);
            _ambienceVolume = PlayerPrefs.GetFloat(PREF_AMB, 0.5f);
            _sfxVolume     = PlayerPrefs.GetFloat(PREF_SFX, 1f);
        }

        private void RefreshAllVolumes()
        {
            if (_musicSource != null)    _musicSource.volume    = _musicVolume   * _masterVolume;
            if (_musicSourceB != null)   _musicSourceB.volume   = _musicVolume   * _masterVolume;
            if (_ambienceSource != null) _ambienceSource.volume = _ambienceVolume * _masterVolume;
            if (_ambienceSourceB != null)_ambienceSourceB.volume = _ambienceVolume * _masterVolume;
        }

        // ── Event Reactions ───────────────────────────────────
        // Audio responds to game events — tension escalates dynamically

        private void OnMissionStarted(MissionStartedEvent evt)
        {
            // TODO: Play mission ambience clip from MissionData
            // AudioManager.Instance.PlayAmbience(missionData.ambientLoopClip);
        }

        private void OnComplicationTriggered(ComplicationTriggeredEvent evt)
        {
            // Music tension spike on complication
            // TODO: Crossfade to tension music layer
            Debug.Log("[AudioManager] Complication triggered — escalating tension audio.");
        }

        private void OnComplicationResolved(ComplicationResolvedEvent evt)
        {
            // Return to base tension level
            Debug.Log("[AudioManager] Complication resolved — reducing tension audio.");
        }

        private void OnHeatChanged(HeatChangedEvent evt)
        {
            // Music responds to heat tier
            // TODO: Load appropriate music tier from AudioLibrary
            Debug.Log($"[AudioManager] Heat changed to tier {evt.newTier} — updating music.");
        }
    }
}
