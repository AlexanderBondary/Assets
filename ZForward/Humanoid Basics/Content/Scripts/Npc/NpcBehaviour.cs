using System;
using System.Linq;
using Humanoid_Basics.Player;
using UnityEngine;
using UnityEngine.AI;
using Quaternion = UnityEngine.Quaternion;
using Vector3 = UnityEngine.Vector3;

namespace Humanoid_Basics.Npc
{
    [DisallowMultipleComponent]
    public class NpcBehaviour : MonoBehaviour
    {

        
        #region Structures

        [Serializable]
        public sealed class TargetingAi
        {
            public float distanceToTrack = 50f;
            
            public float distanceToShoot = 10f;
            public float wasShootingLostDistance = 13f;
            
            public float distanceToMelee = 1.2f;
            public float wasAttackingLostDistance = 2.2f;
            
            public float checkTargetUpdateEvery = 1;
            public float checkRepathEvery = 5f;
        }

        [Serializable]
        public sealed class WaypointAi
        {
            public Waypoint nextWaypoint;
            public WaypointGroup waypoints;
        }
        
        private struct WaypointsData
        {
            public WaypointGroup waypointGroup;
            public float closestDistance;

            public WaypointsData(WaypointGroup wg, float dist)
            {
                waypointGroup = wg;
                closestDistance = dist;
            }
        }
        public enum AITarget
        {
            Idle,
            Waypoints,
            Target,
            Fleeing
        }
        
        #endregion




        
        [Header("Main Setup")]
        public HumanoidCore humanoidCore;
        public HumanoidHealth humanoidHealth;

        [Header("Waypoint  Ai")]
        public WaypointAi waypointAi = new();
        
        [Header("Targeting  Ai")]
        public TargetingAi targetingAi = new();
        
        public AITarget aiType = AITarget.Waypoints;
        public float agentRotationSpeed = 5f;
        
        // Target System
        private GameObject target;
        private HumanoidCore targetHumanoid;
        
        [Header("Development Only")]
        private Vector3 previousPosition;
        private float curSpeed;
        private Vector3 targetOldPosition = Vector3.zero;
        private float targetMovedTime;
        private float checkRepathTime;
        private const int NavMeshAreaMask = (1 << 0) | (1 << 2);
 
        // Private Vars
        private bool wasAttacking;
        private bool wasShooting;
        private float distanceToTarget;
        private NavMeshPath navMeshPath;
        private NavMeshPath lastCorrectPath;
        private int currentCorner;
        private NavMeshObstacle navMeshObstacle;

        private void Start()
        {
            if (target) SetTarget(target);
            humanoidCore = GetComponent<HumanoidCore>();
            humanoidHealth = GetComponent<HumanoidHealth>();
            humanoidCore.crouch = false;
            humanoidCore.playerFeatures.canCrouch = false;
            navMeshObstacle = humanoidCore.playerAnimator.GetComponent<NavMeshObstacle>();
            
            switch (aiType)
            {
                case AITarget.Idle:
                    break;
                case AITarget.Waypoints:
                    waypointAi.waypoints = FindClosestWaypoints();
                    SetAgentDestination(NextWaypoint());
                    break;
                case AITarget.Target:
                    SetTarget(target);
                    break;
                case AITarget.Fleeing:
                    break;
                default:
                    throw new ArgumentOutOfRangeException();
            }
        }

        private void Update()
        {
            if (humanoidCore.humanoidStatus == HumanoidCore.Status.Dead) return;

            var position = humanoidCore.playerAnimator.transform.position;
            var curMove = position - previousPosition;
            curSpeed = curMove.magnitude / Time.deltaTime;
            previousPosition = position;

            if (humanoidCore.humanoidRagdoll.Ragdolled && !humanoidHealth.isDead)
            {
                humanoidCore.SetStand();
                return;
            }

            // AI
            switch (aiType)
            {
                case AITarget.Idle:
                    break;
                case AITarget.Waypoints:
                    WaypointAI();
                    break;
                case AITarget.Target:
                    HuntTarget();
                    break;
                case AITarget.Fleeing:
                    break;
                default:
                    throw new ArgumentOutOfRangeException();
            }

        }

