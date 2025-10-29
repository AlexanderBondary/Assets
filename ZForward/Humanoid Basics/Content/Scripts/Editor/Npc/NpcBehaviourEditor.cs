using Humanoid_Basics.Editor.Helpers;
using Humanoid_Basics.Npc;
using Humanoid_Basics.Player;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Humanoid_Basics.Editor.Npc
{
    [CustomEditor(typeof(NpcBehaviour)), CanEditMultipleObjects]
    public class NpcBehaviourEditor : UnityEditor.Editor
    {
        private SerializedProperty aiType;
        private SerializedProperty agentRotationSpeed;
        private SerializedProperty waypointAi;
        private SerializedProperty targetingAi;

        private void OnEnable()
        {
            aiType = serializedObject.FindProperty("aiType");
            agentRotationSpeed = serializedObject.FindProperty("agentRotationSpeed");
            waypointAi = serializedObject.FindProperty("waypointAi");
            targetingAi = serializedObject.FindProperty("targetingAi");
        }
        
        public override void OnInspectorGUI()
        {
            var npcBehaviour = (NpcBehaviour)target;
            serializedObject.Update();
            EditorGUILayout.LabelField("Npc Behaviour", EditorStyles.boldLabel);
            EditorGUILayout.LabelField("Npc Behaviour is still in heavy development. Use with caution.", EditorStyles.boldLabel);
            EditorGUILayout.Space();

            if (npcBehaviour.targetingAi.distanceToMelee >= npcBehaviour.targetingAi.wasAttackingLostDistance|| npcBehaviour.targetingAi.wasAttackingLostDistance - npcBehaviour.targetingAi.distanceToMelee < 1f)
            {
                npcBehaviour.targetingAi.wasAttackingLostDistance = npcBehaviour.targetingAi.distanceToMelee + 1f;
            }
            
            if (npcBehaviour.targetingAi.distanceToShoot >= npcBehaviour.targetingAi.wasShootingLostDistance || npcBehaviour.targetingAi.wasShootingLostDistance - npcBehaviour.targetingAi.distanceToShoot < 3f)
            {
                npcBehaviour.targetingAi.wasShootingLostDistance = npcBehaviour.targetingAi.distanceToShoot + 3f;
            }

            EditorGUILayout.BeginVertical(GUI.skin.box);
            EditorUtilities.IconLabelField("Npc Settings", "d_NavMeshAgent Icon", EditorStyles.boldLabel);
            using (new EditorGUI.IndentLevelScope())
            {
                EditorGUILayout.Space();
                EditorGUILayout.LabelField("Starting Ai Type", EditorStyles.boldLabel);
                EditorGUILayout.PropertyField(aiType);
                EditorGUILayout.PropertyField(agentRotationSpeed);
                EditorGUILayout.Space();
                EditorUtilities.DropdownField("Waypoint Ai", "d_NavMeshData Icon", waypointAi);
                EditorUtilities.DropdownField("Targeting Ai", "d_OffMeshLink Icon", targetingAi);
            }
            EditorGUILayout.EndVertical();
            
            EditorGUILayout.Space();

            EditorGUILayout.BeginVertical(GUI.skin.box);
            EditorUtilities.IconLabelField("Preview Settings", "console.infoicon", EditorStyles.boldLabel);
            
            using (new EditorGUI.IndentLevelScope())
            { 
                EditorGUILayout.Space();
                if (Application.isPlaying)
                {
                    EditorGUILayout.LabelField("Current State: " + npcBehaviour.aiType, EditorStyles.label);
                    EditorGUILayout.LabelField("Health: " + npcBehaviour.humanoidHealth.health, EditorStyles.label);
                    EditorGUILayout.Space();
                    EditorGUILayout.LabelField("MOVEMENT", EditorStyles.boldLabel);
                    EditorGUILayout.LabelField("Moving: " + (npcBehaviour.humanoidCore.moveAxis != Vector3.zero),
                        EditorStyles.label);
                    EditorGUILayout.LabelField("Aiming: " + npcBehaviour.humanoidCore.isAiming, EditorStyles.label);
                    EditorGUILayout.LabelField("Crouch: " + npcBehaviour.humanoidCore.crouch, EditorStyles.label);
                    EditorGUILayout.LabelField("Swimming: " + npcBehaviour.humanoidCore.isSwimming, EditorStyles.label);
                    EditorGUILayout.LabelField("Climbing: " + npcBehaviour.humanoidCore.isClimbing, EditorStyles.label);
                    EditorGUILayout.Space();
                    EditorGUILayout.LabelField("SENSORS", EditorStyles.boldLabel);
                    EditorGUILayout.LabelField("Climb Hit: " + npcBehaviour.humanoidCore.hasFrontSensorHit,
                        EditorStyles.label);
                    EditorGUILayout.LabelField("Front Hit: " + npcBehaviour.humanoidCore.hasOutwardSensorHit,
                        EditorStyles.label);
                    EditorGUILayout.LabelField("Upwards Hit: " + npcBehaviour.humanoidCore.hasUpwardsSensorHit,
                        EditorStyles.label);

                    EditorGUILayout.Space();
                    EditorGUILayout.LabelField("EQUIPMENT", EditorStyles.boldLabel);
                    if (npcBehaviour.humanoidCore.equippedWeapon)
                    {
                        EditorGUILayout.LabelField(
                            "Current Weapon: " + npcBehaviour.humanoidCore.currentWeapon.weaponSettings.weapon,
                            EditorStyles.label);
                        EditorGUILayout.LabelField(
                            "Ammo: " + npcBehaviour.humanoidCore.currentWeapon.weaponSettings.currentAmmo,
                            EditorStyles.label);
                        EditorGUILayout.LabelField(
                            "Reload Ammo: " + npcBehaviour.humanoidCore.currentWeapon.weaponSettings.reloadBullets,
                            EditorStyles.label);
                        EditorGUILayout.LabelField(
                            "Damage: " + npcBehaviour.humanoidCore.currentWeapon.weaponSettings.damage,
                            EditorStyles.label);
                    }
                    else
                    {
                        EditorGUILayout.LabelField("Current Weapon: Fists", EditorStyles.label);
                    }
                }
                else
                {
                    EditorGUILayout.LabelField("Start to preview data.");
                }
            }
            
            EditorGUILayout.EndVertical();
            
            EditorGUILayout.Space();

            EditorGUILayout.LabelField("Version: " + HumanoidCore.Version, EditorStyles.miniLabel);
            
            Repaint();
            serializedObject.ApplyModifiedProperties();

        }
    }
}
