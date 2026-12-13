using UnityEngine;

namespace EchoIslands
{
    internal static class GameUI
    {
        internal static readonly Color Cream = new Color32(247,237,215,255);
        internal static readonly Color Gold = new Color32(241,186,100,255);
        internal static readonly Color Ice = new Color32(103,242,235,255);
        internal static readonly Color Ink = new Color32(20,18,19,228);
        internal static bool Drawing => Event.current.type == EventType.Repaint;
        internal static float Unit => Mathf.Min(Screen.width/182f,Screen.height/270f);
        static GUIStyle lettering;

        // Menu coordinates stay in the left third of the picture on a wide
        // screen. On narrow screens the column moves towards the centre.
        internal static Rect Box(float x,float y,float width,float height)
        {
            float s = Unit;
            float center = Mathf.Min(Screen.width*.5f,Screen.width*.074f+68*s);
            return new Rect(center+x*s,(Screen.height-270*s)*.5f+y*s,width*s,height*s);
        }

        public static void Fill(Rect area,Color color)
        {
            if (!Drawing) return;
            Color old = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(area,Texture2D.whiteTexture);
            GUI.color = old;
        }

        public static void Label(Rect area,string text,float size,Color color,
            TextAnchor align=TextAnchor.MiddleLeft,bool bold=false)
        {
            if (!Drawing) return;
            if (lettering == null)
                lettering = new GUIStyle(GUI.skin.label) { padding=new RectOffset(),wordWrap=false };
            lettering.fontSize = Mathf.Max(1,Mathf.RoundToInt(size));
            lettering.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
            lettering.normal.textColor = color;
            lettering.alignment = align;
            GUI.Label(area,text,lettering);
        }

        public static void Text(string text,Vector2 center,float size,Color color)
        {
            var area = new Rect(0,center.y-7*size,Screen.width,14*size);
            Label(area,text,8.5f*size,color,TextAnchor.MiddleCenter,true);
        }
    }
}
