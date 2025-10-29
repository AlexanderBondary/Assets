/*
 * WeaponBase.cs - ZForward
 * @version: 1.0.0
*/

using System;
using System.Collections;
using Humanoid_Basics.Camera;
using Humanoid_Basics.Core.Helpers;
using Humanoid_Basics.Npc;
using Humanoid_Basics.Player;
using UnityEngine;
using UnityEngine.Serialization;
using Random = UnityEngine.Random;

namespace Humanoid_Basics.Weapon
{
    [ExecuteInEditMode]
    public class WeaponBase : MonoBehaviour 
    {

        #region Enumerations

        public enum PositioningPresets
        {
            PistolPreset,
            RiflePreset,
            RpgPreset,
            Custom
        }
        
        public enum EjectShellType
        {
            EjectShellDirectly,
            EjectShellWhenReload
        }
        
        #endregion

        public HumanoidCore humanoidCore;
        
        private GameObject mesh;
        private Rigidbody rb;
        private BoxCollider bc;
        public Transform barrel;

        [Serializable]
        public sealed class WeaponSettings
        {
            public string weapon;
            
            public ShootingMode shootingMode = ShootingMode.Raycast;
            
            public int raysPerShot = 1;
            public GameObject projectile;
            
            public int damage;
            public int maxInClipBullets;
            public int reloadBullets;
            public float fireRate;
            public float recoil;
            public float reloadTime;
            public int currentAmmo;
        }
        public WeaponSettings weaponSettings = new();
        
        [Serializable]
        public struct CurrentPositioning
        {
            public Vector3 defaultPosition;
            public Quaternion defaultRotation;

            public Vector3 aimingPosition;
            public Quaternion aimingRotation;

            public static CurrentPositioning DefaultSettings =>
                new CurrentPositioning
                {
                    defaultPosition = Vector3.zero,
                    defaultRotation = Quaternion.identity,
                    aimingPosition = Vector3.zero,
                    aimingRotation = Quaternion.identity,
                };
        }
        
        [Serializable]
        public sealed class PositionSettings
        {
            [Header("Positioning")]
            public bool previewHands = false;
            public UseLeftHand useLeftHand = UseLeftHand.Yes;
            public bool updatePreset = false;
            public PositioningPresets positioningPreset;

            [Header("Current Position")]
            public CurrentPositioning currentPositioning = CurrentPositioning.DefaultSettings;
        }
        public PositionSettings positionSettings = new();
        
        [Serializable]
        public sealed class Effects
        {
            [Header("Muzzle Effects")]
            public bool useMuzzleEffects = true;
            public ParticleSystem bulletTracerFX, muzzleFlashFX, muzzleSmokeFX;
        
            [Header("Shell Eject")]
            public bool useShellEjection;
            public EjectShellType ejectShellType;
            public float shellEjectDelay = 0.1f;
            public GameObject emptyShell;
            [Range(1, 10)] public int shellCount;
            public Transform emptyShellPosRot;
            public Vector3 shellEjectPosition;
        
            [Header("Mag Eject")]
            public bool useMagEjection;
            public float magEjectDelay = 0.1f;
            public GameObject currentMag;
            public GameObject emptyMag, fullMag;
            public float fullMagAppearDelay = 0.5f;
        }
        public Effects effects = new();

        [HideInInspector]
        public bool usingLeftHand;

        [HideInInspector]
        public bool canShoot;

        [HideInInspector]
        public Transform leftHand, rightHand;
        [HideInInspector]
        public Mesh leftHandMesh, rightHandMesh;

        [HideInInspector]
        public Animator animator;

        [HideInInspector]
        public bool shootProgress;

        [HideInInspector]
        public bool isColliding;

        [HideInInspector]
        public bool reloadProgress;

        private readonly Vector3 inventoryPos = new Vector3(0, -.5f, .2f);
        private readonly Quaternion inventoryRot = new Quaternion(.5f, -.35f, 0, 1);

        [HideInInspector]
        public Vector3[] startPos = new Vector3[2];
        [HideInInspector]
        public Quaternion[] startRot = new Quaternion[2];