        private void LateUpdate()
        {

            if (humanoidCore.isAiming)
            {
                var rotation = target.transform.position - humanoidCore.transformToRotate.position;
                // rotation.y = 0;
                humanoidCore.aimRotationAux = Quaternion.LookRotation(rotation);


                // Ik Head Look At Position
                if (humanoidCore.playerFeatures.canMeleeAttack && !humanoidCore.equippedWeapon)
                {
                    humanoidCore.ikControl.lookAtPosition = humanoidCore.ikControl.head.position + humanoidCore.playerAnimator.transform.forward * 
                        humanoidCore.advancedSettings.meleeAimOffset;
                }
                else
                {
                    humanoidCore.ikControl.lookAtPosition = humanoidCore.ikControl.head.position + rotation;
                }
                RotateTowards(target.transform.position);
            }
            else
            {
                humanoidCore.aimRotationAux = humanoidCore.transformToRotate.rotation;

                if (target && targetHumanoid)
                {
                    humanoidCore.ikControl.lookAtPosition = humanoidCore.ikControl.head.position + humanoidCore.transformToRotate.forward;
                }
                else
                {
                    humanoidCore.ikControl.lookAtPosition = humanoidCore.ikControl.head.position + humanoidCore.playerAnimator.transform.forward;
                }
            }

        }

        #region Hunt AI

        /**
         * HUNT AI
         * Used for hunting down the target.
         */
        
        /**
         * Set the current Npc target
         */
        public void SetTarget(GameObject t)
        {
            if (t == target) return;
            target = t;

            if (target)
            {
                targetHumanoid = target.GetComponentInParent<HumanoidCore>();
                aiType = AITarget.Target;
                humanoidCore.isRunning = true;
                SetNavMeshPath(null);
                SetAgentDestination(target.transform.position);
            }
            else 
            { 
                aiType = AITarget.Waypoints;
                SetAgentDestination(NextWaypoint());
            }
        }
        
        /**
         * Get the current Npc target
         */
        public GameObject GetTarget()
        {
            return target;
        }

        /**
         * Can the Npc Fight!
         */
        private bool CanFight()
        {
            return !humanoidCore.isSwimming || !humanoidCore.isClimbing;
        }

        /**
         * Npc Equipment Mechanics
         */
        private void ProcessEquipmentMechanics()
        {
            // Can we use an Item from inventory
            if (humanoidCore.humanoidInventory.weapons.Count > 0 && !humanoidCore.equippedWeapon && CanFight() && (!humanoidCore.isAttacking || !humanoidCore.switchingWeapons))
            {
                var weapon = humanoidCore.humanoidInventory.weapons[0];
                if (weapon.weaponSettings.currentAmmo <= 0 &&
                    weapon.weaponSettings.reloadBullets <= 0)
                {
                    // We can not Equip Weapon
                }
                else
                {
                    // Equip Weapon
                    humanoidCore.SwitchWeapon(0);
                }
            }
        }

        /**
         * Npc Shooting Mechanics
         */
        private void ProcessShootMechanics()
        {
            // Shoot Mechanics
            if (distanceToTarget < (wasShooting?targetingAi.wasShootingLostDistance:targetingAi.distanceToShoot) && humanoidCore.equippedWeapon && CanFight())
            {
                
                // if (!humanoidCore.isAiming)
                humanoidCore.SetAim(true);

                // Check for Ammo. Humanoids Automatically Reload.
                if (humanoidCore.currentWeapon.weaponSettings.currentAmmo <= 0 && humanoidCore.currentWeapon.weaponSettings.reloadBullets <= 0)
                {
                    // Remove Weapon
                    if (humanoidCore.equippedWeapon)
                    {
                        wasShooting = false;
                        humanoidCore.SetAim(false);
                        humanoidCore.EquipWeaponToggle();
                        return;
                    }
                }

                wasShooting = true;
                humanoidCore.UseWeapon();
                SetNavMeshPath(null);
                humanoidCore.moveAxis = Vector3.zero;
                humanoidCore.SetYAxis(0);
            }

            if (wasShooting && distanceToTarget >= targetingAi.wasShootingLostDistance)
            {
                wasShooting = false;
                if (humanoidCore.isAiming) humanoidCore.SetAim(false);
            }
        }
        
