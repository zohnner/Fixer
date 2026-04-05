// ============================================================
// EvidenceTypes.cs
// Evidence/EvidenceTypes.cs
//
// All concrete EvidenceItem subclasses live here.
// Each overrides OnCollect() / OnDestroyed() to define
// type-specific behavior, animations, and sound cues.
//
// TO ADD A NEW EVIDENCE TYPE:
//   1. Create a new class inheriting EvidenceItem
//   2. Override OnCollect() and/or OnDestroyed()
//   3. Add the script to a Prefab in Prefabs/Evidence/
//   4. Set EvidenceType in the Inspector
//
// CLAUDE CODE NOTE:
//   Keep logic here minimal — behavior lives in the base class.
//   These subclasses are hooks for specific feedback only.
// ============================================================

using UnityEngine;
using Fixer.Utilities;

namespace Fixer.Evidence
{
    // ==========================================================
    // PHYSICAL EVIDENCE
    // ==========================================================

    /// <summary>
    /// A body. Heaviest evidence. Requires BiohazardBag tool.
    /// Must be transported to Gray's van.
    /// </summary>
    public class BodyEvidence : EvidenceItem
    {
        [Header("Body Specific")]
        [SerializeField] private bool _hasPhone = false;
        [SerializeField] private bool _hasWeapon = false;

        protected override void OnCollect()
        {
            Debug.Log($"[BodyEvidence] Body bagged and tagged.");

            // TODO: Play body bag animation
            // TODO: Trigger van capacity check
            // TODO: If _hasPhone, spawn PhoneEvidence at same position
            // TODO: If _hasWeapon, spawn WeaponEvidence at same position

            if (_hasPhone)
                Debug.Log("[BodyEvidence] Body had a phone — check for PhoneEvidence prefab.");
            if (_hasWeapon)
                Debug.Log("[BodyEvidence] Body had a weapon — check for WeaponEvidence prefab.");
        }
    }

    /// <summary>
    /// A weapon (gun, knife, etc.). Requires BiohazardBag.
    /// Medium weight. Digital evidence may be linked (serial number lookup).
    /// </summary>
    public class WeaponEvidence : EvidenceItem
    {
        [Header("Weapon Specific")]
        [SerializeField] private bool _hasFingerprints = true;
        [SerializeField] private bool _isRegistered = false;  // Registered weapons are hotter

        protected override void OnCollect()
        {
            Debug.Log($"[WeaponEvidence] Weapon bagged.");

            if (_isRegistered)
            {
                Debug.Log("[WeaponEvidence] WARNING: Registered weapon — high heat if found.");
                // TODO: Flag for higher heat penalty in DebriefSystem
            }

            if (_hasFingerprints)
            {
                Debug.Log("[WeaponEvidence] Fingerprints present — cleaning kit recommended before pickup.");
                // TODO: Spawn linked FingerprintEvidence if CleaningKit not used
            }
        }
    }

    /// <summary>
    /// Shell casings. Small, easy to miss. Low UV visibility unless scanner active.
    /// </summary>
    public class ShellCasingEvidence : EvidenceItem
    {
        [Header("Casing Specific")]
        [SerializeField] private int _casingCount = 1;

        protected override void OnCollect()
        {
            Debug.Log($"[ShellCasingEvidence] {_casingCount} casing(s) recovered.");
            // TODO: Play pickup sound (light metallic clink)
        }
    }

    // ==========================================================
    // BIOLOGICAL EVIDENCE
    // ==========================================================

    /// <summary>
    /// Blood pool or spatter. Requires CleaningKit.
    /// Has a cleaning progress bar — not instant.
    /// Large pools take longer than small spatter.
    /// </summary>
    public class BloodEvidence : EvidenceItem
    {
        [Header("Blood Specific")]
        [SerializeField] private BloodSize _bloodSize = BloodSize.Medium;
        [SerializeField] private bool _isCast = false;   // Cast-off spatter on walls/ceiling

        public enum BloodSize { Small, Medium, Large, Pool }

        protected override void OnCollect()
        {
            Debug.Log($"[BloodEvidence] Blood cleaned. Size: {_bloodSize}");
            // TODO: Play cleaning animation scaled to _bloodSize
            // TODO: Dissolve material over time
        }

        // BloodEvidence overrides TimeToCollect dynamically
        public float GetDynamicCollectionTime()
        {
            return _bloodSize switch
            {
                BloodSize.Small  => 1.5f,
                BloodSize.Medium => 3f,
                BloodSize.Large  => 5f,
                BloodSize.Pool   => 8f,
                _ => 3f
            };
        }
    }

