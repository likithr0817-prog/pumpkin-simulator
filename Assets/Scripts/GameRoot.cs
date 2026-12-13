using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace PumpkinSim
{
    public static class Settings
    {
        public static float Master, Wind, Birds, Sensitivity, Grass;
        public static bool Shadows, Fullscreen;

        public static void Load()
        {
            Master = PlayerPrefs.GetFloat("master", 0.8f);
            Wind = PlayerPrefs.GetFloat("wind", 0.6f);
            Birds = PlayerPrefs.GetFloat("birds", 0.6f);
            Sensitivity = PlayerPrefs.GetFloat("sens", 0.2f);
            Grass = PlayerPrefs.GetFloat("grass", 0.8f);
            Shadows = PlayerPrefs.GetInt("shadows", 1) == 1;
            Fullscreen = PlayerPrefs.GetInt("fullscreen", 1) == 1;
        }

        public static void Save()
        {
            PlayerPrefs.SetFloat("master", Master);
            PlayerPrefs.SetFloat("wind", Wind);
            PlayerPrefs.SetFloat("birds", Birds);
            PlayerPrefs.SetFloat("sens", Sensitivity);
            PlayerPrefs.SetFloat("grass", Grass);
            PlayerPrefs.SetInt("shadows", Shadows ? 1 : 0);
            PlayerPrefs.SetInt("fullscreen", Fullscreen ? 1 : 0);
            PlayerPrefs.Save();
        }
    }

    // Uses the monitor's real size. Nothing here assumes 1920x1080.
    public static class ScreenMode
    {
        public static void Apply()
        {
            if (Application.isEditor) return; // the Game view dropdown controls the size in the editor
            var d = Screen.mainWindowDisplayInfo;
            int dw = d.width > 0 ? d.width : Screen.currentResolution.width;
            int dh = d.height > 0 ? d.height : Screen.currentResolution.height;
            if (Settings.Fullscreen)
            {
                Screen.SetResolution(dw, dh, FullScreenMode.FullScreenWindow);
                return;
            }
            // Windowed: 16:9, at most 80% of the monitor in both directions, so it always fits.
            float w = Mathf.Min(dw * 0.8f, dh * 0.8f * 16f / 9f);
            Screen.SetResolution(Mathf.RoundToInt(w), Mathf.RoundToInt(w * 9f / 16f), FullScreenMode.Windowed);
        }

        public static void Toggle()
        {
            Settings.Fullscreen = !Settings.Fullscreen;
            Settings.Save();
            Apply();
        }
    }

    public class GameRoot : MonoBehaviour
    {
        public const string Menu = "MainMenu", Normal = "NormalMode", Realistic = "RealisticMode";
        public static GameRoot Instance;
        public float Fade = 1f;
        bool loading;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            Settings.Load();
            ScreenMode.Apply();
            var go = new GameObject("GameRoot");
            DontDestroyOnLoad(go);
            Instance = go.AddComponent<GameRoot>();
            go.AddComponent<AmbientAudio>();
            go.AddComponent<GameUI>();
            Application.targetFrameRate = 120;
            SceneManager.sceneLoaded += (s, m) => Instance.Build(s.name);
            Instance.Build(SceneManager.GetActiveScene().name);
        }

        void Build(string scene)
        {
            var cam = Camera.main;
            if (cam == null)
            {
                var c = new GameObject("Main Camera") { tag = "MainCamera" };
                cam = c.AddComponent<Camera>();
                c.AddComponent<AudioListener>();
            }
            if (scene == Realistic)
            {
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = Color.black;
                cam.cullingMask = 0;
                Achievements.Unlock(3);
            }
            else
            {
                new GameObject("ForestWorld").AddComponent<ForestWorld>();
                cam.gameObject.AddComponent<LookCamera>().autoRotate = scene == Menu;
            }
            GetComponent<AmbientAudio>().SetActive(scene != Realistic);
            GetComponent<GameUI>().OnScene(scene);
        }

        public void Go(string scene)
        {
            if (!loading) StartCoroutine(Transition(scene));
        }

        IEnumerator Transition(string scene)
        {
            loading = true;
            while (Fade < 1f) { Fade += Time.unscaledDeltaTime * 2.5f; yield return null; }
            yield return SceneManager.LoadSceneAsync(scene);
            loading = false;
        }

        void Update()
        {
            if (!loading) Fade = Mathf.Max(0f, Fade - Time.unscaledDeltaTime * 1.5f);
        }

        public void Quit()
        {
            Settings.Save();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
