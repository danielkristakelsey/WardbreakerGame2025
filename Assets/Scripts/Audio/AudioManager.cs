using UnityEngine;
using UnityEngine.Audio;
using System.Collections.Generic;

namespace Wardbreaker.Audio
{
    /// <summary>
    /// AudioManager - Singleton audio system that manages music, sound effects, and audio settings.
    /// Persists across scenes and integrates with the main menu and gameplay audio needs.
    /// </summary>
    public class AudioManager : MonoBehaviour
    {
        public static AudioManager Instance { get; private set; }

        [Header("Audio Mixer")]
        [SerializeField] private AudioMixer masterMixer;
        [SerializeField] private AudioMixerGroup musicGroup;
        [SerializeField] private AudioMixerGroup sfxGroup;
        [SerializeField] private AudioMixerGroup uiGroup;

        [Header("Music Sources")]
        [SerializeField] private AudioSource musicSource;
        [SerializeField] private AudioSource ambientSource;

        [Header("SFX Pool")]
        [SerializeField] private int sfxSourcePoolSize = 10;
        [SerializeField] private AudioSource sfxSourcePrefab;

        [Header("Music Tracks")]
        [SerializeField] private AudioClip mainMenuMusic;
        [SerializeField] private AudioClip gameplayMusic;
        [SerializeField] private AudioClip loadingMusic;
        [SerializeField] private AudioClip victoryMusic;

        [Header("UI Sound Effects")]
        [SerializeField] private AudioClip buttonClickSound;
        [SerializeField] private AudioClip buttonHoverSound;
        [SerializeField] private AudioClip errorSound;
        [SerializeField] private AudioClip successSound;

        [Header("Settings")]
        [SerializeField] private float musicFadeDuration = 1.0f;
        [SerializeField] private float defaultMusicVolume = 0.7f;
        [SerializeField] private float defaultSFXVolume = 0.8f;

        // Audio source pools
        private Queue<AudioSource> availableSFXSources = new Queue<AudioSource>();
        private List<AudioSource> allSFXSources = new List<AudioSource>();

        // Current state
        private AudioClip currentMusicTrack;
        private bool isMusicFading = false;
        private Coroutine musicFadeCoroutine;

        // Volume settings (0.0 to 1.0)
        private float masterVolume = 1.0f;
        private float musicVolume = 0.7f;
        private float sfxVolume = 0.8f;

        void Awake()
        {
            // Singleton pattern with persistence
            if (Instance == null)
            {
                Instance = this;
                DontDestroyOnLoad(gameObject);
                InitializeAudioManager();
            }
            else
            {
                Destroy(gameObject);
            }
        }

        private void InitializeAudioManager()
        {
            Debug.Log("[AudioManager] Initializing Audio Manager...");

            // Create SFX source pool
            CreateSFXSourcePool();

            // Load saved audio settings
            LoadAudioSettings();

            // Set initial music based on current scene
            SetInitialMusic();
        }

        private void CreateSFXSourcePool()
        {
            // Create parent object for SFX sources
            GameObject sfxParent = new GameObject("SFX Sources");
            sfxParent.transform.SetParent(transform);

            // Create pool of audio sources for sound effects
            for (int i = 0; i < sfxSourcePoolSize; i++)
            {
                AudioSource source = Instantiate(sfxSourcePrefab, sfxParent.transform);
                source.outputAudioMixerGroup = sfxGroup;
                source.playOnAwake = false;
                
                availableSFXSources.Enqueue(source);
                allSFXSources.Add(source);
            }

            Debug.Log($"[AudioManager] Created SFX source pool with {sfxSourcePoolSize} sources");
        }

        private void SetInitialMusic()
        {
            // Determine initial music based on current scene
            string currentScene = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
            
            AudioClip initialTrack = currentScene.ToLower() switch
            {
                "mainmenu" => mainMenuMusic,
                "loadingscene" => loadingMusic,
                _ => mainMenuMusic // Default to menu music
            };

            if (initialTrack != null)
            {
                PlayMusic(initialTrack);
            }
        }

        #region Music Control

        /// <summary>
        /// Play a music track with optional fade transition
        /// </summary>
        public void PlayMusic(AudioClip musicClip, bool fadeTransition = true)
        {
            if (musicClip == null || musicClip == currentMusicTrack)
                return;

            Debug.Log($"[AudioManager] Playing music: {musicClip.name}");

            if (fadeTransition && musicSource.isPlaying)
            {
                // Fade transition between tracks
                if (musicFadeCoroutine != null)
                {
                    StopCoroutine(musicFadeCoroutine);
                }
                musicFadeCoroutine = StartCoroutine(CrossfadeMusic(musicClip));
            }
            else
            {
                // Immediate transition
                musicSource.clip = musicClip;
                musicSource.volume = musicVolume;
                musicSource.Play();
                currentMusicTrack = musicClip;
            }
        }

