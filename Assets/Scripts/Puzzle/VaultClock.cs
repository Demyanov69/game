using UnityEngine;

namespace EchoIslands
{
    // The timer lives in LevelFlow so disabling the starting room cannot pause the run.
    public sealed class VaultClock : MonoBehaviour
    {
        public GameObject gate;
        public Transform hand;

        public void Activate()
        {
            if (LevelFlow.Instance != null) LevelFlow.Instance.StartClock(this);
        }

        public void Unlock() => gate.SetActive(false);

        void Update()
        {
            var flow = LevelFlow.Instance;
            if (flow != null && flow.ClockRunning)
                hand.localRotation = Quaternion.Euler(0,0,360f*(flow.BeatRemaining/LevelFlow.BeatLength - 1f));
        }
    }
}
