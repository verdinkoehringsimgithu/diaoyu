using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

namespace QingLan
{
    public partial class LakeHud
    {
        readonly LakeDirector lake;
        readonly Color ivory = new Color(1f, .97f, .89f);
        readonly Color gold = new Color(1f, .82f, .34f);
        readonly Color mint = new Color(.38f, .98f, .84f);
        readonly Color coral = new Color(1f, .48f, .52f);
        readonly Color lime = new Color(.36f, .98f, .44f);
        readonly Color shadowCol = new Color(.015f, .035f, .085f, .90f);

        readonly GUIStyle label, field;
        readonly Rect[] tags;
        readonly Texture2D fieldBg, spotlightTex;
        const float PanelGlassAlpha = 0.54f;
        const float BtnGlassAlpha = 0.66f;
        const float TagGlassAlpha = 0.76f;

        // Core HUD & Panel UI Sprites (Resources/QingLanUI/*)
        readonly Texture2D challengeCarp;
        readonly Texture2D texSubTrack, texSubFillGreen, texSubFillGold;
        readonly Texture2D texPanelCard, texBtnGold, texBtnCoral, texBtnTeal;
        readonly Texture2D texTagBoss, texTagTop1, texTagViewer;
        readonly Texture2D texMedal1, texMedal2, texMedal3;

        // Gift Toast, Leaderboard Podium Crests, Settlement MVP Trophy & Player Avatars
        readonly Texture2D texGiftToast, texVictoryBanner, texMvpTrophy;
        readonly Texture2D texCrest1, texCrest2, texCrest3;
        readonly Texture2D[] texAvatars = new Texture2D[9];

        // Temporary buffer for anti-overlap rising fish popups
        readonly List<PopupDrawItem> popupBuffer = new List<PopupDrawItem>(28);

        struct PopupDrawItem
        {
            public LakeActor actor;
            public float sx, sy, u, alpha;
            public int fontSize;
            public string text;
            public Color color;
        }

        float w, h, scale;
        // 默认左下角榜单与右下角礼物面板双双收起！
        bool narrow, foldMenu = false, foldCrew = true;
        bool showLeaderboard;
        int lbTypeTab;   // 0 = 渔获榜, 1 = 积分榜
        int lbPeriodTab = 2; // 2 本局，0 周榜，1 月榜
        Rect menu, crew;

        // 仅平滑 HUD 数值，实际鱼获、目标和胜负始终使用即时结算值。
        struct FishCounter
        {
            public long value;
            long target;
            float elapsed, span;
            long origin;

            public void Reset(long n)
            {
                value = target = origin = n;
                elapsed = span = 0f;
            }

            public void Tick(long next, float dt, bool closing)
            {
                if (next != target)
                {
                    origin = value;
                    target = next;
                    elapsed = 0f;
                    span = closing ? 1.9f : Clamp(System.Math.Abs(target - origin) / 200f, .65f, 4.5f);
                }
                if (value == target || dt <= 0f) return;
                elapsed += dt;
                if (elapsed >= span) { value = target; return; }

                // 两端逐条读数，中段按时间追赶，连送中途改向时从当前显示值接续。
                long distance = System.Math.Abs(target - origin);
                long edge = System.Math.Min(10L, distance / 2);
                float u = elapsed / span;
                long steps;
                if (u < .13f) steps = FloorToInt(edge * u / .13f);
                else if (u > .87f) steps = distance - CeilToInt(edge * (1f - u) / .13f);
                else steps = edge + (long)((distance - 2 * edge) * (u - .13) / .74);
                value = origin + (target > origin ? steps : -steps);
            }
        }

        FishCounter shownCatch, shownGoal;

        public void ResetCounters()
        {
            showLeaderboard = false;
            shownCatch.Reset(lake.seats[0].caught);
            shownGoal.Reset(lake.CurrentGoal);
        }

        public void TickCounters(float dt)
        {
            shownCatch.Tick(lake.seats[0].caught, dt, lake.Closing);
            shownGoal.Tick(lake.CurrentGoal, dt, lake.Closing);
        }

        public LakeHud(LakeDirector l)
        {
            lake = l;
            ResetCounters();
            tags = new Rect[l.seats.Length];
            label = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                font = l.font,
                richText = false,
                padding = new RectOffset(),
                clipping = TextClipping.Clip,
                wordWrap = false
            };

            fieldBg = new Texture2D(1, 16, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave
            };
            for (int i = 0; i < 16; i++)
                fieldBg.SetPixel(0, i, Color.Lerp(new Color(.02f, .05f, .10f, .52f), new Color(.04f, .10f, .18f, .52f), i / 15f));
            fieldBg.Apply(false, true);

            // Soft radial golden spotlight texture for Leaderboard & MVP Settlement headers
            spotlightTex = new Texture2D(64, 64, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave
            };
            for (int py = 0; py < 64; py++)
            {
                for (int px = 0; px < 64; px++)
                {
                    float dx = (px - 31.5f) / 31.5f;
                    float dy = (py - 48f) / 48f;
                    float dist = Sqrt(dx * dx + dy * dy);
                    float a = Pow(Clamp01(1f - dist), 2.2f) * 0.42f;
                    spotlightTex.SetPixel(px, py, new Color(1f, .80f, .32f, a));
                }
            }
            spotlightTex.Apply(false, true);

            field = new GUIStyle(GUI.skin.textField)
            {
                font = l.font,
                alignment = TextAnchor.MiddleLeft,
                fontSize = 15,
                padding = new RectOffset(9, 9, 2, 2)
            };
            field.normal.background = field.focused.background = field.hover.background = field.active.background = fieldBg;
            field.normal.textColor = ivory;
            field.focused.textColor = Color.white;
            field.hover.textColor = ivory;

            challengeCarp = LoadUI("challenge_carp");
            texSubTrack = LoadUI("bar_sub_track");
            texSubFillGreen = LoadUI("bar_sub_fill_green");
            texSubFillGold = LoadUI("bar_sub_fill_gold");

            texPanelCard = LoadUI("panel_card");
            texBtnGold = LoadUI("btn_gold");
            texBtnCoral = LoadUI("btn_coral");
            texBtnTeal = LoadUI("btn_teal");

            texTagBoss = LoadUI("tag_host_boss");
            texTagTop1 = LoadUI("tag_top1");
            texTagViewer = LoadUI("tag_viewer");

            texMedal1 = LoadUI("medal_1");
            texMedal2 = LoadUI("medal_2");
            texMedal3 = LoadUI("medal_3");

            texGiftToast = LoadUI("gift_toast_frame");
            texVictoryBanner = LoadUI("victory_banner");
            texMvpTrophy = LoadUI("mvp_trophy");
            texCrest1 = LoadUI("crest_top1");
            texCrest2 = LoadUI("crest_top2");
            texCrest3 = LoadUI("crest_top3");

            for (int i = 0; i < 9; i++)
                texAvatars[i] = LoadUI("avatar_" + i);
        }

        static Texture2D LoadUI(string key) => Resources.Load<Texture2D>("QingLanUI/" + key);

        Texture2D AvatarTex(int idx) => texAvatars[((idx % 9) + 9) % 9];

        public void Dispose()
        {
            if (rays) Object.Destroy(rays);
            if (fieldBg) Object.Destroy(fieldBg);
            if (spotlightTex) Object.Destroy(spotlightTex);
        }

        static void Fill(Rect r, Color c)
        {
            var prev = GUI.color;
            GUI.color = c;
            GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = prev;
        }

        static void DrawTex(Rect r, Texture tex, Color tint, ScaleMode mode = ScaleMode.StretchToFill)
        {
            if (!tex) return;
            var prev = GUI.color;
            GUI.color = tint;
            GUI.DrawTexture(r, tex, mode, true);
            GUI.color = prev;
        }

        static void Draw3SliceH(Rect r, Texture2D tex, int capLeftPx, int capRightPx, Color tint)
        {
            if (!tex)
            {
                Fill(r, tint);
                return;
            }
            var prev = GUI.color;
            GUI.color = tint;

            float tw = tex.width, th = tex.height;
            float u1 = Clamp01(capLeftPx / tw);
            float u2 = Clamp01(1f - capRightPx / tw);

            float ptL = r.height * (capLeftPx / th);
            float ptR = r.height * (capRightPx / th);
            float sum = ptL + ptR;
            if (sum > r.width && sum > 0.01f)
            {
                float k = r.width / sum;
                ptL *= k;
                ptR *= k;
            }
            float midW = Max(0f, r.width - ptL - ptR);

            if (ptL > 0.1f)
                GUI.DrawTextureWithTexCoords(new Rect(r.x, r.y, ptL, r.height), tex, new Rect(0f, 0f, u1, 1f), true);
            if (midW > 0.1f)
                GUI.DrawTextureWithTexCoords(new Rect(r.x + ptL, r.y, midW, r.height), tex, new Rect(u1, 0f, Max(0.001f, u2 - u1), 1f), true);
            if (ptR > 0.1f)
                GUI.DrawTextureWithTexCoords(new Rect(r.xMax - ptR, r.y, ptR, r.height), tex, new Rect(u2, 0f, 1f - u2, 1f), true);

            GUI.color = prev;
        }