        /// <summary>
        /// Stop music with optional fade out
        /// </summary>
        public void StopMusic(bool fadeOut = true)
        {
            if (!musicSource.isPlaying)
                return;

            Debug.Log("[AudioManager] Stopping music");

            if (fadeOut)
            {
                if (musicFadeCoroutine != null)
                {
                    StopCoroutine(musicFadeCoroutine);
                }
                musicFadeCoroutine = StartCoroutine(FadeOutMusic());
            }
            else
            {
                musicSource.Stop();
                currentMusicTrack = null;
            }
        }

        /// <summary>
        /// Pause/unpause music
        /// </summary>
        public void SetMusicPaused(bool paused)
        {
            if (paused && musicSource.isPlaying)
            {
                musicSource.Pause();
            }
            else if (!paused && !musicSource.isPlaying && musicSource.clip != null)
            {
                musicSource.UnPause();
            }
        }

        private System.Collections.IEnumerator CrossfadeMusic(AudioClip newTrack)
        {
            isMusicFading = true;
            float startVolume = musicSource.volume;
            float elapsed = 0f;

            // Fade out current track
            while (elapsed < musicFadeDuration * 0.5f)
            {
                elapsed += Time.deltaTime;
                float progress = elapsed / (musicFadeDuration * 0.5f);
                musicSource.volume = Mathf.Lerp(startVolume, 0f, progress);
                yield return null;
            }

            // Switch to new track
            musicSource.clip = newTrack;
            musicSource.Play();
            currentMusicTrack = newTrack;

            // Fade in new track
            elapsed = 0f;
            while (elapsed < musicFadeDuration * 0.5f)
            {
                elapsed += Time.deltaTime;
                float progress = elapsed / (musicFadeDuration * 0.5f);
                musicSource.volume = Mathf.Lerp(0f, musicVolume, progress);
                yield return null;
            }

            musicSource.volume = musicVolume;
            isMusicFading = false;
        }

        private System.Collections.IEnumerator FadeOutMusic()
        {
            isMusicFading = true;
            float startVolume = musicSource.volume;
            float elapsed = 0f;

            while (elapsed < musicFadeDuration)
            {
                elapsed += Time.deltaTime;
                float progress = elapsed / musicFadeDuration;
                musicSource.volume = Mathf.Lerp(startVolume, 0f, progress);
                yield return null;
            }

            musicSource.Stop();
            musicSource.volume = musicVolume;
            currentMusicTrack = null;
            isMusicFading = false;
        }

        #endregion

        #region Sound Effects

        /// <summary>
        /// Play a one-shot sound effect
        /// </summary>
        public void PlaySFX(AudioClip sfxClip, float volume = 1.0f)
        {
            if (sfxClip == null) return;

            AudioSource source = GetAvailableSFXSource();
            if (source != null)
            {
                source.volume = volume * sfxVolume;
                source.pitch = 1.0f; // Reset pitch
                source.PlayOneShot(sfxClip);
                
                // Return source to pool after clip finishes
                StartCoroutine(ReturnSFXSourceToPool(source, sfxClip.length));
            }
        }

        /// <summary>
        /// Play a sound effect with random pitch variation
        /// </summary>
        public void PlaySFXWithPitchVariation(AudioClip sfxClip, float volume = 1.0f, float pitchRange = 0.1f)
        {
            if (sfxClip == null) return;

            AudioSource source = GetAvailableSFXSource();
            if (source != null)
            {
                source.volume = volume * sfxVolume;
                source.pitch = 1.0f + Random.Range(-pitchRange, pitchRange);
                source.PlayOneShot(sfxClip);
                
                StartCoroutine(ReturnSFXSourceToPool(source, sfxClip.length));
            }
        }

        /// <summary>
        /// Play UI button click sound
        /// </summary>
        public void PlayButtonClick()
        {
            PlaySFX(buttonClickSound, 0.7f);
        }

        /// <summary>
        /// Play UI button hover sound
        /// </summary>
        public void PlayButtonHover()
        {
            PlaySFX(buttonHoverSound, 0.5f);
        }

        /// <summary>
        /// Play error sound
        /// </summary>
        public void PlayErrorSound()
        {
            PlaySFX(errorSound, 0.8f);
        }

        /// <summary>
        /// Play success sound
        /// </summary>
        public void PlaySuccessSound()
        {
            PlaySFX(successSound, 0.8f);
        }