        //Pistol Preset
        private readonly Vector3 defaultPositionPistol = new(0, -.7f, .2f);
        private readonly Quaternion defaultRotationPistol = new(.45f, -.47f, .25f, 1);
        private readonly Vector3 aimingPositionPistol = new(.2f, -.15f, .55f);
        private readonly Quaternion aimingRotationPistol = new(0, 0, 0, 1);

        //Rifle Preset
        private readonly Vector3 defaultPositionRifle = new(0, -.45f, .2f);
        private readonly Quaternion defaultRotationRifle = new(.35f, -.7f, .25f, 1);
        private readonly Vector3 aimingPositionRifle = new(.2f, -.15f, .35f);
        private readonly Quaternion aimingRotationRifle = new(0, 0, 0, 1);

        //RPG Preset
        private readonly Vector3 defaultPositionRpg = new(.1f, -.05f, .25f);
        private readonly Quaternion defaultRotationRpg = new(0, 0, 0, 1);
        private readonly Vector3 aimingPositionRpg = new Vector3(.1f, -.05f, .50f);
        private readonly Quaternion aimingRotationRpg = new(0, 0, 0, 1);

    
        public enum ShootingMode
        {
            Raycast,
            Projectile
        }
        public enum UseLeftHand
        {
            No,
            Yes
        }
        [HideInInspector]
        public float currentRecoil;
        private AudioSource audioS;
        
        [Serializable]
        public sealed class AudioSettings
        {
            public AudioClip pickUpAudio;
            public AudioClip shotAudio;
            public AudioClip noAmmoAudio;
            public AudioClip reloadAudio;
            public AudioClip aimAudio;
            public AudioClip switchAudio;
        }
        public AudioSettings audioSettings = new();
        
        [Serializable]
        public sealed class Extras
        {
            public Sprite icon;
            public Sprite centerCross;
        }
        public Extras extras = new();

        private void Start()
        {
        
            if (!Application.isPlaying) { return; }

            if (positionSettings.useLeftHand == UseLeftHand.Yes)
            {
                usingLeftHand = true;
            }
            animator = transform.GetChild(0).GetComponent<Animator>();
            leftHand = animator.transform.Find("LeftHand");
            rightHand = animator.transform.Find("RightHand");

            weaponSettings.currentAmmo = weaponSettings.maxInClipBullets;
            mesh = animator.transform.Find("Mesh").gameObject;
            barrel = animator.transform.Find("Barrel");
            rb = GetComponent<Rigidbody>();
            bc = GetComponent<BoxCollider>();
            audioS = GetComponent<AudioSource>();

            startPos[0] = leftHand.localPosition;
            startPos[1] = rightHand.localPosition;

            startRot[0] = leftHand.localRotation;
            startRot[1] = rightHand.localRotation;
        }

        private void SetDefaultPositioning(Vector3 defaultPos, Quaternion defaultRot, Vector3 aimPos, Quaternion aimRot)
        {
            positionSettings.currentPositioning.defaultPosition = defaultPos;
            positionSettings.currentPositioning.defaultRotation = defaultRot;
            positionSettings.currentPositioning.aimingPosition = aimPos;
            positionSettings.currentPositioning.aimingRotation = aimRot;
        }

        private void OnDrawGizmos()
        {
            if (!positionSettings.previewHands) { return; }
            if (!animator)
            {
                animator = transform.GetChild(0).GetComponent<Animator>();
            }
            else
            {
                if (!leftHand)
                {
                    leftHand = animator.transform.Find("LeftHand");
                }
                if (!rightHand)
                {
                    rightHand = animator.transform.Find("RightHand");
                }
            }

            if (leftHand && rightHand)
            {
                if (!leftHandMesh)
                {
                    GameObject _lH = Resources.Load("Editor/Mesh/LeftHand") as GameObject;
                    leftHandMesh = _lH.GetComponent<MeshFilter>().sharedMesh;
                }
                if (!rightHandMesh)
                {
                    GameObject _rh = Resources.Load("Editor/Mesh/RightHand") as GameObject;
                    rightHandMesh = _rh.GetComponent<MeshFilter>().sharedMesh;
                }
                if (leftHandMesh && rightHandMesh)
                {
                    Gizmos.DrawMesh(leftHandMesh, leftHand.position, leftHand.rotation);
                    Gizmos.DrawMesh(rightHandMesh, rightHand.position, rightHand.rotation);
                }
            }
        
        }

