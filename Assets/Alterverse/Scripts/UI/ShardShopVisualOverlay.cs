using Alterverse.Shop;
using UnityEngine;

namespace Alterverse.UI
{
    /// <summary>
    /// Shard artwork drawn by the real shop UI. These methods create no GUI controls
    /// and never handle input; MainMenuController retains the Google Play purchase action.
    /// </summary>
    public static class ShardShopVisualOverlay
    {
        private static Texture2D crystal;
        private static Texture2D glow;
        private static Texture2D sparkle;
        public static readonly Color TabAccent = new Color(.48f, .83f, 1f);
        private static GUIStyle amountStyle;
        private static GUIStyle packStyle;
        private static GUIStyle walletAmountStyle, walletLabelStyle;
        private static readonly GUIContent walletAmountContent = new GUIContent();
        private static int walletBalance = int.MinValue;

        /// <summary>Small cached UI glints. No controls, particles or input interception.</summary>
        public static void DrawTabSparkles(Rect tab, bool selected)
        {
            if (Event.current == null || Event.current.type != EventType.Repaint) return;
            if (sparkle == null) sparkle = BuildSparkleTexture();
            Color previous = GUI.color;
            try
            {
                for (int i = 0; i < 4; i++)
                {
                    float pulse = Mathf.Max(0f, Mathf.Sin(Time.unscaledTime * 1.6f + i * 1.7f));
                    pulse *= pulse;
                    if (pulse < .025f) continue;
                    // Keep the center label clear and every glint inside this tab.
                    float x = tab.x + tab.width * (i == 0 ? .14f : i == 1 ? .86f : i == 2 ? .68f : .36f);
                    float y = tab.y + tab.height * (i % 2 == 0 ? .17f : .83f);
                    float size = Mathf.Min(8f + 4f * pulse, Mathf.Min(tab.width * .14f, tab.height * .28f));
                    GUI.color = new Color(previous.r, previous.g, previous.b, previous.a * pulse * (selected ? .95f : .80f));
                    GUI.DrawTexture(new Rect(x - size * .5f, y - size * .5f, size, size), sparkle, ScaleMode.StretchToFill, true);
                }
            }
            finally { GUI.color = previous; }
        }

        /// <summary>Read-only currency display. Always shows the exact wallet value, never an animated estimate.</summary>
        public static void DrawWallet(Rect card, int balance)
        {
            if(Event.current.type!=EventType.Repaint)return;
            EnsureArtwork();
            if(walletBalance!=balance)
            {
                walletBalance=balance;
                walletAmountContent.text=balance.ToString("N0");
            }
            if(walletAmountStyle==null)
            {
                walletAmountStyle=new GUIStyle(GUI.skin.label){font=FrontEndTypography.Display,
                    alignment=TextAnchor.MiddleLeft,fontStyle=FontStyle.Bold,wordWrap=false,
                    richText=false,clipping=TextClipping.Clip,padding=new RectOffset(0,0,0,0)};
                walletAmountStyle.normal.textColor=new Color(.96f,1f,1f);
                walletLabelStyle=new GUIStyle(walletAmountStyle){font=FrontEndTypography.Body,fontSize=12};
                walletLabelStyle.normal.textColor=new Color(.48f,.86f,1f);
            }
            Color previous=GUI.color;
            try
            {
                float pulse=.91f+.04f*Mathf.Sin(Time.unscaledTime*1.4f);
                GUI.color=new Color(.12f,.72f,1f,.55f*pulse);
                GUI.DrawTexture(new Rect(card.x+2,card.y+2,84,card.height-4),glow,ScaleMode.StretchToFill,true);
                GUI.color=previous;
                Fill(new Rect(card.x+12,card.y+1,card.width-24,1),new Color(.34f,.83f,1f,.80f));
                Fill(new Rect(card.x+1,card.y+14,2,card.height-28),new Color(.22f,.77f,1f,.90f));
                GUI.DrawTexture(new Rect(card.x+12,card.y+6,48,card.height-12),crystal,ScaleMode.ScaleToFit,true);
                Fill(new Rect(card.x+43,card.y+15,9,1),new Color(1f,1f,1f,.82f*pulse));
                Fill(new Rect(card.x+47,card.y+11,1,9),new Color(1f,1f,1f,.82f*pulse));
                GUI.Label(new Rect(card.x+72,card.y+7,card.width-86,18),"SHARDS",walletLabelStyle);
                Rect amountRect=new Rect(card.x+70,card.y+23,card.width-84,card.height-26);
                walletAmountStyle.fontSize=card.height>=64?32:27;
                float textWidth=walletAmountStyle.CalcSize(walletAmountContent).x;
                if(textWidth>amountRect.width)
                    walletAmountStyle.fontSize=Mathf.Max(14,Mathf.FloorToInt(walletAmountStyle.fontSize*amountRect.width/textWidth));
                GUI.Label(amountRect,walletAmountContent,walletAmountStyle);
            }
            finally { GUI.color=previous; }
        }

