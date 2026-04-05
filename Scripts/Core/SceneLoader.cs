// ============================================================
// SceneLoader.cs
// Core/SceneLoader.cs
//
// Handles all scene transitions with loading screens.
// Async loading prevents hitches on scene load.
// Persists data (heat, clients) between scene changes.
//
// USAGE:
//   SceneLoader.Instance.LoadMission(missionData);
//   SceneLoader.Instance.LoadSafeHouse();
//   SceneLoader.Instance.ReloadCurrentScene();
//
// ATTACH TO: Persistent manager GameObject.
//
// ============================================================
// MissionLoader.cs
// Core/MissionLoader.cs
//
// Scene-level component that bootstraps a mission.
// Reads MissionData and configures all systems for that job.
// Place one in each mission scene with the MissionData assigned.
// ============================================================

using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using Fixer.Utilities;
using Fixer.Data;

namespace Fixer.Core
{
    // ==========================================================
    // SCENE LOADER
    // ==========================================================
    public class SceneLoader : Singleton<SceneLoader>
    {
        [Header("Scene Names")]
        [SerializeField] private string _mainMenuScene = "MainMenu";
        [SerializeField] private string _safeHouseScene = "SafeHouse";
        [SerializeField] private string _loadingScene = "LoadingScreen";

        [Header("Loading Screen")]
        [SerializeField] private GameObject _loadingScreenOverlay;
        [SerializeField] private UnityEngine.UI.Slider _loadingBar;

        private string _pendingScene = "";

        // ── Public API ────────────────────────────────────────
        public void LoadMission(MissionData mission)
        {
            if (string.IsNullOrEmpty(mission.sceneToLoad))
            {
                Debug.LogError($"[SceneLoader] MissionData '{mission.missionId}' has no sceneToLoad set.");
                return;
            }

            Debug.Log($"[SceneLoader] Loading mission scene: {mission.sceneToLoad}");
            StartCoroutine(LoadSceneAsync(mission.sceneToLoad));
        }

        public void LoadSafeHouse()
        {
            Debug.Log("[SceneLoader] Loading SafeHouse.");
            StartCoroutine(LoadSceneAsync(_safeHouseScene));
        }

        public void LoadMainMenu()
        {
            Debug.Log("[SceneLoader] Loading MainMenu.");
            StartCoroutine(LoadSceneAsync(_mainMenuScene));
        }

        public void ReloadCurrentScene()
        {
            string current = SceneManager.GetActiveScene().name;
            Debug.Log($"[SceneLoader] Reloading: {current}");
            StartCoroutine(LoadSceneAsync(current));
        }

        // ── Async Loading ─────────────────────────────────────
        private IEnumerator LoadSceneAsync(string sceneName)
        {
            ShowLoadingScreen(true);

            // Brief artificial delay for loading screen to appear
            yield return new WaitForSeconds(0.1f);

            AsyncOperation operation = SceneManager.LoadSceneAsync(sceneName);
            operation.allowSceneActivation = false;

            while (!operation.isDone)
            {
                float progress = Mathf.Clamp01(operation.progress / 0.9f);

                if (_loadingBar != null)
                    _loadingBar.value = progress;

                if (operation.progress >= 0.9f)
                {
                    // Give loading screen a moment to show 100%
                    if (_loadingBar != null) _loadingBar.value = 1f;
                    yield return new WaitForSeconds(0.2f);
                    operation.allowSceneActivation = true;
                }

                yield return null;
            }

            ShowLoadingScreen(false);
        }

        private void ShowLoadingScreen(bool show)
        {
            if (_loadingScreenOverlay != null)
                _loadingScreenOverlay.SetActive(show);
        }
    }

    // ==========================================================
    // MISSION LOADER (per-scene component)
    // ==========================================================
    public class MissionLoader : MonoBehaviour
    {
        [Header("Mission Configuration")]
        [SerializeField] private MissionData _missionData;

        [Header("Player Spawn")]
        [SerializeField] private Transform _playerSpawnPoint;
        [SerializeField] private GameObject _grayPrefab;

        [Header("Scene References")]
        [SerializeField] private Transform _evidenceContainer;   // Parent of all evidence prefabs
        [SerializeField] private Transform _witnessContainer;    // Parent of all witness prefabs
        [SerializeField] private Transform _hiddenEvidenceContainer; // Disabled evidence for complications

        // ── Unity Lifecycle ───────────────────────────────────
        private IEnumerator Start()
        {
            // Wait one frame for all Singletons to initialize
            yield return null;

            if (_missionData == null)
            {
                Debug.LogError("[MissionLoader] No MissionData assigned!");
                yield break;
            }

            BootstrapMission();
        }

        // ── Bootstrap ─────────────────────────────────────────
        private void BootstrapMission()
        {
            Debug.Log($"[MissionLoader] Bootstrapping mission: {_missionData.missionTitle}");

            // 1. Spawn player
            SpawnPlayer();

            // 2. Configure timer
            ConfigureTimer();

            // 3. Configure complications
            ConfigureComplications();

            // 4. Start mission briefing sequence
            GameManager.Instance.StartMission(_missionData.missionId);

            // 5. Play ambience
            if (_missionData.ambientLoopClip != null)
                Audio.AudioManager.Instance?.PlayAmbience(_missionData.ambientLoopClip);

            Debug.Log($"[MissionLoader] Mission ready: {_missionData.missionTitle}");
        }

        private void SpawnPlayer()
        {
            if (_grayPrefab == null || _playerSpawnPoint == null)
            {
                Debug.LogWarning("[MissionLoader] Gray prefab or spawn point not assigned.");
                return;
            }

            Instantiate(_grayPrefab, _playerSpawnPoint.position, _playerSpawnPoint.rotation);
            Debug.Log("[MissionLoader] Gray spawned.");
        }

        private void ConfigureTimer()
        {
            float heatModifier = Systems.HeatSystem.Instance?.GetTimerModifier() ?? 1f;
            float adjustedTime = _missionData.missionTimeSeconds * heatModifier;

            Debug.Log($"[MissionLoader] Timer: {_missionData.missionTimeSeconds}s base " +
                      $"× {heatModifier:F2} heat modifier = {adjustedTime:F0}s");

            Systems.TimerSystem.Instance?.StartTimer(adjustedTime);
        }

        private void ConfigureComplications()
        {
            if (Systems.ComplicationSystem.Instance == null) return;

            // Register any forced complications from MissionData
            for (int i = 0; i < _missionData.forcedComplications.Count; i++)
            {
                ComplicationType type = _missionData.forcedComplications[i];
                float triggerTime = i < _missionData.forcedComplicationTriggerTimes.Count
                    ? _missionData.forcedComplicationTriggerTimes[i]
                    : 300f; // Default to 5 minutes remaining

                // TODO: Register timed forced complication
                Debug.Log($"[MissionLoader] Forced complication: {type} at {triggerTime}s remaining.");
            }
        }

        // ── Public Access ─────────────────────────────────────
        public MissionData GetMissionData() => _missionData;
    }
}