        private void Update()
        {
            if (!positionSettings.updatePreset) return;
            switch (positionSettings.positioningPreset)
            {
                case PositioningPresets.PistolPreset:
                    SetDefaultPositioning(defaultPositionPistol, defaultRotationPistol, aimingPositionPistol, aimingRotationPistol);
                    break;
                case PositioningPresets.RiflePreset:
                    SetDefaultPositioning(defaultPositionRifle, defaultRotationRifle, aimingPositionRifle, aimingRotationRifle);
                    break;
                case PositioningPresets.RpgPreset:
                    SetDefaultPositioning(defaultPositionRpg, defaultRotationRpg, aimingPositionRpg, aimingRotationRpg);
                    break;
                case PositioningPresets.Custom:
                    break;
                default:
                    throw new ArgumentOutOfRangeException();
            }
            positionSettings.updatePreset = false;
            print("Preset Updated");
        }

        private void FixedUpdate()
        {
       
            if (!Application.isPlaying) { return; }
            currentRecoil = weaponSettings.raysPerShot == 1 ? Mathf.Lerp(currentRecoil, 0, .02f) : Mathf.Lerp(currentRecoil, .025f, .03f);

            if (!humanoidCore) return;
            if (humanoidCore.currentWeapon != this) return;
            
            if (positionSettings.useLeftHand == WeaponBase.UseLeftHand.No)
            {
                usingLeftHand = (humanoidCore.isAiming) ? true : false;
            }
            var transform1 = transform;
            var position = transform1.position;
            var forward = transform1.forward;
            var size = bc.size;
            isColliding = Physics.Linecast(position - forward * (size.z * 2), position + forward * size.z, LayerMask.GetMask("Default"));
        }
        
        public void Shoot()
        {
            if (isColliding) { return; }
            if (weaponSettings.currentAmmo > 0 && !reloadProgress && !shootProgress)
            {
                StartCoroutine(ShootProgress());
                return;
            }
            if (weaponSettings.currentAmmo == 0 && !reloadProgress && !shootProgress)
            {
                if (!audioS.isPlaying)
                {
                    audioS.PlayOneShot(audioSettings.noAmmoAudio);
                }
                Reload();
            }
        }

        private IEnumerator ShootProgress()
        {

            shootProgress = true;
            if (!humanoidCore.isAiming)
            {
                yield return new WaitForSeconds(.25f);
            }
            if (!humanoidCore.isAiming)
            {
                shootProgress = false;
                StopCoroutine(ShootProgress());
            }
            else
            {
                animator.Rebind();
                animator.Play("Shoot");
                
                if (effects.useMuzzleEffects)
                {
                    if (effects.muzzleFlashFX) effects.muzzleFlashFX.Play();
                    if (effects.muzzleSmokeFX) effects.muzzleSmokeFX.Play();
                    if (effects.bulletTracerFX) effects.bulletTracerFX.Play();
                }

                humanoidCore.recoil = Random.Range(weaponSettings.recoil, weaponSettings.recoil * 2);
                
                // 
                if (effects.ejectShellType == EjectShellType.EjectShellDirectly)
                {
                    Invoke(nameof(ShellEjection), effects.shellEjectDelay);
                }

                audioS.PlayOneShot(audioSettings.shotAudio);
                weaponSettings.currentAmmo--;

                if (weaponSettings.shootingMode == ShootingMode.Projectile)
                {
                    ProjectileShoot();
                }
                else
                {
                    RaycastShoot();
                }
                if (currentRecoil < weaponSettings.recoil) {
                    currentRecoil += 0.02f; 
                }
                yield return new WaitForSeconds(weaponSettings.fireRate);

                shootProgress = false;

                leftHand.localPosition = startPos[0];
                leftHand.localRotation = startRot[0];

                rightHand.localPosition = startPos[1];
                rightHand.localRotation = startRot[1];
            }
        }

