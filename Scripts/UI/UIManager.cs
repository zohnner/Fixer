// ============================================================
// UIManager.cs
// UI/UIManager.cs
//
// Central UI controller. Manages all screens and overlays.
// Listens to EventBus for events that require UI feedback.
// Other systems never reference UI objects directly — they
// publish events and UIManager handles the display.
//
// SCREENS MANAGED:
//   HUD (in-mission overlay)
//   Briefing screen
//   Debrief screen
//   Notification toasts
//   Witness resolution panel
//   Pause menu
//
// ATTACH TO: Canvas root GameObject in each scene.
// ASSIGN: All UI panel references in the Inspector.
//
// CLAUDE CODE NOTE:
//   Do not call UIManager methods from other systems.
//   Publish events → UIManager reacts.
//   Exception: UIManager.ShowWitnessPanel(witness) called from
//   WitnessManager (acceptable tight coupling for complex UI).
// ============================================================

using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Fixer.Utilities;
using Fixer.Systems;
using Fixer.Witnesses;

namespace Fixer.UI
{
    public class UIManager : Singleton<UIManager>
    {
        // ── Screen References ─────────────────────────────────
        [Header("Screens")]
        [SerializeField] private GameObject _hudScreen;
        [SerializeField] private GameObject _briefingScreen;
        [SerializeField] private GameObject _debriefScreen;
        [SerializeField] private GameObject _pauseScreen;
        [SerializeField] private GameObject _witnessResolutionPanel;

        // ── HUD Elements ──────────────────────────────────────
        [Header("HUD")]
        [SerializeField] private TextMeshProUGUI _timerText;
        [SerializeField] private Image _timerBackground;
        [SerializeField] private TextMeshProUGUI _evidenceCountText;
        [SerializeField] private TextMeshProUGUI _heatText;
        [SerializeField] private Slider _interactionProgressBar;
        [SerializeField] private TextMeshProUGUI _interactionPromptText;
        [SerializeField] private Image _toolIcon;
        [SerializeField] private TextMeshProUGUI _toolNameText;

        // ── Notifications ─────────────────────────────────────
        [Header("Notifications")]
        [SerializeField] private Transform _notificationContainer;
        [SerializeField] private GameObject _notificationPrefab;
        [SerializeField] private int _maxNotifications = 4;
        private Queue<GameObject> _activeNotifications = new Queue<GameObject>();

        // ── Debrief ───────────────────────────────────────────
        [Header("Debrief")]
        [SerializeField] private TextMeshProUGUI _debriefGradeText;
        [SerializeField] private TextMeshProUGUI _debriefEvidenceText;
        [SerializeField] private TextMeshProUGUI _debriefPayText;
        [SerializeField] private TextMeshProUGUI _debriefHeatText;
        [SerializeField] private TextMeshProUGUI _debriefNarrationText;

        // ── Interaction ───────────────────────────────────────
        [Header("Interaction")]
        [SerializeField] private GameObject _interactionPromptRoot;

        // ── Unity Lifecycle ───────────────────────────────────
        private void OnEnable()
        {
            EventBus.Subscribe<TimerTickEvent>(OnTimerTick);
            EventBus.Subscribe<EvidenceCollectedEvent>(OnEvidenceCollected);
            EventBus.Subscribe<HeatChangedEvent>(OnHeatChanged);
            EventBus.Subscribe<ShowNotificationEvent>(OnShowNotification);
            EventBus.Subscribe<MissionStartedEvent>(OnMissionStarted);
            EventBus.Subscribe<ToolEquippedEvent>(OnToolEquipped);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<TimerTickEvent>(OnTimerTick);
            EventBus.Unsubscribe<EvidenceCollectedEvent>(OnEvidenceCollected);
            EventBus.Unsubscribe<HeatChangedEvent>(OnHeatChanged);
            EventBus.Unsubscribe<ShowNotificationEvent>(OnShowNotification);
            EventBus.Unsubscribe<MissionStartedEvent>(OnMissionStarted);
            EventBus.Unsubscribe<ToolEquippedEvent>(OnToolEquipped);
        }

        private void Update()
        {
            UpdateInteractionPrompt();

            if (Input.GetKeyDown(KeyCode.Escape))
                TogglePause();
        }

        // ── Screen Management ─────────────────────────────────
        public void ShowScreen(UIScreen screen)
        {
            HideAllScreens();
            switch (screen)
            {
                case UIScreen.HUD:          _hudScreen?.SetActive(true);              break;
                case UIScreen.Briefing:     _briefingScreen?.SetActive(true);        break;
                case UIScreen.Debrief:      _debriefScreen?.SetActive(true);         break;
                case UIScreen.Pause:        _pauseScreen?.SetActive(true);           break;
            }
        }

        private void HideAllScreens()
        {
            _hudScreen?.SetActive(false);
            _briefingScreen?.SetActive(false);
            _debriefScreen?.SetActive(false);
            _pauseScreen?.SetActive(false);
        }

        private void TogglePause()
        {
            bool isPaused = _pauseScreen != null && _pauseScreen.activeSelf;
            if (isPaused)
            {
                ShowScreen(UIScreen.HUD);
                Time.timeScale = 1f;
            }
            else
            {
                ShowScreen(UIScreen.Pause);
                Time.timeScale = 0f;
            }
        }

        // ── Timer Update ─────────────────────────────────────
        private void OnTimerTick(TimerTickEvent evt)
        {
            if (_timerText != null)
            {
                int minutes = Mathf.FloorToInt(evt.remainingSeconds / 60f);
                int seconds = Mathf.FloorToInt(evt.remainingSeconds % 60f);
                _timerText.text = $"{minutes:00}:{seconds:00}";

                // Color urgency
                Color timerColor = TimerSystem.Instance?.CurrentTimerColor ?? Color.white;
                _timerText.color = timerColor;
            }
        }

