using UnityEngine;
using static EchoIslands.PixelUI;

namespace EchoIslands
{
    public class GameHUD : MonoBehaviour
    {
        public MainMenu menu;
        public ToolController tools;

        int level = 1, shownSeconds = -1;
        string notice, focus, timerText;
        float noticeUntil, nextFocus;

        void Awake() => PixelUI.Load();

        public void SetLevel(int value)
        {
            level = value;
            Clear();
        }

        public void Clear()
        {
            focus = notice = null;
            nextFocus = noticeUntil = 0f;
        }

        public void Notify(string message,float seconds=1.6f)
        {
            notice = message;
            noticeUntil = Time.time+seconds;
        }

        public void ShowWin()
        {
            if (menu != null) menu.ShowVictory();
        }

        bool Hidden => (menu != null && menu.IsOpen) || LevelFlow.Instance == null || LevelFlow.Instance.InTransit;

        string LookHint()
        {
            var flow = LevelFlow.Instance;
            var pad = GravityPad.Nearby;
            if (pad != null && !pad.Ready && level != 5)
                return pad.requiredWorld == WorldKind.Dark ? "ЛКМ  Тьма" : "ЛКМ  Свет";
            if (tools == null || !tools.Aim(out var hit)) return null;
            var target = hit.collider;
            if (target.GetComponentInParent<VaultClock>() != null && !flow.ClockRunning) return "E  Запустить";
            if (target.GetComponentInParent<ToolPickup>() != null) return "E  Посох";
            var pedestal = target.GetComponentInParent<StaffPedestal>();
            if (pedestal != null && pedestal.portal != null && !pedestal.portal.HasStaff)
                return pedestal.portal.HasOrb ? "E  Оставить посох" : "Сначала сфера";
            var orb = target.GetComponentInParent<Orb>();
            if (orb != null && !orb.carried && WorldState.Instance.IsReal(orb.home)) return "E  Сфера";
            var portal = target.GetComponentInParent<PortalFrame>();
            if (portal == null || portal.IsActivated || portal.IsAbsorbing) return null;
            if (portal.HasOrb) return "Посох на пьедестал";
            return flow.CarriedOrb == null ? "Нужна сфера" : "E  Отдать сферу";
        }

        void Update()
        {
            if (Hidden || Time.time<nextFocus) return;
            nextFocus = Time.time+.075f;
            focus = LookHint();
        }

        void DrawClock(float px,Color accent)
        {
            var flow = LevelFlow.Instance;
            if (!flow.ClockRunning) return;
            int left = Mathf.CeilToInt(flow.Level5Remaining);
            if (left != shownSeconds)
            {
                shownSeconds = left;
                timerText = $"{left/60:00}:{left%60:00}";
            }
            float x = Screen.width*.5f;
            Fill(new Rect(x-24*px,6*px,48*px,17*px),Ink);
            Text(timerText,new Vector2(x,14*px),1.25f*px,left<=30 ? Gold : Cream);
            float beat = flow.BeatRemaining;
            Fill(new Rect(x-24*px,22*px,48*px*beat/LevelFlow.BeatLength,1.5f*px),
                beat <= 1.2f ? new Color(1f,.35f,.2f) : accent);
        }

        void OnGUI()
        {
            if (!Drawing || Hidden) return;
            float px = Mathf.Max(1f,Mathf.Round(Screen.height/380f));
            Color accent = WorldState.Instance.Current == WorldKind.Dark ? Ice : Gold;
            if (level == 5) DrawClock(px,accent);
            float x = Screen.width*.5f, y = Screen.height*.5f;
            Fill(new Rect(x-1.6f*px,y-1.6f*px,3.2f*px,3.2f*px),Ink);
            Fill(new Rect(x-.8f*px,y-.8f*px,1.6f*px,1.6f*px),accent);
            string prompt = Time.time<noticeUntil ? notice : focus;
            if (string.IsNullOrEmpty(prompt)) return;
            px = Mathf.Min(px,Screen.width/(prompt.Length*6f+16f));
            float width = (prompt.Length*6+12)*px;
            var area = new Rect(x-width*.5f,y*1.17f,width,16*px);
            Fill(area,Ink);
            Fill(new Rect(area.x,area.y,px,area.height),accent);
            Text(prompt,area.center,px,Cream);
        }
    }
}
