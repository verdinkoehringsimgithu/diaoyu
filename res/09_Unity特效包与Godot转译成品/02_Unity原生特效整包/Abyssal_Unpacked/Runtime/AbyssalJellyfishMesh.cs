// ABYSSAL — Deep-Sea Atmosphere Shaders for Unity 6 URP
// Procedural jellyfish mesh: lathed double-layer bell + tube tentacles.
// Bell sits above object Y = 0, tentacles hang below (matches the
// Bioluminescent shader's "Tentacle Start" = 0 default).
using System.Collections.Generic;
using UnityEngine;

namespace Abyssal
{
    [ExecuteAlways]
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    [AddComponentMenu("Abyssal/Jellyfish Mesh")]
    public sealed class AbyssalJellyfishMesh : MonoBehaviour
    {
        [Header("Bell")]
        [Min(0.05f)] public float bellRadius = 0.95f;
        [Min(0.05f)] public float bellHeight = 0.62f;
        [Range(0.5f, 0.98f)] public float innerBellScale = 0.86f;
        [Range(8, 64)] public int radialSegments = 32;
        [Range(4, 32)] public int bellRings = 12;

        [Header("Tentacles")]
        [Range(0, 32)] public int tentacleCount = 9;
        [Min(0.1f)] public float tentacleLength = 3.2f;
        [Min(0.002f)] public float tentacleRadius = 0.022f;
        [Range(2, 64)] public int tentacleSegments = 24;
        public int seed = 1;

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
                m_Mesh = new Mesh { name = "Abyssal Jellyfish (procedural)" };
                m_Mesh.hideFlags = HideFlags.DontSave;
            }
            var verts = new List<Vector3>();
            var norms = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();

            AddBell(verts, norms, uvs, tris, 1f, 0f, false);
            AddBell(verts, norms, uvs, tris, innerBellScale, -0.22f * bellHeight / 0.62f, true);

            var rng = new System.Random(seed);
            for (int t = 0; t < tentacleCount; t++)
            {
                float a = (t + (float)rng.NextDouble() * 0.3f) / Mathf.Max(1, tentacleCount) * Mathf.PI * 2f;
                float r = bellRadius * (0.55f + 0.1f * (float)rng.NextDouble());
                float len = tentacleLength * (0.7f + 0.3f * (float)rng.NextDouble());
                AddTentacle(verts, norms, uvs, tris, new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r), len);
            }

            m_Mesh.Clear();
            m_Mesh.indexFormat = verts.Count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16;
            m_Mesh.SetVertices(verts);
            m_Mesh.SetNormals(norms);
            m_Mesh.SetUVs(0, uvs);
            m_Mesh.SetTriangles(tris, 0);
            m_Mesh.RecalculateBounds();
            // Generous bounds: vertex animation moves tentacles sideways.
            var b = m_Mesh.bounds; b.Expand(new Vector3(1f, 0.2f, 1f) * tentacleLength * 0.3f); m_Mesh.bounds = b;
            GetComponent<MeshFilter>().sharedMesh = m_Mesh;
        }

        // Bell profile: y = h * (1 - (r/R)^2.2), lathed around Y.
        void AddBell(List<Vector3> v, List<Vector3> n, List<Vector2> uv, List<int> tri, float scale, float yOffset, bool flip)
        {
            int start = v.Count;
            float R = bellRadius * scale, H = bellHeight * scale;
            for (int ring = 0; ring <= bellRings; ring++)
            {
                float k = ring / (float)bellRings;               // 0 = top, 1 = rim
                float r = R * Mathf.Sin(k * Mathf.PI * 0.5f);
                float y = H * (1f - Mathf.Pow(r / R, 2.2f)) + yOffset;
                for (int s = 0; s <= radialSegments; s++)
                {
                    float a = s / (float)radialSegments * Mathf.PI * 2f;
                    var p = new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r);
                    v.Add(p);
                    // analytic-ish normal of an ellipsoid-like dome
                    var nn = new Vector3(p.x / (R * R), (y - yOffset) / (H * H) + 0.15f, p.z / (R * R)).normalized;
                    n.Add(flip ? -nn : nn);
                    uv.Add(new Vector2(s / (float)radialSegments, 1f - k));
                }
            }
            int w = radialSegments + 1;
            for (int ring = 0; ring < bellRings; ring++)
                for (int s = 0; s < radialSegments; s++)
                {
                    int i0 = start + ring * w + s, i1 = i0 + 1, i2 = i0 + w, i3 = i2 + 1;
                    if (!flip) { tri.Add(i0); tri.Add(i1); tri.Add(i2); tri.Add(i1); tri.Add(i3); tri.Add(i2); }
                    else { tri.Add(i0); tri.Add(i2); tri.Add(i1); tri.Add(i1); tri.Add(i2); tri.Add(i3); }
                }
        }

        void AddTentacle(List<Vector3> v, List<Vector3> n, List<Vector2> uv, List<int> tri, Vector3 root, float length)
        {
            const int sides = 4;
            int start = v.Count;
            for (int i = 0; i <= tentacleSegments; i++)
            {
                float k = i / (float)tentacleSegments;
                float rad = tentacleRadius * (1f - 0.8f * k);
                Vector3 c = root * (1f - 0.25f * k) + Vector3.down * (length * k);
                for (int s = 0; s <= sides; s++)
                {
                    float a = s / (float)sides * Mathf.PI * 2f;
                    var dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                    v.Add(c + dir * rad);
                    n.Add(dir);
                    uv.Add(new Vector2(s / (float)sides, 1f - k));
                }
            }
            int w = sides + 1;
            for (int i = 0; i < tentacleSegments; i++)
                for (int s = 0; s < sides; s++)
                {
                    int i0 = start + i * w + s, i1 = i0 + 1, i2 = i0 + w, i3 = i2 + 1;
                    tri.Add(i0); tri.Add(i2); tri.Add(i1); tri.Add(i1); tri.Add(i2); tri.Add(i3);
                }
        }
    }
}