        public static void DrawPackCard(Rect card,ShardPack pack,int tier)
        {
            if(Event.current.type!=EventType.Repaint)return;
            EnsureArtwork();tier=Mathf.Clamp(tier,0,3);
            Color accent=tier==3?new Color(.72f,.48f,1f):new Color(.20f,.88f,1f);
            Fill(new Rect(card.x+2,card.y+2,card.width-4,3),accent);
            Fill(new Rect(card.x+2,card.y+5,card.width-4,106),new Color(.015f,.035f,.09f,.82f));
            GUI.Label(new Rect(card.x+10,card.y+9,card.width-20,22),pack.Name,packStyle);
            float artWidth=Mathf.Min(124,card.width-48);
            DrawCluster(new Rect(card.center.x-artWidth*.5f,card.y+26,artWidth,80),tier,accent);
            amountStyle.fontSize=Mathf.Min(20,Mathf.FloorToInt(card.width*.105f));
            GUI.Label(new Rect(card.x+8,card.y+108,card.width-16,30),pack.Amount.ToString("N0")+" SHARDS",amountStyle);
        }

        public static void DrawSubscriptionArtwork(Rect card)
        {
            if(Event.current.type!=EventType.Repaint)return;
            EnsureArtwork();
            Fill(new Rect(card.x+2,card.y+2,card.width-4,3),new Color(.43f,1f,.88f));
            DrawCluster(new Rect(card.x+16,card.y+8,86,94),2,new Color(.40f,1f,.90f));
        }

        /// <summary>Draws a single normal shard crystal with a soft pulsing glow.</summary>
        public static void DrawShardIcon(Rect rect)
        {
            if(Event.current==null||Event.current.type!=EventType.Repaint)return;
            EnsureArtwork();
            Color previous=GUI.color;
            try
            {
                float pulse=.90f+.10f*Mathf.Sin(Time.unscaledTime*1.8f);
                GUI.color=new Color(.18f,.84f,1f,.62f*pulse);
                GUI.DrawTexture(new Rect(rect.x-10f,rect.y-8f,rect.width+20f,rect.height+16f),glow,ScaleMode.StretchToFill,true);
                GUI.color=previous;
                GUI.DrawTexture(rect,crystal,ScaleMode.ScaleToFit,true);
                float cx=rect.center.x+rect.width*.18f,cy=rect.y+rect.height*.26f;
                Fill(new Rect(cx-5f,cy,11f,1.5f),new Color(1f,1f,1f,.85f*pulse));
                Fill(new Rect(cx,cy-5f,1.5f,11f),new Color(1f,1f,1f,.85f*pulse));
            }
            finally { GUI.color=previous; }
        }

