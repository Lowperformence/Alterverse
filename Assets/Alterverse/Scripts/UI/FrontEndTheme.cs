using System;
using UnityEngine;

namespace Alterverse.UI
{
    /// <summary>Shared frontend surfaces with cached rounded masks for clear mobile controls.</summary>
    internal sealed class FrontEndTheme
    {
        public static readonly Color Background = new(.020f, .028f, .041f);
        // Dark glass and champagne highlights leave the orbital artwork visible.
        public static readonly Color Surface = new(.025f, .040f, .062f, .94f);
        public static readonly Color Raised = new(.060f, .105f, .145f, .98f);
        public static readonly Color Text = new(.96f, .975f, .99f);
        public static readonly Color Muted = new(.63f, .71f, .79f);
        public static readonly Color Accent = new(.91f, .73f, .48f);
        public static readonly Color Zero = new(.60f, .39f, .82f);
        public static readonly Color Positive = new(.37f, .86f, .73f);
        public static readonly Color Warning = new(.96f, .70f, .39f);
        public static readonly Color Danger = new(.95f, .34f, .28f);
        public static Texture2D Pixel => Texture2D.whiteTexture;

        // Thin steel frames and warm selected edges match the orbital artwork.
        private static readonly Color Outline = new(.30f, .43f, .57f, .76f);
        private static readonly Color OutlineSoft = new(.23f, .34f, .46f, .58f);
        private static readonly Color OutlineSelected = new(1f, .84f, .60f, 1f);

        private const int RoundedTextureSize = 48;
        private const float CornerRadius = 10f;
        private const float OutlineThickness = 1.2f;
        private const int SliceBorder = 15;
        private static GUIStyle roundedFillStyle, roundedOutlineStyle;
        private static Texture2D fieldBackground;
        private static int activeTouchScrollId;
        private static bool touchScrollPointerDown;
        private static bool touchScrollDragging;
        private static bool touchScrollTouchDriven;
        private static Vector2 touchScrollPointerStart;
        private static Vector2 touchScrollOrigin;