        static void Draw3SliceH(Rect r, Texture2D tex, int capLeftPx, int capRightPx)
            => Draw3SliceH(r, tex, capLeftPx, capRightPx, Color.white);

        static void Draw9Slice(Rect r, Texture2D tex, int pxBorder, float ptBorder, Color tint)
        {
            if (!tex)
            {
                Fill(r, tint);
                return;
            }
            var prev = GUI.color;
            GUI.color = tint;

            float tw = tex.width, th = tex.height;
            float u1 = Clamp01(pxBorder / tw), u2 = 1f - u1;
            float v1 = Clamp01(pxBorder / th), v2 = 1f - v1;

            float bw = Min(ptBorder, r.width * 0.48f);
            float bh = Min(ptBorder, r.height * 0.48f);
            float mw = Max(0f, r.width - bw * 2f);
            float mh = Max(0f, r.height - bh * 2f);

            float x0 = r.x, x1 = r.x + bw, x2 = r.xMax - bw;
            float y0 = r.y, y1 = r.y + bh, y2 = r.yMax - bh;

            GUI.DrawTextureWithTexCoords(new Rect(x0, y0, bw, bh), tex, new Rect(0f, v2, u1, 1f - v2), true);
            if (mw > 0.1f) GUI.DrawTextureWithTexCoords(new Rect(x1, y0, mw, bh), tex, new Rect(u1, v2, u2 - u1, 1f - v2), true);
            GUI.DrawTextureWithTexCoords(new Rect(x2, y0, bw, bh), tex, new Rect(u2, v2, 1f - u2, 1f - v2), true);

            if (mh > 0.1f)
            {
                GUI.DrawTextureWithTexCoords(new Rect(x0, y1, bw, mh), tex, new Rect(0f, v1, u1, v2 - v1), true);
                if (mw > 0.1f) GUI.DrawTextureWithTexCoords(new Rect(x1, y1, mw, mh), tex, new Rect(u1, v1, u2 - u1, v2 - v1), true);
                GUI.DrawTextureWithTexCoords(new Rect(x2, y1, bw, mh), tex, new Rect(u2, v1, 1f - u2, v2 - v1), true);
            }

            GUI.DrawTextureWithTexCoords(new Rect(x0, y2, bw, bh), tex, new Rect(0f, 0f, u1, v1), true);
            if (mw > 0.1f) GUI.DrawTextureWithTexCoords(new Rect(x1, y2, mw, bh), tex, new Rect(u1, 0f, u2 - u1, v1), true);
            GUI.DrawTextureWithTexCoords(new Rect(x2, y2, bw, bh), tex, new Rect(u2, 0f, 1f - u2, v1), true);

            GUI.color = prev;
        }

        void CardFrame(Rect r, float cornerPt = 14f, float alpha = PanelGlassAlpha)
        {
            Draw9Slice(r, texPanelCard, 55, cornerPt, new Color(1f, 1f, 1f, alpha));
        }

        void OutText(Rect r, string txt, int sz, Color c, Font face = null, TextAnchor align = TextAnchor.MiddleCenter, bool bold = true, float outline = 1f)
        {
            label.font = face ? face : lake.font;
            label.fontSize = sz;
            label.alignment = align;
            label.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;

            var sc = shadowCol;
            sc.a *= c.a;
            label.normal.textColor = sc;
            GUI.Label(new Rect(r.x - outline, r.y, r.width, r.height), txt, label);
            GUI.Label(new Rect(r.x + outline, r.y, r.width, r.height), txt, label);
            GUI.Label(new Rect(r.x, r.y - outline, r.width, r.height), txt, label);
            GUI.Label(new Rect(r.x, r.y + outline * 1.35f, r.width, r.height), txt, label);

            label.normal.textColor = c;
            GUI.Label(r, txt, label);
        }

        void OutFit(Rect r, string txt, int sz, Color c, TextAnchor align = TextAnchor.MiddleCenter, bool bold = true, float outline = 1f)
        {
            label.font = lake.font;
            label.fontSize = sz;
            label.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
            float width = label.CalcSize(new GUIContent(txt)).x;
            if (width > r.width && width > 1f)
                sz = Max(10, FloorToInt(sz * r.width / width));
            OutText(r, txt, sz, c, null, align, bold, outline);
        }

        float MeasureWidth(string txt, int sz, bool bold = true)
        {
            label.font = lake.font;
            label.fontSize = sz;
            label.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
            return label.CalcSize(new GUIContent(txt)).x;
        }

        bool PillClick(Rect r, string txt, int sz, Texture2D btnTex, Color textCol, int capPx = 48, float alpha = 1f)
        {
            bool hot = r.Contains(Event.current.mousePosition);
            float b = hot ? 1.08f : 1f;
            Color tint = new Color(b, b, b, hot ? Min(1f, alpha + 0.16f) : alpha);
            Draw3SliceH(r, btnTex ? btnTex : texBtnTeal, capPx, capPx, tint);
            if (!string.IsNullOrEmpty(txt))
                OutFit(new Rect(r.x + 3f, r.y, r.width - 6f, r.height), txt, sz, textCol);
            if (!GUI.Button(r, GUIContent.none, GUIStyle.none)) return false;
            lake.PlaySfx(SfxKind.UiClick);
            GUI.FocusControl(null);
            return true;
        }

        int editingControl;
        bool Editing => editingControl != 0 && GUIUtility.keyboardControl == editingControl;

        void Inputs(ref string who, ref string cmd, bool end)
        {
            var e = Event.current;
            if (e.type != EventType.KeyDown) return;
            if (!end && !showLeaderboard && !lake.hidePanel && Editing)
            {
                if (e.keyCode == KeyCode.Return || e.keyCode == KeyCode.KeypadEnter)
                {
                    if (!string.IsNullOrEmpty(Input.compositionString)) return;
                    lake.Submit(who, cmd);
                    e.Use();
                }
                else if (e.keyCode == KeyCode.Escape)
                {
                    GUI.FocusControl(null);
                    e.Use();
                }
                return;
            }
            if (e.keyCode == KeyCode.Escape && showLeaderboard) { showLeaderboard = false; e.Use(); return; }
            if (e.keyCode == KeyCode.H) { lake.hidePanel = !lake.hidePanel; e.Use(); return; }
            if (end || showLeaderboard) return;
            if (e.keyCode == KeyCode.Space || e.keyCode == KeyCode.V)
            {
                if (Input.GetKeyDown(e.keyCode)) lake.FishingKey(e.keyCode);
                e.Use();
                return;
            }
            int i = (int)e.keyCode - (int)KeyCode.Alpha0;
            if (i < 0 || i > LakeDirector.ActiveGiftCount) i = (int)e.keyCode - (int)KeyCode.Keypad0;
            if (i == 0) lake.Tour();
            else if (i >= 1 && i <= LakeDirector.ActiveGiftCount) lake.PlayGift(LakeDirector.GiftAt(i - 1), who);
            else if (e.keyCode == KeyCode.L) lake.PlayGift(0, who);
            else return;
            e.Use();
        }

