using UnityEngine;

namespace EchoIslands
{
    // Only the controller's actual support can fire a landing. The same test
    // works for walls, ceilings, moving platforms and newly phased-in decks.
    public abstract class LandingPad : MonoBehaviour
    {
        public abstract void Land(FirstPersonController runner);
    }
}