        private void ProcessMeleeMechanics()
        {
            if (wasShooting) return;
            if (distanceToTarget < (wasAttacking?targetingAi.wasAttackingLostDistance:targetingAi.distanceToMelee) && !humanoidCore.equippedWeapon && CanFight())
            {
                humanoidCore.SetAim(true);
                wasAttacking = true;
                humanoidCore.UseWeapon();
                SetNavMeshPath(null);
                humanoidCore.moveAxis = Vector3.zero;
                humanoidCore.SetYAxis(0);
            }
            
            if (wasAttacking && distanceToTarget >= targetingAi.wasAttackingLostDistance)
            {
                wasAttacking = false;
                if (humanoidCore.isAiming) humanoidCore.SetAim(false);
            }
        }
        
        private void HuntTarget()
        {
            if (!target)
            {
                aiType = AITarget.Waypoints;
                SetTarget(null);
                return;
            }

            if (target && targetHumanoid.humanoidStatus == HumanoidCore.Status.Dead)
            {
                aiType = AITarget.Waypoints;
                SetTarget(null);
                return;
            }

            if (humanoidCore.humanoidRagdoll.Ragdolled) return;
 
            distanceToTarget = Vector3.Distance(humanoidCore.playerAnimator.transform.position, target.transform.position);
            
            if (distanceToTarget >= targetingAi.distanceToTrack)
            {
                // Lose interest in Target.
                target = null;
                aiType = AITarget.Waypoints;
                return;
            }

            // Equipment
            ProcessEquipmentMechanics();
            
            // Shoot Mechanics 
            ProcessShootMechanics();
            
            // Melee
            ProcessMeleeMechanics();
            
            // Set some basics
            if (!humanoidCore.isRunning) humanoidCore.isRunning = true;
            if (humanoidCore.moveAxis != Vector3.zero)
            {
                if (humanoidCore.isAiming && (!wasAttacking || !wasShooting) && !humanoidCore.currentWeapon.shootProgress)
                {
                    humanoidCore.SetAim(false);
                }
            }
            
            // Process Movement AI
            ProcessHuntMovement();
        }
        
        private void ProcessHuntMovement()
        {
            if (humanoidCore.isAttacking || ((humanoidCore.currentWeapon && humanoidCore.currentWeapon.shootProgress) || humanoidCore.isClimbing || (humanoidCore.isAiming && humanoidCore.equippedWeapon)))
            {
                humanoidCore.moveAxis = Vector3.zero;
            }
            else
            {
                if (!AtNavMeshPathEnd())
                {
                    
                    if (navMeshPath != null && navMeshPath.corners.Length > 0)
                    {
                        
                        // Update the target position if he has moved...
                        targetMovedTime += Time.deltaTime;
                        if (targetMovedTime >= targetingAi.checkTargetUpdateEvery)
                        {
                            var position = target.transform.position;
                            if (position != targetOldPosition)
                            {
                                SetNavMeshPath(null);
                                SetAgentDestination(position, false);
                                targetOldPosition = position;
                            }
                            targetMovedTime = 0;
                        }
                        
                        navMeshObstacle.enabled = true;
                        ProcessNpcPath();
                    }
                    else 
                    {
                        navMeshObstacle.enabled = false;
                        SetAgentDestination(target.transform.position, false);
                    }

                }
                else
                {
                    // navMeshObstacle.enabled = false;
                    // SetAgentDestination(target.transform.position);
                    // humanoidCore.moveAxis = Vector3.zero;
                }
            }

            // Control The Humanoid
            humanoidCore.SetYAxis(humanoidCore.moveAxis != Vector3.zero ? 1 : 0);
        }
        
        #endregion

