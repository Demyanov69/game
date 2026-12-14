using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using static EchoIslands.GameUI;

namespace EchoIslands
{
    public class MainMenu : MonoBehaviour
    {
        public FirstPersonController fps;
        public LevelFlow flow;
        enum Page { Home, Pause, Chapters, Settings, Confirm, Win }
        Page page, returnPage;
        bool open = true, startedPlay, sceneHidden;
        static bool? resumeFirstLevel;
        RenderTexture backdrop;
        Texture2D shade;
        Camera viewCamera;
        int gameCullingMask;
        CameraClearFlags gameClearFlags;
        int hover = -1, row, activeRow, count, slider = -1;
        bool keyboard, clicked, reloading;
        Vector2 pointer;
        float lastHover = -1f, savedUntil;
        public bool IsOpen => open;

        void Awake()
        {
            shade = new Texture2D(128,1,TextureFormat.RGBA32,false);
            shade.wrapMode = TextureWrapMode.Clamp;
            for (int i=0;i<shade.width;i++)
            {
                float t = Mathf.InverseLerp(.08f,.73f,(float)i/(shade.width-1));
                shade.SetPixel(i,0,new Color(.03f,.025f,.034f,Mathf.SmoothStep(.71f,.045f,t)));
            }
            shade.Apply(false,true);
        }

        IEnumerator Start()
        {
            Open();
            if (!resumeFirstLevel.HasValue) yield break;
            bool restore = resumeFirstLevel.Value;
            resumeFirstLevel = null;
            reloading = true;
            yield return null;
            reloading = false;
            CloseAndPlay(1,restore);
        }

        void PageTo(Page next)
        {
            if (page == Page.Settings) PlayerPrefs.Save();
            if (next == Page.Chapters || (next == Page.Settings && page != Page.Confirm)) returnPage = page;
            page = next;
            hover = slider = -1;
            activeRow = 0;
            savedUntil = 0;
        }

        void Update()
        {
            if (open && !reloading && (backdrop == null || !backdrop.IsCreated()))
            {
                if (backdrop == null)
                    backdrop = new RenderTexture(1440,810,24,RenderTextureFormat.ARGB32)
                        { name="Хрустальный лёд", useMipMap=false };
                DungeonCampaignBuilder.PhotographHall(backdrop);
            }
            if (flow != null && flow.InTransit) return;
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                if (!open) Open();
                else if (page == Page.Pause) Resume();
                else if (page == Page.Settings || page == Page.Chapters) PageTo(returnPage);
                else if (page == Page.Confirm) PageTo(Page.Settings);
            }
        }

        public void Open()
        {
            if (startedPlay && flow != null) flow.SaveCurrent();
            open = true;
            ShowScene(false);
            PageTo(startedPlay ? Page.Pause : Page.Home);
            if (fps != null) fps.SetControl(false);
            Time.timeScale = 0f;
            EchoSound.Menu(true);
        }

        void Resume()
        {
            open = false;
            ShowScene(true);
            Time.timeScale = 1f;
            if (fps != null) fps.SetControl(true);
            EchoSound.Menu(false);
        }

        public void OnStart() => CloseAndPlay(1,false);
        public void OnContinue() => CloseAndPlay(GameProgress.SavedLevel,GameProgress.HasSave);
        public void OnLoadLevel(int level)
        {
            if (level <= GameProgress.HighestUnlocked) CloseAndPlay(level,false);
        }

        void CloseAndPlay(int level,bool restore)
        {
            var scene = SceneManager.GetActiveScene();
            if (level == 1 && startedPlay && scene.buildIndex >= 0)
            {
                resumeFirstLevel = restore;
                SceneManager.LoadScene(scene.buildIndex);
                return;
            }
            startedPlay = true;
            Resume();
            if (flow != null) flow.Begin(level,restore);
        }

        public void ShowVictory()
        {
            open = true;
            PageTo(Page.Win);
            ShowScene(false);
            if (fps != null) fps.SetControl(false);
            Time.timeScale = 0f;
            EchoSound.Menu(true);
            EchoSound.Play(Cue.Victory);
        }

        void ShowScene(bool visible)
        {
            if (viewCamera == null) viewCamera = Camera.main;
            if (viewCamera == null || sceneHidden == !visible) return;
            sceneHidden = !visible;
            if (visible)
            {
                viewCamera.cullingMask = gameCullingMask;
                viewCamera.clearFlags = gameClearFlags;
            }
            else
            {
                gameCullingMask = viewCamera.cullingMask;
                gameClearFlags = viewCamera.clearFlags;
                viewCamera.clearFlags = CameraClearFlags.SolidColor;
                viewCamera.cullingMask = 0;
            }
        }

