// ABYSSAL — Deep-Sea Atmosphere Shaders for Unity 6 URP
// Procedural kelp cluster: several twisted blade strips.
// UV.x = across the blade (0..1), UV.y = root (0) to tip (1) — the Kelp
// shader uses UV.y for sway weight and colour, UV for the blade outline.
using System.Collections.Generic;
using UnityEngine;

namespace Abyssal
{
    [ExecuteAlways]
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    [AddComponentMenu("Abyssal/Kelp Mesh")]
    public sealed class AbyssalKelpMesh : MonoBehaviour
    {
        [Range(1, 12)] public int blades = 4;
        [Min(0.2f)] public float height = 8f;
        [Range(0f, 0.6f)] public float heightVariation = 0.35f;
        [Min(0.02f)] public float width = 0.45f;
        [Range(2, 64)] public int segments = 24;
        [Tooltip("Radians of twist over the full height.")]
        public float twist = 3f;
        [Min(0f)] public float spread = 0.35f;
        public int seed = 7;

        Mesh m_Mesh;

        void OnEnable() => Rebuild();
        void OnValidate() => Rebuild();

        void OnDestroy()
        {
            if (m_Mesh == null) return;
            if (Application.isPlaying) Destroy(m_Mesh); else DestroyImmediate(m_Mesh);
        }

        public void Rebuild()
        {
            if (m_Mesh == null)
            {
                m_Mesh = new Mesh { name = "Abyssal Kelp (procedural)" };
                m_Mesh.hideFlags = HideFlags.DontSave;
            }
            var v = new List<Vector3>();
            var n = new List<Vector3>();
            var uv = new List<Vector2>();
            var tri = new List<int>();
            var rng = new System.Random(seed);

            for (int b = 0; b < blades; b++)
            {
                float h = height * (1f - heightVariation * (float)rng.NextDouble());
                float baseAngle = (float)rng.NextDouble() * Mathf.PI * 2f;
                var root = new Vector3((float)rng.NextDouble() - 0.5f, 0f, (float)rng.NextDouble() - 0.5f) * spread;
                float lean = ((float)rng.NextDouble() - 0.5f) * 0.25f;
                int start = v.Count;
                for (int i = 0; i <= segments; i++)
                {
                    float k = i / (float)segments;
                    float a = baseAngle + twist * k;
                    var across = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                    var normal = new Vector3(-across.z, 0f, across.x);
                    var c = root + new Vector3(lean * k * k * h * 0.3f, k * h, 0f);
                    v.Add(c - across * (width * 0.5f)); n.Add(normal); uv.Add(new Vector2(0f, k));
                    v.Add(c + across * (width * 0.5f)); n.Add(normal); uv.Add(new Vector2(1f, k));
                }
                for (int i = 0; i < segments; i++)
                {
                    int i0 = start + i * 2;
                    tri.Add(i0); tri.Add(i0 + 2); tri.Add(i0 + 1);
                    tri.Add(i0 + 1); tri.Add(i0 + 2); tri.Add(i0 + 3);
                }
            }

            m_Mesh.Clear();
            m_Mesh.SetVertices(v);
            m_Mesh.SetNormals(n);
            m_Mesh.SetUVs(0, uv);
            m_Mesh.SetTriangles(tri, 0);
            m_Mesh.RecalculateBounds();
            var bb = m_Mesh.bounds; bb.Expand(new Vector3(2f, 0f, 2f)); m_Mesh.bounds = bb;  // room for sway
            GetComponent<MeshFilter>().sharedMesh = m_Mesh;
        }
    }
}