        static void DrawCluster(Rect art,int tier,Color accent)
        {
            Color previous=GUI.color;
            float pulse=.90f+.10f*Mathf.Sin(Time.unscaledTime*1.6f+tier);
            GUI.color=new Color(accent.r,accent.g,accent.b,.80f*pulse);
            GUI.DrawTexture(new Rect(art.x-22,art.y-15,art.width+44,art.height+30),glow,ScaleMode.StretchToFill,true);
            GUI.color=Color.white;
            if(tier>=1)GUI.DrawTexture(new Rect(art.x-12,art.y+24,art.width*.60f,art.height*.72f),crystal,ScaleMode.ScaleToFit,true);
            if(tier>=2)GUI.DrawTexture(new Rect(art.x+art.width*.52f,art.y+28,art.width*.57f,art.height*.68f),crystal,ScaleMode.ScaleToFit,true);
            if(tier>=3)
            {
                GUI.DrawTexture(new Rect(art.x-26,art.y+44,art.width*.45f,art.height*.50f),crystal,ScaleMode.ScaleToFit,true);
                GUI.DrawTexture(new Rect(art.x+art.width*.80f,art.y+46,art.width*.42f,art.height*.48f),crystal,ScaleMode.ScaleToFit,true);
            }
            GUI.DrawTexture(art,crystal,ScaleMode.ScaleToFit,true);
            // Small white glints remain inside the artwork; no per-frame textures.
            float cx=art.center.x+art.width*.22f,cy=art.y+22;
            Fill(new Rect(cx-5,cy,11,1.5f),new Color(1,1,1,.85f*pulse));
            Fill(new Rect(cx,cy-5,1.5f,11),new Color(1,1,1,.85f*pulse));
            GUI.color=previous;
        }

        private static void EnsureArtwork()
        {
            if(crystal==null)crystal=BuildCrystalTexture();
            if(glow==null)glow=BuildGlowTexture();
            if(packStyle==null)
            {
                packStyle=new GUIStyle(GUI.skin.label){alignment=TextAnchor.MiddleCenter,fontSize=12,
                    fontStyle=FontStyle.Bold,clipping=TextClipping.Clip};
                packStyle.normal.textColor=new Color(.64f,.86f,1f,1f);
            }
            if(amountStyle==null)
            {
                amountStyle=new GUIStyle(GUI.skin.label){alignment=TextAnchor.MiddleCenter,fontSize=20,
                    fontStyle=FontStyle.Bold,clipping=TextClipping.Clip};
                amountStyle.normal.textColor=Color.white;
            }
        }

        private static Texture2D BuildCrystalTexture()
        {
            const int size = 128;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false, true)
            {
                name = "DF_ShardCrystal",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.DontSave
            };

            Color32[] p = new Color32[size * size];
            Vector2 a = new Vector2(64, 119);
            Vector2 b = new Vector2(104, 72);
            Vector2 c = new Vector2(79, 9);
            Vector2 d = new Vector2(32, 60);
            Vector2 m = new Vector2(65, 58);

            Triangle(p, size, a, b, m, new Color32(130, 250, 255, 255));
            Triangle(p, size, b, c, m, new Color32(32, 190, 255, 255));
            Triangle(p, size, c, d, m, new Color32(115, 95, 255, 255));
            Triangle(p, size, d, a, m, new Color32(222, 255, 255, 255));
            Line(p, size, a, b, new Color32(224, 255, 255, 255));
            Line(p, size, b, c, new Color32(184, 244, 255, 255));
            Line(p, size, c, d, new Color32(155, 172, 255, 255));
            Line(p, size, d, a, new Color32(219, 255, 255, 255));
            Line(p, size, a, m, new Color32(220, 255, 255, 190));
            Line(p, size, c, m, new Color32(206, 225, 255, 180));

            tex.SetPixels32(p);
            tex.Apply(false, true);
            return tex;
        }

