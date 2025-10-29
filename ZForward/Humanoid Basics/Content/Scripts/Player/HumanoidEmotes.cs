using System;
using System.Collections.Generic;
using UnityEngine;

namespace Humanoid_Basics.Player
{
    public class HumanoidEmotes : MonoBehaviour
    {
        private HumanoidCore humanoidCore;
    
        public List<EmoteAnimation> animationList;
        
        [Serializable]
        public sealed class EmoteAnimation
        {
            public int id;
            public string name;
            public float animLength;
        }

        private bool isEmoting;
        private float emoteLastPlayed = 0f;
        private float blendLayer;
        private float currentBlend;
        
        // Start is called before the first frame update
        private void Start()
        {
            humanoidCore = GetComponent<HumanoidCore>();
        }

        private bool CanPlayEmote()
        {
            if (emoteLastPlayed > Time.time) return false;
            if (humanoidCore.equippedWeapon) return false;
            if (isEmoting) return false;
            return true;
        }

        public void PlayEmote(int id)
        {
            Debug.Log("Play Emote");
            if (!CanPlayEmote()) return;
            Debug.Log("Play Emote Can Play");
            isEmoting = true;
            blendLayer = 0.9f;
            humanoidCore.playerAnimator.Play(animationList[id].name);
            emoteLastPlayed = Time.time + animationList[id].animLength;
        }

        private void Update()
        {
            if (emoteLastPlayed <= Time.time && isEmoting)
            {
                isEmoting = false;
                blendLayer = 0;
            }

            var currentLayerWeight = humanoidCore.playerAnimator.GetLayerWeight(1);

            if (isEmoting && currentLayerWeight < 1)
            {
                currentBlend = Mathf.Lerp(humanoidCore.playerAnimator.GetLayerWeight(1), blendLayer,
                    2f * Time.deltaTime);
            } else if (!isEmoting && currentLayerWeight > 0)
            {
                currentBlend = Mathf.Lerp(humanoidCore.playerAnimator.GetLayerWeight(1), blendLayer,
                    2f * Time.deltaTime);
            }

            humanoidCore.playerAnimator.SetLayerWeight(1, currentBlend);
        }

        public void OnEnable()
        {
            Reseed();
        }

        private void OnValidate()
        {
            Reseed();
        }

        private void OnDisable()
        {
            Reseed();
        }

        private void Reseed()
        {
            foreach (var x in animationList)
            {
                x.id = animationList.IndexOf(x);
            }
        }
    }
}
