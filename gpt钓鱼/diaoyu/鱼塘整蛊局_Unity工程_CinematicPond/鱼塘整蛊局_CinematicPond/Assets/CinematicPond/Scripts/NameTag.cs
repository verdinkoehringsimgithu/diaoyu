using UnityEngine;

namespace CinematicPond
{
    /// <summary>
    /// 观众头顶 ID 名牌：跟随 owner 头顶位置、始终正对相机。
    /// 结构：深色半透明描边底板（切角牌）+ 暖金 TextMesh 主字 + 深色阴影层，远岸小字也读得清。
    /// 由 ViewerJoinManager / PondProjectBuilder 通过 NameTag.Create(...) 创建；运行时和编辑器预览都可用。
    /// </summary>
    public class NameTag : MonoBehaviour
    {
        public Transform owner;
        public float height = 2.36f;
        public float baseScale = 0.94f;
        [Tooltip("参考距离（米）：名牌在 refDistance 处为 baseScale 大小；更远按距离等比放大，保证远岸观众 ID 也读得清")]
        public float refDistance = 14f;
        public float maxDistanceScale = 3.4f;
        public TextMesh mainText;
        public TextMesh shadowText;
        public Camera cam;

        MeshRenderer _plate, _border;
        static Font _font;
        static Material _plateMat, _borderMat;

        public static Font SharedFont
        {
            get
            {
                if (_font != null) return _font;
                try { _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); } catch { }
                if (_font == null) { try { _font = Resources.GetBuiltinResource<Font>("Arial.ttf"); } catch { } }
                if (_font == null) _font = Font.CreateDynamicFontFromOSFont(new[] { "Microsoft YaHei", "SimHei", "Arial" }, 64);
                return _font;
            }
        }

        /// <summary>在 parent 下创建一块跟着 owner 头顶走的名牌</summary>
        public static NameTag Create(Transform parent, Transform owner, string id, Camera cam, float height = 2.36f, float baseScale = 0.94f)
        {
            var go = new GameObject("NameTag_" + (string.IsNullOrEmpty(id) ? "viewer" : id));
            if (parent != null) go.transform.SetParent(parent, false);
            var tag = go.AddComponent<NameTag>();
            tag.owner = owner;
            tag.cam = cam;
            tag.height = height;
            tag.baseScale = baseScale;
            tag._border = MakePlate(go.transform, "Border", new Color(1f, 0.80f, 0.46f, 0.55f), 0.036f, 0.010f);
            tag._plate = MakePlate(go.transform, "Plate", new Color(0.035f, 0.045f, 0.085f, 0.62f), 0f, 0.006f);
            tag.mainText = MakeLayer(go.transform, "Text", new Color(1f, 0.94f, 0.72f, 1f), Vector3.zero);
            tag.shadowText = MakeLayer(go.transform, "Shadow", new Color(0.02f, 0.02f, 0.06f, 0.95f), new Vector3(0.016f, -0.022f, -0.004f));
            tag.SetText(id);
            tag.Follow();
            return tag;
        }

        static void EnsurePlateMaterials()
        {
            if (_plateMat != null) return;
            Shader sh = Shader.Find("CinematicPond/Unlit");
            if (sh == null) sh = Shader.Find("Sprites/Default");
            _plateMat = new Material(sh) { name = "NameTagPlate" };
            _plateMat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            _plateMat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            _plateMat.SetFloat("_ZWrite", 0f);
            _plateMat.SetFloat("_Cull", (float)UnityEngine.Rendering.CullMode.Off);
            _plateMat.renderQueue = 2990;
            _borderMat = new Material(_plateMat) { name = "NameTagPlateBorder" };
            _borderMat.renderQueue = 2988;
        }

        static MeshRenderer MakePlate(Transform parent, string name, Color color, float pad, float z)
        {
            EnsurePlateMaterials();
            Material mat = new Material(name == "Border" ? _borderMat : _plateMat);
            mat.SetColor("_Color", color.linear);
            mat.renderQueue = name == "Border" ? 2988 : 2990;

            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(0f, -0.012f, z);
            var mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = BuildOctagonMesh();
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
            mr.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
            go.transform.localScale = new Vector3(1f, 0.34f, 1f);
            return mr;
        }

