using UnityEngine;
using static UnityEngine.Mathf;

namespace QingLan
{
    public partial class LakeHud
    {
        Texture2D rays;
        void FishingOverlay(bool controls)
        {
            float cx = w * .5f;
            Rect viewButton = narrow ? new Rect(w - 113f, 113f, 106f, 28f)
                                     : new Rect(w - 141f, 46f, 132f, 32f);
            if (controls && PillClick(viewButton,
                lake.Manual ? "V  切回自动" : "V  第一视角", narrow ? 14 : 15, texBtnTeal, ivory))
                lake.FishingKey(KeyCode.V);
            if (!lake.AnglerView) return;
            if (lake.prizes.Count > 0) { ShowPrize(cx); return; }
            float y = narrow ? Max(192f, h * .225f) : Max(190f, h * .267f);
            if (lake.Miss != null && lake.seats[0].Age < 2.4f)
            {
                Signal(cx, y, lake.Miss, "跑鱼了！本竿 +0", coral, true);
                return;
            }
            if (lake.Closing || lake.seats[0].Age < LakeActor.Cycle) return;
            if (!string.IsNullOrEmpty(lake.Status))
                OutFit(new Rect(cx - (narrow ? 210 : 200), 105, narrow ? 305 : 400, 30), lake.Status, 19, gold);
            if (lake.WaitingStrike)
            {
                Signal(cx, y, lake.Temper + "上钩了！  " + CeilToInt(lake.WaitLeft) + " 秒", "按空格  拉！", gold, true);
                return;
            }
            if (!lake.PlayingFish)
            {
                Signal(cx, y, "", lake.Assisted ? "本竿自动收线" : "等待咬钩", ivory, false);
                return;
            }

            bool burst = lake.Warning || lake.Surging;
            bool release = burst && lake.SlackLeft >= 1.8f;
            bool change = release == lake.Pulling;
            string state = lake.SlackLeft < 1.8f ? "快跑鱼了" : lake.Surging ? "正在猛冲" :
                lake.Warning ? "即将发力" : lake.Pulling ? "正在收线" : "已经卸力";
            string action = change ? (release ? "按空格  放！" : "按空格  拉！")
                                   : (release ? "保持放线" : "保持拉线");
            Color accent = change ? (release ? new Color(1f,.43f,.26f) : gold) : mint;
            Signal(cx, y, lake.Temper + "  ·  " + state, action, accent, change);

            float bars = h * (narrow ? .677f : .75f);
            float span = narrow ? 364 : 412;
            Gauge(cx, bars, span, "鱼体力", lake.Fish, gold);
            Gauge(cx, bars + 35, span, "竿耐力", lake.Rod, lake.Rod < .32f ? coral : mint);
        }

        static void Plate(Rect bounds, Color color, float radius)
        {
            GUI.DrawTexture(bounds, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, color, 0, radius);
        }

        void Signal(float cx, float y, string detail, string action, Color accent, bool urgent)
        {
            // Keep the text anchored in the sky. Pulse the lettering, with no backing panel.
            bool single = detail.Length == 0;
            float wave = .5f + .5f * Cos(Time.time * (urgent ? 7f : 4f));
            float size = single ? 26 : urgent ? 43 : 34;
            float zoom = urgent ? .93f + .17f * wave : .97f + .06f * wave;
            if (!single)
                OutText(new Rect(cx - 205, y - 49, 410, 35), detail, 23, ivory, outline: 2f);
            var saved = GUI.matrix;
            float mid = single ? y : y + 15;
            GUIUtility.ScaleAroundPivot(new Vector2(zoom, zoom), new Vector2(cx, mid));
            OutFit(new Rect(cx - 200, mid - 34, 400, 68), action, RoundToInt(size), accent,
                TextAnchor.MiddleCenter, true, 2.6f);
            GUI.matrix = saved;
        }

