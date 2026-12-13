using UnityEngine;

namespace EchoIslands
{
    public sealed class DungeonHazard : MonoBehaviour
    {
        // Lava and void falls always send the runner back to the checkpoint.
        public bool blockable;

        void OnTriggerEnter(Collider other) { Kill(other); }
        void OnTriggerStay(Collider other) { Kill(other); }

        void Kill(Collider other)
        {
            var flow = LevelFlow.Instance;
            if (flow == null || flow.Controller == null ||
                other.GetComponentInParent<FirstPersonController>() != flow.Controller) return;
            if (blockable && flow.Controller.BlockHit()) return;
            flow.Respawn();
        }
    }
}