        public void OnQuit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        void Scenery()
        {
            if (!Drawing) return;
            var screen = new Rect(0,0,Screen.width,Screen.height);
            Fill(screen,Ink);
            if (backdrop != null && backdrop.IsCreated())
                GUI.DrawTexture(screen,backdrop,ScaleMode.ScaleAndCrop);
            GUI.DrawTexture(screen,shade);

            if (page == Page.Home)
            {
                float y = GameProgress.HasSave ? 86f : 99f;
                Label(Box(-68,y-48,146,19),"Подземелья",14f*Unit,Gold,TextAnchor.MiddleLeft,true);
                Label(Box(-68,y-32,146,24),"Междумирья",18f*Unit,Cream,TextAnchor.MiddleLeft,true);
                return;
            }
            string heading = page switch {
                Page.Pause => "Пауза",
                Page.Chapters => "Уровни", Page.Settings => "Настройки",
                Page.Confirm => "Удалить прогресс?", _ => "Победа"
            };
            float top = page switch {
                Page.Confirm => 125f, Page.Win => 112f, _ => 75f
            };
            float font = page == Page.Confirm ? 11f : 14f;
            Label(Box(-68,top-32,148,25),heading,font*Unit,Cream,TextAnchor.MiddleLeft,true);
        }

        static void Lock(Rect area)
        {
            Color dim = new Color32(163,155,144,255);
            float s = Unit;
            float x = area.xMax-14*s,y = area.center.y-4*s;
            Fill(new Rect(x+s,y,5*s,s),dim);
            Fill(new Rect(x+s,y+s,s,3*s),dim);
            Fill(new Rect(x+5*s,y+s,s,3*s),dim);
            Fill(new Rect(x,y+3*s,7*s,5*s),dim);
            Fill(new Rect(x+3*s,y+4*s,s,2*s),Ink);
        }

        bool Button(int y,string label,bool active=true)
        {
            Rect area = Box(-68,y,136,21);
            var e = Event.current;
            int id = active ? row++ : -1;
            bool inside = active && !keyboard && area.Contains(e.mousePosition);
            bool selected = inside || active && keyboard && id == activeRow;
            if (Drawing && selected && hover != id)
            {
                if (Time.unscaledTime-lastHover>.058f)
                {
                    EchoSound.Play(Cue.Hover);
                    lastHover = Time.unscaledTime;
                }
                hover = id;
                activeRow = id;
            }
            else if (Drawing && active && !selected && hover == id) hover = -1;
            Rect hitArea = area;
            bool down = selected && (Input.GetMouseButton(0) || clicked);
            if (down) area.y += Unit*.6f;
            Color panel = !active ? new Color32(23,21,21,154) : selected ?
                new Color32(84,58,33,236) : new Color32(31,27,25,222);
            Fill(area,panel);
            Fill(new Rect(area.x,area.y,area.width,Mathf.Max(1,.35f*Unit)),
                selected ? Gold : new Color32(211,188,153,75));
            if (selected) Fill(new Rect(area.x,area.y,1.35f*Unit,area.height),Gold);
            if (!active) Lock(area);
            float inset = (selected ? 10f : 8f)*Unit;
            Label(new Rect(area.x+inset,area.y,area.width-inset,area.height),label,7.3f*Unit,
                !active ? new Color32(167,159,149,255) : selected ? Color.white : Cream);
            if (!active || !(GUI.Button(hitArea,GUIContent.none,GUIStyle.none) || clicked && selected)) return false;
            clicked = false;
            EchoSound.Play(Cue.Click);
            return true;
        }

