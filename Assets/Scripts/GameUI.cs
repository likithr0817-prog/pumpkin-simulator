using UnityEngine;

namespace PumpkinSim
{
    public static class Achievements
    {
        public static readonly string[] Names = { "Beginner at Nothing", "Professional Nothing Doer", "Neck Exercise", "Truly Realistic" };
        public static readonly string[] Hints = { "Do nothing for 1 minute", "Do nothing for 5 minutes", "Look a full circle around", "Try Realistic Mode" };
        public static string Toast;
        public static float ToastUntil;

        public static bool Has(int i) { return PlayerPrefs.GetInt("ach" + i, 0) == 1; }

        public static void Unlock(int i)
        {
            if (Has(i)) return;
            PlayerPrefs.SetInt("ach" + i, 1);
            PlayerPrefs.Save();
            Toast = "ACHIEVEMENT: " + Names[i];
            ToastUntil = Time.unscaledTime + 5f;
        }
    }

    public class GameUI : MonoBehaviour
    {
        enum Panel { None, Settings, Achievements }
        Panel panel;
        string scene = GameRoot.Menu, typed = "";
        float sceneTime, width, eggUntil;
        bool hideHud;
        Font display;
        GUIStyle title, text, button, plain;

        static readonly string[] Jokes =
        {
            "The pumpkin has not moved. Experts are not surprised.",
            "Breaking news: still a pumpkin.",
            "Tip: try doing less.",
            "The pumpkin is ignoring you professionally.",
            "Loading action... 0% forever.",
            "A bird looked at the pumpkin. Nothing happened."
        };

        public void OnScene(string name) { scene = name; sceneTime = 0f; panel = Panel.None; hideHud = false; }

        void Update()
        {
            sceneTime += Time.unscaledDeltaTime;
            if (scene != GameRoot.Normal) return;
            if (sceneTime >= 60f) Achievements.Unlock(0);
            if (sceneTime >= 300f) Achievements.Unlock(1);
        }

        static Color Hex(string h) { Color c; ColorUtility.TryParseHtmlString(h, out c); return c; }

        void Styles()
        {
            if (title != null) return;
            display = Font.CreateDynamicFontFromOSFont(new[] { "Impact", "Arial Black", "Arial" }, 64);
            title = new GUIStyle(GUI.skin.label) { font = display, alignment = TextAnchor.MiddleLeft, wordWrap = false };
            text = new GUIStyle(GUI.skin.label) { fontSize = 26, wordWrap = true };
            text.normal.textColor = Hex("#F5EBD7");
            plain = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, wordWrap = true, clipping = TextClipping.Overflow };
            button = new GUIStyle(GUI.skin.label) { font = display, fontSize = 34, alignment = TextAnchor.MiddleCenter };
        }

        static void Box(Rect r, Color c)
        {
            Color old = GUI.color;
            GUI.color = c;
            GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = old;
        }

        void Label(Rect r, string s, GUIStyle style, int size, Color c)
        {
            style.fontSize = size;
            style.normal.textColor = style.hover.textColor = c;
            GUI.Label(r, s, style);
        }

        bool Button(Rect r, string s)
        {
            bool over = r.Contains(Event.current.mousePosition);
            if (over) r.x += 14f;
            Box(new Rect(r.x + 6, r.y + 7, r.width, r.height), new Color(0, 0, 0, 0.4f));
            Box(r, over ? Hex("#F28C28") : new Color(0.09f, 0.14f, 0.08f, 0.92f));
            Box(new Rect(r.x, r.y, 10, r.height), Hex(over ? "#F5EBD7" : "#F28C28"));
            Label(r, s, button, 34, over ? Hex("#1B2412") : Hex("#F5EBD7"));
            return GUI.Button(r, GUIContent.none, GUIStyle.none);
        }

