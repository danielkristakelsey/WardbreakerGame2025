using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections;

namespace Wardbreaker.UI
{
    /// <summary>
    /// LoadingSceneManager - Handles the loading screen UI and progress display.
    /// Shows loading progress, tips, and manages transitions between scenes.
    /// </summary>
    public class LoadingSceneManager : MonoBehaviour
    {
        [Header("Loading UI Elements")]
        [SerializeField] private Slider progressBar;
        [SerializeField] private TextMeshProUGUI progressText;
        [SerializeField] private TextMeshProUGUI loadingTipText;
        [SerializeField] private TextMeshProUGUI currentTaskText;
        [SerializeField] private Image backgroundImage;
        [SerializeField] private GameObject loadingSpinner;
        
        [Header("Loading Configuration")]
        [SerializeField] private float minimumLoadingTime = 2.0f;
        [SerializeField] private float tipChangeInterval = 3.0f;
        [SerializeField] private string[] loadingTips = {
            "Tip: Use teamwork to overcome challenging obstacles!",
            "Tip: Explore every corner to find hidden treasures.",
            "Tip: Your Steam friends can join your adventure anytime!",
            "Tip: Different character abilities complement each other.",
            "Tip: Save your progress frequently during long adventures."
        };
        
        [Header("Audio")]
        [SerializeField] private AudioSource loadingMusicSource;
        [SerializeField] private AudioClip loadingMusicClip;

        // State tracking
        private float currentProgress = 0f;
        private float targetProgress = 0f;
        private bool isLoading = false;
        private float loadingStartTime;
        private Coroutine tipRotationCoroutine;
        private Coroutine progressUpdateCoroutine;

        void Start()
        {
            InitializeLoadingScreen();
        }

        private void InitializeLoadingScreen()
        {
            Debug.Log("[LoadingSceneManager] Initializing loading screen...");
            
            loadingStartTime = Time.time;
            isLoading = true;
            
            // Set initial UI state
            if (progressBar != null)
            {
                progressBar.value = 0f;
            }
            
            UpdateProgressText(0f);
            SetCurrentTask("Initializing...");
            
            // Start rotating loading tips
            if (loadingTipText != null && loadingTips.Length > 0)
            {
                tipRotationCoroutine = StartCoroutine(RotateLoadingTips());
            }
            
            // Start progress update coroutine
            progressUpdateCoroutine = StartCoroutine(UpdateProgressDisplay());
            
            // Start loading music
            PlayLoadingMusic();
            
            // Enable loading spinner animation
            if (loadingSpinner != null)
            {
                loadingSpinner.SetActive(true);
                StartCoroutine(SpinLoadingIcon());
            }
        }

        /// <summary>
        /// Update the loading progress (0.0 to 1.0)
        /// </summary>
        public void SetProgress(float progress)
        {
            targetProgress = Mathf.Clamp01(progress);
            
            // Update current task based on progress
            UpdateCurrentTaskByProgress(progress);
        }

        /// <summary>
        /// Set the current loading task description
        /// </summary>
        public void SetCurrentTask(string task)
        {
            if (currentTaskText != null)
            {
                currentTaskText.text = task;
            }
        }

        /// <summary>
        /// Complete the loading process
        /// </summary>
        public void CompleteLoading()
        {
            if (!isLoading) return;
            
            Debug.Log("[LoadingSceneManager] Loading completed!");
            isLoading = false;
            
            // Ensure minimum loading time has passed
            float timeElapsed = Time.time - loadingStartTime;
            if (timeElapsed < minimumLoadingTime)
            {
                float remainingTime = minimumLoadingTime - timeElapsed;
                StartCoroutine(DelayedComplete(remainingTime));
            }
            else
            {
                FinalizeLoading();
            }
        }

        private IEnumerator DelayedComplete(float delay)
        {
            SetCurrentTask("Finalizing...");
            SetProgress(1.0f);
            
            yield return new WaitForSeconds(delay);
            FinalizeLoading();
        }

        private void FinalizeLoading()
        {
            SetCurrentTask("Ready!");
            SetProgress(1.0f);
            
            // Stop all loading processes
            if (tipRotationCoroutine != null)
            {
                StopCoroutine(tipRotationCoroutine);
            }
            
            if (progressUpdateCoroutine != null)
            {
                StopCoroutine(progressUpdateCoroutine);
            }
            
            // Fade out loading music
            if (loadingMusicSource != null && loadingMusicSource.isPlaying)
            {
                StartCoroutine(FadeOutMusic());
            }
            
            // Disable loading spinner
            if (loadingSpinner != null)
            {
                loadingSpinner.SetActive(false);
            }
            
            Debug.Log("[LoadingSceneManager] Loading process finalized");
        }