        private static Texture2D BuildSparkleTexture()
        {
            const int size = 32;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false, true)
            {
                name = "DF_ShardTabSparkle", filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave
            };
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float u = (x - (size - 1) * .5f) / (size * .5f);
                float v = (y - (size - 1) * .5f) / (size * .5f);
                float horizontal = Mathf.Pow(Mathf.Max(0f, 1f - Mathf.Abs(v) * 8f), 2f) * Mathf.Pow(1f - Mathf.Abs(u), 1.6f);
                float vertical = Mathf.Pow(Mathf.Max(0f, 1f - Mathf.Abs(u) * 8f), 2f) * Mathf.Pow(1f - Mathf.Abs(v), 1.6f);
                float core = Mathf.Pow(Mathf.Max(0f, 1f - u * u - v * v), 5f);
                byte alpha = (byte)(Mathf.Min(1f, Mathf.Max(horizontal, vertical) + core * .7f) * 255f);
                pixels[y * size + x] = new Color32(255, 255, 255, alpha);
            }
            tex.SetPixels32(pixels); tex.Apply(false, true);
            return tex;
        }

        private static Texture2D BuildGlowTexture()
        {
            const int size = 64;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false, true)
            {
                name = "DF_ShardGlow",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.DontSave
            };
            Color32[] p = new Color32[size * size];
            Vector2 center = new Vector2(31.5f, 31.5f);
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float d = Vector2.Distance(new Vector2(x, y), center) / 31.5f;
                if (d >= 1f) continue;
                float a = Mathf.Pow(1f - d, 2.2f);
                p[y * size + x] = new Color32(255, 255, 255, (byte)(a * 225f));
            }
            tex.SetPixels32(p);
            tex.Apply(false, true);
            return tex;
        }

        private static void Triangle(Color32[] pixels, int size, Vector2 a, Vector2 b, Vector2 c, Color32 color)
        {
            int minX = Mathf.Clamp(Mathf.FloorToInt(Mathf.Min(a.x, Mathf.Min(b.x, c.x))), 0, size - 1);
            int maxX = Mathf.Clamp(Mathf.CeilToInt(Mathf.Max(a.x, Mathf.Max(b.x, c.x))), 0, size - 1);
            int minY = Mathf.Clamp(Mathf.FloorToInt(Mathf.Min(a.y, Mathf.Min(b.y, c.y))), 0, size - 1);
            int maxY = Mathf.Clamp(Mathf.CeilToInt(Mathf.Max(a.y, Mathf.Max(b.y, c.y))), 0, size - 1);
            float area = Edge(a, b, c);
            if (Mathf.Abs(area) < .001f) return;

            for (int y = minY; y <= maxY; y++)
            for (int x = minX; x <= maxX; x++)
            {
                Vector2 q = new Vector2(x + .5f, y + .5f);
                float w0 = Edge(b, c, q), w1 = Edge(c, a, q), w2 = Edge(a, b, q);
                bool inside = area > 0 ? w0 >= 0 && w1 >= 0 && w2 >= 0 : w0 <= 0 && w1 <= 0 && w2 <= 0;
                if (inside) pixels[y * size + x] = color;
            }
        }

        private static float Edge(Vector2 a, Vector2 b, Vector2 p)
        {
            return (p.x - a.x) * (b.y - a.y) - (p.y - a.y) * (b.x - a.x);
        }

        private static void Line(Color32[] pixels, int size, Vector2 a, Vector2 b, Color32 color)
        {
            int steps = Mathf.Max(1, Mathf.CeilToInt(Vector2.Distance(a, b)));
            for (int i = 0; i <= steps; i++)
            {
                float t = i / (float)steps;
                int x = Mathf.RoundToInt(Mathf.Lerp(a.x, b.x, t));
                int y = Mathf.RoundToInt(Mathf.Lerp(a.y, b.y, t));
                if (x >= 0 && y >= 0 && x < size && y < size) pixels[y * size + x] = color;
            }
        }

        private static void Fill(Rect rect, Color color)
        {
            Color old = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = old;
        }
    }
}