        void OnGUI()
        {
            if (!open || reloading) return;
            var e = Event.current;
            if (Drawing && !pointer.Equals(e.mousePosition))
            {
                pointer = e.mousePosition;
                keyboard = false;
            }
            if (e.type == EventType.MouseMove || e.type == EventType.MouseDown || e.type == EventType.MouseDrag)
                keyboard = false;
            if (e.type == EventType.MouseUp || Drawing && !Input.GetMouseButton(0)) slider = -1;
            clicked = false;
            if (e.type == EventType.KeyDown && count > 0)
            {
                if (e.keyCode == KeyCode.UpArrow || e.keyCode == KeyCode.DownArrow)
                {
                    int dir = e.keyCode == KeyCode.UpArrow ? -1 : 1;
                    activeRow = keyboard ? (activeRow+dir+count)%count : dir>0 ? 0 : count-1;
                    keyboard = true;
                    e.Use();
                }
                else if (e.keyCode == KeyCode.Return || e.keyCode == KeyCode.KeypadEnter)
                {
                    clicked = keyboard = true;
                    e.Use();
                }
            }
            row = 0;
            Scenery();
            switch (page)
            {
                case Page.Home:
                    bool hasSave = GameProgress.HasSave;
                    int y = hasSave ? 86 : 99;
                    if (hasSave && Button(y,"Продолжить")) { OnContinue(); break; }
                    if (hasSave) y+=26;
                    if (Button(y,"Новая игра")) OnStart();
                    else if (Button(y+26,"Уровни")) PageTo(Page.Chapters);
                    else if (Button(y+52,"Настройки")) PageTo(Page.Settings);
                    else if (Button(y+78,"Выход")) OnQuit();
                    break;
                case Page.Pause:
                    if (Button(75,"Продолжить")) Resume();
                    else if (Button(100,Time.unscaledTime<savedUntil ? "Сохранено" : "Сохранить"))
                    {
                        if (flow != null) flow.SaveCurrent();
                        savedUntil = Time.unscaledTime+1f;
                    }
                    else if (Button(125,"Начать заново")) CloseAndPlay(flow != null ? flow.current : 1,false);
                    else if (Button(150,"Уровни")) PageTo(Page.Chapters);
                    else if (Button(175,"Настройки")) PageTo(Page.Settings);
                    else if (Button(200,"Главное меню")) PageTo(Page.Home);
                    break;
                case Page.Chapters:
                    for (int i=1;i<=5;i++)
                        if (Button(50+i*25,LevelFlow.LevelNames[i],i<=GameProgress.HighestUnlocked))
                        {
                            OnLoadLevel(i);
                            return;
                        }
                    if (Button(200,"Назад")) PageTo(returnPage);
                    break;
                case Page.Settings: Settings(); break;
                case Page.Confirm:
                    if (Button(125,"Отмена")) PageTo(Page.Settings);
                    else if (Button(151,"Удалить")) { GameProgress.Reset(); PageTo(Page.Settings); }
                    break;
                case Page.Win:
                    if (Button(112,"Новая игра")) OnStart();
                    else if (Button(138,"Уровни")) PageTo(Page.Chapters);
                    else if (Button(164,"Выход")) OnQuit();
                    break;
            }
            if (Drawing) count = row;
        }

        void Slider(int y,string label,string key,float initial,float low=0f,float high=1f)
        {
            float value = PlayerPrefs.GetFloat(key,initial);
            float t = Mathf.InverseLerp(low,high,value);
            var e = Event.current;
            Rect track = Box(-1,y-6,68,13);
            if (e.type == EventType.MouseDown && track.Contains(e.mousePosition)) slider = y;
            if (slider == y && (e.type == EventType.MouseDrag || e.type == EventType.MouseDown))
            {
                t = Mathf.InverseLerp(track.x+4*Unit,track.xMax-4*Unit,e.mousePosition.x);
                value = Mathf.Lerp(low,high,t);
                PlayerPrefs.SetFloat(key,value);
                if (key == "echo_sensitivity" && fps != null) fps.lookSensitivity = value;
                else EchoSound.RefreshVolumes();
                e.Use();
            }
            Label(Box(-60,y-6,59,12),label,6.5f*Unit,Cream);
            Fill(Box(3,y-1,60,2),new Color32(85,77,69,255));
            Fill(Box(3,y-1,60*t,2),Gold);
            Fill(Box(2+60*t,y-3,2,6),Cream);
        }

        void Settings()
        {
            Fill(Box(-68,74,136,53),Ink);
            Slider(81,"Громкость","echo_volume",.85f);
            Slider(94,"Музыка","echo_music",.56f);
            Slider(107,"Звуки","echo_sfx",.88f);
            Slider(120,"Мышь","echo_sensitivity",2.2f,.45f,5f);
            if (Button(130,Screen.fullScreen ? "Полный экран" : "В окне")) Screen.fullScreen = !Screen.fullScreen;
            else if (Button(155,"Сброс прогресса")) PageTo(Page.Confirm);
            else if (Button(180,"Назад")) PageTo(returnPage);
        }

        void OnDestroy()
        {
            ShowScene(true);
            if (backdrop != null)
            {
                backdrop.Release();
                Destroy(backdrop);
            }
            if (shade != null) Destroy(shade);
        }
    }
}