        public static Vector2 BeginTouchScrollView(Rect viewport, Vector2 scroll, Rect contentRect, bool alwaysShowHorizontal = false, bool alwaysShowVertical = false)
        {
            Event e = Event.current;
            int id = GUIUtility.GetControlID(FocusType.Passive);
            float maxScrollX = Mathf.Max(0f, contentRect.width - viewport.width);
            float maxScrollY = Mathf.Max(0f, contentRect.height - viewport.height);
            bool hasVerticalBar = alwaysShowVertical || contentRect.height > viewport.height;
            Rect dragArea = new Rect(viewport.x, viewport.y, Mathf.Max(0f, viewport.width - (hasVerticalBar ? 18f : 0f)), viewport.height);

            var ts = UnityEngine.InputSystem.Touchscreen.current;
            if (ts != null)
            {
                var touch = ts.primaryTouch;
                bool pressed = touch.press.isPressed;
                Vector2 screenPos = touch.position.ReadValue();
                Vector3 local3 = GUI.matrix.inverse.MultiplyPoint3x4(new Vector3(screenPos.x, Screen.height - screenPos.y, 0f));
                Vector2 touchGuiPos = new Vector2(local3.x, local3.y);

                if (pressed)
                {
                    if (!touchScrollPointerDown && touch.press.wasPressedThisFrame && dragArea.Contains(touchGuiPos))
                    {
                        activeTouchScrollId = id;
                        touchScrollPointerDown = true;
                        touchScrollDragging = false;
                        touchScrollTouchDriven = true;
                        touchScrollPointerStart = touchGuiPos;
                        touchScrollOrigin = scroll;
                    }
                    else if (touchScrollPointerDown && activeTouchScrollId == id)
                    {
                        float dy = touchGuiPos.y - touchScrollPointerStart.y;
                        float dx = touchGuiPos.x - touchScrollPointerStart.x;
                        if (touchScrollDragging || Mathf.Abs(dy) > 5f || (maxScrollX > 0f && Mathf.Abs(dx) > 5f))
                        {
                            touchScrollDragging = true;
                            GUIUtility.hotControl = id;
                            scroll.y = Mathf.Clamp(touchScrollOrigin.y - dy, 0f, maxScrollY);
                            if (maxScrollX > 0f)
                                scroll.x = Mathf.Clamp(touchScrollOrigin.x - dx, 0f, maxScrollX);
                        }
                    }
                }
                else if (touchScrollTouchDriven && touchScrollPointerDown && activeTouchScrollId == id && e != null && e.type == EventType.Repaint)
                {
                    touchScrollPointerDown = false;
                    activeTouchScrollId = 0;
                    touchScrollTouchDriven = false;
                    if (touchScrollDragging)
                    {
                        if (GUIUtility.hotControl == id) GUIUtility.hotControl = 0;
                        touchScrollDragging = false;
                    }
                }
            }

            if (e != null)
            {
                if (e.type == EventType.MouseDown && e.button == 0 && dragArea.Contains(e.mousePosition))
                {
                    activeTouchScrollId = id;
                    touchScrollPointerDown = true;
                    touchScrollDragging = false;
                    touchScrollPointerStart = e.mousePosition;
                    touchScrollOrigin = scroll;
                }
                else if (e.rawType == EventType.MouseDrag && touchScrollPointerDown && activeTouchScrollId == id)
                {
                    float dy = e.mousePosition.y - touchScrollPointerStart.y;
                    float dx = e.mousePosition.x - touchScrollPointerStart.x;
                    if (touchScrollDragging || Mathf.Abs(dy) > 5f || (maxScrollX > 0f && Mathf.Abs(dx) > 5f))
                    {
                        touchScrollDragging = true;
                        GUIUtility.hotControl = id;
                        scroll.y = Mathf.Clamp(touchScrollOrigin.y - dy, 0f, maxScrollY);
                        if (maxScrollX > 0f)
                            scroll.x = Mathf.Clamp(touchScrollOrigin.x - dx, 0f, maxScrollX);
                        e.Use();
                    }
                }
                else if (e.rawType == EventType.MouseUp && touchScrollPointerDown && activeTouchScrollId == id)
                {
                    touchScrollPointerDown = false;
                    activeTouchScrollId = 0;
                    touchScrollTouchDriven = false;
                    if (touchScrollDragging)
                    {
                        if (GUIUtility.hotControl == id) GUIUtility.hotControl = 0;
                        touchScrollDragging = false;
                        e.Use();
                    }
                }
            }

            scroll.y = Mathf.Clamp(scroll.y, 0f, maxScrollY);
            if (maxScrollX > 0f)
                scroll.x = Mathf.Clamp(scroll.x, 0f, maxScrollX);

            return GUI.BeginScrollView(viewport, scroll, contentRect, alwaysShowHorizontal, alwaysShowVertical);
        }

        public readonly GUIStyle Title, Heading, Body, Small, Button, Field;
        private readonly GUIStyle centered, badge, monogram;
        private readonly GUIContent measuredText = new GUIContent();
        public void FitLabel(Rect rect, string text, GUIStyle style, bool muted = false)
        {
            text = Alterverse.Profile.GameLanguage.Text(text);
            int size = style.fontSize;
            bool wrap = style.wordWrap;
            TextClipping clip = style.clipping;
            style.wordWrap = false;
            style.clipping = TextClipping.Clip;
            measuredText.text = text;
            float availW = Mathf.Max(1f, rect.width - 2f);
            float width = style.CalcSize(measuredText).x;
            if (width > availW)
                style.fontSize = Mathf.Max(10, Mathf.FloorToInt(size * availW / width));
            while (style.fontSize > 10 && style.CalcSize(measuredText).x > availW)
                style.fontSize--;
            Color original = GUI.color;
            if (muted) GUI.color *= Muted;
            bool rendered = LocalizedText.Draw(rect, text, style);
            GUI.color = original;
            if (!rendered)
                Label(rect, text, style, muted);
            style.fontSize = size;
            style.wordWrap = wrap;
            style.clipping = clip;
        }

