using Humanoid_Basics.Editor.Helpers;
using Humanoid_Basics.Player;
using UnityEditor;
using UnityEngine;

namespace Humanoid_Basics.Editor.Player
{
    [CustomEditor(typeof(HumanoidRagdoll)), CanEditMultipleObjects]
    public class HumanoidRagdollEditor : UnityEditor.Editor
    {
        // References
        private SerializedProperty humanoidCore;
        
        // Advanced Settings
        private SerializedProperty advancedSettings;
        
        private void OnEnable()
        {
            humanoidCore = serializedObject.FindProperty("humanoidCore");
            
            // Advanced Settings
            advancedSettings = serializedObject.FindProperty("advancedSettings");
        }
        
        public override void OnInspectorGUI()
        {
            serializedObject.Update();

            EditorGUILayout.LabelField("Humanoid Ragdoll", EditorStyles.boldLabel);

            EditorGUILayout.Space();
            
            EditorGUILayout.BeginVertical(GUI.skin.box);
            EditorUtilities.IconLabelField("References", "FixedJoint Icon", EditorStyles.boldLabel);
            using (new EditorGUI.IndentLevelScope())
            {
                EditorGUILayout.PropertyField(humanoidCore);
            }
            EditorGUILayout.EndVertical();

            EditorGUILayout.Space();
            
            EditorGUILayout.LabelField("Ragdoll Main", EditorStyles.boldLabel);
            EditorUtilities.DropdownField("Advanced Settings", "AvatarMask Icon", advancedSettings);
            
            EditorGUILayout.Space();
            
            EditorGUILayout.LabelField("Version: " + HumanoidRagdoll.Version, EditorStyles.miniLabel);
            
            Repaint();
            serializedObject.ApplyModifiedProperties();
        }
    }
}