        private IEnumerator UpdateProgressDisplay()
        {
            while (isLoading)
            {
                // Smoothly animate progress bar to target
                if (currentProgress < targetProgress)
                {
                    currentProgress = Mathf.MoveTowards(currentProgress, targetProgress, Time.deltaTime * 2f);
                    
                    if (progressBar != null)
                    {
                        progressBar.value = currentProgress;
                    }
                    
                    UpdateProgressText(currentProgress);
                }
                
                yield return null;
            }
            
            // Final update to ensure 100%
            currentProgress = 1f;
            if (progressBar != null)
            {
                progressBar.value = 1f;
            }
            UpdateProgressText(1f);
        }

        private void UpdateProgressText(float progress)
        {
            if (progressText != null)
            {
                int percentage = Mathf.RoundToInt(progress * 100f);
                progressText.text = $"{percentage}%";
            }
        }

        private void UpdateCurrentTaskByProgress(float progress)
        {
            string task = progress switch
            {
                < 0.2f => "Loading game data...",
                < 0.4f => "Preparing game world...",
                < 0.6f => "Setting up multiplayer...",
                < 0.8f => "Loading assets...",
                < 1.0f => "Almost ready...",
                _ => "Ready!"
            };
            
            SetCurrentTask(task);
        }

        private IEnumerator RotateLoadingTips()
        {
            int currentTipIndex = 0;
            
            while (isLoading)
            {
                if (loadingTipText != null && loadingTips.Length > 0)
                {
                    loadingTipText.text = loadingTips[currentTipIndex];
                    currentTipIndex = (currentTipIndex + 1) % loadingTips.Length;
                }
                
                yield return new WaitForSeconds(tipChangeInterval);
            }
        }

        private IEnumerator SpinLoadingIcon()
        {
            while (loadingSpinner != null && loadingSpinner.activeInHierarchy)
            {
                loadingSpinner.transform.Rotate(0, 0, -360f * Time.deltaTime);
                yield return null;
            }
        }

        private void PlayLoadingMusic()
        {
            if (loadingMusicSource != null && loadingMusicClip != null)
            {
                loadingMusicSource.clip = loadingMusicClip;
                loadingMusicSource.loop = true;
                loadingMusicSource.volume = 0.5f;
                loadingMusicSource.Play();
            }
        }

        private IEnumerator FadeOutMusic()
        {
            float startVolume = loadingMusicSource.volume;
            float fadeTime = 1.0f;
            float elapsed = 0f;
            
            while (elapsed < fadeTime)
            {
                elapsed += Time.deltaTime;
                loadingMusicSource.volume = Mathf.Lerp(startVolume, 0f, elapsed / fadeTime);
                yield return null;
            }
            
            loadingMusicSource.Stop();
            loadingMusicSource.volume = startVolume; // Reset for next time
        }

        /// <summary>
        /// Public method for external systems to simulate loading progress
        /// </summary>
        public void SimulateLoading()
        {
            if (!isLoading)
            {
                StartCoroutine(SimulateLoadingProgress());
            }
        }

        private IEnumerator SimulateLoadingProgress()
        {
            float duration = Random.Range(3f, 6f); // Simulate variable loading times
            float elapsed = 0f;
            
            while (elapsed < duration && isLoading)
            {
                elapsed += Time.deltaTime;
                float progress = elapsed / duration;
                
                // Add some randomness to make it feel more realistic
                progress += Random.Range(-0.05f, 0.05f);
                progress = Mathf.Clamp01(progress);
                
                SetProgress(progress);
                
                yield return null;
            }
            
            SetProgress(1f);
            CompleteLoading();
        }

        void OnDestroy()
        {
            // Clean up coroutines
            if (tipRotationCoroutine != null)
            {
                StopCoroutine(tipRotationCoroutine);
            }
            
            if (progressUpdateCoroutine != null)
            {
                StopCoroutine(progressUpdateCoroutine);
            }
        }

        #region Editor Testing

        [ContextMenu("Test Loading Simulation")]
        private void TestLoadingSimulation()
        {
            if (Application.isPlaying)
            {
                SimulateLoading();
            }
        }

        [ContextMenu("Set Progress 50%")]
        private void SetProgress50()
        {
            if (Application.isPlaying)
            {
                SetProgress(0.5f);
            }
        }

        [ContextMenu("Complete Loading")]
        private void TestCompleteLoading()
        {
            if (Application.isPlaying)
            {
                CompleteLoading();
            }
        }

        #endregion
    }
}