        public FrontEndTheme()
        {
            EnsureRoundedStyles();
            Title = Label(42, FontStyle.Bold);
            Title.font = FrontEndTypography.Brand;
            Heading = Label(26, FontStyle.Bold);
            Heading.font = FrontEndTypography.Brand;
            Body = Label(19, FontStyle.Normal);
            Small = Label(16, FontStyle.Normal);
            Button = Label(19, FontStyle.Bold);
            Button.alignment = TextAnchor.MiddleCenter;
            // Menu actions are always single-line controls. Their authored rectangle owns the
            // layout; labels are reduced slightly when needed instead of letting a button expand
            // into the neighbouring control.
            Button.wordWrap = false;
            Button.clipping = TextClipping.Clip;
            centered = Label(16, FontStyle.Normal);
            centered.alignment = TextAnchor.MiddleCenter;
            badge = Label(14, FontStyle.Bold);
            badge.alignment = TextAnchor.MiddleCenter;
            badge.wordWrap = false;
            monogram = Label(22, FontStyle.Bold);
            monogram.alignment = TextAnchor.MiddleCenter;

            Field = new GUIStyle(GUI.skin.textField)
            {
                font = FrontEndTypography.Body,
                fontSize = 23,
                padding = new RectOffset(14, 14, 4, 4),
                alignment = TextAnchor.MiddleLeft,
                wordWrap = false,
                richText = false,
                border = new RectOffset(SliceBorder, SliceBorder, SliceBorder, SliceBorder)
            };
            // TextField draws its own background. Bake the dark tint into its texture so
            // the white mask used by panels cannot hide the light text, including on focus.
            foreach (GUIStyleState state in new[]
            {
                Field.normal, Field.hover, Field.active, Field.focused,
                Field.onNormal, Field.onHover, Field.onActive, Field.onFocused
            })
            {
                state.textColor = Text;
                state.background = fieldBackground;
#if UNITY_EDITOR
                // Do not inherit a bright high-DPI background from the editor's skin.
                state.scaledBackgrounds = Array.Empty<Texture2D>();
#endif
            }
        }

        private static void EnsureRoundedStyles()
        {
            if (roundedFillStyle != null && roundedOutlineStyle != null && fieldBackground != null) return;

            Texture2D fill = BuildRoundedMask(false, Color.white);
            Texture2D outline = BuildRoundedMask(true, Color.white);
            fieldBackground = BuildRoundedMask(false, Raised);
            fieldBackground.name = "DF_UI_FieldBackground";
            var border = new RectOffset(SliceBorder, SliceBorder, SliceBorder, SliceBorder);

            roundedFillStyle = new GUIStyle { border = border };
            roundedFillStyle.normal.background = fill;
            roundedOutlineStyle = new GUIStyle { border = border };
            roundedOutlineStyle.normal.background = outline;
        }

        private static Texture2D BuildRoundedMask(bool outline, Color tint)
        {
            var texture = new Texture2D(RoundedTextureSize, RoundedTextureSize, TextureFormat.RGBA32, false)
            {
                name = outline ? "DF_UI_RoundedOutline" : "DF_UI_RoundedFill",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                hideFlags = HideFlags.HideAndDontSave
            };

            var pixels = new Color32[RoundedTextureSize * RoundedTextureSize];
            Color32 tintBytes = tint;
            float half = RoundedTextureSize * .5f;

            for (int y = 0; y < RoundedTextureSize; y++)
            for (int x = 0; x < RoundedTextureSize; x++)
            {
                float px = x + .5f - half;
                float py = y + .5f - half;
                float outer = RoundedSignedDistance(px, py, half - .75f, CornerRadius);
                float outerAlpha = Mathf.Clamp01(.85f - outer);
                float alpha = outerAlpha;

                if (outline)
                {
                    float innerHalf = half - .75f - OutlineThickness;
                    float innerRadius = Mathf.Max(1f, CornerRadius - OutlineThickness);
                    float inner = RoundedSignedDistance(px, py, innerHalf, innerRadius);
                    float innerAlpha = Mathf.Clamp01(.85f - inner);
                    alpha = outerAlpha * (1f - innerAlpha);
                }

                byte a = (byte)Mathf.RoundToInt(alpha * tint.a * 255f);
                pixels[y * RoundedTextureSize + x] = new Color32(tintBytes.r, tintBytes.g, tintBytes.b, a);
            }

            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return texture;
        }