        private WaypointGroup FindClosestWaypoints()
        {
            var waypointData = (from w in FindObjectsOfType<WaypointGroup>()
                                         select new WaypointsData(w, 0)).ToArray();
    
            for (var i = 0; i < waypointData.Length; i++)
            {
                float distance = 0;
    
                foreach (var point in waypointData[i].waypointGroup.waypoints)
                {
                    float newDistance;
    
                    if ((newDistance = Vector3.Distance(transform.position, point.transform.position)) < distance || distance == 0)
                    {
                        distance = newDistance;
                    }
                }
    
                waypointData[i].closestDistance = distance;
            }
    
            return waypointData.OrderBy(x => x.closestDistance).FirstOrDefault().waypointGroup;
        }

        private void WaypointAI()
        {
            if (humanoidCore.humanoidRagdoll.Ragdolled)
            {
                aiType = AITarget.Idle;
            }
            
            if (humanoidCore.isAiming)
            {
                humanoidCore.SetAim(true);
            }
            
            if (!AtNavMeshPathEnd())
            {
                
                if (navMeshPath != null && navMeshPath.corners.Length > 0)
                {
                    navMeshObstacle.enabled = true;
                    ProcessNpcPath();
                }
                else 
                {
                    navMeshObstacle.enabled = false;
                    SetAgentDestination(NextWaypoint());
                }
            }
            else
            {
                navMeshObstacle.enabled = false;
                SetAgentDestination(NextWaypoint());
            } 
            
            // Control The Humanoid
            humanoidCore.SetYAxis(humanoidCore.moveAxis != Vector3.zero ? 1 : 0);
        }

        private void SetNavMeshPath(NavMeshPath path)
        {
            currentCorner = 0;
            navMeshPath = path;
            lastCorrectPath = path;
        }

        private void OnDrawGizmos()
        {
            Vector3 posToDetect = humanoidCore.transformToRotate.position + (humanoidCore.transformToRotate.up * 1f ) + (humanoidCore.transformToRotate.forward * 1f); 
            Gizmos.DrawSphere(posToDetect, 0.5f);
        }

        private void ProcessNpcPath()
        {
            if (navMeshPath == null) return;
            // This is move of a fallback for a stuck path
            // 5s is okay
            checkRepathTime += Time.deltaTime;
            if (checkRepathTime >= targetingAi.checkRepathEvery)
            {
                SetNavMeshPath(null);
                SetAgentDestination(aiType == AITarget.Waypoints
                    ? waypointAi.nextWaypoint.transform.position
                    : target.transform.position);
                checkRepathTime = 0;
                return;
            }
            
            if (!AtNavMeshPathCorner())
            {
                if (humanoidCore.isClimbing)
                {
                    humanoidCore.moveAxis = Vector3.zero;
                    humanoidCore.SetYAxis(humanoidCore.moveAxis.y);
                    return;
                }
                
                var baseTransform = humanoidCore.playerAnimator.transform;
                var baseTransformUp = baseTransform.up;
                var baseSensorPosition = baseTransform.position;
                
                // Front Sensor (Jump Sensor)
                var frontSensorStart = baseSensorPosition + humanoidCore.transformToRotate.forward * 0.55f + humanoidCore.transformToRotate.up * (3.1f * HumanoidCore.CharacterHeight);
                Debug.DrawLine(frontSensorStart, frontSensorStart + -baseTransformUp, Color.yellow);
                var hasFrontSensorHit = Physics.Raycast(frontSensorStart, -baseTransformUp, out var frontSensorHit, 1f);
                if (hasFrontSensorHit)
                {
                    var hit = frontSensorHit;
                    var dist = hit.point.y - humanoidCore.playerAnimator.transform.position.y;
                    if (hit.collider.CompareTag("Climbable"))
                    {
                        if (dist is > 1.0f and < 15.8f)
                        {
                            humanoidCore.moveAxis = Vector3.zero;
                            humanoidCore.SetYAxis(humanoidCore.moveAxis.y);
                            humanoidCore.Jump();
                            currentCorner++;
                            return;
                        }
                    }
                }
                else
                {
                    if (humanoidCore.SomethingInFront() && curSpeed <= 0)
                    {
                        navMeshObstacle.enabled = false;
                        if (aiType == AITarget.Waypoints)
                        {
                            SetAgentDestination(NextWaypoint());

                        }
                        else
                        {
                            SetAgentDestination(target.transform.position);

                        }
                    }

                }

                RotateTowards(navMeshPath.corners[currentCorner]);
                humanoidCore.moveAxis = humanoidCore.playerAnimator.transform.forward;
            }
            else
            {
                currentCorner++;
                humanoidCore.moveAxis = Vector3.zero;
            }
        }
        
