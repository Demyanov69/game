using System.Collections;
using UnityEngine;

namespace EchoIslands
{
    public sealed class RouteSwitch : LandingPad
    {
        public PathReveal reveal;
        public Transform mechanism;
        public WorldPresence nextWorld;
        public Renderer[] buttons;
        public Material ready, lit;
        public bool twoWorlds;
        int progress;
        bool HasButtons => buttons != null && buttons.Length > 0;

        static readonly string[] Numerals = { "I", "II", "III" };
        static readonly int[] Trials = { 2, 0, 1 };
        static readonly int[] Temple = { 1, 2, 0 };
        int Next => (twoWorlds ? Temple : Trials)[progress];
        WorldKind Required => progress == 1 ? WorldKind.Dark : WorldKind.Light;
        string Sequence => twoWorlds ? "II → III → I" : "III → I → II";

        public override void Land(FirstPersonController runner)
        {
            if (reveal.IsOpen) return;
            if (!HasButtons)
            {
                Unlock();
                return;
            }
            LevelFlow.Instance.Notify("Порядок рун   " + Sequence + "\nНаведите прицел на кнопку и нажмите E.", 4.5f);
        }

        public string Hint(int number)
        {
            if (reveal.IsOpen) return null;
            string world = twoWorlds ? Required == WorldKind.Light ? "   ·   свет" : "   ·   тьма" : "";
            return $"E — {Numerals[number]}     |     {Sequence}\nСледующая руна   {Numerals[Next]}{world}";
        }

        public void Press(int number)
        {
            if (reveal.IsOpen || !HasButtons) return;
            var flow = LevelFlow.Instance;
            if (flow == null || !flow.HasBegun || flow.Controller == null ||
                flow.Controller.IsTurningGravity || Time.timeScale <= 0f) return;
            var state = WorldState.Instance;
            if (twoWorlds && (state == null || state.Current != Required || state.Target != Required))
            {
                flow.Notify(Required == WorldKind.Light ? "ЛКМ — нужен светлый мир" : "ЛКМ — нужен тёмный мир",1.6f);
                return;
            }

            if (number != Next)
            {
                for (int i = 0; i < progress; i++) SetButton((twoWorlds ? Temple : Trials)[i],false);
                progress = 0;
                flow.Notify("Неверная руна. Сначала   " + Sequence,2.1f);
                return;
            }

            SetButton(number,true);
            if (++progress == 3) Unlock();
            else flow.Notify($"Руна принята   ·   {progress} / 3",1.2f);
        }

        void SetButton(int number, bool pressed)
        {
            var key = buttons[number];
            key.sharedMaterial = pressed ? lit : ready;
            key.transform.localPosition += Vector3.forward * (pressed ? .065f : -.065f);
        }

        void Unlock()
        {
            reveal.Open();
            StartCoroutine(Depress());
            var flow = LevelFlow.Instance;
            var state = WorldState.Instance;
            bool nextDark = nextWorld == WorldPresence.Dark;
            bool wait = nextWorld != WorldPresence.Both && state != null &&
                        nextDark != (state.Target == WorldKind.Dark);
            string message = HasButtons ? "Замок открыт!" : "Путь открыт!";
            if (wait)
            {
                if (flow.ClockRunning) message += " Дождитесь удара часов.";
                else message += nextDark ? " ЛКМ — в тёмный мир." : " ЛКМ — в светлый мир.";
            }
            flow.Notify(message,2.1f);
        }

        IEnumerator Depress()
        {
            var start = mechanism.localPosition;
            if (HasButtons)
                foreach (var collider in mechanism.GetComponentsInChildren<Collider>()) collider.enabled = false;
            for (float t=0f; t<.32f; t+=Time.deltaTime)
            {
                float amount = Mathf.SmoothStep(0f,1f,t/.32f);
                if (HasButtons) mechanism.localScale = new Vector3(1f,1f-.995f*amount,1f);
                else mechanism.localPosition = start - Vector3.up * (.055f*amount);
                yield return null;
            }
            Finish();
        }

        void Finish()
        {
            if (HasButtons) mechanism.gameObject.SetActive(false);
            else mechanism.localPosition = new Vector3(0f,.01f,0f);
        }

        void OnDisable()
        {
            if (reveal != null && reveal.IsOpen && mechanism != null) Finish();
        }
    }
}