    /// <summary>
    /// Fingerprints on surfaces. UV scanner reveals these.
    /// Quick to collect but easy to miss without scanner.
    /// </summary>
    public class FingerprintEvidence : EvidenceItem
    {
        [Header("Fingerprint Specific")]
        [SerializeField] private string _surfaceType = "Glass";  // For audio/vfx

        protected override void OnCollect()
        {
            Debug.Log($"[FingerprintEvidence] Prints wiped from {_surfaceType}.");
            // TODO: Play wipe animation on surface
        }
    }

    // ==========================================================
    // DIGITAL EVIDENCE
    // ==========================================================

    /// <summary>
    /// A phone. May contain texts, photos, location data.
    /// Can be wiped or physically destroyed.
    /// Client may want specific data extracted before destruction.
    /// </summary>
    public class PhoneEvidence : EvidenceItem
    {
        [Header("Phone Specific")]
        [SerializeField] private bool _isLocked = true;
        [SerializeField] private bool _clientWantsData = false;  // Extract before destroy
        [SerializeField] private bool _isConnectedToCloud = false; // Cloud backup complicates things

        protected override void OnCollect()
        {
            Debug.Log($"[PhoneEvidence] Phone secured.");

            if (_isConnectedToCloud)
            {
                Debug.Log("[PhoneEvidence] WARNING: Cloud backup active — remote wipe required.");
                // TODO: Trigger ComplicationSystem for cloud backup complication
            }

            if (_clientWantsData)
            {
                Debug.Log("[PhoneEvidence] Client wants data extracted — hand off to TechKit.");
                // TODO: Flag for secondary interaction with TechKit
            }
        }
    }

    /// <summary>
    /// A security camera. Must be looped or physically disabled.
    /// Looping buys time; physical destruction is permanent but obvious.
    /// </summary>
    public class CameraEvidence : EvidenceItem
    {
        [Header("Camera Specific")]
        [SerializeField] private bool _isActive = true;
        [SerializeField] private bool _isNetworked = true;        // Networked = footage off-site
        [SerializeField] private float _footageWindowHours = 24f; // How much footage exists

        protected override void OnCollect()
        {
            Debug.Log($"[CameraEvidence] Camera disabled.");

            if (_isNetworked)
            {
                Debug.Log("[CameraEvidence] WARNING: Networked camera — DVR must also be handled.");
                // TODO: Spawn linked DVREvidence if not already present
            }
        }

        public void LoopFeed()
        {
            Debug.Log("[CameraEvidence] Feed looped. Camera still appears active.");
            // TODO: Visual indicator that camera is looped (blinking loop icon)
            // NOTE: Looping is discovered if police check metadata
            Collect();
        }
    }

    /// <summary>
    /// A hard drive or DVR. Contains recorded footage.
    /// Must be physically removed or wiped with TechKit.
    /// </summary>
    public class HardDriveEvidence : EvidenceItem
    {
        [Header("Drive Specific")]
        [SerializeField] private bool _isEncrypted = false;
        [SerializeField] private bool _hasOffSiteBackup = false;

        protected override void OnCollect()
        {
            Debug.Log($"[HardDriveEvidence] Drive removed.");

            if (_hasOffSiteBackup)
            {
                Debug.Log("[HardDriveEvidence] WARNING: Off-site backup detected.");
                // TODO: This is a complication — not fully resolvable
            }
        }
    }

    // ==========================================================
    // ENVIRONMENTAL EVIDENCE
    // ==========================================================

    /// <summary>
    /// A bullet hole in a wall or surface.
    /// Requires RepairKit. Takes time to spackle and match paint.
    /// </summary>
    public class BulletHoleEvidence : EvidenceItem
    {
        [Header("Bullet Hole Specific")]
        [SerializeField] private string _wallMaterialColor = "White";
        [SerializeField] private int _holeCount = 1;

        protected override void OnCollect()
        {
            Debug.Log($"[BulletHoleEvidence] {_holeCount} hole(s) repaired in {_wallMaterialColor} surface.");
            // TODO: Play spackle animation, fade in wall material over time
        }
    }

    /// <summary>
    /// A broken lock or door. Must be repaired to look undisturbed.
    /// </summary>
    public class BrokenLockEvidence : EvidenceItem
    {
        [Header("Lock Specific")]
        [SerializeField] private bool _isFrontDoor = false;  // Front door = higher visibility

        protected override void OnCollect()
        {
            Debug.Log($"[BrokenLockEvidence] Lock repaired. Front door: {_isFrontDoor}");
            // TODO: Play repair animation on door/frame
        }
    }
}