        private bool AtNavMeshPathCorner()
        {
            if (navMeshPath == null || navMeshPath.corners.Length <= 0) return false;
            var distance = Vector3.Distance(humanoidCore.playerAnimator.transform.position, navMeshPath.corners[currentCorner]);
            var maxDistanceCheck = 0.2f;
            if (humanoidCore.isSwimming)
            {
                maxDistanceCheck = 0.5f;
            }
            return distance <= maxDistanceCheck;
        }

        public void SetAgentDestination(Vector3? destination, bool useLastCorrectPath = true)
        {
            if (destination == null) return;
            var path = new NavMeshPath();
            var dest = destination.Value;

            navMeshObstacle.enabled = false;
            
            if (NavMesh.CalculatePath(humanoidCore.playerAnimator.transform.position, dest, NavMeshAreaMask, path))
            {
                SetNavMeshPath(path.status != NavMeshPathStatus.PathInvalid ? path : null);
            }
            else
            {
                if (useLastCorrectPath)
                {
                    SetNavMeshPath(lastCorrectPath);
                }
            }
            
        }

        private bool IsPathPossible(Vector3 path)
        {
            var meshPath = new NavMeshPath();
            NavMesh.CalculatePath(humanoidCore.playerAnimator.transform.position, path, NavMeshAreaMask, meshPath);
            return meshPath.status != NavMeshPathStatus.PathPartial && meshPath.status != NavMeshPathStatus.PathInvalid;
        }

        private Vector3? NextWaypoint()
        {
            if (waypointAi.waypoints && waypointAi.waypoints.waypoints.Count > 1)
            {
                var possibleWaypoints = waypointAi.waypoints.waypoints.Where(x => (!x.isOccupied|| x.isOccupied && x.occupiedBy == gameObject) && IsPathPossible(x.transform.position)).OrderBy(x => x.gameObject.name).ToList();
                if (possibleWaypoints.Count > 0)
                {
                    if (waypointAi.nextWaypoint)
                    {
                        waypointAi.nextWaypoint.isOccupied = false;
                        waypointAi.nextWaypoint.occupiedBy = null;
                    }

                    var next = waypointAi.nextWaypoint != null
                        ? possibleWaypoints.IndexOf(waypointAi.nextWaypoint) == possibleWaypoints.Count - 1
                            ? 0
                            : possibleWaypoints.IndexOf(waypointAi.nextWaypoint) + 1
                        : 0;

                    waypointAi.nextWaypoint = possibleWaypoints[next];
                    waypointAi.nextWaypoint.isOccupied = true;
                    waypointAi.nextWaypoint.occupiedBy = gameObject;
                    
                    return waypointAi.nextWaypoint.transform.position;
                }
            }
            return null;
        }
        
        private bool AtNavMeshPathEnd()
        {
            if (navMeshPath == null || navMeshPath.corners.Length <= 0) return false;
            var distance = Vector3.Distance(humanoidCore.playerAnimator.transform.position, navMeshPath.corners[^1]);
            var maxDistanceCheck = 0.2f;
            if (humanoidCore.isSwimming)
            {
                maxDistanceCheck = 0.5f;
            }
            return distance <= maxDistanceCheck;
        }

        private void RotateTowards(Vector3 vector)
        {
            // Rotate transform towards target
            var direction = (vector - humanoidCore.playerAnimator.transform.position).normalized;
            var lookRotation = Quaternion.LookRotation(new Vector3(direction.x, 0, direction.z));
            humanoidCore.playerAnimator.transform.rotation = Quaternion.SlerpUnclamped(humanoidCore.playerAnimator.transform.rotation, lookRotation, Time.deltaTime * agentRotationSpeed);
        }

    }
}
