// ============================================================
// WitnessSystem.cs
// Witnesses/WitnessSystem.cs
//
// Witness NPC AI and management.
// Witnesses can see/hear Gray and react accordingly.
// Player must resolve witnesses before extraction.
//
// WITNESS STATES:
//   Unaware → Suspicious → Spotted → Calling911
//   (Resolved states: Bribed, Intimidated, Relocated, etc.)
//
// ATTACH WitnessController TO: Each witness NPC prefab.
// ATTACH WitnessManager TO: Mission scene manager.
//
// CLAUDE CODE NOTE:
//   Noise level from GrayController.NoiseLevel is checked each
//   frame. UV scanner light increases detection range when on.
//   Resolution options available depend on Gray's relationship
//   level with the relevant client faction.
// ============================================================

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using Fixer.Utilities;
using Fixer.Player;
using Fixer.Core;

namespace Fixer.Witnesses
{
    // ==========================================================
    // WITNESS CONTROLLER (per-NPC)
    // ==========================================================
    public class WitnessController : MonoBehaviour, Player.IInteractable
    {
        // ── Inspector Fields ──────────────────────────────────
        [Header("Witness Identity")]
        [SerializeField] private string _witnessId;
        [SerializeField] private string _witnessName = "Unknown";
        [SerializeField] private WitnessType _witnessType = WitnessType.Civilian;

        [Header("Detection")]
        [SerializeField] private float _visionRange = 10f;
        [SerializeField] private float _visionAngle = 90f;   // Degrees (half cone each side)
        [SerializeField] private float _hearingRange = 5f;
        [SerializeField] private float _suspicionBuildRate = 0.3f;
        [SerializeField] private float _suspicionDecayRate = 0.1f;
        [SerializeField] private float _suspicionThreshold = 1.0f;  // Full suspicion = spotted

        [Header("Patrol")]
        [SerializeField] private Transform[] _patrolPoints;
        [SerializeField] private float _waitAtPointTime = 2f;

        [Header("Resolution Options")]
        [SerializeField] private bool _canBeBribed = true;
        [SerializeField] private bool _canBeIntimidated = true;
        [SerializeField] private int _bribeCost = 500;

        // ── State ─────────────────────────────────────────────
        public WitnessState State { get; private set; } = WitnessState.Unaware;
        private float _suspicion = 0f;
        private float _callTimer = 10f;  // Seconds before 911 call completes
        private bool _isResolved = false;

        // ── Patrol State ──────────────────────────────────────
        private NavMeshAgent _navAgent;
        private int _currentPatrolPoint = 0;
        private float _waitTimer = 0f;
        private bool _waiting = false;

        // ── References ────────────────────────────────────────
        private Transform _grayTransform;
        private GrayController _grayController;

        // ── IInteractable ─────────────────────────────────────
        public string InteractionPrompt => State switch
        {
            WitnessState.Suspicious => $"Talk to {_witnessName}",
            WitnessState.Spotted    => $"Deal with {_witnessName}",
            WitnessState.Calling911 => $"STOP {_witnessName}",
            _ => $"Approach {_witnessName}"
        };

        public float HoldTime => 0.5f;

        public bool CanInteract(ToolType currentTool)
        {
            return !_isResolved && State != WitnessState.Unaware;
        }

        public void Interact()
        {
            // Open resolution menu — handled by UI
            WitnessManager.Instance?.OpenResolutionMenu(this);
        }

        public void OnHoverEnter() { }
        public void OnHoverExit() { }

        // ── Unity Lifecycle ───────────────────────────────────
        private void Awake()
        {
            _navAgent = GetComponent<NavMeshAgent>();

            if (string.IsNullOrEmpty(_witnessId))
                _witnessId = $"Witness_{_witnessName}_{GetInstanceID()}";
        }

