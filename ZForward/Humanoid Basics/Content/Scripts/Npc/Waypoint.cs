using System;
using UnityEngine;

namespace Humanoid_Basics.Npc
{
    [Serializable]
    public class Waypoint : MonoBehaviour
    {
        public bool isOccupied;
        public GameObject occupiedBy;
    }
}
