using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;

namespace Humanoid_Basics.Player
{
    public class HumanoidRagdoll : MonoBehaviour
    {
        //Possible states of the ragdoll
        public enum RagdollState
        {
            Animated,    //Mecanim is fully in control
            Ragdolled,   //Mecanim turned off, physics controls the ragdoll
            BlendToAnim  //Mecanim in control, but LateUpdate() is used to partially blend in the last ragdolled pose
        }

        public const string Version = "1.2.0";

        [FormerlySerializedAs("pB")] public HumanoidCore humanoidCore;
        public GameObject ragdollObject;

        [Header("Advanced Settings")]
        public AdvancedSettings advancedSettings = new AdvancedSettings();

        //The current state
        public RagdollState state = RagdollState.Animated;

        //Declare a list of body parts, initialized in Start()
        public List<BodyPart> bodyParts = new List<BodyPart>();

        //Declare an Animator member variable, initialized in Start to point to this gameobject Animator component.
        Animator anim;
        private Component[] components;

        // Additional vectors for storing the pose the ragdoll ended up in.
        Vector3 ragdolledHipPosition, ragdolledHeadPosition, ragdolledFeetPosition;

        //A helper variable to store the time when we transitioned from ragdolled to blendToAnim state
        float ragdollingEndTime = -100;
        private Component[] rigidBodyComponents;

        //public property that can be set to toggle between ragdolled and animated character
        public bool Ragdolled
        {
            get => state != RagdollState.Animated;
            set
            {
                if (value)
                {
                    if (state != RagdollState.Animated) return;
                    //Transition from animated to ragdolled
                    SetKinematic(false); //allow the ragdoll RigidBodies to react to the environment
                    anim.enabled = false; //disable animation
                    state = RagdollState.Ragdolled;
                }
                else
                {
                    if (state != RagdollState.Ragdolled) return;
                    //Transition from ragdolled to animated through the blendToAnim state
                    SetKinematic(true); //disable gravity etc.
                    ragdollingEndTime = Time.time; //store the state change time
                    anim.enabled = true; //enable animation
                    state = RagdollState.BlendToAnim;

                    //Store the ragdolled position for blending
                    foreach (var b in bodyParts)
                    {
                        b.storedRotation = b.transform.rotation;
                        b.storedPosition = b.transform.position;
                    }

                    // Remember some key positions
                    ragdolledFeetPosition = 0.5f * (anim.GetBoneTransform(HumanBodyBones.LeftFoot).position + anim.GetBoneTransform(HumanBodyBones.RightFoot).position);
                    ragdolledHeadPosition = anim.GetBoneTransform(HumanBodyBones.Head).position;
                    ragdolledHipPosition = anim.GetBoneTransform(HumanBodyBones.Hips).position;

                    var aimHelperForward = humanoidCore.aimHelper.forward;

                    // Initiate the get up animation
                    // hips forward vector pointing upwards, initiate the get up from back animation
                    if (humanoidCore.isSwimming)
                    {
                        //anim.Play("")
                    }
                    else
                    {
                        anim.Play(!Physics.SphereCast(humanoidCore.aimHelperSpine.position - aimHelperForward, 0.5f,
                            aimHelperForward - Vector3.up * 0.2f, out _, 5) 
                            ? "Get Up Back"
                            : "Get Up Front");
                    }

                }
            }
        }

        // Initialization, first frame of game
        private void Start()
        {
            ragdollObject = humanoidCore.transformToRotate.gameObject;
            //Get an array of components that are of type Rigidbody
            rigidBodyComponents = ragdollObject.GetComponentsInChildren(typeof(Rigidbody));
            
            //Set all RigidBodies to kinematic so that they can be controlled with Mecanim
            //and there will be no glitches when transitioning to a ragdoll
            SetKinematic(true);

            //Find all the transforms in the character, assuming that this script is attached to the root
            components = ragdollObject.GetComponentsInChildren(typeof(Transform));

            //For each of the transforms, create a BodyPart instance and store the transform 
            foreach (Component c in components)
            {
                if (c.GetComponent<Rigidbody>() != null)
                {
                    BodyPart bodyPart = new BodyPart();
                    bodyPart.transform = c as Transform;
                    bodyParts.Add(bodyPart);
                }
            }
            // _components = null;
            //Store the Animator component
            anim = ragdollObject.GetComponent<Animator>();
            
        }

