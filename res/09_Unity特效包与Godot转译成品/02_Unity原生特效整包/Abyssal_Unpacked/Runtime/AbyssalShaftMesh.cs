// ABYSSAL — Deep-Sea Atmosphere Shaders for Unity 6 URP
// Procedural open truncated cone for the Light Shaft shader.
// Object Y runs from -1 (bottom, wide) to +1 (top, narrow). Scale Y on the
// Transform to set the length; rotate to align with your sun.
using System.Collections.Generic;
using UnityEngine;

namespace Abyssal
{
    [ExecuteAlways]
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    [AddComponentMenu("Abyssal/Light Shaft Mesh")]
    public sealed class AbyssalShaftMesh : MonoBehaviour
    {
        [Min(0.01f)] public float bottomRadius = 1.6f;
        [Min(0.01f)] public float topRadius = 0.6f;
        [Range(6, 64)] public int radialSegments = 24;
        [Range(1, 16)] public int heightSegments = 4;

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
                m_Mesh = new Mesh { name = "Abyssal Light Shaft (procedural)" };
                m_Mesh.hideFlags = HideFlags.DontSave;
            }
            var v = new List<Vector3>();
            var n = new List<Vector3>();
            var uv = new List<Vector2>();
            var tri = new List<int>();
            float slope = (bottomRadius - topRadius) / 2f;
            for (int j = 0; j <= heightSegments; j++)
            {
                float k = j / (float)heightSegments;           // 0 bottom .. 1 top
                float y = -1f + 2f * k;
                float r = Mathf.Lerp(bottomRadius, topRadius, k);
                for (int i = 0; i <= radialSegments; i++)
                {
                    float a = i / (float)radialSegments * Mathf.PI * 2f;
                    var dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                    v.Add(dir * r + Vector3.up * y);
                    n.Add((dir + Vector3.up * slope).normalized);
                    uv.Add(new Vector2(i / (float)radialSegments, k));
                }
            }
            int w = radialSegments + 1;
            for (int j = 0; j < heightSegments; j++)
                for (int i = 0; i < radialSegments; i++)
                {
                    int i0 = j * w + i, i1 = i0 + 1, i2 = i0 + w, i3 = i2 + 1;
                    tri.Add(i0); tri.Add(i2); tri.Add(i1); tri.Add(i1); tri.Add(i2); tri.Add(i3);
                }
            m_Mesh.Clear();
            m_Mesh.SetVertices(v);
            m_Mesh.SetNormals(n);
            m_Mesh.SetUVs(0, uv);
            m_Mesh.SetTriangles(tri, 0);
            m_Mesh.RecalculateBounds();
            GetComponent<MeshFilter>().sharedMesh = m_Mesh;
        }
    }
}