        void Icon(Rect r, int cell, float pulse, float alpha = 1f)
        {
            var saved = GUI.matrix;
            var prevCol = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, alpha);
            float phase = lake.Clock * 2.6f + cell * .88f;
            float angle = cell < 0 ? 0f : Sin(phase) * 6f + 360f * SmoothStep(0f, 1f, pulse);
            float size = 1f + .035f * Sin(phase) + .16f * Sin(PI * pulse);
            var p = r.center;
            GUI.matrix = saved
                * Matrix4x4.TRS(new Vector3(p.x, p.y, 0f), Quaternion.Euler(0f, 0f, angle), new Vector3(size, size, 1f))
                * Matrix4x4.Translate(new Vector3(-p.x, -p.y, 0f));
            if (cell == 7)
            {
                GUIUtility.RotateAroundPivot(40,p);
                Fill(new Rect(p.x-2,p.y-2,4,r.height*.56f),new Color(.23f,.93f,.59f));
                GUIUtility.RotateAroundPivot(-40,p);
                OutFit(new Rect(r.x+3,r.y-4,r.width,r.height),"★",21,new Color(.34f,1,.39f),TextAnchor.MiddleCenter,true,1.3f);
            }
            else if (cell < 0)
            {
                if (lake.likeIcon) GUI.DrawTexture(r, lake.likeIcon, ScaleMode.ScaleToFit, true);
            }
            else
            {
                float u = (cell % 4) * .25f, v = (1 - cell / 4) * .5f;
                GUI.DrawTextureWithTexCoords(r, lake.icons, new Rect(u + .002f, v + .004f, .246f, .492f), true);
            }
            GUI.color = prevCol;
            GUI.matrix = saved;
        }

        // ------------------------------------------------------------------
        // Top HUD + Item 4: Upper-Sky Player Attraction Copy
        // ------------------------------------------------------------------
        void DrawTopBars(float cx, bool controls, bool end, string who)
        {
            if (controls)
            {
                const string gameTitle = "一竿爆护";
                OutText(new Rect(10f, 4f, narrow ? 132f : 210f, 40f), gameTitle, narrow ? 27 : 38, ivory, lake.brush, TextAnchor.MiddleLeft, false, 1.5f);

                if (PillClick(new Rect(w - 150f, 9f, 46f, 28f), "榜单", 12, texBtnGold, Color.white))
                    showLeaderboard = true;
                if (PillClick(new Rect(w - 101f, 9f, 46f, 28f), lake.Touring ? "停播" : "演示", 12, lake.Touring ? texBtnCoral : texBtnTeal, ivory))
                    lake.Tour();
            }
            if (!end)
            {
                var hideBtn = new Rect(w - 52f, 9f, 44f, 28f);
                if (PillClick(hideBtn, lake.hidePanel ? "界面" : "清屏", 12, lake.hidePanel ? texBtnGold : texBtnTeal, Color.white))
                    lake.hidePanel = !lake.hidePanel;
            }

            long goal = shownGoal.value;
            long caught = shownCatch.value;
            long gap = System.Math.Max(0L, goal - caught);
            float mainW = narrow ? Min(w - 36f, 412f) : 456f;
            var sun = new Color(1f, .88f, .12f);
            float wing = Min(112f, cx - 178f);
            int titleSize = narrow ? 25 : 32;
            OutFit(new Rect(cx - 26f - wing, 1f, wing, 43f), "不爆护", titleSize, sun, TextAnchor.MiddleRight, true, 2.2f);
            OutFit(new Rect(cx + 26f, 1f, wing, 43f), "不下播", titleSize, sun, TextAnchor.MiddleLeft, true, 2.2f);
            DrawTex(new Rect(cx - 26f, 1f + Sin(lake.Clock * 3f), 52f, 43f), challengeCarp, Color.white, ScaleMode.ScaleToFit);

            // 主数字始终表示距目标还差多少鱼，保留独立收竿条。
            string amount = gap.ToString("N0", System.Globalization.CultureInfo.InvariantCulture);
            var value = new Rect(cx - 65f, 39f, 130f, 43f);
            OutFit(new Rect(value.x - 77f, 43f, 74f, 38f), "还差", 21, ivory, TextAnchor.MiddleRight, true, 1.8f);
            OutFit(value, amount, 36, gap <= goal * .2f ? sun : new Color(1f, .96f, .65f), TextAnchor.MiddleCenter, true, 2.2f);
            OutFit(new Rect(value.xMax + 3f, 43f, 74f, 38f), "条鱼", 21, ivory, TextAnchor.MiddleLeft, true, 1.8f);

            // Lower Slimmer Secondary Rounded Progress Bar (Emerald-Green / Climax-Gold)
            float subW = mainW * 0.81f;
            float subH = 15f;
            var subBar = new Rect(cx - subW * .5f, 83f, subW, subH);
            Draw3SliceH(subBar, texSubTrack, 32, 32);

            float rodPct = Clamp01(lake.seats[0].progress);
            float subFillW = (subBar.width - 3f) * rodPct;
            if (subFillW > 1.5f)
            {
                bool climax = rodPct >= 0.75f;
                bool cursed = lake.CurseStacks > 0;
                Texture2D subTex = climax && !cursed ? texSubFillGold : texSubFillGreen;
                Color subTint = cursed ? new Color(.92f, .42f, .96f, 1f) : Color.white;

                GUI.BeginGroup(new Rect(subBar.x + 1.5f, subBar.y + 1.5f, subFillW, subBar.height - 3f));
                Draw3SliceH(new Rect(0f, 0f, subBar.width - 3f, subBar.height - 3f), subTex, 30, 30, subTint);
                GUI.EndGroup();
            }

            // 互动提示与当前鱼获
            if (!end && controls && !lake.InFlight && !lake.AnglerView && !lake.BigScene)
            {
                float ay = subBar.yMax + 5f;
                float vsSpan = 38f;
                float sideW = 154f;

                OutText(new Rect(cx - vsSpan * .5f - sideW, ay, sideW, 24f), "让主播爆护？", 17, mint, null, TextAnchor.MiddleRight, true, 1.5f);
                int vsSz = RoundToInt(21f + 1.5f * Sin(lake.Clock * 5.2f));
                OutText(new Rect(cx - vsSpan * .5f, ay - 1f, vsSpan, 25f), "VS", vsSz, gold, null, TextAnchor.MiddleCenter, true, 1.8f);
                OutText(new Rect(cx + vsSpan * .5f, ay, sideW, 24f), "给主播捣乱？", 17, coral, null, TextAnchor.MiddleLeft, true, 1.5f);

                OutText(new Rect(cx - 140f, ay + 23f, 280f, 20f), "鱼获 " + caught + " · 目标 " + goal, 15, ivory, null, TextAnchor.MiddleCenter, true, 1.4f);

                Color ctaCol = Color.Lerp(gold, Color.white, 0.25f + 0.25f * Sin(lake.Clock * 6f));
                var ctaRect = new Rect(cx - 110f, ay + 43f, 220f, 22f);
                OutText(ctaRect, "落座抢鱼！", 16, ctaCol, null, TextAnchor.MiddleCenter, true, 1.5f);
                if (GUI.Button(ctaRect, GUIContent.none, GUIStyle.none))
                {
                    GUI.FocusControl(null);
                    lake.JoinViewer(who);
                }
            }

            if (!end && !lake.AnglerView && !string.IsNullOrEmpty(lake.Status))
            {
                float ty = (!lake.InFlight && controls && !lake.AnglerView) ? (subBar.yMax + 68f) : (subBar.yMax + 6f);
                float sw = Clamp(MeasureWidth(lake.Status, 14) + 36f, 150f, mainW - 12f);
                var toast = new Rect(cx - sw * .5f, ty, sw, 26f);
                Draw3SliceH(toast, texBtnTeal, 48, 48, new Color(1f, 1f, 1f, .95f));
                OutFit(new Rect(toast.x + 10f, toast.y, toast.width - 20f, toast.height), lake.Status, 14, gold);
            }
        }

        // ------------------------------------------------------------------
        // Item 1: Compact Left-Sliding 3-Element Gift Popup (头像 + 名字 + 礼物数量)
        // ------------------------------------------------------------------
        void DrawGiftPopups()
        {
            if (lake.ShowLabel.Length>0)
                OutFit(new Rect(narrow ? 209f : w*.5f-175f,lake.BigScene ? 158f : narrow ? 196f : 209f,narrow ? w-217f : 350f,32f), lake.ShowLabel,16,gold);
            var list = lake.giftToasts;
            if (list == null || list.Count == 0) return;

            float now = Time.unscaledTime;
            float baseY = narrow ? 186f : 118f;
            const float bw = 198f, bh = 52f;

            int drawn = 0;
            for (int i = 0; i < list.Count; i++)
            {
                var gt = list[i];
                float sinceUpdate = now - gt.updateTime;
                if (sinceUpdate > 2.55f) continue;

                float sinceStart = now - gt.startTime;
                float slideIn = SmoothStep(0f, 1f, Clamp01(sinceStart / 0.22f));
                float fadeOut = SmoothStep(0f, 1f, Clamp01((2.55f - sinceUpdate) / 0.35f));
                float alpha = fadeOut;

                float rx = Lerp(-bw - 12f, 6f, slideIn) - (1f - fadeOut) * 36f;
                float ry = baseY + drawn * 54f;
                drawn++;

                var banner = new Rect(rx, ry, bw, bh);
                DrawTex(banner, texGiftToast, new Color(1f, 1f, 1f, alpha));

                // 1. Circular Player Avatar in Left Golden Socket (normalized socket center 0.1888, 0.50)
                Texture2D av = AvatarTex(gt.avatarId);
                if (av)
                {
                    float avSize = 35f;
                    float avCx = rx + bw * 0.1888f;
                    float avCy = ry + bh * 0.50f;
                    DrawTex(new Rect(avCx - avSize * .5f, avCy - avSize * .5f, avSize, avSize), av, new Color(1f, 1f, 1f, alpha));
                }

                // 2. Sender Name (top line inside banner)
                Color nameCol = new Color(ivory.r, ivory.g, ivory.b, alpha);
                OutFit(new Rect(rx + 61f, ry + 7f, 68f, 18f), gt.sender, 13, nameCol, TextAnchor.MiddleLeft);

                // 3. Gift Title + Gift Icon + Punch-Scaled Quantity (×N)
                Color sendCol = new Color(gold.r, gold.g, gold.b, alpha);
                OutFit(new Rect(rx + 61f, ry + 25f, 66f, 18f), "送 " + gt.giftTitle, 11, sendCol, TextAnchor.MiddleLeft);

                float comboAge = Clamp01(sinceUpdate / 0.30f);
                Icon(new Rect(rx + 126f, ry + 9f, 33f, 33f), gt.iconCell, 1f - comboAge, alpha);

                int qtySz = RoundToInt(Lerp(21f, 16f, SmoothStep(0f, 1f, comboAge)));
                Color qtyCol = new Color(1f, .86f, .28f, alpha);
                OutFit(new Rect(rx + 156f, ry + 10f, 48f, 32f), "×" + gt.count, gt.count>=100?13:qtySz, qtyCol, TextAnchor.MiddleLeft, true, 1.4f);
            }
        }

        // ------------------------------------------------------------------
        // Item 5: Rarity-Colored Fish Name Rising from Feet & Fading Out
        // ------------------------------------------------------------------
        void DrawFishPopups()
        {
            if (lake.fx == null || lake.fx.fishPopups.Count == 0) return;

            var popups = lake.fx.fishPopups;
            float now = Time.time;
            popupBuffer.Clear();

            for (int i = popups.Count - 1; i >= 0; i--)
            {
                var fp = popups[i];
                float age = now - fp.spawnTime;
                if (age < 0f || age >= fp.duration) continue;

                float u = Clamp01(age / Max(0.1f, fp.duration));
                Vector3 footWorld = (fp.actor != null && fp.actor.gameObject.activeSelf && fp.actor.rig != null)
                    ? fp.actor.rig.position
                    : fp.worldFoot;

                Vector3 sp = lake.main.WorldToScreenPoint(footWorld);
                if (sp.z <= 0f) continue;

                float sx = sp.x / scale;
                float footSy = h - sp.y / scale - 4f;
                float riseSpan = fp.isHost ? 54f : 36f;
                float rise = riseSpan * (1f - Pow(1f - u, 1.6f));
                float sy = footSy - rise;

                // Keep vertically stacked popups on the same actor cleanly separated (newest near feet, older pushed higher)
                float minGap = fp.isHost ? 20f : 14f;
                for (int j = 0; j < popupBuffer.Count; j++)
                {
                    if (popupBuffer[j].actor == fp.actor && Abs(popupBuffer[j].sy - sy) < minGap)
                        sy = popupBuffer[j].sy - minGap;
                }

                float alpha = SmoothStep(1f, 0f, (u - .25f) / .75f);
                float bounce = u < 0.14f
                    ? Lerp(0.72f, fp.rarity >= 4 ? 1.26f : 1.14f, u / 0.14f)
                    : (u < 0.28f ? Lerp(fp.rarity >= 4 ? 1.26f : 1.14f, 1f, (u - 0.14f) / 0.14f) : 1f);

                int baseSz = fp.isHost ? (fp.rarity >= 5 ? 20 : fp.rarity >= 4 ? 18 : 17) : 13;
                int sz = Max(11, RoundToInt(baseSz * bounce));

                popupBuffer.Add(new PopupDrawItem
                {
                    actor = fp.actor,
                    sx = sx,
                    sy = sy,
                    u = u,
                    alpha = alpha,
                    fontSize = sz,
                    text = fp.text,
                    color = new Color(fp.color.r, fp.color.g, fp.color.b, alpha)
                });
            }

            for (int i = popupBuffer.Count - 1; i >= 0; i--)
            {
                var d = popupBuffer[i];
                var r = new Rect(Clamp(d.sx - 90f, 4f, w - 184f), d.sy - 13f, 180f, 26f);
                OutText(r, d.text, d.fontSize, d.color, null, TextAnchor.MiddleCenter, true, d.fontSize >= 17 ? 1.5f : 1.1f);
            }
        }

        // ------------------------------------------------------------------
        // Item 3 (New): Smaller, Lighter, Semi-Transparent Floating Character Nameplates
        // ------------------------------------------------------------------
        void Names(bool controls, string currentViewer)
        {
            int n = 0;
            string myId = (currentViewer ?? "").Trim();
            var l0 = lake.Fleet.Leader(0);
            var l1 = lake.Fleet.Leader(1);
            var l2 = lake.Fleet.Leader(2);
            bool shownHijackPrompt = false;
            float minY = (controls && !lake.InFlight) ? (narrow ? 174f : 164f) : 106f;
            Color glassTint = new Color(1f, 1f, 1f, TagGlassAlpha);

            for (int i = 0; i < lake.seats.Length; i++)
            {
                var a = lake.seats[i];
                if (!a.gameObject.activeSelf || (i > 0 && lake.InFlight)) continue;
                var p = lake.main.WorldToScreenPoint(a.LabelPosition);
                if (p.z <= 0f) continue;

                bool host = i == 0;
                bool isMe = !host && myId.Length > 0 && a.nickname == myId;
                bool focus = !host && a.nickname == lake.Fleet.FocusId && lake.Clock < lake.Fleet.FocusUntil;
                int rank = host || a.caught <= 0 ? -1
                    : (l0 != null && l0.id == a.nickname ? 0
                    : (l1 != null && l1.id == a.nickname ? 1
                    : (l2 != null && l2.id == a.nickname ? 2 : -1)));

                bool highlight = host || rank == 0 || isMe || focus;
                bool compact = !highlight && lake.Fleet.Count > 8;

                string displayTxt;
                float height, leftPad, rightPad;

                if (host)
                {
                    displayTxt = a.nickname;
                    height = 19f;
                    leftPad = 21f;
                    rightPad = 8f;
                }
                else if (compact)
                {
                    displayTxt = a.nickname + " " + a.caught;
                    height = 13f;
                    leftPad = 5f;
                    rightPad = 5f;
                }
                else if (rank == 0 || isMe || focus)
                {
                    displayTxt = a.nickname + " " + a.caught;
                    height = 17f;
                    leftPad = 16f;
                    rightPad = 7f;
                }
                else
                {
                    displayTxt = a.nickname + " " + a.caught;
                    height = 16f;
                    leftPad = (rank == 1 || rank == 2) ? 15f : 7f;
                    rightPad = 7f;
                }

                int fontSz = host ? 11 : (compact ? 8 : 10);
                float txtW = MeasureWidth(displayTxt, fontSz);
                float maxW = narrow ? 114f : 148f;
                float width = Clamp(txtW + leftPad + rightPad + 3f, host ? 58f : (compact ? 40f : 52f), maxW);

                float sx = p.x / scale, sy = h - p.y / scale;
                Rect tag = new Rect(Clamp(sx - width * .5f, 4f, w - width - 4f), Clamp(sy - height - 4f, minY, h - height - 10f), width, height);

                for (int pass = 0; pass <= n + 2; pass++)
                {
                    float prior = tag.y;
                    if (controls && tag.Overlaps(menu)) tag.y = menu.y - height - 3f;
                    if (controls && tag.Overlaps(crew)) tag.y = crew.y - height - 3f;
                    for (int j = 0; j < n; j++)
                        if (tag.Overlaps(tags[j])) tag.y = tags[j].y - height - 2f;
                    if (tag.y == prior) break;
                }
                if (tag.y < minY) tag.y = minY;
                tags[n++] = tag;

                if (sy - tag.yMax > 12f)
                {
                    Color lc = host || rank == 0 ? gold : mint;
                    Fill(new Rect(Clamp(sx, tag.x + 6f, tag.xMax - 6f), tag.yMax, 1f, sy - tag.yMax - 2f), new Color(lc.r, lc.g, lc.b, .35f));
                }

                if (host)
                {
                    Draw3SliceH(tag, texTagBoss, 110, 46, glassTint);
                    OutFit(new Rect(tag.x + leftPad, tag.y, tag.width - leftPad - rightPad, tag.height), displayTxt, fontSz, ivory, TextAnchor.MiddleCenter, true, 0.8f);
                }
                else if (rank == 0 || isMe || focus)
                {
                    Draw3SliceH(tag, texTagTop1, 74, 38, glassTint);
                    OutFit(new Rect(tag.x + leftPad, tag.y, tag.width - leftPad - rightPad, tag.height - 1f), displayTxt, fontSz, rank == 0 ? gold : mint, TextAnchor.MiddleCenter, true, 0.8f);
                }
                else
                {
                    Draw3SliceH(tag, texTagViewer, 42, 42, glassTint);
                    if (!compact && (rank == 1 || rank == 2))
                    {
                        Texture2D med = rank == 1 ? texMedal2 : texMedal3;
                        if (med) DrawTex(new Rect(tag.x + 2f, tag.center.y - 6.5f, 13f, 13f), med, glassTint, ScaleMode.ScaleToFit);
                    }
                    OutFit(new Rect(tag.x + leftPad, tag.y, tag.width - leftPad - rightPad, tag.height - 1f), displayTxt, fontSz, Color.white, TextAnchor.MiddleCenter, true, 0.8f);
                }

                if (!host)
                {
                    float barX = tag.x + (rank == 0 || isMe || focus ? 14f : 7f);
                    float barMaxW = Max(10f, tag.xMax - 7f - barX);
                    float vp = Clamp01(a.progress);
                    if (vp > 0.02f)
                        Fill(new Rect(barX, tag.yMax - 2.5f, barMaxW * vp, 1.5f), vp >= .7f ? gold : mint);

                    if (!compact && vp >= .70f && (isMe || !shownHijackPrompt))
                    {
                        shownHijackPrompt = true;
                        float pulse = 1f + 0.04f * Sin(lake.Clock * 10f);
                        float pw = 66f * pulse, ph = 15f * pulse;
                        var callout = new Rect(tag.center.x - pw * .5f, Max(minY - 14f, tag.y - ph - 1.5f), pw, ph);
                        Draw3SliceH(callout, texBtnGold, 48, 48, new Color(1f, 1f, 1f, .86f));
                        OutFit(callout, isMe ? "快提竿!" : "发「提竿」", 9, Color.white, TextAnchor.MiddleCenter, true, 0.8f);
                    }
                }
            }
        }

        // ------------------------------------------------------------------
        // Item 2 & 4 (New): Compact, Semi-Transparent Panels (Both Collapsed by Default, 6 Gifts Only, No Group-Brush!)
        // ------------------------------------------------------------------
        void Standings(Rect r)
        {
            float rowH = r.height / 3f;
            for (int j = 0; j < 3; j++)
            {
                var v = lake.Fleet.Leader(j);
                if (v == null) break;
                float y = r.y + j * rowH;
                if (j == 0 && v.caught > 0)
                    Fill(new Rect(r.x + 1f, y + 1f, r.width - 2f, rowH - 1f), new Color(1f, .82f, .30f, .08f));

                Texture2D med = j == 0 ? texMedal1 : (j == 1 ? texMedal2 : texMedal3);
                if (med)
                    GUI.DrawTexture(new Rect(r.x + 1f, y + (rowH - 15f) * .5f, 15f, 15f), med, ScaleMode.ScaleToFit, true);

                Texture2D av = AvatarTex(v.avatar);
                if (av)
                    GUI.DrawTexture(new Rect(r.x + 18f, y + (rowH - 15f) * .5f, 15f, 15f), av, ScaleMode.ScaleToFit, true);

                OutFit(new Rect(r.x + 35f, y, r.width - 76f, rowH), v.id, 11, j == 0 ? gold : ivory, TextAnchor.MiddleLeft, true, 0.8f);
                OutText(new Rect(r.xMax - 40f, y, 39f, rowH), v.caught + "条", 11, j == 0 ? gold : mint, null, TextAnchor.MiddleRight, true, 0.8f);
            }
        }

        void Crew(string who)
        {
            var fleet = lake.Fleet;
            if (foldCrew)
            {
                CardFrame(crew, 10f, PanelGlassAlpha);
                if (texMedal1)
                    GUI.DrawTexture(new Rect(crew.x + 6f, crew.y + 5f, 18f, 18f), texMedal1, ScaleMode.ScaleToFit, true);
                if (PillClick(new Rect(crew.x + 26f, crew.y + 4f, 44f, 20f), "总榜", 11, texBtnTeal, ivory, 48, BtnGlassAlpha))
                    showLeaderboard = true;
                if (PillClick(new Rect(crew.xMax - 48f, crew.y + 4f, 42f, 20f), "展开", 11, texBtnGold, Color.white, 48, 0.78f)
                    || GUI.Button(crew, GUIContent.none, GUIStyle.none))
                {
                    GUI.FocusControl(null);
                    foldCrew = false;
                }
                return;
            }

            CardFrame(crew, 13f, PanelGlassAlpha);
            float x = crew.x + 7f, y = crew.y + 5f, b = crew.width - 14f;

            if (texMedal1)
                GUI.DrawTexture(new Rect(x, y + 2f, 16f, 16f), texMedal1, ScaleMode.ScaleToFit, true);
            OutFit(new Rect(x + 18f, y, b - 92f, 20f), "抢鱼榜·" + fleet.Count, 12, gold, TextAnchor.MiddleLeft, true, 0.9f);
            if (PillClick(new Rect(x + b - 72f, y + 1f, 34f, 18f), "总榜", 10, texBtnGold, Color.white, 48, 0.76f))
                showLeaderboard = true;
            if (PillClick(new Rect(x + b - 35f, y + 1f, 35f, 18f), "收起", 10, texBtnTeal, ivory, 48, BtnGlassAlpha))
                foldCrew = true;

            Standings(new Rect(x, y + 21f, b, 54f));

            y += 77f;
            if (PillClick(new Rect(x, y, 20f, 20f), "<", 11, texBtnTeal, ivory, 48, BtnGlassAlpha))
                fleet.Show(fleet.Page - 1, lake.Clock);
            string pageLabel = fleet.Pages > 1 ? (fleet.Page + 1) + "/" + fleet.Pages : "船队";
            OutFit(new Rect(x + 21f, y, b - 116f, 20f), pageLabel, 10, ivory);
            if (PillClick(new Rect(x + b - 94f, y, 20f, 20f), ">", 11, texBtnTeal, ivory, 48, BtnGlassAlpha))
                fleet.Show(fleet.Page + 1, lake.Clock);
            if (PillClick(new Rect(x + b - 72f, y, 34f, 20f), "轮播", 10, fleet.Auto ? texBtnGold : texBtnTeal, Color.white, 48, BtnGlassAlpha))
                fleet.Toggle(lake.Clock);
            if (PillClick(new Rect(x + b - 36f, y, 36f, 20f), "+50", 10, texBtnTeal, mint, 48, BtnGlassAlpha))
            {
                fleet.Populate(lake.Clock);
                lake.Hint("50艘钓船杀入鱼塘！", 1.4f);
            }

            y += 23f;
            var likeRect = new Rect(x, y, b * .47f - 2f, 26f);
            if (PillClick(likeRect, "", 11, texBtnCoral, Color.white, 48, 0.74f))
                lake.PlayGift(0, who);
            Icon(new Rect(likeRect.x + 4f, likeRect.y + 3f, 20f, 20f), -1, lake.LastGift == 0 ? Clamp01((lake.Clock - lake.GiftTime) / .38f) : 0f, 0.92f);
            OutFit(new Rect(likeRect.x + 24f, likeRect.y, likeRect.width - 28f, likeRect.height), "点赞", 11, Color.white);

            var viewer = fleet.Find(who.Trim());
            var reelRect = new Rect(x + b * .47f + 2f, y, b * .53f - 2f, 26f);
            bool ready = viewer != null && viewer.progress >= .7f;
            string reelLabel = viewer == null ? "提竿抢鱼" : ready ? "快提竿!" : "提竿 " + FloorToInt(100f * viewer.progress) + "%";
            if (PillClick(reelRect, reelLabel, 11, ready ? texBtnGold : texBtnTeal, Color.white, 48, ready ? 0.86f : BtnGlassAlpha))
                lake.Submit(who, "提竿");
            if (viewer != null && !ready && viewer.progress > 0.02f)
            {
                float pw = (reelRect.width - 14f) * Clamp01(viewer.progress);
                Fill(new Rect(reelRect.x + 7f, reelRect.yMax - 3.5f, pw, 2f), mint);
            }
        }

        void Gifts(string who)
        {
            if (foldMenu)
            {
                CardFrame(menu, 10f, PanelGlassAlpha);
                OutFit(new Rect(menu.x + 10f, menu.y + 4f, menu.width - 58f, 20f), "互动礼物", 12, gold, TextAnchor.MiddleLeft);
                if (PillClick(new Rect(menu.xMax - 46f, menu.y + 4f, 40f, 20f), "展开", 11, texBtnGold, Color.white, 48, 0.78f)
                    || GUI.Button(menu, GUIContent.none, GUIStyle.none))
                {
                    GUI.FocusControl(null);
                    foldMenu = false;
                }
                return;
            }

            CardFrame(menu, 13f, PanelGlassAlpha);
            float x = menu.x + 7f, y = menu.y + 5f, b = menu.width - 14f;

            OutFit(new Rect(x + 2f, y, b - 42f, 20f), "互动礼物", 12, gold, TextAnchor.MiddleLeft);
            if (PillClick(new Rect(x + b - 36f, y + 1f, 36f, 18f), "收起", 10, texBtnTeal, ivory, 48, BtnGlassAlpha))
                foldMenu = true;

            y += 22f;
            if (PillClick(new Rect(x, y, b, 20f), "点赞 " + lake.LikeProgress + "/" + LakeDirector.LikesPerWave + "  目标+" + LakeDirector.LikeTarget, 11, texBtnTeal, ivory))
                lake.PlayGift(0, who, LakeDirector.LikesPerWave);
            if (PillClick(new Rect(x, y + 22f, b, 20f), "首次关注  目标+" + LakeDirector.FollowTarget, 11, texBtnTeal, ivory))
                lake.Follow(who);
            y += 45f;
            float row = (menu.yMax - y - 6f) / LakeDirector.ActiveGiftCount;
            float icon = Min(26f, row - 2f);
            float age = lake.Clock - lake.GiftTime;

            for (int i = 0; i < LakeDirector.ActiveGiftCount; i++)
            {
                int id = LakeDirector.GiftAt(i);
                var r = new Rect(x, y + i * row, b, row);
                bool active = lake.LastGift == id && age < LakeDirector.Window;
                bool aid = id == 2 || id == 4 || id == LakeDirector.GreenWand || id == LakeDirector.Mirror;
                var tint = aid ? mint : coral;

                if (i % 2 == 1)
                    Fill(new Rect(x + 2f, r.y + 1f, b - 4f, row - 2f), new Color(1f, 1f, 1f, .025f));
                if (active || r.Contains(Event.current.mousePosition))
                    Fill(new Rect(x + 2f, r.y + 1f, b - 4f, row - 2f), new Color(tint.r, tint.g, tint.b, active ? .18f : .09f));

                Icon(new Rect(x + 2f, r.center.y - icon * .5f, icon, icon), i, active ? Clamp01(age / .56f) : 0f, 0.94f);
                float tx = x + icon + 5f;
                OutFit(new Rect(tx, r.y, 54f, row * .5f), lake.Gift(id).title, 12, ivory, TextAnchor.MiddleLeft, true, 0.85f);
                OutFit(new Rect(tx + 55f, r.y, r.xMax - tx - 57f, row * .5f), lake.Effect(id), 11, tint, TextAnchor.MiddleRight, true, 0.85f);
                OutFit(new Rect(tx, r.center.y, r.xMax - tx - 2f, row * .5f), lake.ComboEffect(id), 11, tint, TextAnchor.MiddleLeft);

                if (active)
                    Fill(new Rect(x + 3f, r.yMax - 1.5f, (b - 6f) * (1f - age / LakeDirector.Window), 1.5f), gold);
                if (GUI.Button(r, GUIContent.none, GUIStyle.none))
                {
                    GUI.FocusControl(null);
                    lake.PlayGift(id, who);
                }
            }
        }

        void Chat(ref string who, ref string cmd)
        {
            float width = Min(w - 16f, 440f);
            float x = (w - width) * .5f, y = h - 39f;
            CardFrame(new Rect(x, y, width, 33f), 10f, 0.48f);

            float idWidth = width * .26f;
            var nickRect = new Rect(x + 36f, y + 4f, idWidth, 25f);
            var chatRect = new Rect(x + 41f + idWidth, y + 4f, width - idWidth - 146f, 25f);
            var e = Event.current;
            if (e.type == EventType.MouseDown && !nickRect.Contains(e.mousePosition)
                && !chatRect.Contains(e.mousePosition) && Editing)
                GUI.FocusControl(null);
            OutText(new Rect(x + 6f, y, 30f, 33f), "昵称", 11, gold);
            GUI.SetNextControlName("nickname");
            who = GUI.TextField(nickRect, who, 32, field);

            GUI.SetNextControlName("chat");
            cmd = GUI.TextField(chatRect, cmd, 36, field);

            if (PillClick(new Rect(x + width - 101f, y + 4f, 48f, 25f), "发送", 12, texBtnGold, Color.white, 48, 0.80f))
            {
                lake.Submit(who, cmd);
                GUI.FocusControl("chat");
            }
            if (PillClick(new Rect(x + width - 50f, y + 4f, 45f, 25f), "上船", 11, texBtnTeal, mint, 48, BtnGlassAlpha))
                lake.JoinViewer(who);

            string focused = GUI.GetNameOfFocusedControl();
            bool active = focused == "nickname" || focused == "chat";
            editingControl = active ? GUIUtility.keyboardControl : 0;
            if (active)
            {
                var r = focused == "chat" ? chatRect : nickRect;
                Draw3SliceH(new Rect(r.x, r.yMax - 2f, r.width, 2f), texBtnGold, 2, 2, Color.white);
            }
        }

        // ------------------------------------------------------------------
        // Item 2: Dual-Dimension (渔获榜 / 积分榜) × Dual-Period (周榜 / 月榜) Leaderboard Modal
        // ------------------------------------------------------------------
        void DrawPodiumCrest(Rect r, Texture2D crestTex, Vector2 socketNorm, float socketDiamRatio, LakeFleet.RankEntry entry, bool byPoints, int rank)
        {
            DrawTex(r, crestTex, Color.white);
            Texture2D av = AvatarTex(entry.avatar);
            if (av)
            {
                float d = r.width * socketDiamRatio;
                float ax = r.x + r.width * socketNorm.x - d * .5f;
                float ay = r.y + r.height * socketNorm.y - d * .5f;
                GUI.DrawTexture(new Rect(ax, ay, d, d), av, ScaleMode.ScaleToFit, true);
            }

            string scoreStr = byPoints ? LakeFleet.FormatScore(entry.value) : (entry.value + "条");
            Color scoreCol = rank == 1 ? gold : (rank == 2 ? mint : new Color(1f, .76f, .52f));
            float plaqueY = r.y + r.height * (rank == 1 ? 0.77f : 0.73f);
            OutFit(new Rect(r.x + 10f, plaqueY, r.width - 20f, 18f), entry.id, rank == 1 ? 13 : 12, Color.white);
            OutFit(new Rect(r.x + 4f, r.yMax - 2f, r.width - 8f, 17f), scoreStr, rank == 1 ? 14 : 13, scoreCol);
            OutFit(new Rect(r.x + 4f, r.yMax + 13f, r.width - 8f, 15f), entry.winStreak + "连胜", 11, lime);
        }

        void DrawLeaderboardModal(float cx)
        {
            // Full-screen prestige dark backdrop + golden spotlight
            Fill(new Rect(0f, 0f, w, h), new Color(.012f, .024f, .055f, .92f));
            if (spotlightTex)
                GUI.DrawTexture(new Rect(cx - 230f, -20f, 460f, 280f), spotlightTex, ScaleMode.StretchToFill, true);

            float boardW = Min(w - 20f, 448f);
            float topY = Max(6f, (h - 672f) * .5f);

            // Header Crown Banner
            var hdr = new Rect(cx - 116f, topY, 232f, 88f);
            DrawTex(hdr, texVictoryBanner, Color.white);
            OutText(new Rect(hdr.x + 28f, hdr.y + 32f, hdr.width - 56f, 32f), "荣耀排行榜", 19, gold, null, TextAnchor.MiddleCenter, true, 1.5f);

            // Two Big Primary Tabs: 渔获榜 | 积分榜
            float y = hdr.yMax + 3f;
            if (PillClick(new Rect(cx - 126f, y, 120f, 32f), "渔获榜", 15, lbTypeTab == 0 ? texBtnGold : texBtnTeal, Color.white))
                lbTypeTab = 0;
            if (PillClick(new Rect(cx + 6f, y, 120f, 32f), "积分榜", 15, lbTypeTab == 1 ? texBtnGold : texBtnTeal, Color.white))
                lbTypeTab = 1;

            // 本局独立于周榜、月榜。
            y += 36f;
            if (PillClick(new Rect(cx - 132f, y, 80f, 24f), "本局", 13, lbPeriodTab == 2 ? texBtnGold : texBtnTeal, lbPeriodTab == 2 ? Color.white : ivory))
                lbPeriodTab = 2;
            if (PillClick(new Rect(cx - 40f, y, 80f, 24f), "周榜", 13, lbPeriodTab == 0 ? texBtnGold : texBtnTeal, lbPeriodTab == 0 ? Color.white : ivory))
                lbPeriodTab = 0;
            if (PillClick(new Rect(cx + 52f, y, 80f, 24f), "月榜", 13, lbPeriodTab == 1 ? texBtnGold : texBtnTeal, lbPeriodTab == 1 ? Color.white : ivory))
                lbPeriodTab = 1;

            bool byPoints = lbTypeTab == 1;
            bool monthly = lbPeriodTab == 1;
            var entries = lbPeriodTab == 2 ? lake.Fleet.GetRoundSettlement(10, byPoints) : lake.Fleet.GetLeaderboard(byPoints, monthly, 10);

            // Top 3 Winged Podium (Silver #2 Left, Gold Crown #1 Center Elevated, Bronze #3 Right)
            y += 28f;
            if (entries.Count >= 2)
                DrawPodiumCrest(new Rect(cx - 176f, y + 18f, 106f, 92f), texCrest2, new Vector2(0.498f, 0.439f), 0.38f, entries[1], byPoints, 2);
            if (entries.Count >= 1)
                DrawPodiumCrest(new Rect(cx - 64f, y, 128f, 112f), texCrest1, new Vector2(0.500f, 0.510f), 0.35f, entries[0], byPoints, 1);
            if (entries.Count >= 3)
                DrawPodiumCrest(new Rect(cx + 70f, y + 18f, 106f, 92f), texCrest3, new Vector2(0.502f, 0.436f), 0.37f, entries[2], byPoints, 3);

            // Ranks 4 - 10 Table
            y += 146f;
            float tableH = Clamp(h - y - 66f, 185f, 266f);
            var tableRect = new Rect(cx - boardW * .5f, y, boardW, tableH);
            CardFrame(tableRect, 18f);

            float tx = tableRect.x + 14f, tw = tableRect.width - 28f;
            float hy = tableRect.y + 8f;
            OutText(new Rect(tx, hy, 42f, 22f), "排名", 12, gold);
            OutText(new Rect(tx + 48f, hy, tw - 196f, 22f), "玩家信息", 12, gold, null, TextAnchor.MiddleLeft);
            OutText(new Rect(tx + tw - 146f, hy, 82f, 22f), byPoints ? "总积分" : "总渔获", 12, gold, null, TextAnchor.MiddleRight);
            OutText(new Rect(tx + tw - 58f, hy, 56f, 22f), "连胜", 12, gold, null, TextAnchor.MiddleRight);
            Fill(new Rect(tx, hy + 23f, tw, 1f), new Color(1f, .82f, .40f, .28f));

            int listCount = entries.Count;
            float rowH = (tableRect.height - 40f) / 7f;
            for (int idx = 3; idx < entries.Count && idx < 10; idx++)
            {
                var e = entries[idx];
                int rowIdx = idx - 3;
                float ry = hy + 25f + rowIdx * rowH;
                if (rowIdx % 2 == 1)
                    Fill(new Rect(tx, ry, tw, rowH - 1f), new Color(1f, 1f, 1f, .035f));

                // Rank badge
                Draw3SliceH(new Rect(tx + 5f, ry + (rowH - 20f) * .5f, 30f, 20f), texBtnTeal, 48, 48);
                OutText(new Rect(tx + 5f, ry, 30f, rowH), (idx + 1).ToString(), 12, ivory);

                // Circular avatar + nickname
                Texture2D av = AvatarTex(e.avatar);
                float avSz = Min(22f, rowH - 4f);
                if (av)
                    GUI.DrawTexture(new Rect(tx + 46f, ry + (rowH - avSz) * .5f, avSz, avSz), av, ScaleMode.ScaleToFit, true);
                OutFit(new Rect(tx + 46f + avSz + 6f, ry, tw - 204f, rowH), e.id, 13, Color.white, TextAnchor.MiddleLeft);

                // Value + Win streak
                string valTxt = byPoints ? LakeFleet.FormatScore(e.value) : (e.value + "条");
                OutText(new Rect(tx + tw - 146f, ry, 82f, rowH), valTxt, 13, gold, null, TextAnchor.MiddleRight);
                OutText(new Rect(tx + tw - 58f, ry, 56f, rowH), e.winStreak + "连胜", 12, lime, null, TextAnchor.MiddleRight);
            }
            if (listCount <= 0)
                OutText(new Rect(tx, hy + 40f, tw, 30f), "虚位以待", 14, ivory);

            // Return button + settlement rule caption
            float btnY = tableRect.yMax + 8f;
            if (PillClick(new Rect(cx - 66f, btnY, 132f, 34f), "← 返回", 15, texBtnTeal, Color.white))
                showLeaderboard = false;
            OutText(new Rect(cx - 180f, btnY + 35f, 360f, 18f),
                lbPeriodTab == 2 ? (byPoints ? "本局互动与钓鱼积分 · 每20赞得10分，点赞最多300分" : "本局实钓条数 · 礼物不计入渔获") : monthly ? "每月最后一天24点结算并清空月榜" : "每周日24点结算并清空周榜", 11, new Color(.78f, .86f, .95f, .8f));
        }

        // ------------------------------------------------------------------
        // Item 3: 5-Element Settlement Screen (名次、名称、积分、连胜、周排行) + MVP Trophy
        // ------------------------------------------------------------------
        void DrawSideTopCard(Rect r, LakeFleet.RankEntry e, int rank)
        {
            CardFrame(r, 14f);
            Texture2D av = AvatarTex(e.avatar);
            if (av)
                GUI.DrawTexture(new Rect(r.center.x - 21f, r.y + 8f, 42f, 42f), av, ScaleMode.ScaleToFit, true);

            OutFit(new Rect(r.x + 6f, r.y + 52f, r.width - 12f, 17f), e.id, 12, Color.white);
            OutText(new Rect(r.x + 6f, r.y + 68f, r.width - 12f, 15f), "TOP " + rank, 11, rank == 2 ? mint : new Color(1f, .76f, .52f));
            OutFit(new Rect(r.x + 6f, r.y + 83f, r.width - 12f, 18f), LakeFleet.FormatScore(e.value), 14, gold);
            OutFit(new Rect(r.x + 4f, r.y + 100f, r.width - 8f, 15f), "周排行: " + e.weeklyRank, 11, ivory);
            string st = "连胜" + e.winStreak + (e.streakGain > 0 ? "(+" + e.streakGain + ")" : "");
            OutFit(new Rect(r.x + 4f, r.y + 114f, r.width - 8f, 15f), st, 11, lime);
        }

        void DrawSettlementModal(float cx)
        {
            Fill(new Rect(0f, 0f, w, h), new Color(.012f, .022f, .050f, .92f));
            if (spotlightTex)
                GUI.DrawTexture(new Rect(cx - 240f, -10f, 480f, 340f), spotlightTex, ScaleMode.StretchToFill, true);

            float boardW = Min(w - 20f, 448f);
            float topY = Max(8f, (h - 664f) * .5f);

            // 1. Victory Crown Banner
            var hdr = new Rect(cx - 126f, topY, 252f, 96f);
            DrawTex(hdr, texVictoryBanner, Color.white);
            string winTitle = lake.seats[0].nickname + "爆护 胜利";
            OutFit(new Rect(hdr.x + 28f, hdr.y + 35f, hdr.width - 56f, 36f), winTitle, 20, gold, TextAnchor.MiddleCenter, true, 1.6f);

            var list = lake.Fleet.GetRoundSettlement(6);

            // 2. Center MVP Golden Trophy + Flanking TOP 2 / TOP 3 Prestige Cards
            float stageY = hdr.yMax + 2f;
            OutText(new Rect(cx - 60f, stageY, 120f, 22f), "MVP", 21, gold, null, TextAnchor.MiddleCenter, true, 1.6f);

            if (list.Count >= 2)
                DrawSideTopCard(new Rect(cx - 180f, stageY + 34f, 102f, 134f), list[1], 2);
            if (list.Count >= 3)
                DrawSideTopCard(new Rect(cx + 78f, stageY + 34f, 102f, 134f), list[2], 3);

            var cupRect = new Rect(cx - 62f, stageY + 18f, 124f, 138f);
            DrawTex(cupRect, texMvpTrophy, Color.white);
            if (list.Count >= 1)
            {
                var mvp = list[0];
                Texture2D av = AvatarTex(mvp.avatar);
                if (av)
                {
                    float d = 30f;
                    float ax = cupRect.x + cupRect.width * 0.50f - d * .5f;
                    float ay = cupRect.y + cupRect.height * 0.349f - d * .5f;
                    GUI.DrawTexture(new Rect(ax, ay, d, d), av, ScaleMode.ScaleToFit, true);
                }
                // Pedestal plaque label ("TOP 1") + clean dark-backdrop MVP stats right beneath trophy base
                OutText(new Rect(cx - 44f, cupRect.y + cupRect.height * 0.78f, 88f, 18f), "TOP 1", 11, Color.white);
                float infoY = cupRect.yMax + 1f;
                OutFit(new Rect(cx - 68f, infoY, 136f, 17f), mvp.id, 14, Color.white);
                OutFit(new Rect(cx - 68f, infoY + 16f, 136f, 18f), LakeFleet.FormatScore(mvp.value), 15, gold);
                string st = "周榜#" + mvp.weeklyRank + " · 连胜" + mvp.winStreak + (mvp.streakGain > 0 ? "(+" + mvp.streakGain + ")" : "");
                OutFit(new Rect(cx - 74f, infoY + 33f, 148f, 16f), st, 11, lime);
            }

            // 3. Explicit 5-Element Settlement Table: 名次 | 名称 | 积分 | 连胜 | 周排行
            float tableY = stageY + 212f;
            float tableH = Clamp(h - tableY - 56f, 148f, 206f);
            var tableRect = new Rect(cx - boardW * .5f, tableY, boardW, tableH);
            CardFrame(tableRect, 18f);

            float tx = tableRect.x + 12f, tw = tableRect.width - 24f;
            float hy = tableRect.y + 7f;

            float cRankW = 42f;
            float cScoreW = 72f;
            float cStreakW = 74f;
            float cWeekW = 64f;
            float cNameW = Max(80f, tw - cRankW - cScoreW - cStreakW - cWeekW);

            OutText(new Rect(tx, hy, cRankW, 22f), "名次", 12, gold);
            OutText(new Rect(tx + cRankW, hy, cNameW, 22f), "名称", 12, gold, null, TextAnchor.MiddleLeft);
            OutText(new Rect(tx + cRankW + cNameW, hy, cScoreW, 22f), "积分", 12, gold, null, TextAnchor.MiddleRight);
            OutText(new Rect(tx + cRankW + cNameW + cScoreW, hy, cStreakW, 22f), "连胜", 12, gold, null, TextAnchor.MiddleCenter);
            OutText(new Rect(tx + tw - cWeekW, hy, cWeekW, 22f), "周排行", 12, gold, null, TextAnchor.MiddleRight);
            Fill(new Rect(tx, hy + 23f, tw, 1f), new Color(1f, .82f, .40f, .28f));

            int rows = Min(5, list.Count);
            float rowH = (tableRect.height - 38f) / 5f;
            for (int i = 0; i < rows; i++)
            {
                var e = list[i];
                float ry = hy + 25f + i * rowH;
                if (i == 0)
                    Fill(new Rect(tx, ry, tw, rowH - 1f), new Color(1f, .82f, .30f, .10f));
                else if (i % 2 == 1)
                    Fill(new Rect(tx, ry, tw, rowH - 1f), new Color(1f, 1f, 1f, .03f));

                // 1) 名次
                if (i < 3)
                {
                    Texture2D med = i == 0 ? texMedal1 : (i == 1 ? texMedal2 : texMedal3);
                    if (med)
                        GUI.DrawTexture(new Rect(tx + 10f, ry + (rowH - 20f) * .5f, 20f, 20f), med, ScaleMode.ScaleToFit, true);
                }
                else
                {
                    OutText(new Rect(tx, ry, cRankW, rowH), (i + 1).ToString(), 13, ivory);
                }

                // 2) 名称 (+ 头像)
                Texture2D av = AvatarTex(e.avatar);
                float avSz = Min(20f, rowH - 4f);
                if (av)
                    GUI.DrawTexture(new Rect(tx + cRankW, ry + (rowH - avSz) * .5f, avSz, avSz), av, ScaleMode.ScaleToFit, true);
                OutFit(new Rect(tx + cRankW + avSz + 5f, ry, cNameW - avSz - 7f, rowH), e.id, 13, i == 0 ? gold : Color.white, TextAnchor.MiddleLeft);

                // 3) 积分
                OutText(new Rect(tx + cRankW + cNameW, ry, cScoreW, rowH), LakeFleet.FormatScore(e.value), 13, gold, null, TextAnchor.MiddleRight);

                // 4) 连胜
                string stTxt = e.winStreak + "连胜" + (e.streakGain > 0 ? "(+" + e.streakGain + ")" : "");
                OutFit(new Rect(tx + cRankW + cNameW + cScoreW + 2f, ry, cStreakW - 4f, rowH), stTxt, 12, lime);

                // 5) 周排行
                OutText(new Rect(tx + tw - cWeekW, ry, cWeekW, rowH), "第" + e.weeklyRank + "名", 12, mint, null, TextAnchor.MiddleRight);
            }

            // 4. Bottom Action Buttons: 再来一局 | 排行榜
            float btnY = tableRect.yMax + 10f;
            if (PillClick(new Rect(cx - 140f, btnY, 132f, 38f), "再来一局", 16, texBtnGold, Color.white))
            {
                showLeaderboard = false;
                lake.RestartRound();
            }
            if (PillClick(new Rect(cx + 8f, btnY, 132f, 38f), "排行榜", 16, texBtnTeal, ivory))
                showLeaderboard = true;
        }

        // ------------------------------------------------------------------
        // Main Draw Entry
        // ------------------------------------------------------------------
        public void Draw(ref string who, ref string cmd, bool end)
        {
            narrow = Screen.width < Screen.height;
            scale = Max(.1f, narrow ? Min(Screen.width / 488f, Screen.height / 800f) : Min(Screen.width / 1260f, Screen.height / 698f));
            w = Screen.width / scale;
            h = Screen.height / scale;
            var old = GUI.matrix;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
            try
            {
                if (!lake.Closing || end) Inputs(ref who, ref cmd, end);

                if (showLeaderboard)
                {
                    DrawLeaderboardModal(w * .5f);
                    return;
                }

                if (end)
                {
                    DrawSettlementModal(w * .5f);
                    return;
                }

                bool controls = !lake.hidePanel && !lake.Closing;
                float cx = w * .5f;
                float bottomY = h - 44f;
                float menuWidth = narrow ? 185f : 202f;
                float crewWidth = narrow ? 174f : 188f;
                float boardHeight = narrow ? 379f : 391f;
                const float crewHeight = 134f;
                const float foldWLeft = 124f;
                const float foldWRight = 114f;
                const float foldH = 28f;

                menu = foldMenu
                    ? new Rect(w - foldWRight - 8f, bottomY - foldH, foldWRight, foldH)
                    : new Rect(w - menuWidth - 8f, narrow ? bottomY - boardHeight : (h - boardHeight) * .5f, menuWidth, boardHeight);

                crew = foldCrew
                    ? new Rect(8f, bottomY - foldH, foldWLeft, foldH)
                    : new Rect(8f, bottomY - crewHeight, crewWidth, crewHeight);

                // IMGUI assigns IDs in draw order. Keep text fields ahead of variable popups and rows.
                if (controls) Chat(ref who, ref cmd);
                else editingControl = 0;
                if (!lake.AnglerView && !lake.BigScene) Names(controls, who);
                DrawFishPopups();
                DrawTopBars(cx, controls, false, who);
                DrawGiftPopups();
                FishingOverlay(controls);

                if(lake.PhotoTime>0){
                    float age=lake.PhotoTime;
                    float flash=Clamp01(1-Min(Abs(age-4.12f),Abs(age-5.24f))/.16f);
                    var frameColor=new Color(1,1,.94f,.88f);
                    for(int sx=-1;sx<=1;sx+=2)for(int sy=-1;sy<=1;sy+=2){
                        float px=w*(sx<0?.08f:.92f),py=h*(sy<0?.315f:.683f);
                        Fill(new Rect(px-(sx>0?31:0),py,34,3),frameColor);
                        Fill(new Rect(px,py-(sy>0?31:0),3,34),frameColor);
                    }
                    OutFit(new Rect(w*.23f,h*.315f,w*.54f,30),age<4.7f?"三、二、一，笑！":"谁把我挤出去了？",18,gold);
                    if(flash>0)Fill(new Rect(0,0,w,h),new Color(1,1,.96f,flash*.38f));
                }
                if (lake.SlapText) OutText(new Rect(w*.4f,h*.44f,100f,65f),"啪！",42,gold,null,TextAnchor.MiddleCenter,true,3f);
                if (controls)
                {
                    Gifts(who);
                    Crew(who);
                }
            }
            finally
            {
                GUI.matrix = old;
            }
        }
    }
}