        private void LateUpdate()
        {
            //Clear the get up animation controls so that we don't end up repeating the animations indefinitely

            //Blending from ragdoll back to animated
            if (state == RagdollState.BlendToAnim)
            {
                if (Time.time <= ragdollingEndTime + advancedSettings.ragdollGetUpTime)
                {
                    //If we are waiting for Mecanim to start playing the get up animations, update the root of the mecanim
                    //character to the best match with the ragdoll
                    Vector3 animatedToRagdolled = ragdolledHipPosition - anim.GetBoneTransform(HumanBodyBones.Hips).position;
                    Vector3 newRootPosition = ragdollObject.transform.position + animatedToRagdolled;

                    //Now cast a ray from the computed position downwards and find the highest hit that does not belong to the character 
                    RaycastHit[] hits = Physics.RaycastAll(new Ray(newRootPosition, Vector3.down));
                    newRootPosition.y = 0;
                    foreach (RaycastHit hit in hits)
                    {
                        if (!hit.transform.IsChildOf(ragdollObject.transform))
                        {
                            newRootPosition.y = Mathf.Max(newRootPosition.y, hit.point.y);
                        }
                    }
                    ragdollObject.transform.position = newRootPosition;

                    //Get body orientation in ground plane for both the ragdolled pose and the animated get up pose
                    Vector3 ragdolledDirection = ragdolledHeadPosition - ragdolledFeetPosition;
                    ragdolledDirection.y = 0;

                    Vector3 meanFeetPosition = 0.5f * (anim.GetBoneTransform(HumanBodyBones.LeftFoot).position + anim.GetBoneTransform(HumanBodyBones.RightFoot).position);
                    Vector3 animatedDirection = anim.GetBoneTransform(HumanBodyBones.Head).position - meanFeetPosition;
                    animatedDirection.y = 0;

                    //Try to match the rotations. Note that we can only rotate around Y axis, as the animated characted must stay upright,
                    //hence setting the y components of the vectors to zero. 
                    ragdollObject.transform.rotation *= Quaternion.FromToRotation(animatedDirection.normalized, ragdolledDirection.normalized);
                }
                //compute the ragdoll blend amount in the range 0...1
                float ragdollBlendAmount = 1f - (Time.time - ragdollingEndTime - advancedSettings.ragdollGetUpTime) / advancedSettings.ragdollBlendTime;
                ragdollBlendAmount = Mathf.Clamp01(ragdollBlendAmount);

                //In LateUpdate(), Mecanim has already updated the body pose according to the animations. 
                //To enable smooth transitioning from a ragdoll to animation, we lerp the position of the hips 
                //and slerp all the rotations towards the ones stored when ending the ragdolling
                foreach (BodyPart b in bodyParts)
                {
                    if (b.transform != ragdollObject.transform)
                    {
                        if (b.transform == anim.GetBoneTransform(HumanBodyBones.Hips))
                            b.transform.position = Vector3.Lerp(b.transform.position, b.storedPosition, ragdollBlendAmount);
                        
                        //rotation is interpolated for all body parts
                        b.transform.rotation = Quaternion.Lerp(b.transform.rotation, b.storedRotation, ragdollBlendAmount);
                    }
                }

                humanoidCore.rb.velocity = Vector3.zero;
                humanoidCore.rb.isKinematic = false;
                humanoidCore.rb.useGravity = true;
                if (ragdollBlendAmount == 0)
                {
                    state = RagdollState.Animated;
                }
            }
        }

        //A helper function to set the isKinematc property of all RigidBodies in the children of the 
        //game object that this script is attached to
        private void SetKinematic(bool newValue)
        {
            // For each of the components in the array, treat the component as a Rigidbody and set its isKinematic property
            foreach (var c in rigidBodyComponents)
            {
                if (c.transform == ragdollObject.transform) continue;
                ((Rigidbody)c).isKinematic = newValue;
            }
        }

        [Serializable]
        public sealed class AdvancedSettings
        {
            public float ragdollBlendTime = 0.6f;  // Previous Default 0.3f
            public float ragdollGetUpTime = 0.15f; // Previous Default 0.05f
        }

        // Declare a class that will hold useful information for each body part
        [Serializable]
        public class BodyPart
        {
            public Transform transform;
            public Vector3 storedPosition;
            public Quaternion storedRotation;
        }
    }
}
