using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace PumpkinSim
{
    public class ForestWorld : MonoBehaviour
    {
        class Cell { public Matrix4x4[] matrices; public Bounds bounds; }
        readonly List<Cell> cells = new List<Cell>();
        readonly List<Object> owned = new List<Object>();
        Mesh grass;
        Material grassMat, solidMat, leafMat;
        Light sun;

        void Start()
        {
            Random.State old = Random.state;
            Random.InitState(1031);
            var source = Resources.Load<Material>("Nature");
            if (source == null) { Debug.LogError("Run the menu: Pumpkin Simulator > Set Up Project"); return; }
            solidMat = Make(source, 0f, 0.3f);
            leafMat = Make(source, 0.035f, 0.15f);
            grassMat = Make(source, 0.045f, 0.1f);
            Atmosphere();

            Spawn("Terrain", Own(MeshFactory.Terrain()), solidMat, Vector3.zero, 0, 1f);
            Spawn("Pumpkin (never moves)", Own(MeshFactory.Pumpkin()), solidMat, Vector3.zero, 25f, 1f);

            var trees = new[] { Own(MeshFactory.Tree(0)), Own(MeshFactory.Tree(1)), Own(MeshFactory.Tree(2)) };
            // Inner ring of twelve cedars, then a mixed forest behind it.
            for (int i = 0; i < 12; i++)
            {
                float a = i / 12f * Mathf.PI * 2f, r = i % 2 == 0 ? 13f : 19f;
                Place("Cedar", trees[0], leafMat, Mathf.Cos(a) * r, Mathf.Sin(a) * r, Random.Range(0.85f, 1.1f));
            }
            Scatter("Tree", trees, leafMat, 380, 21f, 90f, 0.75f, 1.35f);
            Scatter("Bush", new[] { Own(MeshFactory.Bush()), Own(MeshFactory.Bush()), Own(MeshFactory.Bush()), Own(MeshFactory.Bush()) }, leafMat, 130, 6f, 45f, 0.6f, 1.3f);
            Scatter("Rock", new[] { Own(MeshFactory.Rock(1)), Own(MeshFactory.Rock(7)), Own(MeshFactory.Rock(13)), Own(MeshFactory.Rock(19)), Own(MeshFactory.Rock(29)) }, solidMat, 55, 4f, 40f, 0.12f, 0.65f);

            grass = Own(MeshFactory.GrassClump());
            BuildGrass(45f, 12f);
            Random.state = old;
        }

        T Own<T>(T o) where T : Object { owned.Add(o); return o; }
        void OnDestroy() { foreach (var o in owned) Destroy(o); }

        Material Make(Material source, float wind, float detail)
        {
            var m = Own(new Material(source));
            m.SetFloat("_Wind", wind);
            m.SetFloat("_Detail", detail);
            m.enableInstancing = true;
            return m;
        }

        void Atmosphere()
        {
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            Color fog; ColorUtility.TryParseHtmlString("#AAB8A0", out fog);
            RenderSettings.fogColor = fog;
            RenderSettings.fogDensity = 0.019f;
            RenderSettings.skybox = Resources.Load<Material>("Sky");
            Shader.SetGlobalColor("_AmbientSky", new Color(0.30f, 0.37f, 0.44f));
            Shader.SetGlobalColor("_AmbientGround", new Color(0.10f, 0.09f, 0.06f));

            sun = new GameObject("Warm Sun").AddComponent<Light>();
            sun.transform.SetParent(transform);
            sun.type = LightType.Directional;
            sun.transform.rotation = Quaternion.Euler(35f, -25f, 0f);
            Color warm; ColorUtility.TryParseHtmlString("#FFF0D0", out warm);
            sun.color = warm;
            sun.intensity = 1.35f;
            RenderSettings.sun = sun;
        }

        GameObject Spawn(string label, Mesh mesh, Material mat, Vector3 pos, float yaw, float scale)
        {
            var go = new GameObject(label);
            go.transform.SetParent(transform);
            go.transform.SetPositionAndRotation(pos, Quaternion.Euler(0, yaw, 0));
            go.transform.localScale = Vector3.one * scale;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = mat;
            return go;
        }

        void Place(string label, Mesh mesh, Material mat, float x, float z, float scale)
        {
            Spawn(label, mesh, mat, new Vector3(x, MeshFactory.Height(x, z), z), Random.value * 360f, scale);
        }

        void Scatter(string label, Mesh[] meshes, Material mat, int count, float min, float max, float s0, float s1)
        {
            for (int i = 0; i < count; i++)
            {
                float a = Random.value * Mathf.PI * 2f;
                float r = Mathf.Sqrt(Random.Range(min * min, max * max));
                Place(label, meshes[Random.Range(0, meshes.Length)], mat, Mathf.Cos(a) * r, Mathf.Sin(a) * r, Random.Range(s0, s1));
            }
        }

        // Grass is drawn with GPU instancing in square cells, so there are no per-clump GameObjects.
        void BuildGrass(float radius, float size)
        {
            for (float x0 = -radius; x0 < radius; x0 += size)
                for (float z0 = -radius; z0 < radius; z0 += size)
                {
                    var list = new List<Matrix4x4>();
                    for (int i = 0; i < 900; i++)
                    {
                        float x = x0 + Random.value * size, z = z0 + Random.value * size;
                        float d = Mathf.Sqrt(x * x + z * z);
                        if (d < 1.6f || d > radius) continue;
                        if (d > 20f && Random.value < Mathf.InverseLerp(20f, radius, d)) continue;
                        float s = Random.Range(0.7f, 1.3f) * Mathf.Lerp(0.45f, 1f, Mathf.InverseLerp(1.6f, 5f, d));
                        list.Add(Matrix4x4.TRS(new Vector3(x, MeshFactory.Height(x, z) - 0.02f, z), Quaternion.Euler(0, Random.value * 360f, 0), Vector3.one * s));
                    }
                    if (list.Count == 0) continue;
                    var centre = new Vector3(x0 + size / 2, 0, z0 + size / 2);
                    cells.Add(new Cell { matrices = list.ToArray(), bounds = new Bounds(centre, new Vector3(size + 2, 12, size + 2)) });
                }
        }

        void Update()
        {
            Shader.SetGlobalFloat("_GustStrength", AmbientAudio.Gust);
            if (sun != null) sun.shadows = Settings.Shadows ? LightShadows.Soft : LightShadows.None;
            if (grass == null) return;
            foreach (var c in cells)
            {
                int n = Mathf.Min(1023, Mathf.RoundToInt(c.matrices.Length * Settings.Grass));
                if (n == 0) continue;
                var rp = new RenderParams(grassMat) { worldBounds = c.bounds, shadowCastingMode = ShadowCastingMode.Off, receiveShadows = true };
                Graphics.RenderMeshInstanced(rp, grass, 0, c.matrices, n);
            }
        }
    }
}