        private AudioSource GetAvailableSFXSource()
        {
            if (availableSFXSources.Count > 0)
            {
                return availableSFXSources.Dequeue();
            }

            // If no sources available, find one that's finished playing
            foreach (AudioSource source in allSFXSources)
            {
                if (!source.isPlaying)
                {
                    return source;
                }
            }

            // All sources busy - return null or expand pool
            Debug.LogWarning("[AudioManager] All SFX sources are busy!");
            return null;
        }

        private System.Collections.IEnumerator ReturnSFXSourceToPool(AudioSource source, float delay)
        {
            yield return new WaitForSeconds(delay + 0.1f); // Small buffer
            
            if (!availableSFXSources.Contains(source))
            {
                source.pitch = 1.0f; // Reset pitch
                availableSFXSources.Enqueue(source);
            }
        }

        #endregion

        #region Volume Control

        /// <summary>
        /// Set master volume (0.0 to 1.0)
        /// </summary>
        public void SetMasterVolume(float volume)
        {
            masterVolume = Mathf.Clamp01(volume);
            masterMixer.SetFloat("MasterVolume", LinearToDecibel(masterVolume));
            SaveAudioSettings();
        }

        /// <summary>
        /// Set music volume (0.0 to 1.0)
        /// </summary>
        public void SetMusicVolume(float volume)
        {
            musicVolume = Mathf.Clamp01(volume);
            
            if (!isMusicFading)
            {
                musicSource.volume = musicVolume;
            }
            
            masterMixer.SetFloat("MusicVolume", LinearToDecibel(musicVolume));
            SaveAudioSettings();
        }

        /// <summary>
        /// Set SFX volume (0.0 to 1.0)
        /// </summary>
        public void SetSFXVolume(float volume)
        {
            sfxVolume = Mathf.Clamp01(volume);
            masterMixer.SetFloat("SFXVolume", LinearToDecibel(sfxVolume));
            SaveAudioSettings();
        }

        /// <summary>
        /// Get current master volume
        /// </summary>
        public float GetMasterVolume() => masterVolume;

        /// <summary>
        /// Get current music volume
        /// </summary>
        public float GetMusicVolume() => musicVolume;

        /// <summary>
        /// Get current SFX volume
        /// </summary>
        public float GetSFXVolume() => sfxVolume;

        private float LinearToDecibel(float linear)
        {
            return linear <= 0f ? -80f : Mathf.Log10(linear) * 20f;
        }

        #endregion

        #region Scene-Specific Music

        /// <summary>
        /// Play main menu music
        /// </summary>
        public void PlayMainMenuMusic()
        {
            PlayMusic(mainMenuMusic);
        }

        /// <summary>
        /// Play gameplay music
        /// </summary>
        public void PlayGameplayMusic()
        {
            PlayMusic(gameplayMusic);
        }

        /// <summary>
        /// Play loading music
        /// </summary>
        public void PlayLoadingMusic()
        {
            PlayMusic(loadingMusic);
        }

        /// <summary>
        /// Play victory music
        /// </summary>
        public void PlayVictoryMusic()
        {
            PlayMusic(victoryMusic, false); // No fade for victory music
        }

        #endregion

        #region Settings Persistence

        private void LoadAudioSettings()
        {
            masterVolume = PlayerPrefs.GetFloat("Audio_MasterVolume", 1.0f);
            musicVolume = PlayerPrefs.GetFloat("Audio_MusicVolume", defaultMusicVolume);
            sfxVolume = PlayerPrefs.GetFloat("Audio_SFXVolume", defaultSFXVolume);

            // Apply loaded settings
            SetMasterVolume(masterVolume);
            SetMusicVolume(musicVolume);
            SetSFXVolume(sfxVolume);

            Debug.Log($"[AudioManager] Loaded audio settings - Master: {masterVolume:F2}, Music: {musicVolume:F2}, SFX: {sfxVolume:F2}");
        }

        private void SaveAudioSettings()
        {
            PlayerPrefs.SetFloat("Audio_MasterVolume", masterVolume);
            PlayerPrefs.SetFloat("Audio_MusicVolume", musicVolume);
            PlayerPrefs.SetFloat("Audio_SFXVolume", sfxVolume);
            PlayerPrefs.Save();
        }

        #endregion

        #region Cleanup

        void OnDestroy()
        {
            SaveAudioSettings();
        }

        void OnApplicationFocus(bool hasFocus)
        {
            // Pause/unpause audio when application loses/gains focus
            if (hasFocus)
            {
                AudioListener.pause = false;
            }
            else
            {
                AudioListener.pause = true;
            }
        }

        void OnApplicationPause(bool pauseStatus)
        {
            AudioListener.pause = pauseStatus;
        }

        #endregion
    }
}