        private static float RoundedSignedDistance(float x, float y, float half, float radius)
        {
            float qx = Mathf.Abs(x) - (half - radius);
            float qy = Mathf.Abs(y) - (half - radius);
            float ox = Mathf.Max(qx, 0);
            float oy = Mathf.Max(qy, 0);
            return Mathf.Sqrt(ox * ox + oy * oy) + Mathf.Min(Mathf.Max(qx, qy), 0) - radius;
        }

        private static GUIStyle Label(int size, FontStyle weight)
        {
            var style = new GUIStyle(GUI.skin.label)
            {
                font = weight == FontStyle.Bold ? FrontEndTypography.Display : FrontEndTypography.Body,
                fontSize = size,
                fontStyle = weight,
                wordWrap = true,
                alignment = TextAnchor.MiddleLeft,
                padding = new RectOffset(0, 0, 0, 0),
                clipping = TextClipping.Clip,
                richText = false
            };
            style.normal.textColor = Text;
            return style;
        }

        public static void Fill(Rect rect, Color color)
        {
            Color before = GUI.color;
            GUI.color = color * before;
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = before;
        }

        private static bool CanPaintRounded()
        {
            // GUIStyle.Draw throws when called during Layout/Mouse/etc. OnGUI runs several times per frame,
            // so rounded artwork must only be emitted in the Repaint pass. Button hit-testing still happens
            // normally because GUI.Button below remains active on every IMGUI event.
            return Event.current != null && Event.current.type == EventType.Repaint;
        }

        internal static void RoundedFill(Rect rect, Color color)
        {
            if (!CanPaintRounded()) return;
            EnsureRoundedStyles();
            Color before = GUI.color;
            GUI.color = color * before;
            roundedFillStyle.Draw(rect, GUIContent.none, false, false, false, false);
            GUI.color = before;
        }

        internal static void RoundedOutline(Rect rect, Color color)
        {
            if (!CanPaintRounded()) return;
            EnsureRoundedStyles();
            Color before = GUI.color;
            GUI.color = color * before;
            roundedOutlineStyle.Draw(rect, GUIContent.none, false, false, false, false);
            GUI.color = before;
        }

        public void Frame(Rect rect,bool emphasized=false)
        {
            RoundedOutline(rect,emphasized?OutlineSelected:OutlineSoft);
        }

        public void Panel(Rect rect)
        {
            RoundedFill(new Rect(rect.x, rect.y + 3, rect.width, rect.height), new Color(0, 0, 0, .18f));
            RoundedFill(rect, Surface);
            RoundedOutline(rect, OutlineSoft);
        }

        private static Color RankingMedalColor(int rank) => rank switch
        {
            1 => new Color(.96f, .77f, .30f),
            2 => new Color(.78f, .84f, .91f),
            3 => new Color(.86f, .57f, .36f),
            _ => Text
        };

        public void RankingPanel(Rect rect, int rank)
        {
            Panel(rect);
            if (rank < 1 || rank > 3) return;
            Color tint = RankingMedalColor(rank);
            RoundedFill(rect, new Color(tint.r, tint.g, tint.b, .09f));
            RoundedOutline(rect, new Color(tint.r, tint.g, tint.b, .82f));
        }

        public void RankingBadge(Rect rect, int rank)
        {
            if (rank >= 1 && rank <= 3)
            {
                string medal = rank == 1 ? "GOLD" : rank == 2 ? "SILVER" : "BRONZE";
                StatusBadge(rect, $"#{rank}  {medal}", RankingMedalColor(rank));
            }
            else FitLabel(rect, $"#{rank}", Small);
        }

        public void HudPanel(Rect rect) => HudPanel(rect, .40f);

        public void HudPanel(Rect rect, float opacity)
        {
            // One fill only: a stacked shadow would make the backdrop less transparent.
            RoundedFill(rect, new Color(Surface.r, Surface.g, Surface.b, Mathf.Clamp01(opacity)));
            RoundedOutline(rect, OutlineSoft);
        }

