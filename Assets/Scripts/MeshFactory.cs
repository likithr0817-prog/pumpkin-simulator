using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace PumpkinSim
{
    public class MeshBuilder
    {
        readonly List<Vector3> v = new List<Vector3>();
        readonly List<Vector3> n = new List<Vector3>();
        readonly List<Color> c = new List<Color>();
        readonly List<int> t = new List<int>();

        public int Add(Vector3 pos, Vector3 normal, Color color, float sway = 0f)
        {
            Color lin = color.linear;
            lin.a = sway;
            v.Add(pos); n.Add(normal.normalized); c.Add(lin);
            return v.Count - 1;
        }

        public void Tri(int a, int b, int d) { t.Add(a); t.Add(b); t.Add(d); }

        // Parametric surface; normals come from finite differences, pointed away from 'inside'.
        public void Surface(int cols, int rows, System.Func<float, float, Vector3> f,
                            System.Func<float, float, Color> col, System.Func<Vector3, Vector3> inside)
        {
            int start = v.Count;
            for (int y = 0; y <= rows; y++)
                for (int x = 0; x <= cols; x++)
                {
                    float u = x / (float)cols, w = y / (float)rows;
                    float s = Mathf.Clamp(w, 0.002f, 0.998f);
                    Vector3 p = f(u, w);
                    Vector3 du = f(u + 0.001f, s) - f(u - 0.001f, s);
                    Vector3 dv = f(u, s + 0.001f) - f(u, s - 0.001f);
                    Vector3 nn = Vector3.Cross(du, dv).normalized;
                    if (Vector3.Dot(nn, p - inside(p)) < 0) nn = -nn;
                    Add(p, nn, col(u, w));
                }
            for (int y = 0; y < rows; y++)
                for (int x = 0; x < cols; x++)
                {
                    int i = start + y * (cols + 1) + x, j = i + cols + 1;
                    Tri(i, j, i + 1); Tri(i + 1, j, j + 1);
                }
        }

        public Mesh Build(string name)
        {
            var m = new Mesh { name = name, indexFormat = IndexFormat.UInt32 };
            m.SetVertices(v); m.SetNormals(n); m.SetColors(c); m.SetTriangles(t, 0);
            m.RecalculateBounds();
            return m;
        }
    }

    public static class MeshFactory
    {
        const float Tau = Mathf.PI * 2f;

        public static float Height(float x, float z)
        {
            float away = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(8f, 40f, Mathf.Sqrt(x * x + z * z)));
            float h = (Mathf.PerlinNoise(x * 0.035f + 31f, z * 0.035f + 17f) - 0.45f) * 6f;
            h += (Mathf.PerlinNoise(x * 0.12f, z * 0.12f) - 0.5f) * 0.8f;
            return h * away + (Mathf.PerlinNoise(x * 0.4f + 5f, z * 0.4f + 5f) - 0.5f) * 0.08f;
        }

        public static Mesh Terrain()
        {
            var b = new MeshBuilder();
            const float size = 220f;
            b.Surface(180, 180,
                (u, w) => { float x = (u - 0.5f) * size, z = (w - 0.5f) * size; return new Vector3(x, Height(x, z), z); },
                (u, w) =>
                {
                    float x = (u - 0.5f) * size, z = (w - 0.5f) * size;
                    Color g = Color.Lerp(new Color(0.20f, 0.33f, 0.11f), new Color(0.36f, 0.45f, 0.17f), Mathf.PerlinNoise(x * 0.15f, z * 0.15f));
                    float soil = 1f - Mathf.InverseLerp(1f, 3.2f, Mathf.Sqrt(x * x + z * z));
                    return Color.Lerp(g, new Color(0.31f, 0.22f, 0.13f), Mathf.Max(soil, Mathf.PerlinNoise(x * 0.07f + 9, z * 0.07f) - 0.55f));
                },
                p => p + Vector3.down);
            return b.Build("Terrain");
        }

        public static Mesh Pumpkin()
        {
            var b = new MeshBuilder();
            System.Func<float, float> rib = u => Mathf.Pow(Mathf.Abs(Mathf.Sin(u * Mathf.PI * 11f)), 0.45f);
            b.Surface(220, 80,
                (u, w) =>
                {
                    float lat = w * Mathf.PI, lon = u * Tau;
                    float r = 0.62f * Mathf.Sin(lat) * (0.9f + 0.1f * rib(u));
                    float cos = Mathf.Cos(lat);
                    float y = -cos * 0.43f * (0.94f + 0.06f * rib(u));
                    y -= Mathf.Sign(y) * 0.11f * Mathf.Pow(Mathf.Abs(cos), 10f);
                    return new Vector3(Mathf.Cos(lon) * r, y + 0.34f, Mathf.Sin(lon) * r);
                },
                (u, w) =>
                {
                    Color col = Color.Lerp(new Color(0.69f, 0.28f, 0.03f), new Color(0.97f, 0.52f, 0.09f), rib(u));
                    return Color.Lerp(new Color(0.55f, 0.33f, 0.06f), col, Mathf.Clamp01(Mathf.Sin(w * Mathf.PI) * 1.8f));
                },
                p => new Vector3(0, 0.34f, 0));
            System.Func<float, Vector3> spine = w => new Vector3(0.17f * w * w, 0.63f + 0.30f * w, 0);
            b.Surface(24, 12,
                (u, w) =>
                {
                    float r = Mathf.Lerp(0.11f, 0.047f, Mathf.Sqrt(Mathf.Clamp01(w))) * (1f + 0.12f * Mathf.Sin(u * Tau * 5f));
                    return spine(w) + new Vector3(Mathf.Cos(u * Tau) * r, 0, Mathf.Sin(u * Tau) * r);
                },
                (u, w) => Color.Lerp(new Color(0.27f, 0.25f, 0.09f), new Color(0.45f, 0.32f, 0.16f), w),
                p => spine(Mathf.Clamp01((p.y - 0.63f) / 0.30f)));
            int tip = b.Add(spine(1f), Vector3.up, new Color(0.55f, 0.43f, 0.25f));
            for (int i = 0; i < 16; i++)
            {
                float a = i / 16f * Tau, d = (i + 1) / 16f * Tau;
                b.Tri(tip, b.Add(spine(1f) + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * 0.048f, Vector3.up, new Color(0.45f, 0.32f, 0.16f)),
                           b.Add(spine(1f) + new Vector3(Mathf.Cos(d), 0, Mathf.Sin(d)) * 0.048f, Vector3.up, new Color(0.45f, 0.32f, 0.16f)));
            }
            return b.Build("Pumpkin");
        }

        static void Leaf(MeshBuilder b, Vector3 p, Vector3 normal, float size, Color col, float sway)
        {
            Vector3 a = Random.onUnitSphere * size;
            Vector3 s = Vector3.Cross(a, Random.onUnitSphere).normalized * size * 0.5f;
            b.Tri(b.Add(p - a, normal, col * 0.85f, sway * 0.6f), b.Add(p + s, normal, col, sway), b.Add(p + a, normal, col * 1.12f, sway));
            b.Tri(b.Add(p - a, normal, col * 0.85f, sway * 0.6f), b.Add(p + a, normal, col * 1.12f, sway), b.Add(p - s, normal, col, sway));
        }

        static void Cluster(MeshBuilder b, Vector3 centre, Vector3 radius, int count, float size, Color dark, Color light, float sway)
        {
            for (int i = 0; i < count; i++)
            {
                Vector3 d = Random.insideUnitSphere;
                Vector3 p = centre + Vector3.Scale(d, radius);
                Leaf(b, p, d + Vector3.up * 0.5f, size * Random.Range(0.7f, 1.3f), Color.Lerp(dark, light, Random.value * 0.5f + (d.y + 1f) * 0.25f), sway);
            }
        }

        static void Trunk(MeshBuilder b, float height, float radius, Color col)
        {
            b.Surface(10, 8,
                (u, w) =>
                {
                    float r = radius * (1f - 0.75f * w) * (1f + 0.5f * Mathf.Pow(Mathf.Clamp01(1f - w * 5f), 2));
                    return new Vector3(Mathf.Cos(u * Tau) * r, w * height - 0.3f, Mathf.Sin(u * Tau) * r);
                },
                (u, w) => col * (0.85f + 0.3f * Mathf.PerlinNoise(u * 20f, w * 12f)),
                p => new Vector3(0, p.y, 0));
        }

        // kind: 0 = cedar, 1 = pine, 2 = broadleaf
        public static Mesh Tree(int kind)
        {
            var b = new MeshBuilder();
            var bark = new Color(0.33f, 0.22f, 0.15f);
            if (kind == 2)
            {
                Trunk(b, 5f, 0.35f, bark);
                var dark = new Color(0.17f, 0.31f, 0.08f); var light = new Color(0.48f, 0.60f, 0.19f);
                Cluster(b, new Vector3(0, 5.4f, 0), new Vector3(1.8f, 1.5f, 1.8f), 500, 0.2f, dark, light, 1f);
                for (int i = 0; i < 6; i++)
                {
                    float a = i / 6f * Tau;
                    Cluster(b, new Vector3(Mathf.Cos(a) * 1.7f, Random.Range(3.8f, 5.2f), Mathf.Sin(a) * 1.7f), Vector3.one * 1.15f, 180, 0.18f, dark, light, 1f);
                }
            }
            else
            {
                bool pine = kind == 1;
                float h = pine ? 9f : 10.5f;
                Trunk(b, h, pine ? 0.28f : 0.34f, bark);
                var dark = pine ? new Color(0.07f, 0.19f, 0.12f) : new Color(0.11f, 0.24f, 0.09f);
                var light = pine ? new Color(0.22f, 0.39f, 0.23f) : new Color(0.31f, 0.46f, 0.17f);
                int tiers = pine ? 11 : 15;
                for (int i = 0; i < tiers; i++)
                {
                    float f = i / (float)tiers;
                    float reach = (pine ? 2.6f : 1.9f) * (1f - f) + 0.35f;
                    float y = Mathf.Lerp(1.8f, h, f);
                    for (int k = 0; k < 7; k++)
                    {
                        float a = (k / 7f + i * 0.37f) * Tau;
                        var dir = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                        for (int s = 1; s <= 3; s++)
                            Cluster(b, dir * reach * s / 3f + Vector3.up * (y - 0.18f * s), new Vector3(0.42f, 0.2f, 0.42f), 14, 0.17f, dark, light, 0.3f * s);
                    }
                }
                Cluster(b, new Vector3(0, h, 0), new Vector3(0.25f, 0.6f, 0.25f), 50, 0.12f, dark, light, 1f);
            }
            return b.Build("Tree" + kind);
        }

        public static Mesh Bush()
        {
            var b = new MeshBuilder();
            for (int i = 0; i < 5; i++)
                Cluster(b, new Vector3(Random.Range(-0.5f, 0.5f), Random.Range(0.2f, 0.55f), Random.Range(-0.5f, 0.5f)),
                        Vector3.one * 0.42f, 90, 0.09f, new Color(0.13f, 0.27f, 0.08f), new Color(0.39f, 0.53f, 0.17f), 0.5f);
            return b.Build("Bush");
        }

        public static Mesh Rock(float seed)
        {
            var b = new MeshBuilder();
            b.Surface(24, 16,
                (u, w) =>
                {
                    float lat = w * Mathf.PI, lon = u * Tau;
                    var d = new Vector3(Mathf.Sin(lat) * Mathf.Cos(lon), -Mathf.Cos(lat), Mathf.Sin(lat) * Mathf.Sin(lon));
                    float r = 0.65f + 0.7f * Mathf.PerlinNoise(d.x * 1.7f + d.y + seed, d.z * 1.7f - d.y + seed);
                    return Vector3.Scale(d * r, new Vector3(1f, 0.65f, 0.85f));
                },
                (u, w) => Color.Lerp(new Color(0.36f, 0.36f, 0.33f), new Color(0.29f, 0.37f, 0.18f), Mathf.InverseLerp(0.6f, 0.95f, w)),
                p => Vector3.zero);
            return b.Build("Rock");
        }

        // A clump of curved, pointed blades.
        public static Mesh GrassClump()
        {
            var b = new MeshBuilder();
            for (int i = 0; i < 11; i++)
            {
                var root = new Vector3(Random.Range(-0.2f, 0.2f), 0, Random.Range(-0.2f, 0.2f));
                float a = Random.value * Tau, h = Random.Range(0.18f, 0.42f), lean = Random.Range(0.05f, 0.2f);
                var fwd = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                var side = new Vector3(-fwd.z, 0, fwd.x) * Random.Range(0.012f, 0.022f);
                var normal = Vector3.up + fwd * 0.35f;
                Color baseCol = new Color(0.18f, 0.31f, 0.09f), tipCol = Color.Lerp(new Color(0.40f, 0.58f, 0.18f), new Color(0.65f, 0.64f, 0.27f), Random.value);
                int pl = 0, pr = 0;
                for (int s = 0; s < 3; s++)
                {
                    float f = s / 3f;
                    Vector3 p = root + Vector3.up * h * f + fwd * lean * f * f;
                    Color col = Color.Lerp(baseCol, tipCol, f);
                    int l = b.Add(p - side * (1f - f * 0.7f), normal, col, f * f);
                    int r = b.Add(p + side * (1f - f * 0.7f), normal, col, f * f);
                    if (s > 0) { b.Tri(pl, l, pr); b.Tri(pr, l, r); }
                    pl = l; pr = r;
                }
                b.Tri(pl, b.Add(root + Vector3.up * h + fwd * lean, normal, tipCol, 1f), pr);
            }
            return b.Build("GrassClump");
        }
    }
}