        void OnGUI()
        {
            Styles();
            GUI.depth = 0;
            // Same maths as Unity's Canvas Scaler: reference 1920x1080, Match = 0.5 (log blend of width and height).
            // Capped by height so wider-than-16:9 screens never clip the bottom of the layout.
            float byW = Screen.width / 1920f, byH = Screen.height / 1080f;
            float scale = Mathf.Min(Mathf.Sqrt(byW * byH), byH);
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1));
            width = Screen.width / scale;
            float height = Screen.height / scale;
            Keys();

            if (scene == GameRoot.Menu) MenuScreen(height);
            else if (scene == GameRoot.Normal) { if (!hideHud) Hud(height); }
            else
            {
                Box(new Rect(0, 0, width, height), Color.black);
                float boxW = Mathf.Min(width - 160f, 1500f);
                Label(new Rect((width - boxW) / 2f, 0, boxW, height), "The pumpkin has no eyes, so you can't see anything.", plain, 54, Color.white);
            }

            if (scene != GameRoot.Realistic && Time.unscaledTime < Achievements.ToastUntil)
            {
                Box(new Rect(width / 2 - 360, 30, 720, 70), Hex("#F28C28"));
                Label(new Rect(width / 2 - 360, 30, 720, 70), Achievements.Toast, button, 30, Hex("#1B2412"));
            }
            if (GameRoot.Instance.Fade > 0f) Box(new Rect(0, 0, width, height), new Color(0, 0, 0, Mathf.Clamp01(GameRoot.Instance.Fade)));
        }

        void Keys()
        {
            Event e = Event.current;
            if (e.type != EventType.KeyDown) return;
            if (e.keyCode == KeyCode.Escape)
            {
                if (panel != Panel.None) { panel = Panel.None; Settings.Save(); }
                else if (scene != GameRoot.Menu) { Settings.Save(); GameRoot.Instance.Go(GameRoot.Menu); }
            }
            if (e.keyCode == KeyCode.H) hideHud = !hideHud;
            if (e.keyCode == KeyCode.F11) ScreenMode.Toggle();
            if (e.keyCode >= KeyCode.A && e.keyCode <= KeyCode.Z)
            {
                typed += e.keyCode.ToString().ToLower();
                if (typed.Length > 7) typed = typed.Substring(typed.Length - 7);
                if (typed == "pumpkin") eggUntil = Time.unscaledTime + 6f;
            }
        }

        void MenuScreen(float height)
        {
            Box(new Rect(0, 0, 760, height), new Color(0.03f, 0.06f, 0.03f, 0.72f));
            float bob = Mathf.Sin(Time.unscaledTime * 1.5f) * 5f;
            Label(new Rect(90, 80 + bob, 660, 180), "PUMPKIN", title, 150, Hex("#F28C28"));
            Label(new Rect(94, 240 + bob, 660, 120), "SIMULATOR", title, 100, Hex("#F5EBD7"));
            Label(new Rect(98, 360, 660, 50), "THE ART OF DOING NOTHING", title, 34, Hex("#A5A08F"));
            if (panel == Panel.None)
            {
                if (Button(new Rect(98, 470, 480, 76), "NORMAL MODE")) GameRoot.Instance.Go(GameRoot.Normal);
                if (Button(new Rect(98, 564, 480, 76), "REALISTIC MODE")) GameRoot.Instance.Go(GameRoot.Realistic);
                if (Button(new Rect(98, 658, 480, 76), "SETTINGS")) panel = Panel.Settings;
                if (Button(new Rect(98, 752, 480, 76), "ACHIEVEMENTS")) panel = Panel.Achievements;
                if (Button(new Rect(98, 846, 480, 76), "QUIT")) GameRoot.Instance.Quit();
            }
            else if (panel == Panel.Settings) SettingsPanel();
            else AchievementPanel();
            Label(new Rect(98, height - 80, 640, 50), Jokes[(int)(Time.unscaledTime / 6f) % Jokes.Length], text, 24, Hex("#A5A08F"));
        }

        float Slider(float y, string name, float value, float min, float max)
        {
            Label(new Rect(98, y, 240, 40), name, text, 26, Hex("#F5EBD7"));
            return GUI.HorizontalSlider(new Rect(350, y + 14, 320, 30), value, min, max);
        }

        void SettingsPanel()
        {
            Settings.Master = Slider(460, "Master volume", Settings.Master, 0, 1);
            Settings.Wind = Slider(520, "Wind", Settings.Wind, 0, 1);
            Settings.Birds = Slider(580, "Birds", Settings.Birds, 0, 1);
            Settings.Sensitivity = Slider(640, "Look speed", Settings.Sensitivity, 0.05f, 0.6f);
            Settings.Grass = Slider(700, "Grass density", Settings.Grass, 0.1f, 1);
            if (Button(new Rect(98, 765, 480, 62), Settings.Shadows ? "SHADOWS: ON" : "SHADOWS: OFF")) Settings.Shadows = !Settings.Shadows;
            if (Button(new Rect(98, 842, 480, 62), Settings.Fullscreen ? "DISPLAY: FULLSCREEN" : "DISPLAY: WINDOWED")) ScreenMode.Toggle();
            if (Button(new Rect(98, 919, 480, 62), "BACK")) { Settings.Save(); panel = Panel.None; }
        }

        void AchievementPanel()
        {
            for (int i = 0; i < Achievements.Names.Length; i++)
            {
                bool has = Achievements.Has(i);
                Label(new Rect(98, 450 + i * 100, 620, 44), (has ? "[DONE] " : "[ ? ] ") + Achievements.Names[i], text, 30, Hex(has ? "#F28C28" : "#F5EBD7"));
                Label(new Rect(98, 490 + i * 100, 620, 40), Achievements.Hints[i], text, 22, Hex("#A5A08F"));
            }
            if (Button(new Rect(98, 880, 480, 70), "BACK")) panel = Panel.None;
        }

        void Card(Rect r, string head, string body)
        {
            Box(r, new Color(0.03f, 0.06f, 0.03f, 0.7f));
            Box(new Rect(r.x, r.y, r.width, 6), Hex("#F28C28"));
            Label(new Rect(r.x + 18, r.y + 14, r.width - 30, 36), head, title, 24, Hex("#F28C28"));
            Label(new Rect(r.x + 18, r.y + 52, r.width - 30, r.height - 56), body, text, 24, Hex("#F5EBD7"));
        }

        void Hud(float height)
        {
            string wind = AmbientAudio.Gust < 0.4f ? "Calm" : AmbientAudio.Gust < 0.6f ? "Gentle breeze" : "Gusty";
            Card(new Rect(30, 30, 300, 130), "FOREST WEATHER", "Sunny, hazy\nWind: " + wind);
            int s = (int)sceneTime;
            Card(new Rect(width - 330, 30, 300, 130), "TIME", System.DateTime.Now.ToString("HH:mm") + "\nNothing done: " + (s / 60).ToString("00") + ":" + (s % 60).ToString("00"));
            Card(new Rect(30, height - 220, 380, 190), "AMBIENT SOUND", "Wind\n\nBirds");
            Settings.Wind = GUI.HorizontalSlider(new Rect(150, height - 148, 230, 30), Settings.Wind, 0, 1);
            Settings.Birds = GUI.HorizontalSlider(new Rect(150, height - 84, 230, 30), Settings.Birds, 0, 1);
            string note = Time.unscaledTime < eggUntil ? "You typed the sacred word. The pumpkin remains unimpressed." : Jokes[(s / 12) % Jokes.Length];
            Card(new Rect(width - 530, height - 170, 500, 140), "PUMPKIN NEWS", note);
            Label(new Rect(width / 2 - 330, height - 50, 700, 40), "Right mouse + drag: look   H: hide UI   Esc: menu   F11: fullscreen", text, 22, Hex("#F5EBD7"));
        }
    }
}
