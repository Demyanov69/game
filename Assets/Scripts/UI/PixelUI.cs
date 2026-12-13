using UnityEngine;

namespace EchoIslands
{
    // One point-sampled atlas. Coordinates start at the upper left of each sprite.
    // Text uses the same pixel grid on every platform, including Cyrillic.
    internal static class PixelUI
    {
        const string Glyphs = "АБВГДЕЖЗИЙКЛМНОПРСТУФХЦЧШЩЪЫЬЭЮЯабвгдежзийклмнопрстуфхцчшщъыьэюяёEVSync0123456789:.-?%+·!";
        static Texture2D atlas;
        internal static readonly Color Cream = new Color32(255,244,215,255);
        internal static readonly Color Gold = new Color32(255,194,101,255);
        internal static readonly Color Ice = new Color32(103,242,235,255);
        internal static readonly Color Ink = new Color32(23,14,24,235);
        internal static bool Drawing => Event.current.type == EventType.Repaint;
        internal static float Unit => Mathf.Min(Screen.width/224f,Screen.height/270f);

        public static void Load()
        {
            if (atlas == null) atlas = Resources.Load<Texture2D>("EchoMenu/Relics");
        }

        public static Rect Box(float x,float y,float width,float height)
        {
            float s = Unit;
            return new Rect(Screen.width*.5f+x*s, (Screen.height-270*s)*.5f+y*s, width*s, height*s);
        }

        public static void Fill(Rect area,Color color)
        {
            if (!Drawing) return;
            Color old = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(area,Texture2D.whiteTexture);
            GUI.color = old;
        }

        public static void Sprite(Rect area,int x,int y,int w,int h)
        {
            if (!Drawing) return;
            GUI.DrawTextureWithTexCoords(area,atlas,new Rect(x/256f,1f-(y+h)/256f,w/256f,h/256f));
        }

        static void Line(string text,float x,float y,float size,Color color)
        {
            GUI.color = color;
            for (int i=0; i<text.Length; i++)
            {
                if (text[i] == ' ') continue;
                int k = Glyphs.IndexOf(text[i]);
                if (k < 0) k = Glyphs.IndexOf('?');
                Sprite(new Rect(x+i*size*6,y,size*5,size*9),8*(k%32),96+k/32*10,5,9);
            }
        }

        public static void Text(string text,Vector2 center,float size,Color color)
        {
            if (!Drawing || string.IsNullOrEmpty(text)) return;
            float x = Mathf.Round(center.x - (text.Length*3f-.5f)*size);
            float y = Mathf.Round(center.y - 3.5f*size);
            Color old = GUI.color;
            Line(text,x,y+size,size,Ink);
            Line(text,x,y,size,color);
            GUI.color = old;
        }
    }
}