        private void RaycastShoot()
        {
            for (var i = 0; i < weaponSettings.raysPerShot; i++)
            {
                var _recoil = UnityEngine.Random.insideUnitSphere * currentRecoil;
            
                if(i > 0)
                {
                    _recoil *= i;
                }

                RaycastHit hit, centerHit;

                // TODO: Remove Camera Reference, this needs to be done differently.
                if (humanoidCore.humanoidType == HumanoidCore.Type.Player)
                {
                    var centerHitted = Physics.Raycast(CameraCore.Instance.cameraObject.transform.position, CameraCore.Instance.cameraObject.transform.forward + _recoil, out centerHit);
                    if (centerHitted)
                    {
                        if (Physics.Raycast(barrel.position, centerHit.point - barrel.transform.position, out hit))
                        {
                            if (!hit.transform) return;
                            HandleHit(hit);
                        }
                        else
                        {
                            
                        }
 
                    }
                } 
                else if (humanoidCore.humanoidType == HumanoidCore.Type.Npc)
                {
                    var npcB = humanoidCore.GetComponent<NpcBehaviour>();
                    var fromPosition = barrel.position;
                    var toPosition = npcB.GetTarget().transform.position;
                    var direction = toPosition - fromPosition;
                    if (Physics.Raycast(barrel.position, direction + _recoil, out hit))
                    {
                        HandleHit(hit);
                    }
                }
            }
        }

        private void HandleHit(RaycastHit h)
        {
            // Your Custom Code
            
            // Hitting an Humanoid
            if (h.transform.CompareTag("Npc") || h.transform.CompareTag("Player"))
            {
                var parent = h.transform.root;
                if (h.transform.CompareTag("Npc"))
                {
                    var npcB = parent.GetComponent<NpcBehaviour>();
                    npcB.SetTarget(humanoidCore.playerAnimator.gameObject);
                }
 
                var humanoid = parent.GetComponent<HumanoidCore>();
                
                if (!humanoid) return;
                if (humanoid == humanoidCore) return;
                var humanoidHealth = parent.GetComponent<HumanoidHealth>();
                if (humanoidHealth)
                    humanoidHealth.Damage(weaponSettings.damage);
            }
            
            ShotVisuals(h);
        }

        private void ShotVisuals(RaycastHit h)
        {
            var hTag = h.transform.tag;
            if (hTag is "" or "Weapon" or "Player" or "Npc") return;
            
            var hRotation = Quaternion.FromToRotation(Vector3.up, h.normal);
            var hPosition = h.point;
            var rScale = Random.Range(.1f, .2f);
            var hPrefab = (GameObject)Resources.Load("Prefabs/Particles/BulletHole");
            var bulletHole = Instantiate(hPrefab, hPosition, hRotation);
            bulletHole.transform.localPosition += .02f * h.normal;
            bulletHole.transform.localScale = new Vector3(rScale, 1, rScale);
            bulletHole.transform.parent = h.transform;
        }

        // TODO: Remove Camera Reference, this needs to be done differently.
        private void ProjectileShoot()
        {
            RaycastHit hit;
            Physics.Raycast(CameraCore.Instance.cameraObject.transform.position, CameraCore.Instance.cameraObject.transform.forward, out hit);

            var _projectile = Instantiate(weaponSettings.projectile, barrel.position, barrel.rotation) as GameObject;
            if (hit.transform == null) { return; }

            if (humanoidCore.isAiming)
            {
                _projectile.transform.LookAt(hit.point);
                

                
                HandleHit(hit);
            }
        }
        
        public void Reload()
        {
            if (weaponSettings.currentAmmo < weaponSettings.maxInClipBullets && weaponSettings.reloadBullets > 0 && !reloadProgress)
            {
                StartCoroutine(ReloadProgress());
            }
        }

        private IEnumerator ShellEjectProgress()
        {
            yield return new WaitForSeconds(effects.shellEjectDelay);
            ShellEjection();
        }

        private IEnumerator MagEjectProgress()
        {
            yield return new WaitForSeconds(effects.magEjectDelay);
            MagEjection();
        }

        private IEnumerator ReloadProgress()
        {
            var toRefill = weaponSettings.maxInClipBullets - weaponSettings.currentAmmo;

            shootProgress = false;
            reloadProgress = true;
            animator.Play("Reload");
            audioS.PlayOneShot(audioSettings.reloadAudio);

            // Eject Shell
            if (effects.ejectShellType == EjectShellType.EjectShellWhenReload)
            {
                StartCoroutine(ShellEjectProgress());
            }
            
            // Eject Mag
            StartCoroutine(MagEjectProgress());
            
            yield return new WaitForSeconds(weaponSettings.reloadTime);

            if (toRefill <= weaponSettings.reloadBullets)
            {
                weaponSettings.reloadBullets -= toRefill;
                weaponSettings.currentAmmo += toRefill;
            }
            else{
                weaponSettings.currentAmmo += weaponSettings.reloadBullets;
                weaponSettings.reloadBullets = 0;
            }

            reloadProgress = false;
            leftHand.localPosition = startPos[0];
            leftHand.localRotation = startRot[0];

            rightHand.localPosition = startPos[1];
            rightHand.localRotation = startRot[1];
        }
        