        public void StatusBadge(Rect rect, string text, Color tint)
        {
            RoundedFill(rect, new Color(tint.r, tint.g, tint.b, .12f));
            RoundedOutline(rect, new Color(tint.r, tint.g, tint.b, .36f));
            Color before = GUI.color;
            GUI.color *= tint;
            FitLabel(new Rect(rect.x + 6, rect.y, rect.width - 12, rect.height), text, badge);
            GUI.color = before;
        }

        public void IdentityTile(Rect rect, string name, bool highlighted = false)
        {
            RoundedFill(rect, highlighted ? Raised : new Color(.10f, .16f, .22f, 1f));
            RoundedOutline(rect, highlighted ? Positive : OutlineSoft);
            string initial = string.IsNullOrWhiteSpace(name) ? "?" : System.Globalization.StringInfo.GetNextTextElement(name.Trim()).ToUpperInvariant();
            Label(rect, initial, monogram);
        }

        public void EmptyState(Rect rect, string title, string detail)
        {
            Panel(rect);
            Label(new Rect(rect.x + 24, rect.y + 18, rect.width - 48, 32), title, Heading);
            Label(new Rect(rect.x + 24, rect.y + 56, rect.width - 48, rect.height - 70), detail, Body, true);
        }

        public void Label(Rect rect, string text, GUIStyle style, bool muted = false)
        {
            text = Alterverse.Profile.GameLanguage.Text(text);
            Color before = GUI.color;
            if (muted) GUI.color *= Muted;
            int size=style.fontSize;
            measuredText.text=text;
            if(style.wordWrap&&rect.width>0&&rect.height>0)
                while(style.fontSize>12&&style.CalcHeight(measuredText,rect.width)>rect.height+1)
                    style.fontSize--;
            if (!LocalizedText.Draw(rect, text, style)) GUI.Label(rect, text, style);
            style.fontSize=size;
            GUI.color = before;
        }

        private Rect FitActionRect(Rect rect, string text)
        {
            // Never alter a control's authored rectangle here. Expanding individual IMGUI buttons
            // around their centre caused the top navigation controls to overlap one another.
            return rect;
        }

        public bool Action(Rect rect, string text, bool primary = false, bool selected = false, bool enabled = true, bool locked = false, Color? accent = null)
        {
            enabled = enabled && !locked;
            text = Alterverse.Profile.GameLanguage.Text(text ?? string.Empty);
            // Buttons are menu actions, not paragraphs: normalize any legacy hard line break.
            text = (text ?? string.Empty).Replace('\n', ' ').Replace('\r', ' ');
            rect = FitActionRect(rect, text);

            bool previous = GUI.enabled;
            GUI.enabled = previous && enabled;

            bool hovered=enabled && rect.Contains(Event.current.mousePosition);
            Color surface = primary ? new Color(.23f,.18f,.11f,.90f) : selected || hovered ? Raised : Surface;
            if (accent.HasValue)
                surface = Color.Lerp(accent.Value, Color.white, selected ? .18f : hovered ? .10f : 0f);
            RoundedFill(rect, enabled ? surface : Surface);

            Color border = !enabled
                ? new Color(OutlineSoft.r, OutlineSoft.g, OutlineSoft.b, .52f)
                : accent.HasValue
                    ? selected ? Color.white : new Color(.62f, .90f, 1f, .96f)
                : primary
                    ? new Color(1f, .85f, .63f, 1f)
                    : selected
                        ? OutlineSelected
                        : Outline;
            RoundedOutline(rect, border);

            // Important/selected controls receive one inner ring rather than the old square side stripe.
            if ((selected || primary) && rect.width > 8 && rect.height > 8)
            {
                Color inner = accent.HasValue
                    ? new Color(1f, 1f, 1f, .58f)
                    : primary ? new Color(1f, 1f, 1f, .32f)
                    : new Color(Accent.r, Accent.g, Accent.b, .48f);
                RoundedOutline(new Rect(rect.x + 2, rect.y + 2, rect.width - 4, rect.height - 4), inner);
            }

            bool clicked = GUI.Button(rect, GUIContent.none, GUIStyle.none) && !touchScrollDragging;
            Color before = GUI.color;
            int originalFontSize = Button.fontSize;
            measuredText.text = text;
            float labelWidth = Button.CalcSize(measuredText).x;
            Rect textRect = locked ? new Rect(rect.x + 36, rect.y, rect.width - 42, rect.height) : rect;
            float availableTextWidth = Mathf.Max(1f, textRect.width - 14f);
            if (labelWidth > availableTextWidth)
                Button.fontSize = Mathf.Max(10, Mathf.FloorToInt(originalFontSize * availableTextWidth / labelWidth));
            while (Button.fontSize > 10 && Button.CalcSize(measuredText).x > availableTextWidth)
                Button.fontSize--;

            GUI.color *= !enabled ? Muted : accent.HasValue ? new Color(.025f,.085f,.14f) : primary ? new Color(1f,.91f,.75f) : Text;
            if (!LocalizedText.Draw(textRect, text, Button)) GUI.Label(textRect, text, Button);
            GUI.color = before;
            Button.fontSize = originalFontSize;

            if (GUI.enabled && rect.Contains(Event.current.mousePosition) && GUIUtility.hotControl != 0 &&
                rect.width > 8 && rect.height > 8)
            {
                RoundedFill(new Rect(rect.x + 2, rect.y + 2, rect.width - 4, rect.height - 4),
                    new Color(1, 1, 1, .11f));
            }

            GUI.enabled = previous;
            if (locked) DrawLock(new Rect(rect.x + 12, rect.center.y - 12, 24, 24));
            if (clicked) Alterverse.Audio.UiSoundRouter.Confirm();
            return clicked;
        }

