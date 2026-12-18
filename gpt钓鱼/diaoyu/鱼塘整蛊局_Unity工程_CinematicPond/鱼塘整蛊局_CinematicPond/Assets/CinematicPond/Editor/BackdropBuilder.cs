#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace CinematicPond.EditorTools
{
    /// <summary>
    /// 暮色山塘 · 远景背板（程序化生成，全部为真实 3D 网格 + 顶点色，不依赖外部模型）：
    ///  · 外湖对岸的起伏山坡 / 层叠远山山脊（暮色渐变 + 暖色山尖）
    ///  · 约 150 棵程序化树木（松树 / 阔叶 / 银杏金 / 红枫 / 垂柳 / 花树），组成远岸林带
    ///  · 山坡上的村落（暖光窗）、五层宝塔、湖面渔舟；孔明灯升空、萤火虫、流动雾带
    ///  · 远岸两盏暖色补光，把观众与岸线照亮
    /// 由 PondProjectBuilder.BuildScene 调用（退出 Play 后执行“全部执行”会一并重建）。
    /// </summary>
    public static class BackdropBuilder
    {
        const string MaterialsDir = "Assets/CinematicPond/Materials";
        const string TexturesDir = "Assets/CinematicPond/Textures";

        static Material _backdropMat, _additiveMat, _mistMat;
        static System.Random _rng;
        static Transform _root;

        /* ============================ 入口 ============================ */

        public static void Build()
        {
            _rng = new System.Random(20261218);
            var rootGo = new GameObject("Backdrop_Dusk");
            _root = rootGo.transform;

            SetupMaterials();
            if (_backdropMat == null) { Debug.LogWarning("[Backdrop] 缺少 Backdrop 着色器，跳过远景背板"); return; }

            // 1) 地形：山坡 + 两层山脊
            var terrain = new MB();
            BuildHillside(terrain);
            Commit(terrain, "BG_Hillside", _backdropMat);

            var ridge = new MB();
            // 远山（最远一层，低饱和蓝紫，山尖带一点晚霞暖粉）、中景丘陵
            BuildRidge(ridge, 122f, 12.0f, 6.5f, -190f, 190f, 4.0f, 1.0f, 0.0f,
                H("#262a56"), H("#3a3a70"), H("#a06a8a"), 0.60f);
            BuildRidge(ridge, 88f, 7.0f, 4.8f, -150f, 150f, 3.5f, 1.3f, 1.7f,
                H("#1b2848"), H("#2c4660"), H("#9a6478"), 0.62f);
            BuildRidge(ridge, 66f, 3.0f, 2.2f, -110f, 110f, 3.0f, 2.6f, 3.1f,
                H("#12202e"), H("#1e3a44"), H("#7a5666"), 0.68f);
            Commit(ridge, "BG_Ridges", _backdropMat);

            // 2) 树林
            var trees = new MB();
            BuildTrees(trees);
            Commit(trees, "BG_Trees", _backdropMat);

            // 3) 建筑与渔舟（实体）
            var props = new MB();
            var glow = new MB();
            BuildVillage(props, glow);
            BuildPagoda(props, glow, new Vector3(-10.8f, HillY(-10.8f, 41f), 41f), 0.62f);
            BuildBoat(props, glow, new Vector3(-8.8f, -0.26f, 20.8f), 0.55f);
            BuildBoat(props, glow, new Vector3(9.6f, -0.26f, 24.5f), -0.9f);
            // 远岸两侧的灯笼杆（暖光点）
            BuildShoreLanterns(props, glow);
            Commit(props, "BG_Village", _backdropMat);
            Commit(glow, "BG_GlowStatic", _additiveMat);

            // 4) 雾带（流动）
            BuildMist();

            // 5) 孔明灯 + 萤火虫（动画小物件）
            BuildSkyLanterns();
            BuildFireflies();
            BuildNightSky();

            // 6) 远岸暖色补光，让对岸观众不再是一排黑影
            AddBankFillLights();

            Debug.Log("[Backdrop] 远景背板生成完毕：山坡/山脊/树林/村落/宝塔/渔舟/孔明灯/萤火虫/雾带/星空月色");
        }

        /* ============================ 材质 ============================ */

        static void SetupMaterials()
        {
            _backdropMat = Mat("BG_Backdrop.mat", "CinematicPond/Backdrop", m =>
            {
                m.SetColor("_Tint", Color.white);
                m.SetColor("_HazeColor", H("#5a4a78"));      // 暮色雾霭（灰紫）
                m.SetFloat("_HazeStart", 24f);
                m.SetFloat("_HazeEnd", 150f);
                m.SetFloat("_HazeMax", 0.70f);
            });
            _additiveMat = Mat("BG_Additive.mat", "CinematicPond/AdditiveGlow", m =>
            {
                var tex = LoadTexture(TexturesDir + "/glow_soft.png", TextureWrapMode.Clamp, true);
                m.SetTexture("_MainTex", tex);
                m.SetColor("_Color", Color.white);
                m.SetFloat("_Intensity", 1.0f);
                m.SetFloat("_SrcBlend", (float)BlendMode.One);
                m.SetFloat("_DstBlend", (float)BlendMode.One);
                m.renderQueue = 3010;
            });
            _mistMat = Mat("BG_Mist.mat", "CinematicPond/MistBand", m =>
            {
                m.SetColor("_Color", Color.white);
                m.SetFloat("_Intensity", 1f);
                m.SetVector("_Scale", new Vector4(3.2f, 1.15f, 0, 0));
                m.SetFloat("_Speed", 0.035f);
                m.SetFloat("_Soft", 0.30f);
                m.SetFloat("_Seed", 0f);
            });
        }

        static Material Mat(string name, string shaderName, Action<Material> setup)
        {
            Shader sh = Shader.Find(shaderName);
            if (sh == null) { Debug.LogError("[Backdrop] 找不到着色器 " + shaderName); return null; }
            string path = MaterialsDir + "/" + name;
            Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                if (!AssetDatabase.IsValidFolder(MaterialsDir)) AssetDatabase.CreateFolder("Assets/CinematicPond", "Materials");
                m = new Material(sh);
                AssetDatabase.CreateAsset(m, path);
            }
            else if (m.shader != sh) m.shader = sh;
            setup?.Invoke(m);
            EditorUtility.SetDirty(m);
            return m;
        }

        static Texture2D LoadTexture(string path, TextureWrapMode wrap, bool alphaTransparency)
        {
            var imp = AssetImporter.GetAtPath(path) as TextureImporter;
            if (imp != null)
            {
                bool dirty = false;
                if (imp.wrapMode != wrap) { imp.wrapMode = wrap; dirty = true; }
                if (imp.alphaIsTransparency != alphaTransparency) { imp.alphaIsTransparency = alphaTransparency; dirty = true; }
                if (!imp.mipmapEnabled) { imp.mipmapEnabled = true; dirty = true; }
                if (dirty) imp.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        /* ============================ 调色板（sRGB → 线性） ============================ */

        static Color H(string hex)
        {
            if (ColorUtility.TryParseHtmlString(hex.StartsWith("#") ? hex : "#" + hex, out Color c)) return c.linear;
            return Color.white;
        }
        static Color Mix(Color a, Color b, float t) => Color.Lerp(a, b, Mathf.Clamp01(t));

        /* ============================ 地形函数 ============================ */

        /// <summary>对岸山坡高度：从岸外 z=16.5 的低洼缓缓抬升，带柔和起伏</summary>
        public static float HillY(float x, float z)
        {
            float t = Mathf.InverseLerp(16.4f, 56f, z);
            float s = t * t * (3f - 2f * t);
            float und = (Mathf.Sin(x * 0.105f + z * 0.06f + 0.7f) * 0.85f + Mathf.Sin(x * 0.21f + 1.9f - z * 0.03f) * 0.38f) * s;
            float edge = Mathf.Clamp01((z - 16.4f) / 3.2f);          // 贴着岸外沿平缓接上
            return Mathf.Lerp(-0.28f, 4.3f, s) + und * edge;
        }

        static float FrustumHalf(float z) => (z + 20.5f) * 0.40f + 5f;

        /* ============================ 地形网格 ============================ */

        static void BuildHillside(MB mb)
        {
            float[] zs = { 16.4f, 17.6f, 19f, 21f, 23.5f, 26.5f, 30f, 34f, 38.5f, 43.5f, 49f, 55f, 60f };
            float x0 = -84f, x1 = 84f; int nx = 70;
            var idx = new int[zs.Length, nx + 1];
            Color cLow = H("#0d1a20"), cMid = H("#17342f"), cHigh = H("#21473c"), cWarm = H("#4a4a4a");
            for (int r = 0; r < zs.Length; r++)
            {
                float z = zs[r];
                for (int i = 0; i <= nx; i++)
                {
                    float x = Mathf.Lerp(x0, x1, i / (float)nx);
                    float y = HillY(x, z);
                    float n = 0.5f + 0.5f * Mathf.Sin(x * 0.33f + z * 0.19f) * Mathf.Sin(x * 0.11f - z * 0.27f + 1.3f);
                    float t = Mathf.InverseLerp(16.4f, 52f, z);
                    Color c = Mix(Mix(cLow, cMid, t), cHigh, n * 0.55f * t);
                    // 更远的坡面略微偏蓝紫，和山脊衔接
                    c = Mix(c, H("#243a4a"), Mathf.Clamp01((z - 44f) / 22f) * 0.6f);
                    idx[r, i] = mb.Vert(new Vector3(x, y, z), c);
                }
            }
            for (int r = 0; r < zs.Length - 1; r++)
                for (int i = 0; i < nx; i++)
                {
                    int a = idx[r, i], b = idx[r, i + 1], c = idx[r + 1, i + 1], d = idx[r + 1, i];
                    mb.Tri(a, c, b); mb.Tri(a, d, c);
                }
        }

        static void BuildRidge(MB mb, float zFront, float hBase, float hAmp, float xMin, float xMax, float step,
            float zJitter, float seed, Color cBottom, Color cMid, Color cTip, float rimStart)
        {
            int n = Mathf.CeilToInt((xMax - xMin) / step);
            Func<float, float> hf = x =>
            {
                float w = hBase + hAmp * (0.50f * Mathf.Sin(x * 0.043f + seed) + 0.28f * Mathf.Sin(x * 0.103f + seed * 2.1f + 0.8f)
                          + 0.15f * Mathf.Sin(x * 0.213f + seed * 3.7f + 2.0f) + 0.07f * Mathf.Sin(x * 0.47f + seed));
                return Mathf.Max(0.8f, w);
            };
            float hMax = 0.01f;
            for (int i = 0; i <= n; i++) hMax = Mathf.Max(hMax, hf(Mathf.Lerp(xMin, xMax, i / (float)n)));

            int prevLo = -1, prevHi = -1;
            for (int i = 0; i <= n; i++)
            {
                float x = Mathf.Lerp(xMin, xMax, i / (float)n);
                float h = hf(x);
                float z = zFront + Mathf.Sin(x * 0.08f + seed * 2.3f) * 1.6f * (zJitter > 0 ? 1f : 0f) + zJitter * 0f;
                float crest = Mathf.SmoothStep(rimStart, 1.0f, h / hMax);
                Color top = Mix(cMid, cTip, crest);
                int lo = mb.Vert(new Vector3(x, -1.2f, z), cBottom);
                int hi = mb.Vert(new Vector3(x, h, z), top);
                if (i > 0)
                {
                    mb.Tri(prevLo, hi, lo); mb.Tri(prevLo, prevHi, hi);
                }
                prevLo = lo; prevHi = hi;
            }
        }

        /* ============================ 树林 ============================ */

        static readonly Color[][] RoundPalettes =
        {
            new Color[] { H("#0c2624"), H("#1d443c"), H("#9a6248") },   // 深青松绿
            new Color[] { H("#12352e"), H("#2a5a48"), H("#b07a58") },   // 青玉绿
            new Color[] { H("#3e2a18"), H("#8a5a2e"), H("#d09a5a") },   // 暮色银杏（低饱和金）
            new Color[] { H("#3a1a1e"), H("#7e3832"), H("#b86452") },   // 暗红枫
            new Color[] { H("#32202e"), H("#75455c"), H("#b88898") },   // 暮粉花树（灰粉）
            new Color[] { H("#262a18"), H("#5e5a30"), H("#b0905a") },   // 橄榄褐绿
        };

        static void BuildTrees(MB mb)
        {
            int placed = 0, guard = 0;
            while (placed < 118 && guard++ < 1400)
            {
                float z = Mathf.Lerp(25f, 50f, (float)Math.Pow(Rnd(), 0.82));
                float half = FrustumHalf(z) * 0.96f;
                float x = (float)(Rnd() * 2 - 1) * Mathf.Min(half, 36f);
                if (z < 26.5f && Mathf.Abs(x) < 9.5f) continue;                       // 远岸正后方留出观众视线
                float y = HillY(x, z);

                // 村落 / 宝塔位置留空
                if (x > 9.5f && x < 30.5f && z > 34f && z < 53f) continue;
                if (Mathf.Abs(x + 10.8f) < 2.4f && z > 38f && z < 45f) continue;

                float r = (float)Rnd();
                float scale = Mathf.Lerp(0.70f, 1.02f, (float)Rnd()) * Mathf.Lerp(0.94f, 1.10f, Mathf.InverseLerp(25f, 46f, z));
                if (r < 0.44f) Pine(mb, new Vector3(x, y - 0.2f, z), scale);
                else if (r < 0.90f) Leafy(mb, new Vector3(x, y - 0.2f, z), scale);
                else Willow(mb, new Vector3(x, y - 0.2f, z), scale);
                placed++;
            }

            // 远岸两侧：低矮灌木与几棵小树，柔和过渡到岸边，不遮挡观众
            for (int i = 0; i < 16; i++)
            {
                float z = Mathf.Lerp(17.0f, 23.5f, (float)Rnd());
                float side = (i % 2 == 0) ? -1f : 1f;
                float x = side * Mathf.Lerp(10.6f, 23f, (float)Rnd());
                Vector3 p = new Vector3(x, HillY(x, z) - 0.05f, z);
                float s = Mathf.Lerp(0.55f, 0.95f, (float)Rnd());
                if (i % 3 == 0) Leafy(mb, p, s * 0.82f, RoundPalettes[i % RoundPalettes.Length]);
                else
                {
                    Color cb = H("#0c2024"), ct = H("#1f4a3e");
                    float r = Mathf.Lerp(0.7f, 1.4f, (float)Rnd()) * s;
                    mb.Blob(p + Vector3.up * r * 0.5f, new Vector3(r, r * 0.72f, r * 0.9f), cb, Mix(ct, H("#8a5e48"), 0.35f), 5, 8, 0.18f);
                }
            }
        }

        static void Pine(MB mb, Vector3 p, float s, Color? cDark = null, Color? cMidIn = null, Color? cTipIn = null)
        {
            Color cDark2 = H("#0a2226"), cMid = H("#1a443e"), cTip = H("#a0644c");
            if (cDark.HasValue) cDark2 = cDark.Value;
            if (cMidIn.HasValue) cMid = cMidIn.Value;
            if (cTipIn.HasValue) cTip = cTipIn.Value;

            float trunkH = 2.2f * s;
            mb.Tube(p, 0.16f * s, 0.10f * s, trunkH, 5, H("#241812"), Mix(H("#241812"), H("#4a2e20"), 0.4f));
            int layers = 4;
            float y = trunkH * 0.62f;
            float r0 = 1.75f * s;
            float hLayer = 2.15f * s;
            for (int i = 0; i < layers; i++)
            {
                float k = i / (float)(layers - 1);
                float rad = r0 * Mathf.Lerp(1f, 0.34f, k) * Mathf.Lerp(0.9f, 1.08f, (float)Rnd());
                Color cb = Mix(cDark2, cMid, 0.25f + 0.45f * k);
                Color ct = Mix(Mix(cMid, cTip, 0.18f), cTip, k * k * 0.62f);
                float ox = ((float)Rnd() - 0.5f) * 0.25f * s, oz = ((float)Rnd() - 0.5f) * 0.25f * s;
                mb.Cone(new Vector3(p.x + ox, p.y + y, p.z + oz), rad, hLayer * Mathf.Lerp(1.05f, 0.9f, k), 8, cb, ct, 0.06f * s);
                y += hLayer * 0.58f;
            }
        }

        static void Leafy(MB mb, Vector3 p, float s, Color[] pal = null)
        {
            if (pal == null) pal = RoundPalettes[(int)(Rnd() * RoundPalettes.Length) % RoundPalettes.Length];
            float trunkH = 2.4f * s;
            mb.Tube(p, 0.17f * s, 0.11f * s, trunkH, 5, H("#22160f"), H("#43291c"));
            float R = 1.9f * s;
            int blobs = 4 + (int)(Rnd() * 2.99f);
            // 主冠
            Vector3 cc = new Vector3(p.x, p.y + trunkH + R * 0.62f, p.z);
            mb.Blob(cc, new Vector3(R, R * 0.86f, R * 0.92f) * 1.05f, pal[0], Mix(pal[1], pal[2], 0.22f), 6, 9, 0.14f);
            for (int i = 1; i < blobs; i++)
            {
                float a = (float)(Rnd() * 6.283f);
                float d = R * Mathf.Lerp(0.45f, 0.8f, (float)Rnd());
                Vector3 c = cc + new Vector3(Mathf.Cos(a) * d, Mathf.Lerp(-0.45f, 0.5f, (float)Rnd()) * R * 0.8f, Mathf.Sin(a) * d * 0.8f);
                float rb = R * Mathf.Lerp(0.45f, 0.68f, (float)Rnd());
                mb.Blob(c, new Vector3(rb, rb * 0.84f, rb * 0.9f), pal[0], Mix(pal[1], pal[2], 0.30f + 0.22f * (float)Rnd()), 5, 8, 0.16f);
            }
            // 冠顶受晚霞照亮的一团
            mb.Blob(cc + new Vector3(0.1f * R, 0.52f * R, -0.05f * R), new Vector3(R * 0.52f, R * 0.40f, R * 0.5f), Mix(pal[1], pal[2], 0.34f), Mix(pal[1], pal[2], 0.62f), 5, 8, 0.1f);
        }

        static void Willow(MB mb, Vector3 p, float s)
        {
            Color cD = H("#122c26"), cM = H("#2e5440"), cT = H("#8aa068");
            float trunkH = 2.1f * s;
            mb.Tube(p, 0.18f * s, 0.12f * s, trunkH, 5, H("#22160f"), H("#4a2e1e"));
            float R = 2.0f * s;
            Vector3 cc = new Vector3(p.x, p.y + trunkH + R * 0.42f, p.z);
            mb.Blob(cc, new Vector3(R * 1.12f, R * 0.78f, R * 0.95f), cD, cM, 6, 10, 0.16f);
            for (int i = 0; i < 4; i++)
            {
                float a = (float)(Rnd() * 6.283f);
                Vector3 c = cc + new Vector3(Mathf.Cos(a) * R * 0.7f, -R * 0.28f, Mathf.Sin(a) * R * 0.6f);
                mb.Blob(c, new Vector3(R * 0.42f, R * 0.62f, R * 0.42f), cD, Mix(cM, cT, 0.5f), 5, 7, 0.15f);
            }
        }

        /* ============================ 建筑 / 渔舟 ============================ */

        static void BuildVillage(MB mb, MB glow)
        {
            // 右坡上的小村：错落 7 户，窗里透出暖光
            float[,] houses =
            {
                { 11.8f, 38.5f, 2.6f, 2.2f, 1.9f, 1.25f },
                { 15.6f, 41.0f, 3.1f, 2.4f, 2.2f, 1.45f },
                { 19.6f, 39.6f, 2.4f, 2.0f, 1.8f, 1.15f },
                { 23.4f, 43.2f, 3.2f, 2.5f, 2.3f, 1.5f },
                { 15.2f, 46.0f, 2.8f, 2.2f, 2.0f, 1.3f },
                { 19.8f, 47.8f, 3.3f, 2.5f, 2.4f, 1.55f },
                { 27.6f, 47.6f, 2.6f, 2.1f, 1.9f, 1.2f },
            };
            for (int i = 0; i < houses.GetLength(0); i++)
            {
                float x = houses[i, 0], z = houses[i, 1];
                Vector3 c = new Vector3(x, HillY(x, z) - 0.25f, z);
                House(mb, glow, c, houses[i, 2], houses[i, 3], houses[i, 4], houses[i, 5]);
            }
        }

        static void House(MB mb, MB glow, Vector3 c, float w, float d, float wallH, float roofH)
        {
            Color cWallB = H("#2e2a48"), cWallT = H("#8a5f6a");
            Color cRoofB = H("#141831"), cRoofT = H("#7c4660");
            float x0 = c.x - w * 0.5f, x1 = c.x + w * 0.5f, z0 = c.z - d * 0.5f, z1 = c.z + d * 0.5f, y0 = c.y, y1 = c.y + wallH;
            // 四面墙（下暗上暖）
            mb.Quad(new Vector3(x0, y0, z0), new Vector3(x1, y0, z0), new Vector3(x1, y1, z0), new Vector3(x0, y1, z0), cWallB, cWallB, cWallT, cWallT);
            mb.Quad(new Vector3(x1, y0, z0), new Vector3(x1, y0, z1), new Vector3(x1, y1, z1), new Vector3(x1, y1, z0), cWallB, cWallB, cWallT, cWallT);
            mb.Quad(new Vector3(x1, y0, z1), new Vector3(x0, y0, z1), new Vector3(x0, y1, z1), new Vector3(x1, y1, z1), cWallB, cWallB, cWallT, cWallT);
            mb.Quad(new Vector3(x0, y0, z1), new Vector3(x0, y0, z0), new Vector3(x0, y1, z0), new Vector3(x0, y1, z1), cWallB, cWallB, cWallT, cWallT);
            // 屋顶（悬山式：前后两坡 + 山墙三角）
            float ov = 0.42f, ridgeX0 = x0 - ov, ridgeX1 = x1 + ov, eaveZ0 = z0 - ov, eaveZ1 = z1 + ov;
            float yr = y1 + roofH, ym = y1 - 0.05f;
            Color cR0 = Mix(cRoofB, cRoofT, 0.15f), cR1 = Mix(cRoofB, cRoofT, 0.85f);
            // 前坡（朝镜头 -Z）
            mb.Quad(new Vector3(ridgeX0, ym, eaveZ0), new Vector3(ridgeX1, ym, eaveZ0), new Vector3(ridgeX1, yr, c.z), new Vector3(ridgeX0, yr, c.z), cR0, cR0, cR1, cR1);
            // 后坡
            mb.Quad(new Vector3(ridgeX1, ym, eaveZ1), new Vector3(ridgeX0, ym, eaveZ1), new Vector3(ridgeX0, yr, c.z), new Vector3(ridgeX1, yr, c.z), cR0, cR0, cR1, cR1);
            // 山墙三角
            Color cG = Mix(cWallT, cRoofT, 0.35f);
            mb.Tri(mb.Vert(new Vector3(x0, y1, z0), cG), mb.Vert(new Vector3(x0, y1, z1), cG), mb.Vert(new Vector3(x0, yr, c.z), cR1));
            mb.Tri(mb.Vert(new Vector3(x1, y1, z1), cG), mb.Vert(new Vector3(x1, y1, z0), cG), mb.Vert(new Vector3(x1, yr, c.z), cR1));
            // 屋脊
            mb.Quad(new Vector3(ridgeX0, yr, c.z - 0.05f), new Vector3(ridgeX1, yr, c.z - 0.05f), new Vector3(ridgeX1, yr + 0.12f, c.z), new Vector3(ridgeX0, yr + 0.12f, c.z), cR1, cR1, Mix(cR1, H("#ffd0a0"), 0.35f), Mix(cR1, H("#ffd0a0"), 0.35f));

            // 暖光窗（朝镜头一面 2 扇）+ 门口 + 光晕
            float winY = y0 + wallH * 0.52f;
            AddGlowQuad(glow, new Vector3(c.x - w * 0.24f, winY, z0 - 0.03f), 0.62f, 0.72f, new Color(1f, 0.72f, 0.36f, 0.95f), true);
            AddGlowQuad(glow, new Vector3(c.x + w * 0.24f, winY, z0 - 0.03f), 0.62f, 0.72f, new Color(1f, 0.72f, 0.36f, 0.95f), true);
            AddGlowQuad(glow, new Vector3(c.x, y0 + wallH * 0.42f, z0 - 0.30f), w * 2.4f, wallH * 2.6f, new Color(1f, 0.62f, 0.32f, 0.22f), false);
        }

        static void BuildPagoda(MB mb, MB glow, Vector3 basePos, float s)
        {
            Color cWallB = H("#2a2648"), cWallT = H("#946070"), cRoofB = H("#131730"), cRoofT = H("#7a4662"), cFin = H("#ffcf8a");
            float y = basePos.y;
            int tiers = 5;
            for (int k = 0; k < tiers; k++)
            {
                float bw = (3.5f - 0.42f * k) * s;
                float bh = 1.9f * s;
                // 塔身
                float x0 = basePos.x - bw * 0.5f, x1 = basePos.x + bw * 0.5f, z0 = basePos.z - bw * 0.5f, z1 = basePos.z + bw * 0.5f;
                mb.Quad(new Vector3(x0, y, z0), new Vector3(x1, y, z0), new Vector3(x1, y + bh, z0), new Vector3(x0, y + bh, z0), cWallB, cWallB, cWallT, cWallT);
                mb.Quad(new Vector3(x1, y, z0), new Vector3(x1, y, z1), new Vector3(x1, y + bh, z1), new Vector3(x1, y + bh, z0), cWallB, cWallB, cWallT, cWallT);
                mb.Quad(new Vector3(x1, y, z1), new Vector3(x0, y, z1), new Vector3(x0, y + bh, z1), new Vector3(x1, y + bh, z1), cWallB, cWallB, cWallT, cWallT);
                mb.Quad(new Vector3(x0, y, z1), new Vector3(x0, y, z0), new Vector3(x0, y + bh, z0), new Vector3(x0, y + bh, z1), cWallB, cWallB, cWallT, cWallT);
                // 每层正面一扇暖光窗 + 光晕
                AddGlowQuad(glow, new Vector3(basePos.x, y + bh * 0.50f, z0 - 0.04f), bw * 0.42f, bh * 0.56f, new Color(1f, 0.74f, 0.38f, 0.95f), true);
                AddGlowQuad(glow, new Vector3(basePos.x, y + bh * 0.5f, z0 - 0.45f), bw * 1.9f, bh * 2.0f, new Color(1f, 0.64f, 0.34f, 0.20f), false);
                // 飞檐（四面坡的方锥台）
                float ew = bw * 0.5f + 0.85f * s, tw = bw * 0.5f - 0.30f * s, rh = 0.78f * s;
                float ey = y + bh, ty = ey + rh;
                PagodaRoofQuad(mb, basePos.x, basePos.z, ew, tw, ey, ty, z0, z1, x0, x1, cRoofB, cRoofT);
                y = ty - 0.08f * s;
            }
            // 塔刹
            mb.Cone(new Vector3(basePos.x, y, basePos.z), 0.28f * s, 2.1f * s, 6, Mix(cRoofT, cFin, 0.3f), cFin);
            mb.Blob(new Vector3(basePos.x, y + 0.35f * s, basePos.z), Vector3.one * 0.34f * s, cFin, H("#fff0c8"), 4, 6, 0.05f);
        }

        static void PagodaRoofQuad(MB mb, float cx, float cz, float ew, float tw, float ey, float ty, float z0, float z1, float x0, float x1, Color cB, Color cT)
        {
            Color eave = Mix(cB, cT, 0.55f), top = Mix(cB, cT, 0.95f);
            // 前
            mb.Quad(new Vector3(cx - ew, ey, cz - ew), new Vector3(cx + ew, ey, cz - ew), new Vector3(cx + tw, ty, cz - tw), new Vector3(cx - tw, ty, cz - tw), eave, eave, top, top);
            // 后
            mb.Quad(new Vector3(cx + ew, ey, cz + ew), new Vector3(cx - ew, ey, cz + ew), new Vector3(cx - tw, ty, cz + tw), new Vector3(cx + tw, ty, cz + tw), eave, eave, top, top);
            // 左
            mb.Quad(new Vector3(cx - ew, ey, cz + ew), new Vector3(cx - ew, ey, cz - ew), new Vector3(cx - tw, ty, cz - tw), new Vector3(cx - tw, ty, cz + tw), eave, eave, top, top);
            // 右
            mb.Quad(new Vector3(cx + ew, ey, cz - ew), new Vector3(cx + ew, ey, cz + ew), new Vector3(cx + tw, ty, cz + tw), new Vector3(cx + tw, ty, cz - tw), eave, eave, top, top);
            // 檐口亮边（前）
            Color rim = Mix(eave, H("#ffcf9a"), 0.35f);
            mb.Quad(new Vector3(cx - ew, ey - 0.10f, cz - ew - 0.02f), new Vector3(cx + ew, ey - 0.10f, cz - ew - 0.02f), new Vector3(cx + ew, ey + 0.10f, cz - ew - 0.02f), new Vector3(cx - ew, ey + 0.10f, cz - ew - 0.02f), rim, rim, rim, rim);
        }

        static void BuildBoat(MB mb, MB glow, Vector3 c, float yawRad)
        {
            // 小篷船：船身用两头上翘的六边截面近似；带一盏船头灯
            float ca = Mathf.Cos(yawRad), sa = Mathf.Sin(yawRad);
            Func<float, float, float, Vector3> R = (lx, ly, lz) => new Vector3(c.x + lx * ca + lz * sa, c.y + ly, c.z - lx * sa + lz * ca);
            Color hull = H("#3a2622"), hullT = H("#a06a4a"), rim = H("#e0a878");
            float L = 2.6f, W = 0.52f, Hh = 0.42f;
            float[] zs = { -L, -L * 0.55f, 0f, L * 0.55f, L };
            float[] ws = { 0.05f, W, W * 1.05f, W, 0.05f };
            for (int i = 0; i < zs.Length - 1; i++)
            {
                float z0 = zs[i], z1 = zs[i + 1], w0 = ws[i], w1 = ws[i + 1];
                // 两舷（外倾）
                Vector3 a = R(-w0, Hh, z0), b = R(-w1, Hh, z1), c2 = R(-w1 * 0.62f, 0f, z1), d = R(-w0 * 0.62f, 0f, z0);
                mb.Quad(a, b, c2, d, hullT, hullT, hull, hull);
                Vector3 e = R(w0, Hh, z0), f = R(w1, Hh, z1), g = R(w1 * 0.62f, 0f, z1), h = R(w0 * 0.62f, 0f, z0);
                mb.Quad(f, e, h, g, hullT, hullT, hull, hull);
                // 舷边亮条
                mb.Quad(R(-w0, Hh, z0), R(-w1, Hh, z1), R(-w1, Hh + 0.07f, z1), R(-w0, Hh + 0.07f, z0), rim, rim, rim, rim);
                mb.Quad(R(w0, Hh, z0), R(w1, Hh, z1), R(w1, Hh + 0.07f, z1), R(w0, Hh + 0.07f, z0), rim, rim, rim, rim);
                // 船底
                mb.Quad(R(-w0 * 0.62f, 0f, z0), R(-w1 * 0.62f, 0f, z1), R(w1 * 0.62f, 0f, z1), R(w0 * 0.62f, 0f, z0), hull, hull, hull, hull);
            }
            // 船篷（拱形三折）
            Color can0 = H("#2a2238"), can1 = H("#6a4a5a");
            float cz0 = -0.5f, cz1 = 0.75f;
            mb.Quad(R(-0.46f, Hh + 0.05f, cz0), R(-0.46f, Hh + 0.05f, cz1), R(-0.30f, Hh + 0.62f, cz1), R(-0.30f, Hh + 0.62f, cz0), can0, can0, can1, can1);
            mb.Quad(R(-0.30f, Hh + 0.62f, cz0), R(-0.30f, Hh + 0.62f, cz1), R(0.30f, Hh + 0.62f, cz1), R(0.30f, Hh + 0.62f, cz0), can1, can1, can1, can1);
            mb.Quad(R(0.30f, Hh + 0.62f, cz0), R(0.30f, Hh + 0.62f, cz1), R(0.46f, Hh + 0.05f, cz1), R(0.46f, Hh + 0.05f, cz0), can1, can1, can0, can0);
            // 船头灯：小灯体（实体亮色）+ 光晕
            Vector3 lamp = R(0.0f, Hh + 0.86f, -1.55f);
            mb.Tube(lamp + Vector3.down * 0.12f, 0.10f, 0.08f, 0.26f, 6, H("#ffb85a"), H("#fff0c0"));
            AddGlowQuad(glow, lamp + Vector3.up * 0.02f, 1.5f, 1.5f, new Color(1f, 0.68f, 0.34f, 0.75f), false);
            // 水面倒影光带
            AddGlowQuad(glow, new Vector3(lamp.x, c.y + 0.03f, lamp.z + 0.75f), 0.55f, 2.2f, new Color(1f, 0.62f, 0.30f, 0.42f), false);
        }

        static void BuildShoreLanterns(MB mb, MB glow)
        {
            // 远岸两侧各两根挂灯木杆 + 光晕，给对岸一点暖色节奏
            float[,] posts = { { -8.9f, 15.2f }, { -16.5f, 15.8f }, { 8.9f, 15.2f }, { 16.8f, 15.9f }, { 21.5f, 17.4f } };
            for (int i = 0; i < posts.GetLength(0); i++)
            {
                float x = posts[i, 0], z = posts[i, 1];
                float y = HillY(x, z);
                mb.Tube(new Vector3(x, y, z), 0.09f, 0.07f, 2.9f, 6, H("#2a1c16"), H("#5a3a2a"));
                // 横臂
                Vector3 dir = x < 0 ? Vector3.right : Vector3.left;
                mb.Quad(new Vector3(x, y + 2.72f, z), new Vector3(x + dir.x * 0.62f, y + 2.72f, z), new Vector3(x + dir.x * 0.62f, y + 2.80f, z), new Vector3(x, y + 2.80f, z), H("#3a261c"), H("#3a261c"), H("#6a4630"), H("#6a4630"));
                Vector3 lamp = new Vector3(x + dir.x * 0.52f, y + 2.38f, z);
                mb.Tube(lamp + Vector3.down * 0.17f, 0.17f, 0.13f, 0.34f, 8, H("#ff9e4a"), H("#ffe0a0"));
                AddGlowQuad(glow, lamp, 2.1f, 2.1f, new Color(1f, 0.66f, 0.32f, 0.62f), false);
            }
        }

        /// <summary>加法发光面片：billboard 朝 -Z（相机方向）；radial=true 用柔光贴图，false 也是柔光（更散）</summary>
        static void AddGlowQuad(MB glow, Vector3 center, float w, float h, Color color, bool crisp)
        {
            Color c = new Color(color.r, color.g, color.b, color.a).linear;
            // crisp 窗格：小一点光晕（用柔光贴图中心亮部），普通光晕用整张
            Vector3 p0 = center + new Vector3(-w * 0.5f, -h * 0.5f, 0f);
            Vector3 p1 = center + new Vector3(w * 0.5f, -h * 0.5f, 0f);
            Vector3 p2 = center + new Vector3(w * 0.5f, h * 0.5f, 0f);
            Vector3 p3 = center + new Vector3(-w * 0.5f, h * 0.5f, 0f);
            int a = glow.Vert(p0, c, new Vector2(0, 0)), b = glow.Vert(p1, c, new Vector2(1, 0)), d = glow.Vert(p2, c, new Vector2(1, 1)), e = glow.Vert(p3, c, new Vector2(0, 1));
            glow.Tri(a, d, b); glow.Tri(a, e, d);
        }

        /* ============================ 雾带 ============================ */

        static void BuildMist()
        {
            if (_mistMat == null) return;
            // 三条竖雾帘（卡片）：z=19.5 / 33 / 50，自下而上淡出；一条偏暖粉、一条偏紫、一条偏冷蓝
            MistCurtain("BG_Mist_Near", new Vector3(0f, 0.3f, 24.5f), 70f, 5.0f, 3, new Color(1f, 0.60f, 0.66f, 1f), 0.42f, 3.4f, 1.25f, 0.045f, 0.34f, 1.7f);
            MistCurtain("BG_Mist_Mid", new Vector3(2f, 1.8f, 38f), 90f, 8.5f, 4, new Color(0.90f, 0.58f, 0.86f, 1f), 0.34f, 2.6f, 1.0f, 0.032f, 0.36f, 4.1f);
            MistCurtain("BG_Mist_Far", new Vector3(-4f, 2.8f, 62f), 130f, 11f, 4, new Color(0.62f, 0.58f, 1f, 1f), 0.30f, 2.0f, 0.85f, 0.024f, 0.40f, 7.3f);
            // 水平薄雾，贴着山坡/林带漂
            MistSheet("BG_Mist_Ground_A", new Vector3(0f, 1.3f, 27f), 66f, 12f, new Color(1f, 0.70f, 0.74f, 1f), 0.30f, 2.4f, 1.5f, 0.05f, 0.34f, 2.6f);
            MistSheet("BG_Mist_Ground_B", new Vector3(0f, 3.2f, 42f), 96f, 20f, new Color(0.82f, 0.66f, 0.98f, 1f), 0.24f, 1.9f, 1.1f, 0.035f, 0.36f, 5.5f);
        }

        static readonly List<Material> _mistInstances = new List<Material>();
        static int _mistIdx;

        static Material MistVariant(Color col, float intensity, float sx, float sy, float speed, float soft, float seed)
        {
            string path = MaterialsDir + "/BG_Mist_" + (_mistIdx++) + ".mat";
            Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(_mistMat); AssetDatabase.CreateAsset(m, path); }
            else m.CopyPropertiesFromMaterial(_mistMat);
            m.SetColor("_Color", new Color(col.r * intensity, col.g * intensity, col.b * intensity, 1f).linear);
            m.SetVector("_Scale", new Vector4(sx, sy, 0, 0));
            m.SetFloat("_Speed", speed);
            m.SetFloat("_Soft", soft);
            m.SetFloat("_Seed", seed);
            EditorUtility.SetDirty(m);
            return m;
        }

        static void MistCurtain(string name, Vector3 basePos, float width, float height, int rows, Color col, float intensity, float sx, float sy, float speed, float soft, float seed)
        {
            var mb = new MB();
            int cols = 12;
            for (int r = 0; r <= rows; r++)
            {
                float fy = r / (float)rows;
                // 雾帘向上略微后仰，像从林间升起的雾
                float y = basePos.y + fy * height + 0.35f;
                float z = basePos.z + fy * 1.6f;
                for (int i = 0; i <= cols; i++)
                {
                    float fx = i / (float)cols;
                    float x = basePos.x - width * 0.5f + fx * width;
                    // 两侧稍矮，呈波浪起伏
                    float hh = 1f - 0.35f * Mathf.Pow(Mathf.Abs(fx - 0.5f) * 2f, 2f);
                    Vector3 p = new Vector3(x, basePos.y + 0.3f + fy * height * hh, z);
                    mb.Vert(p, Color.white, new Vector2(fx, fy));
                }
            }
            for (int r = 0; r < rows; r++)
                for (int i = 0; i < cols; i++)
                {
                    int a = r * (cols + 1) + i, b = a + 1, c = a + cols + 2, d = a + cols + 1;
                    mb.Tri(a, c, b); mb.Tri(a, d, c);
                }
            var mat = MistVariant(col, intensity, sx, sy, speed, soft, seed);
            var go = mb.Commit(name, _root, mat);
            go.GetComponent<MeshRenderer>().receiveShadows = false;
        }

        static void MistSheet(string name, Vector3 center, float width, float depth, Color col, float intensity, float sx, float sy, float speed, float soft, float seed)
        {
            var mb = new MB();
            int nx = 10, nz = 4;
            for (int r = 0; r <= nz; r++)
                for (int i = 0; i <= nx; i++)
                {
                    float fx = i / (float)nx, fz = r / (float)nz;
                    Vector3 p = new Vector3(center.x - width * 0.5f + fx * width, center.y + Mathf.Sin(fx * 3.1f + seed) * 0.25f + fz * 0.8f, center.z - depth * 0.5f + fz * depth);
                    mb.Vert(p, Color.white, new Vector2(fx, fz));
                }
            for (int r = 0; r < nz; r++)
                for (int i = 0; i < nx; i++)
                {
                    int a = r * (nx + 1) + i, b = a + 1, c = a + nx + 2, d = a + nx + 1;
                    mb.Tri(a, c, b); mb.Tri(a, d, c);
                }
            var mat = MistVariant(col, intensity, sx, sy, speed, soft, seed);
            var go = mb.Commit(name, _root, mat);
            var mr = go.GetComponent<MeshRenderer>();
            mr.receiveShadows = false;
            mr.shadowCastingMode = ShadowCastingMode.Off;
        }

        /* ============================ 孔明灯 / 萤火虫 ============================ */

        static Mesh _lanternBodyMesh, _haloMesh, _flyMesh;

        static Mesh LanternBodyMesh()
        {
            if (_lanternBodyMesh != null) return _lanternBodyMesh;
            var mb = new MB();
            Color cb = H("#ff8a3a"), ct = H("#ffe2a8");
            mb.Tube(new Vector3(0, -0.34f, 0), 0.30f, 0.20f, 0.68f, 8, cb, ct, true);
            mb.Tube(new Vector3(0, -0.42f, 0), 0.16f, 0.24f, 0.09f, 8, H("#a04a22"), H("#ff9a4a"));
            _lanternBodyMesh = mb.ToMesh("BG_SkyLanternBody");
            return _lanternBodyMesh;
        }

        static Mesh HaloQuadMesh()
        {
            if (_haloMesh != null) return _haloMesh;
            var mb = new MB();
            mb.Quad(new Vector3(-0.5f, -0.5f, 0), new Vector3(0.5f, -0.5f, 0), new Vector3(0.5f, 0.5f, 0), new Vector3(-0.5f, 0.5f, 0), Color.white, Color.white, Color.white, Color.white);
            _haloMesh = mb.ToMesh("BG_HaloQuad");
            return _haloMesh;
        }

        static void BuildSkyLanterns()
        {
            var parent = new GameObject("BG_SkyLanterns").transform;
            parent.SetParent(_root, false);
            var bodyMesh = LanternBodyMesh();
            var haloMesh = HaloQuadMesh();
            var haloMat = _additiveMat;
            Color haloCol = new Color(1f, 0.56f, 0.24f, 0.42f).linear;
            int n = 16;
            for (int i = 0; i < n; i++)
            {
                float z = Mathf.Lerp(30f, 60f, (float)Rnd());
                float x = ((float)Rnd() * 2 - 1) * Mathf.Min(FrustumHalf(z) * 0.88f, 28f);
                float y = Mathf.Lerp(7.5f, 14.5f, (float)Rnd());
                float s = Mathf.Lerp(0.55f, 0.95f, (float)Rnd());

                var go = new GameObject("SkyLantern_" + i);
                go.transform.SetParent(parent, false);
                go.transform.localPosition = new Vector3(x, y, z);
                go.transform.localScale = Vector3.one * s;
                go.transform.localRotation = Quaternion.Euler((float)(Rnd() * 10 - 5), (float)(Rnd() * 360), (float)(Rnd() * 10 - 5));

                var body = new GameObject("Body");
                body.transform.SetParent(go.transform, false);
                body.AddComponent<MeshFilter>().sharedMesh = bodyMesh;
                var br = body.AddComponent<MeshRenderer>();
                br.sharedMaterial = _backdropMat; br.shadowCastingMode = ShadowCastingMode.Off; br.receiveShadows = false;
                // 灯体自带轻微明暗（顶点色 * 白）
                // 光晕
                var halo = new GameObject("Halo");
                halo.transform.SetParent(go.transform, false);
                halo.transform.localPosition = new Vector3(0f, 0f, 0.35f);
                halo.transform.localScale = Vector3.one * (2.1f + 0.7f * (float)Rnd());
                halo.AddComponent<MeshFilter>().sharedMesh = haloMesh;
                var hr = halo.AddComponent<MeshRenderer>();
                var hm = new Material(haloMat) { name = "SkyLanternHalo" };
                hm.SetColor("_Color", haloCol);
                hm.SetFloat("_Intensity", 1.0f);
                hr.sharedMaterial = hm; hr.shadowCastingMode = ShadowCastingMode.Off; hr.receiveShadows = false;

                var af = go.AddComponent<AmbientFloat>();
                af.drift = new Vector3(0.5f + (float)Rnd() * 0.6f, 0f, 0.2f);
                af.driftSpeed = 0.18f + (float)Rnd() * 0.14f;
                af.bobAmp = 0.04f; af.bobSpeed = 0.9f;
                af.riseSpan = 7f + (float)Rnd() * 4f;
                af.risePeriod = 52f + (float)Rnd() * 34f;
                af.flashAmp = 0.10f; af.flashSpeed = 1.3f + (float)Rnd() * 0.9f;
            }
        }

        static void BuildFireflies()
        {
            var parent = new GameObject("BG_Fireflies").transform;
            parent.SetParent(_root, false);
            var quad = HaloQuadMesh();
            int n = 48;
            for (int i = 0; i < n; i++)
            {
                float z = Mathf.Lerp(13.5f, 30f, (float)Math.Pow(Rnd(), 0.9));
                float x = ((float)Rnd() * 2 - 1) * Mathf.Min(FrustumHalf(z) * 0.85f, 20f);
                float y;
                if (z < 17f) y = Mathf.Lerp(0.5f, 2.2f, (float)Rnd());          // 远岸草边
                else y = Mathf.Lerp(0.7f, 5.2f, (float)Rnd());
                float s = Mathf.Lerp(0.10f, 0.24f, (float)Rnd());
                var go = new GameObject("Firefly_" + i);
                go.transform.SetParent(parent, false);
                go.transform.localPosition = new Vector3(x, y, z);
                go.transform.localScale = Vector3.one * s;
                go.AddComponent<MeshFilter>().sharedMesh = quad;
                var r = go.AddComponent<MeshRenderer>();
                var m = new Material(_additiveMat) { name = "FireflyMat" };
                bool warm = Rnd() > 0.35;
                Color fc = warm ? new Color(1f, 0.84f, 0.42f, 0.95f) : new Color(0.62f, 1f, 0.62f, 0.9f);
                m.SetColor("_Color", fc.linear);
                m.SetFloat("_Intensity", 0.95f);
                r.sharedMaterial = m; r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false;
                var af = go.AddComponent<AmbientFloat>();
                af.drift = new Vector3(0.5f + (float)Rnd() * 0.9f, 0f, 0.3f + (float)Rnd() * 0.5f);
                af.driftSpeed = 0.5f + (float)Rnd() * 0.7f;
                af.bobAmp = 0.25f + (float)Rnd() * 0.35f; af.bobSpeed = 0.7f + (float)Rnd() * 0.9f;
                af.riseSpan = 0f; af.risePeriod = 1f;
                af.flashAmp = 0.55f; af.flashSpeed = 1.5f + (float)Rnd() * 2.2f;
            }
        }

        /* ============================ 夜空：星星 + 月亮 ============================ */

        static Vector3 SkyDir(float azDeg, float elDeg)
        {
            float az = azDeg * Mathf.Deg2Rad, el = elDeg * Mathf.Deg2Rad;
            return new Vector3(Mathf.Cos(el) * Mathf.Sin(az), Mathf.Sin(el), Mathf.Cos(el) * Mathf.Cos(az));
        }

        /// <summary>在夜空球面上放一片朝向原点的柔光面片（星星 / 月晕）</summary>
        static void AddSkyQuad(MB mb, Vector3 dir, float r, float size, Color col)
        {
            Vector3 p = dir * r;
            Vector3 right = Vector3.Cross(Vector3.up, dir).normalized;
            Vector3 up = Vector3.Cross(dir, right);
            float h = size * 0.5f;
            mb.Quad(p - right * h - up * h, p + right * h - up * h, p + right * h + up * h, p - right * h + up * h, col, col, col, col);
        }

        /// <summary>月盘：中心亮、边缘略暗的圆面（UV 径向映射到 glow_soft，边缘自然羽化）</summary>
        static void AddSkyDisc(MB mb, Vector3 dir, float r, float radius, Color cCenter, Color cEdge)
        {
            Vector3 center = dir * r;
            Vector3 right = Vector3.Cross(Vector3.up, dir).normalized;
            Vector3 up = Vector3.Cross(dir, right);
            int segs = 36;
            int cIdx = mb.Vert(center, cCenter, new Vector2(0.5f, 0.5f));
            int prev = -1;
            for (int i = 0; i <= segs; i++)
            {
                float a = i * Mathf.PI * 2f / segs;
                float cx = Mathf.Cos(a), sx = Mathf.Sin(a);
                Vector3 p = center + (right * cx + up * sx) * radius;
                int cur = mb.Vert(p, cEdge, new Vector2(0.5f + 0.5f * cx, 0.5f + 0.5f * sx));
                if (i > 0) mb.Tri(cIdx, prev, cur);
                prev = cur;
            }
        }

        static void BuildNightSky()
        {
            Shader sh = Shader.Find("CinematicPond/StarGlow");
            if (sh == null) { Debug.LogWarning("[Backdrop] 缺少 StarGlow 着色器，跳过星空"); return; }
            Material mat = Mat("BG_NightSky.mat", "CinematicPond/StarGlow", m =>
            {
                m.SetTexture("_MainTex", LoadTexture(TexturesDir + "/glow_soft.png", TextureWrapMode.Clamp, true));
                m.SetFloat("_Intensity", 1.0f);
                m.renderQueue = 2950;
            });

            var mb = new MB();
            const float R = 156f;   // 必须在天空穹顶（半径 170）之内，否则被穹顶深度遮挡

            // 1) 星星：方位 ±64°、仰角 6°~70°，越靠地平线越稀，亮度呈长尾分布
            for (int i = 0; i < 210; i++)
            {
                float az = Mathf.Lerp(-64f, 64f, (float)Rnd());
                float el = Mathf.Lerp(6f, 70f, Mathf.Pow((float)Rnd(), 1.25f));
                float b = Mathf.Pow((float)Rnd(), 2.2f);
                float s = Mathf.Lerp(0.9f, 2.5f, b);
                Color c = Rnd() > 0.72f ? new Color(1f, 0.86f, 0.68f) : new Color(0.78f, 0.86f, 1f);
                float k = Mathf.Lerp(0.35f, 1f, b);
                c = new Color(c.r * k, c.g * k, c.b * k, Mathf.Lerp(0.28f, 0.92f, b));
                AddSkyQuad(mb, SkyDir(az, el), R, s, c);
            }

            // 2) 月亮：右侧偏上 15.5° / 13.4°，暖白月盘 + 三层月晕
            Vector3 md = SkyDir(15.5f, 13.4f);
            AddSkyQuad(mb, md, R, 120f, new Color(0.52f, 0.46f, 0.78f, 0.085f));   // 冷紫大晕
            AddSkyQuad(mb, md, R, 56f, new Color(1f, 0.82f, 0.58f, 0.13f));       // 暖金中晕
            AddSkyQuad(mb, md, R, 28f, new Color(1f, 0.90f, 0.72f, 0.26f));       // 亮核
            AddSkyDisc(mb, md, R, 7.6f, new Color(1f, 0.97f, 0.88f, 0.96f), new Color(1f, 0.90f, 0.72f, 0.80f));

            var go = Commit(mb, "BG_NightSky", mat);
            go.GetComponent<MeshRenderer>().receiveShadows = false;
        }

        /* ============================ 远岸补光 ============================ */

        static void AddBankFillLights()
        {
            var root = new GameObject("BG_BankFill").transform;
            root.SetParent(_root, false);
            AddPoint(root, new Vector3(-6.6f, 2.7f, 13.2f), new Color(1f, 0.74f, 0.48f), 2.1f, 15f);
            AddPoint(root, new Vector3(6.6f, 2.7f, 13.2f), new Color(1f, 0.74f, 0.48f), 2.1f, 15f);
            AddPoint(root, new Vector3(-12.0f, 3.4f, 13.8f), new Color(1f, 0.60f, 0.66f), 1.2f, 13f);
            AddPoint(root, new Vector3(12.0f, 3.4f, 13.8f), new Color(1f, 0.60f, 0.66f), 1.2f, 13f);
        }

        static void AddPoint(Transform parent, Vector3 pos, Color color, float intensity, float range)
        {
            var go = new GameObject("BankFillLight");
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            var l = go.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = color;
            l.intensity = intensity;
            l.range = range;
            l.shadows = LightShadows.None;
            l.renderMode = LightRenderMode.Auto;
        }

        /* ============================ 顶点色网格构建器 ============================ */

        class MB
        {
            readonly List<Vector3> _v = new List<Vector3>();
            readonly List<Color> _c = new List<Color>();
            readonly List<Vector2> _uv = new List<Vector2>();
            readonly List<int> _t = new List<int>();

            public int Vert(Vector3 p, Color col, Vector2 uv = default)
            {
                _v.Add(p); _c.Add(col); _uv.Add(uv); return _v.Count - 1;
            }
            public void Tri(int a, int b, int c) { _t.Add(a); _t.Add(b); _t.Add(c); }

            public void Quad(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, Color c0, Color c1, Color c2, Color c3)
            {
                int a = Vert(p0, c0, new Vector2(0, 0)), b = Vert(p1, c1, new Vector2(1, 0)), c = Vert(p2, c2, new Vector2(1, 1)), d = Vert(p3, c3, new Vector2(0, 1));
                Tri(a, b, c); Tri(a, c, d);
            }

            /// <summary>圆锥（松树层 / 塔尖）：baseCenter 为底面中心，向上收尖</summary>
            public void Cone(Vector3 baseCenter, float radius, float height, int segs, Color cb, Color ct, float tipJitter = 0f)
            {
                int tip = Vert(baseCenter + new Vector3(tipJitter, height, tipJitter * 0.5f), ct);
                int first = -1, prev = -1;
                for (int i = 0; i <= segs; i++)
                {
                    float a = i * Mathf.PI * 2f / segs;
                    Vector3 p = baseCenter + new Vector3(Mathf.Cos(a) * radius, 0f, Mathf.Sin(a) * radius);
                    int cur = Vert(p, cb);
                    if (i > 0) { Tri(prev, tip, cur); }
                    if (i == 0) first = cur;
                    prev = cur;
                }
                // 底面封口（深色）
                int c0 = Vert(baseCenter, Color.Lerp(cb, Color.black, 0.35f));
                for (int i = 0; i < segs; i++)
                {
                    float a0 = i * Mathf.PI * 2f / segs, a1 = (i + 1) * Mathf.PI * 2f / segs;
                    int i0 = Vert(baseCenter + new Vector3(Mathf.Cos(a0) * radius, 0f, Mathf.Sin(a0) * radius), Color.Lerp(cb, Color.black, 0.35f));
                    int i1 = Vert(baseCenter + new Vector3(Mathf.Cos(a1) * radius, 0f, Mathf.Sin(a1) * radius), Color.Lerp(cb, Color.black, 0.35f));
                    Tri(c0, i1, i0);
                }
            }

            /// <summary>低模椭球（树冠）：逐顶点径向抖动，底暗顶亮</summary>
            public void Blob(Vector3 center, Vector3 radii, Color cBot, Color cTop, int rings, int segs, float jitter)
            {
                var idx = new int[rings + 1, segs + 1];
                for (int r = 0; r <= rings; r++)
                {
                    float phi = -Mathf.PI * 0.5f + Mathf.PI * r / rings;
                    float sy = Mathf.Sin(phi), cy = Mathf.Cos(phi);
                    for (int s = 0; s <= segs; s++)
                    {
                        float th = Mathf.PI * 2f * s / segs;
                        float j = 1f + jitter * (Noise(center.x * 1.7f + r * 3.13f + s * 1.71f, center.z * 2.3f + r * 2.07f - s * 0.93f) * 2f - 1f);
                        Vector3 dir = new Vector3(cy * Mathf.Cos(th), sy, cy * Mathf.Sin(th));
                        Vector3 p = center + new Vector3(dir.x * radii.x, dir.y * radii.y, dir.z * radii.z) * j;
                        float k = Mathf.Clamp01((sy + 0.35f) / 1.35f);
                        Color col = Mix(cBot, cTop, k * k * (3f - 2f * k));
                        // 侧面一点冷暖斑驳
                        col = Mix(col, cTop, 0.12f * Mathf.Abs(Mathf.Cos(th * 2f + r)));
                        idx[r, s] = Vert(p, col);
                    }
                }
                for (int r = 0; r < rings; r++)
                    for (int s = 0; s < segs; s++)
                    {
                        int a = idx[r, s], b = idx[r, s + 1], c = idx[r + 1, s + 1], d = idx[r + 1, s];
                        Tri(a, c, b); Tri(a, d, c);
                    }
            }

            /// <summary>圆台 / 圆柱（树干、灯杆、灯体）</summary>
            public void Tube(Vector3 baseC, float rBot, float rTop, float h, int segs, Color cb, Color ct, bool capTop = false)
            {
                for (int i = 0; i < segs; i++)
                {
                    float a0 = i * Mathf.PI * 2f / segs, a1 = (i + 1) * Mathf.PI * 2f / segs;
                    Vector3 d0 = new Vector3(Mathf.Cos(a0), 0, Mathf.Sin(a0)), d1 = new Vector3(Mathf.Cos(a1), 0, Mathf.Sin(a1));
                    Vector3 b0 = baseC + d0 * rBot, b1 = baseC + d1 * rBot;
                    Vector3 t0 = baseC + new Vector3(0, h, 0) + d0 * rTop, t1 = baseC + new Vector3(0, h, 0) + d1 * rTop;
                    Quad(b0, b1, t1, t0, cb, cb, ct, ct);
                }
                if (capTop)
                {
                    int c0 = Vert(baseC + new Vector3(0, h, 0), ct);
                    for (int i = 0; i < segs; i++)
                    {
                        float a0 = i * Mathf.PI * 2f / segs, a1 = (i + 1) * Mathf.PI * 2f / segs;
                        int i0 = Vert(baseC + new Vector3(0, h, 0) + new Vector3(Mathf.Cos(a0), 0, Mathf.Sin(a0)) * rTop, ct);
                        int i1 = Vert(baseC + new Vector3(0, h, 0) + new Vector3(Mathf.Cos(a1), 0, Mathf.Sin(a1)) * rTop, ct);
                        Tri(c0, i0, i1);
                    }
                }
            }

            public Mesh ToMesh(string name)
            {
                var m = new Mesh { name = name };
                if (_v.Count > 65000) m.indexFormat = IndexFormat.UInt32;
                m.SetVertices(_v); m.SetColors(_c); m.SetUVs(0, _uv); m.SetTriangles(_t, 0);
                m.RecalculateBounds();
                return m;
            }

            public GameObject Commit(string name, Transform parent, Material mat)
            {
                var go = new GameObject(name);
                go.transform.SetParent(parent, false);
                var mesh = ToMesh(name);
                var mf = go.AddComponent<MeshFilter>();
                var mr = go.AddComponent<MeshRenderer>();
                mf.sharedMesh = mesh;
                mr.sharedMaterial = mat;
                mr.shadowCastingMode = ShadowCastingMode.Off;
                mr.receiveShadows = false;
                mr.lightProbeUsage = LightProbeUsage.Off;
                return go;
            }
        }

        static GameObject Commit(MB mb, string name, Material mat)
        {
            return mb.Commit(name, _root, mat);
        }

        /* ============================ 噪声小工具 ============================ */

        static float Rnd() => (float)_rng.NextDouble();

        static float Noise(float x, float y)
        {
            float v = Mathf.Sin(x * 12.9898f + y * 78.233f) * 43758.5453f;
            return v - Mathf.Floor(v);
        }
    }
}
#endif