        private void Start()
        {
            GameObject gray = GameObject.FindGameObjectWithTag("Player");
            if (gray != null)
            {
                _grayTransform = gray.transform;
                _grayController = gray.GetComponent<GrayController>();
            }

            WitnessManager.Instance?.RegisterWitness(this);
            StartPatrol();
        }

        private void OnDestroy()
        {
            WitnessManager.Instance?.UnregisterWitness(this);
        }

        private void Update()
        {
            if (_isResolved || !GameManager.Instance.IsInMission()) return;

            UpdateDetection();
            UpdateBehavior();
        }

        // ── Detection ─────────────────────────────────────────
        private void UpdateDetection()
        {
            if (_grayTransform == null) return;

            bool grayDetected = CanSeeGray() || CanHearGray();

            if (grayDetected)
            {
                _suspicion += _suspicionBuildRate * Time.deltaTime;
                _suspicion = Mathf.Min(_suspicion, _suspicionThreshold);
            }
            else
            {
                _suspicion -= _suspicionDecayRate * Time.deltaTime;
                _suspicion = Mathf.Max(_suspicion, 0f);
            }

            UpdateStateFromSuspicion();
        }

        private bool CanSeeGray()
        {
            if (_grayTransform == null) return false;

            Vector3 toGray = _grayTransform.position - transform.position;
            if (toGray.magnitude > _visionRange) return false;

            float angle = Vector3.Angle(transform.forward, toGray);
            if (angle > _visionAngle) return false;

            // Line of sight check
            if (Physics.Raycast(transform.position + Vector3.up,
                toGray.normalized, out RaycastHit hit, _visionRange))
            {
                return hit.transform == _grayTransform;
            }

            return false;
        }

        private bool CanHearGray()
        {
            if (_grayTransform == null || _grayController == null) return false;

            float distance = Vector3.Distance(transform.position, _grayTransform.position);
            float noiseLevel = _grayController.NoiseLevel;
            float effectiveHearing = _hearingRange * noiseLevel;

            return distance <= effectiveHearing;
        }

        private void UpdateStateFromSuspicion()
        {
            WitnessState newState = _suspicion switch
            {
                0f                                      => WitnessState.Unaware,
                > 0f and < 0.5f                         => WitnessState.Suspicious,
                >= 0.5f and < 1.0f                      => WitnessState.Suspicious,
                >= 1.0f when State != WitnessState.Calling911 => WitnessState.Spotted,
                _ => State
            };

            if (newState != State)
                SetState(newState);
        }

        private void SetState(WitnessState newState)
        {
            State = newState;
            Debug.Log($"[WitnessController] {_witnessName}: {newState}");

            switch (newState)
            {
                case WitnessState.Spotted:
                    EventBus.Publish(new WitnessSpottedPlayerEvent { witnessId = _witnessId });
                    StopPatrol();
                    break;

                case WitnessState.Calling911:
                    StartCallingPolice();
                    break;
            }
        }

        // ── Patrol ────────────────────────────────────────────
        private void StartPatrol()
        {
            if (_patrolPoints == null || _patrolPoints.Length == 0) return;
            MoveToNextPatrolPoint();
        }

        private void StopPatrol()
        {
            if (_navAgent != null) _navAgent.isStopped = true;
        }

        private void MoveToNextPatrolPoint()
        {
            if (_navAgent == null || _patrolPoints.Length == 0) return;
            _navAgent.SetDestination(_patrolPoints[_currentPatrolPoint].position);
        }