        void Gauge(float cx, float y, float span, string title, float value, Color tint)
        {
            float x = cx - span/2;
            OutText(new Rect(x+8,y,86,34),title,22,ivory,outline: 1.9f);
            Plate(new Rect(x+93,y+6,span-173,22), new Color(.08f,.22f,.33f,.86f),11);
            Plate(new Rect(x+95,y+8,span-177,18), new Color(.47f,.78f,.84f,.50f),9);
            float len = (span-177) * Clamp01(value);
            if (len > 0) Plate(new Rect(x+95,y+8,len,18),tint,Min(9,len/2));
            OutText(new Rect(x+span-80,y,76,34),CeilToInt(100 * value) + "%",22,ivory,outline: 1.9f);
        }

        void ShowPrize(float cx)
        {
            if (Event.current.type != EventType.Repaint) return;
            if (!rays)
            {
                rays = new Texture2D(256, 256, TextureFormat.RGBA32, false);
                var pixels = new Color32[256 * 256];
                for (int i = 0; i < pixels.Length; i++)
                {
                    float x = (i % 256 - 127.5f) / 128, y = (i / 256 - 127.5f) / 128;
                    float r = Sqrt(x*x + y*y), a = Atan2(y,x);
                    float beam = Pow(.5f + .5f * Cos(a * 24), 3);
                    float ring = Clamp01(1 - Abs(r - .56f) * 90);
                    pixels[i] = new Color(1,1,1, Clamp01((1 - r) * (.48f + .86f * beam) + ring * .53f));
                }
                rays.SetPixels32(pixels);
                rays.Apply(false, true);
            }
            float age = lake.PrizeAge, side = Min(w, h * .83f), top = (h - side) * .5f;
            float fade = SmoothStep(0, 1, age / .4f) * Clamp01((2.32f - age) / .4f);
            int tier = lake.prizes[0].rarity;
            Color tint = tier == 0 ? Color.gray : LakeEffects.RarityColor(tier);
            float radius = side * .46f * fade;
            Vector2 pivot = new Vector2(cx, top + side * (lake.prizes.Count > 1 ? .4f : .49f));
            var saved = GUI.matrix;
            GUIUtility.RotateAroundPivot(age * 22, pivot);
            DrawTex(new Rect(cx-radius,pivot.y-radius,2*radius,2*radius), rays, tint);
            GUI.matrix = saved;
            if (tier >= 3)
            {
                for (int i = 0; i < 12; i++)
                {
                    float a = i * 2.4f + age * .6f, r = radius * (.5f + .08f * (i % 5));
                    float size = (1.5f + Sin(age * 7 + i)) * fade;
                    float x = cx + r * Cos(a), y = pivot.y + r * Sin(a);
                    Fill(new Rect(x - size * 2, y - .65f, 4 * size, 1.3f), ivory);
                    Fill(new Rect(x - .65f, y - size * 3, 1.3f, 6 * size), gold);
                }
            }
            DrawTex(new Rect(cx-side/2, top, side, side * 1.5f), lake.PrizeImage, Color.white);
            foreach (var p in lake.prizes)
            {
                var c = p.rarity == 0 ? ivory : LakeEffects.RarityColor(p.rarity);
                c.a = p.alpha;
                bool big = p == lake.prizes[0];
                float width = big ? 240 : side * .91f / Max(1, lake.prizes.Count - 1);
                OutFit(new Rect(cx + (p.x - .5f) * side - width/2, top + (p.y + (big ? .134f : .067f)) * side, width, 29),
                    p.title, big ? 29 : 20, c);
            }
            string caption = tier == 0 ? "空军" : lake.KingPrize ? "鱼王入护" : tier == 5 ? "神话降临" : tier == 4 ? "传说渔获" : "一竿爆护";
            if (age > .25f && age < 2.05f)
            {
                OutText(new Rect(cx-170,top+.12f*side,340,42),caption,36,gold,lake.brush);
                OutText(new Rect(cx-150,top+.84f*side,300,40),"本竿  +" + lake.PrizeGain + " 条",32,gold);
            }
        }
    }
}
