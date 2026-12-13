using System.Collections;
using UnityEngine;

namespace EchoIslands
{
    // One segment per mechanism. Its parent is in the room's coordinate frame.
    // Individual stones still obey their own light/dark colliders and shaders.
    public sealed class PathReveal : MonoBehaviour
    {
        public Transform path;
        public bool IsOpen { get; private set; }

        public void Open()
        {
            if (IsOpen) return;
            IsOpen = true;
            StartCoroutine(Raise());
        }

        IEnumerator Raise()
        {
            Vector3 start = -path.InverseTransformDirection(transform.up) * .68f;
            path.localPosition = start;
            path.gameObject.SetActive(true);
            const float duration = .32f;
            for (float t = 0f; t < duration; t += Time.deltaTime)
            {
                path.localPosition = start * (1f - Mathf.SmoothStep(0f,1f,t / duration));
                yield return null;
            }
            path.localPosition = Vector3.zero;
        }

        void OnDisable()
        {
            // A sector can be hidden mid-animation by a checkpoint teleport.
            if (IsOpen && path != null) path.localPosition = Vector3.zero;
        }
    }
}