        private void UpdateBehavior()
        {
            if (State == WitnessState.Calling911)
            {
                _callTimer -= Time.deltaTime;
                if (_callTimer <= 0f)
                {
                    // Police called — massive heat, mission complication
                    HeatSystem.Instance?.AddHeat(30f, "Witness called 911");
                    EventBus.Publish(new ComplicationTriggeredEvent
                    {
                        complicationId = "WitnessCalled",
                        complicationType = ComplicationType.EarlyArrival
                    });
                    Resolve(WitnessResolution.Ignored);
                }
            }
            else if (State == WitnessState.Unaware && _navAgent != null)
            {
                // Continue patrol
                if (!_navAgent.pathPending && _navAgent.remainingDistance < 0.5f)
                {
                    if (!_waiting)
                    {
                        _waiting = true;
                        _waitTimer = _waitAtPointTime;
                    }
                    else
                    {
                        _waitTimer -= Time.deltaTime;
                        if (_waitTimer <= 0f)
                        {
                            _waiting = false;
                            _currentPatrolPoint = (_currentPatrolPoint + 1) % _patrolPoints.Length;
                            MoveToNextPatrolPoint();
                        }
                    }
                }
            }
        }

        private void StartCallingPolice()
        {
            StopPatrol();
            _callTimer = 10f;
            Debug.Log($"[WitnessController] {_witnessName} is calling police! {_callTimer}s remaining.");
        }

        // ── Resolution ────────────────────────────────────────
        public void Resolve(WitnessResolution resolution)
        {
            if (_isResolved) return;

            _isResolved = true;
            State = WitnessState.Resolved;

            EventBus.Publish(new WitnessResolvedEvent
            {
                witnessId = _witnessId,
                resolution = resolution
            });

            Debug.Log($"[WitnessController] {_witnessName} resolved via {resolution}");

            // Apply resolution effects
            switch (resolution)
            {
                case WitnessResolution.Bribed:
                    HeatSystem.Instance?.AddHeat(2f, "Bribe risk");
                    break;
                case WitnessResolution.Intimidated:
                    HeatSystem.Instance?.AddHeat(5f, "Intimidation risk");
                    break;
                case WitnessResolution.Ignored:
                    // Already handled by call timer if it completed
                    break;
            }

            gameObject.SetActive(false);
        }

        public int GetBribeCost() => _bribeCost;
        public bool CanBeBribed => _canBeBribed;
        public bool CanBeIntimidated => _canBeIntimidated;
        public string WitnessId => _witnessId;
        public string WitnessName => _witnessName;
    }

    // ==========================================================
    // WITNESS MANAGER (scene-level)
    // ==========================================================
    public class WitnessManager : Singleton<WitnessManager>
    {
        private readonly List<WitnessController> _witnesses = new List<WitnessController>();

        public int TotalWitnesses => _witnesses.Count;
        public int UnresolvedWitnesses
        {
            get
            {
                int count = 0;
                foreach (var w in _witnesses)
                    if (w.State != WitnessState.Resolved) count++;
                return count;
            }
        }

        public void RegisterWitness(WitnessController witness)
        {
            if (!_witnesses.Contains(witness))
            {
                _witnesses.Add(witness);
                Debug.Log($"[WitnessManager] Registered: {witness.WitnessName}");
            }
        }

        public void UnregisterWitness(WitnessController witness)
        {
            _witnesses.Remove(witness);
        }

        public void OpenResolutionMenu(WitnessController witness)
        {
            // TODO: Tell UIManager to open witness resolution panel
            // UIManager.Instance.ShowWitnessPanel(witness);
            Debug.Log($"[WitnessManager] Opening resolution menu for {witness.WitnessName}");
        }

        public void SpawnUnexpectedWitness()
        {
            // TODO: Instantiate a witness prefab at a predefined spawn point
            // This is called by ComplicationSystem for UnexpectedWitness complication
            Debug.Log("[WitnessManager] Spawning unexpected witness — assign spawn prefab.");
        }

        public void Reset()
        {
            _witnesses.Clear();
        }
    }

    // ── Enums ─────────────────────────────────────────────────
    public enum WitnessState
    {
        Unaware,
        Suspicious,
        Spotted,
        Calling911,
        Resolved
    }

    public enum WitnessType
    {
        Civilian,
        Neighbor,
        Security,
        DeliveryDriver,
        Investigator    // Plainclothes — spotted late, hardest to resolve
    }
}
