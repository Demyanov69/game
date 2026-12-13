using UnityEngine;

namespace EchoIslands
{
    public sealed class RuneButton : MonoBehaviour
    {
        public RouteSwitch panel;
        public int number;
        public string Hint => panel.Hint(number);
        public void Press() => panel.Press(number);
    }
}
