using Humanoid_Basics.Editor.Helpers;
using Humanoid_Basics.Player;
using Humanoid_Basics.Weapon;
using UnityEditor;
using UnityEngine;

namespace Humanoid_Basics.Editor.Player
{
    [CustomEditor(typeof(WeaponBase)), CanEditMultipleObjects]
    public class WeaponBaseEditor : UnityEditor.Editor
    {
        // References
        private SerializedProperty humanoidCore;

        // Weapon Settings
        private SerializedProperty weaponSettings;        
        
        // Position Settings
        private SerializedProperty positionSettings;    
        
        // Special Effects
        private SerializedProperty effects;    
        
        // Audio Effects
        private SerializedProperty audioSettings;    
        
        // Extras
        private SerializedProperty extras;
        
        private void OnEnable()
        {
            humanoidCore = serializedObject.FindProperty("humanoidCore");
            weaponSettings = serializedObject.FindProperty("weaponSettings");
            positionSettings = serializedObject.FindProperty("positionSettings");
            effects = serializedObject.FindProperty("effects");
            audioSettings = serializedObject.FindProperty("audioSettings");
            extras = serializedObject.FindProperty("extras");
        }
        
        public override void OnInspectorGUI()
        {
            serializedObject.Update();

            EditorGUILayout.LabelField("Weapon Base", EditorStyles.boldLabel);

            EditorGUILayout.Space();
            
            EditorGUILayout.BeginVertical(GUI.skin.box);
            EditorUtilities.IconLabelField("References", "FixedJoint Icon", EditorStyles.boldLabel);
            using (new EditorGUI.IndentLevelScope())
            {
                EditorGUILayout.PropertyField(humanoidCore);
            }
            EditorGUILayout.EndVertical();
            
            EditorGUILayout.Space();

            EditorGUILayout.BeginVertical(GUI.skin.box);
            EditorUtilities.IconLabelField("Core Settings", "BodyPartPicker", EditorStyles.boldLabel);
            using (new EditorGUI.IndentLevelScope())
            {
                EditorUtilities.DropdownField("Weapon Settings", "AvatarMask Icon", weaponSettings);
                EditorUtilities.DropdownField("Position Settings", "AvatarMask Icon", positionSettings);
                EditorUtilities.DropdownField("Weapon Effects", "AvatarMask Icon", effects);
                EditorUtilities.DropdownField("Audio Effects", "AvatarMask Icon", audioSettings);
                EditorUtilities.DropdownField("Extras", "AvatarMask Icon", extras);
            }
            EditorGUILayout.EndVertical();

            EditorGUILayout.Space();
            
            EditorGUILayout.LabelField("Version: " + HumanoidHealth.Version, EditorStyles.miniLabel);
            
            Repaint();
            serializedObject.ApplyModifiedProperties();
        }
    }
}
 