        // ── Evidence Count ────────────────────────────────────
        private void OnEvidenceCollected(EvidenceCollectedEvent evt)
        {
            UpdateEvidenceCount();
        }

        private void UpdateEvidenceCount()
        {
            if (_evidenceCountText == null) return;
            var mgr = EvidenceManager.Instance;
            if (mgr == null) return;
            _evidenceCountText.text = $"{mgr.CollectedCount}/{mgr.TotalEvidenceCount}";
        }

        // ── Heat Display ──────────────────────────────────────
        private void OnHeatChanged(HeatChangedEvent evt)
        {
            if (_heatText == null) return;
            _heatText.text = $"HEAT: {HeatSystem.Instance?.TierName.ToUpper() ?? "COLD"}";

            // Color by tier
            _heatText.color = evt.newTier switch
            {
                0 => Color.white,
                1 => Color.yellow,
                2 => new Color(1f, 0.5f, 0f),  // Orange
                3 => Color.red,
                4 => new Color(0.8f, 0f, 0f),   // Dark red
                _ => Color.white
            };
        }

        // ── Notifications ─────────────────────────────────────
        private void OnShowNotification(ShowNotificationEvent evt)
        {
            if (_notificationContainer == null || _notificationPrefab == null) return;

            // Remove oldest if at max
            if (_activeNotifications.Count >= _maxNotifications)
            {
                GameObject oldest = _activeNotifications.Dequeue();
                if (oldest != null) Destroy(oldest);
            }

            GameObject notification = Instantiate(_notificationPrefab, _notificationContainer);
            _activeNotifications.Enqueue(notification);

            // Set text (assumes TextMeshProUGUI component on prefab root)
            TextMeshProUGUI text = notification.GetComponentInChildren<TextMeshProUGUI>();
            if (text != null) text.text = evt.message;

            // Color by priority
            Image bg = notification.GetComponent<Image>();
            if (bg != null)
            {
                bg.color = evt.priority switch
                {
                    NotificationPriority.Low      => new Color(0.2f, 0.2f, 0.2f, 0.8f),
                    NotificationPriority.Medium   => new Color(0.3f, 0.3f, 0f, 0.9f),
                    NotificationPriority.High     => new Color(0.4f, 0.2f, 0f, 0.9f),
                    NotificationPriority.Critical => new Color(0.6f, 0f, 0f, 1f),
                    _ => new Color(0.2f, 0.2f, 0.2f, 0.8f)
                };
            }

            if (evt.duration > 0f)
                StartCoroutine(RemoveNotificationAfter(notification, evt.duration));
        }

        private IEnumerator RemoveNotificationAfter(GameObject notification, float delay)
        {
            yield return new WaitForSeconds(delay);
            if (notification != null)
            {
                _activeNotifications = RemoveFromQueue(_activeNotifications, notification);
                Destroy(notification);
            }
        }

        private Queue<T> RemoveFromQueue<T>(Queue<T> queue, T item)
        {
            Queue<T> newQueue = new Queue<T>();
            foreach (T element in queue)
                if (!element.Equals(item)) newQueue.Enqueue(element);
            return newQueue;
        }

        // ── Interaction Prompt ────────────────────────────────
        private void UpdateInteractionPrompt()
        {
            // PlayerInteraction publishes ShowNotificationEvent for prompts
            // This is a simpler direct update path for the hold progress bar
            var interaction = FindObjectOfType<Player.PlayerInteraction>();
            if (interaction == null) return;

            bool hasTarget = interaction.CurrentTarget != null;
            _interactionPromptRoot?.SetActive(hasTarget);

            if (hasTarget && _interactionProgressBar != null)
            {
                _interactionProgressBar.value = interaction.HoldProgress;
                if (_interactionPromptText != null)
                    _interactionPromptText.text = interaction.CurrentTarget.InteractionPrompt;
            }
        }

        // ── Tool Display ──────────────────────────────────────
        private void OnToolEquipped(ToolEquippedEvent evt)
        {
            if (_toolNameText != null)
                _toolNameText.text = evt.toolType.ToString();
            // TODO: Update _toolIcon with tool sprite
        }

        // ── Mission Started ───────────────────────────────────
        private void OnMissionStarted(MissionStartedEvent evt)
        {
            ShowScreen(UIScreen.HUD);
            UpdateEvidenceCount();
        }

        // ── Debrief Display ───────────────────────────────────
        public void ShowDebriefScreen(DebriefReport report)
        {
            ShowScreen(UIScreen.Debrief);

            if (_debriefGradeText != null)   _debriefGradeText.text = report.Grade;
            if (_debriefPayText != null)     _debriefPayText.text = $"${report.TotalPay:F0}";
            if (_debriefEvidenceText != null)
                _debriefEvidenceText.text = $"{report.CollectedEvidence}/{report.TotalEvidence} ({report.EvidenceRating:P0})";
            if (_debriefHeatText != null)
                _debriefHeatText.text = $"Heat: {HeatSystem.Instance?.TierName ?? "—"}";
        }

        // ── Witness Resolution Panel ──────────────────────────
        public void ShowWitnessPanel(WitnessController witness)
        {
            if (_witnessResolutionPanel == null) return;
            _witnessResolutionPanel.SetActive(true);
            // TODO: Populate panel with witness name, resolution options, costs
            // TODO: Wire buttons to witness.Resolve(WitnessResolution.X)
        }

        public void HideWitnessPanel()
        {
            _witnessResolutionPanel?.SetActive(false);
        }
    }

    // ── Screen Enum ───────────────────────────────────────────
    public enum UIScreen
    {
        HUD,
        Briefing,
        Debrief,
        Pause
    }
}