        static Mesh _oct;
        static Mesh BuildOctagonMesh()
        {
            if (_oct != null) return _oct;
            // 单位宽 1、高 1 的切角矩形，四角切掉 0.10
            float c = 0.10f;
            Vector2[] pts =
            {
                new Vector2(-0.5f + c, -0.5f), new Vector2(0.5f - c, -0.5f), new Vector2(0.5f, -0.5f + c), new Vector2(0.5f, 0.5f - c),
                new Vector2(0.5f - c, 0.5f), new Vector2(-0.5f + c, 0.5f), new Vector2(-0.5f, 0.5f - c), new Vector2(-0.5f, -0.5f + c),
            };
            var verts = new Vector3[pts.Length + 1];
            var uvs = new Vector2[pts.Length + 1];
            var tris = new int[pts.Length * 3];
            verts[0] = Vector3.zero; uvs[0] = new Vector2(0.5f, 0.5f);
            for (int i = 0; i < pts.Length; i++)
            {
                verts[i + 1] = new Vector3(pts[i].x, pts[i].y, 0f);
                uvs[i + 1] = new Vector2(pts[i].x + 0.5f, pts[i].y + 0.5f);
                tris[i * 3] = 0; tris[i * 3 + 1] = i + 1; tris[i * 3 + 2] = (i + 1) % pts.Length + 1;
            }
            _oct = new Mesh { name = "NameTagPlateOct" };
            _oct.vertices = verts; _oct.uv = uvs; _oct.triangles = tris;
            _oct.RecalculateBounds();
            return _oct;
        }

        static TextMesh MakeLayer(Transform parent, string name, Color color, Vector3 localPos)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            var tm = go.AddComponent<TextMesh>();
            Font f = SharedFont;
            tm.font = f;
            tm.fontSize = 72;
            tm.characterSize = 0.034f;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            tm.lineSpacing = 0.9f;
            tm.color = color;
            var mr = go.GetComponent<MeshRenderer>();
            if (mr != null)
            {
                mr.sharedMaterial = f.material;
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                mr.receiveShadows = false;
            }
            return tm;
        }

        static float TextUnits(string t)
        {
            float w = 0f;
            foreach (char ch in t)
            {
                if (ch >= 0x2E80) w += 1.0f;         // CJK 全角
                else if (ch == ' ') w += 0.35f;
                else w += 0.62f;
            }
            return w;
        }

        public void SetText(string id)
        {
            string t = string.IsNullOrEmpty(id) ? "观众" : id;
            if (mainText != null) mainText.text = t;
            if (shadowText != null) shadowText.text = t;
            float w = Mathf.Max(0.86f, TextUnits(t) * 0.240f + 0.26f);
            if (_plate != null) _plate.transform.localScale = new Vector3(w, 0.345f, 1f);
            if (_border != null) _border.transform.localScale = new Vector3(w + 0.07f, 0.405f, 1f);
        }

        public void Follow()
        {
            if (owner == null) return;
            Camera c = cam != null ? cam : Camera.main;
            transform.position = owner.position + Vector3.up * height;
            if (c != null) transform.rotation = c.transform.rotation;
            float d = c != null ? Vector3.Distance(c.transform.position, transform.position) : refDistance;
            float k = Mathf.Clamp(d / Mathf.Max(1f, refDistance), 0.55f, maxDistanceScale);
            transform.localScale = Vector3.one * baseScale * k;
        }

        void LateUpdate()
        {
            Follow();
        }

        void OnDestroy()
        {
            if (_plate != null && _plate.sharedMaterial != null && Application.isPlaying) Destroy(_plate.sharedMaterial);
            if (_border != null && _border.sharedMaterial != null && Application.isPlaying) Destroy(_border.sharedMaterial);
        }
    }
}
