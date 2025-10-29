using UnityEngine;

namespace Humanoid_Basics.Core
{
    
    public class WaterController : MonoBehaviour
    {
        public GameObject waterNavMesh;
        private float waterNavMeshY = -1.251f;
        
        // Start is called before the first frame update
        private void Start()
        {
            waterNavMesh.SetActive(false);
        }
        
    }
}
