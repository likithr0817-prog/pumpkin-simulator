using UnityEngine;

namespace PumpkinSim
{
    // Wind and birdsong are synthesised in code, so no audio files are needed.
    public class AmbientAudio : MonoBehaviour
    {
        public static float Gust;
        const int Rate = 44100;
        AudioSource wind, bird;
        AudioClip[] chirps;
        float next = 2f;
        bool on = true;

        void Awake()
        {
            wind = gameObject.AddComponent<AudioSource>();
            wind.clip = MakeWind(14);
            wind.loop = true;
            wind.volume = 0f;
            wind.Play();
            bird = gameObject.AddComponent<AudioSource>();
            chirps = new AudioClip[6];
            for (int i = 0; i < chirps.Length; i++) chirps[i] = MakeChirp(i);
        }

        public void SetActive(bool value) { on = value; if (!value) bird.Stop(); }

        void Update()
        {
            AudioListener.volume = Settings.Master;
            Gust = Mathf.PerlinNoise(Time.time * 0.12f, 0.5f);
            wind.volume = on ? Settings.Wind * (0.35f + 0.65f * Gust) : 0f;
            next -= Time.deltaTime;
            if (on && next <= 0f)
            {
                bird.panStereo = Random.Range(-0.85f, 0.85f);
                bird.pitch = Random.Range(0.9f, 1.12f);
                bird.PlayOneShot(chirps[Random.Range(0, chirps.Length)], Settings.Birds * Random.Range(0.25f, 0.8f));
                next = Random.Range(1.2f, 6f);
            }
        }

        static AudioClip MakeWind(int seconds)
        {
            int n = Rate * seconds, fade = Rate * 2;
            var raw = new float[n + fade];
            var r = new System.Random(5);
            float a = 0f, b = 0f;
            for (int i = 0; i < raw.Length; i++)
            {
                a += ((float)r.NextDouble() * 2f - 1f - a) * 0.04f;
                b += (a - b) * 0.08f;
                raw[i] = b * 2.6f;
            }
            var data = new float[n];
            System.Array.Copy(raw, data, n);
            for (int i = 0; i < fade; i++)
            {
                float t = i / (float)fade;
                data[i] = raw[i] * Mathf.Sqrt(t) + raw[n + i] * Mathf.Sqrt(1f - t);
            }
            var clip = AudioClip.Create("Wind", n, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        static AudioClip MakeChirp(int seed)
        {
            var r = new System.Random(100 + seed);
            int notes = r.Next(2, 6), len = (int)(Rate * 0.16f);
            var data = new float[notes * len];
            float start = 2400f + (float)r.NextDouble() * 2200f;
            for (int k = 0; k < notes; k++)
            {
                double phase = 0;
                float sweep = (float)r.NextDouble() * 1600f - 600f;
                int used = (int)(len * (0.4 + r.NextDouble() * 0.4));
                for (int i = 0; i < used; i++)
                {
                    float t = i / (float)used;
                    float f = start + sweep * t + 180f * Mathf.Sin(t * 28f);
                    phase += 2.0 * System.Math.PI * f / Rate;
                    data[k * len + i] = (float)System.Math.Sin(phase) * Mathf.Pow(Mathf.Sin(t * Mathf.PI), 2f) * 0.3f;
                }
            }
            var clip = AudioClip.Create("Chirp" + seed, data.Length, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