        private void FullMagAppear()
        {
            effects.currentMag.gameObject.SetActive(true);
        }
        
                
        private void ShellEjection()
        {
            if (!effects.useShellEjection) return;
            for(var i = 0; i < effects.shellCount; i++) {
                var emptyShellTransform = effects.emptyShellPosRot.transform;
                var spawnedShell = Instantiate(effects.emptyShell, emptyShellTransform.position, emptyShellTransform.rotation);
                
                var shellRb = spawnedShell.GetComponent<Rigidbody>();
                shellRb.velocity = humanoidCore.rb.velocity;
                shellRb.AddRelativeForce(effects.shellEjectPosition);
                shellRb.AddRelativeTorque(Random.Range(-100, 100), Random.Range(-100, 100), Random.Range(200, 500),
                    ForceMode.VelocityChange);
            }
        }

        private void MagEjection()
        {
            if (!effects.useMagEjection) return;
            effects.currentMag.gameObject.SetActive(false);
            var spawnedMag = Instantiate(effects.emptyMag, effects.currentMag.transform.position, effects.currentMag.transform.rotation);
            var spawnedMagRb = spawnedMag.GetComponent<Rigidbody>();
            spawnedMagRb.velocity = humanoidCore.rb.velocity;
            Invoke(nameof(FullMagAppear), effects.fullMagAppearDelay);
        }
        
        public void AimAudio()
        {
            audioS.PlayOneShot(audioSettings.aimAudio);
        }
        
        public void PutInPhysicalInventory()
        {
            Destroy(rb);
            bc.enabled = false;
            SetAwayPosition();
        }
        
        public void RemoveFromInventory()
        {
            gameObject.AddComponent<Rigidbody>();
            bc.enabled = true;
        }

        public void SetAwayPosition()
        {
            transform.localPosition = inventoryPos;
            transform.localRotation = inventoryRot;
        }
        
        public void ToggleRenderer(bool value)
        {
            mesh.SetActive(value);
            switch (value)
            {
                case true:
                    audioS.PlayOneShot(audioSettings.switchAudio);
                    break;
                case false:
                    SetAwayPosition();
                    break;
            }
        }
        
        public void MoveTo(Transform reference)
        {
            Vector3 _offset = positionSettings.currentPositioning.defaultPosition;
            Quaternion _toRot = Quaternion.identity;

            if (humanoidCore.isAiming || reloadProgress)
            {
                if (reloadProgress)
                {
                    usingLeftHand = true;
                }
                if (humanoidCore.halfSwitchingWeapons)
                {
                    _offset = positionSettings.currentPositioning.aimingPosition;
                    _toRot = positionSettings.currentPositioning.aimingRotation;
                }
            }
            else
            {
                if (!humanoidCore.crouch)
                {
                    if (humanoidCore.grounded)
                    {
                        _offset = positionSettings.currentPositioning.defaultPosition;
                    }
                    else
                    {
                        _offset = positionSettings.currentPositioning.defaultPosition;
                        _offset.y += 0.3f; 
                        _offset.z += 0.1f;
                    }
                }
                else
                {
                    _offset.z -= 0.1f;
                }
                _toRot = positionSettings.currentPositioning.defaultRotation;

            }
            if (humanoidCore.switchingWeapons && !humanoidCore.halfSwitchingWeapons)
            {
                _offset = inventoryPos;
                _toRot = inventoryRot;
            }

            _offset.z += humanoidCore.advancedSettings.bellyOffset;
            transform.localPosition = Vector3.Slerp(transform.localPosition, _offset, 6 * Time.deltaTime);
            transform.localRotation = Quaternion.Slerp(transform.localRotation, _toRot, 8 * Time.deltaTime);

        }
    }
}