        private static void DrawLock(Rect rect)
        {
            // Draw the padlock as geometry so every mobile font can display it.
            RoundedOutline(new Rect(rect.x + 5, rect.y, 14, 17), Muted);
            RoundedFill(new Rect(rect.x + 1, rect.y + 10, 22, 14), Muted);
            if (CanPaintRounded()) Fill(new Rect(rect.x + 11, rect.y + 14, 2, 6), Surface);
        }

        public bool Navigation(Rect rect,string text,int icon,bool primary=false,bool selected=false)
        {
            bool clicked=Action(rect,"",primary,selected);
            bool tall=rect.height>=70f;
            bool medium=rect.height>=54f;
            float iconSize=tall?44f:medium?Mathf.Min(36f,rect.height-14f):Mathf.Min(32f,rect.height-8f);
            float iconX=rect.x+(tall?18f:12f);
            FrontEndNavigation.DrawIcon(new Rect(iconX,rect.center.y-iconSize*.5f,iconSize,iconSize),icon,Color.white);
            TextAnchor previousAlignment=Button.alignment;
            int previousFontSize=Button.fontSize;
            Button.alignment=TextAnchor.MiddleLeft;
            if(tall)Button.fontSize=Mathf.Max(previousFontSize,24);
            else if(medium)Button.fontSize=Mathf.Max(previousFontSize,21);
            float textX=iconX+iconSize+(tall?16f:13f);
            FitLabel(new Rect(textX,rect.y,Mathf.Max(20f,rect.xMax-textX-14f),rect.height),text,Button);
            Button.fontSize=previousFontSize;
            Button.alignment=previousAlignment;
            if(primary||selected)Fill(new Rect(rect.x+1,rect.y+9,tall?3f:2f,rect.height-18),Accent);
            return clicked;
        }

        public void Progress(Rect rect, float fraction)
        {
            // Very thin progress bars do not benefit from a 9-sliced corner texture. Draw a clean framed rail
            // and inset fill instead; visually it still reads rounded at mobile scale without slicing artefacts.
            Fill(rect, OutlineSoft);
            Rect rail = new Rect(rect.x + 1, rect.y + 1, Mathf.Max(0, rect.width - 2), Mathf.Max(1, rect.height - 2));
            Fill(rail, Raised);
            float width = rail.width * Mathf.Clamp01(fraction);
            if (width > 0) Fill(new Rect(rail.x, rail.y, width, rail.height), Accent);
        }

        public void Center(Rect rect, string text)
        {
            Label(rect, text, centered, true);
        }
    }
}


