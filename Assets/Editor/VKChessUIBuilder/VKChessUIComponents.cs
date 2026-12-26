#if UNITY_EDITOR
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace VKing.Editor.UIBuilder
{
    /// <summary>
    /// Factory methods that create reusable uGUI elements programmatically.
    /// All methods return the root GameObject of the created component.
    /// </summary>
    public static class UIComponents
    {
        // ── Primitives ────────────────────────────────────────────────────────

        public static GameObject Rect(string name, Transform parent,
            float w, float h, Color color, float anchorX = 0.5f, float anchorY = 0.5f)
        {
            var go  = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rt  = go.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(w, h);
            rt.anchorMin = rt.anchorMax = new Vector2(anchorX, anchorY);
            rt.pivot     = new Vector2(anchorX, anchorY);
            go.GetComponent<Image>().color = color;
            return go;
        }

        public static GameObject StretchRect(string name, Transform parent, Color color,
            float left = 0, float right = 0, float top = 0, float bottom = 0)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(left, bottom);
            rt.offsetMax = new Vector2(-right, -top);
            go.GetComponent<Image>().color = color;
            return go;
        }

        // ── Text ─────────────────────────────────────────────────────────────

        public static TextMeshProUGUI Text(string name, Transform parent,
            string content, float fontSize, Color color,
            TextAlignmentOptions align = TextAlignmentOptions.Left,
            float w = 400, float h = 50, bool bold = false)
        {
            var go  = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt  = go.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(w, h);
            var tmp = go.AddComponent<TextMeshProUGUI>();
            tmp.text           = content;
            tmp.fontSize       = fontSize;
            tmp.color          = color;
            tmp.alignment      = align;
            tmp.enableWordWrapping = true;
            if (bold) tmp.fontStyle = FontStyles.Bold;
            return tmp;
        }

        public static TextMeshProUGUI CenteredText(string name, Transform parent,
            string content, float fontSize, Color color, bool bold = false)
            => Text(name, parent, content, fontSize, color,
                   TextAlignmentOptions.Center, 600, 60, bold);

        // ── Buttons ───────────────────────────────────────────────────────────

        public static Button PrimaryButton(string name, Transform parent,
            string label, float w = 240, float h = 52)
        {
            var bg   = Rect(name, parent, w, h, Theme.Gold);
            RoundCorners(bg, Theme.BtnRadius);
            var txt  = Text("Label", bg.transform, label, Theme.FontBody,
                             Theme.BgPrimary, TextAlignmentOptions.Center, w, h, bold: true);
            txt.GetComponent<RectTransform>().anchorMin = Vector2.zero;
            txt.GetComponent<RectTransform>().anchorMax = Vector2.one;
            txt.GetComponent<RectTransform>().offsetMin = Vector2.zero;
            txt.GetComponent<RectTransform>().offsetMax = Vector2.zero;
            var btn = bg.AddComponent<Button>();
            var cb  = new ColorBlock {
                normalColor      = Theme.Gold,
                highlightedColor = Theme.GoldLight,
                pressedColor     = Theme.GoldDark,
                selectedColor    = Theme.Gold,
                disabledColor    = Theme.Alpha(Theme.Gold, 0.4f),
                colorMultiplier  = 1f,
                fadeDuration     = 0.1f
            };
            btn.colors = cb;
            btn.targetGraphic = bg.GetComponent<Image>();
            return btn;
        }

        public static Button SecondaryButton(string name, Transform parent,
            string label, float w = 240, float h = 52)
        {
            var bg  = Rect(name, parent, w, h, Theme.Transparent);
            RoundCorners(bg, Theme.BtnRadius);
            // Outline via a child image
            var outline = Rect("Outline", bg.transform, w, h, Theme.BorderGold);
            RoundCorners(outline, Theme.BtnRadius);
            var txt = Text("Label", bg.transform, label, Theme.FontBody,
                            Theme.Gold, TextAlignmentOptions.Center, w, h, bold: true);
            txt.GetComponent<RectTransform>().anchorMin = Vector2.zero;
            txt.GetComponent<RectTransform>().anchorMax = Vector2.one;
            txt.GetComponent<RectTransform>().offsetMin = Vector2.zero;
            txt.GetComponent<RectTransform>().offsetMax = Vector2.zero;
            var btn = bg.AddComponent<Button>();
            btn.targetGraphic = outline.GetComponent<Image>();
            return btn;
        }

        public static Button DangerButton(string name, Transform parent,
            string label, float w = 240, float h = 52)
        {
            var bg  = Rect(name, parent, w, h, Theme.Error);
            RoundCorners(bg, Theme.BtnRadius);
            var txt = Text("Label", bg.transform, label, Theme.FontBody,
                            Theme.TextPrimary, TextAlignmentOptions.Center, w, h, bold: true);
            txt.GetComponent<RectTransform>().anchorMin = Vector2.zero;
            txt.GetComponent<RectTransform>().anchorMax = Vector2.one;
            txt.GetComponent<RectTransform>().offsetMin = Vector2.zero;
            txt.GetComponent<RectTransform>().offsetMax = Vector2.zero;
            var btn = bg.AddComponent<Button>();
            btn.targetGraphic = bg.GetComponent<Image>();
            return btn;
        }

        // ── Card ─────────────────────────────────────────────────────────────

        public static GameObject Card(string name, Transform parent, float w, float h)
        {
            var go = Rect(name, parent, w, h, Theme.BgCard);
            RoundCorners(go, Theme.CardRadius);
            // subtle border
            var border = Rect("Border", go.transform, w, h, Theme.BorderGold);
            RoundCorners(border, Theme.CardRadius);
            border.GetComponent<Image>().color = Theme.BorderGold;
            return go;
        }

        // ── Header bar ────────────────────────────────────────────────────────

        public static GameObject Header(string title, Transform parent, float screenW = 1080)
        {
            var bar = new GameObject("Header", typeof(RectTransform), typeof(Image));
            bar.transform.SetParent(parent, false);
            var rt  = bar.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0, 1);
            rt.anchorMax = new Vector2(1, 1);
            rt.pivot     = new Vector2(0.5f, 1);
            rt.sizeDelta = new Vector2(0, 80);
            rt.offsetMin = new Vector2(0, rt.offsetMin.y);
            rt.offsetMax = new Vector2(0, rt.offsetMax.y);
            bar.GetComponent<Image>().color = Theme.BgElevated;

            // Title text
            var t = Text("Title", bar.transform, title, Theme.FontH2,
                          Theme.TextPrimary, TextAlignmentOptions.Center, screenW, 80, bold: true);
            t.GetComponent<RectTransform>().anchorMin = new Vector2(0.15f, 0);
            t.GetComponent<RectTransform>().anchorMax = new Vector2(0.85f, 1);
            t.GetComponent<RectTransform>().offsetMin = Vector2.zero;
            t.GetComponent<RectTransform>().offsetMax = Vector2.zero;

            // Back button (left)
            var back = SecondaryButton("BackButton", bar.transform, "← Back", 110, 44);
            var brt  = back.GetComponent<RectTransform>();
            brt.anchorMin = new Vector2(0, 0.5f);
            brt.anchorMax = new Vector2(0, 0.5f);
            brt.pivot     = new Vector2(0, 0.5f);
            brt.anchoredPosition = new Vector2(12, 0);

            return bar;
        }

        // ── Divider ──────────────────────────────────────────────────────────

        public static GameObject Divider(Transform parent)
        {
            var go = new GameObject("Divider", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0, 0.5f);
            rt.anchorMax = new Vector2(1, 0.5f);
            rt.sizeDelta = new Vector2(0, 1);
            go.GetComponent<Image>().color = Theme.Border;
            return go;
        }

        // ── Input field ──────────────────────────────────────────────────────

        public static TMP_InputField InputField(string name, Transform parent,
            string placeholder, float w = 400, float h = 52)
        {
            var bg   = Rect(name, parent, w, h, Theme.BgElevated);
            RoundCorners(bg, 8f);
            var field = bg.AddComponent<TMP_InputField>();

            var textArea = new GameObject("TextArea", typeof(RectTransform));
            textArea.transform.SetParent(bg.transform, false);
            var tart = textArea.GetComponent<RectTransform>();
            tart.anchorMin = Vector2.zero; tart.anchorMax = Vector2.one;
            tart.offsetMin = new Vector2(12, 4); tart.offsetMax = new Vector2(-12, -4);

            var ph = new GameObject("Placeholder", typeof(RectTransform), typeof(TextMeshProUGUI));
            ph.transform.SetParent(textArea.transform, false);
            var phrt = ph.GetComponent<RectTransform>();
            phrt.anchorMin = Vector2.zero; phrt.anchorMax = Vector2.one;
            phrt.offsetMin = phrt.offsetMax = Vector2.zero;
            var phTmp = ph.GetComponent<TextMeshProUGUI>();
            phTmp.text = placeholder; phTmp.fontSize = Theme.FontBody;
            phTmp.color = Theme.TextDisabled;

            var txt = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
            txt.transform.SetParent(textArea.transform, false);
            var txtrt = txt.GetComponent<RectTransform>();
            txtrt.anchorMin = Vector2.zero; txtrt.anchorMax = Vector2.one;
            txtrt.offsetMin = txtrt.offsetMax = Vector2.zero;
            var tmp = txt.GetComponent<TextMeshProUGUI>();
            tmp.fontSize = Theme.FontBody; tmp.color = Theme.TextPrimary;

            field.textViewport  = textArea.GetComponent<RectTransform>();
            field.placeholder   = phTmp;
            field.textComponent = tmp;
            field.targetGraphic = bg.GetComponent<Image>();

            return field;
        }

        // ── Bottom nav ───────────────────────────────────────────────────────

        public static GameObject BottomNavBar(Transform parent,
            string[] tabs, string[] screenIds)
        {
            var bar = new GameObject("BottomNavBar", typeof(RectTransform), typeof(Image));
            bar.transform.SetParent(parent, false);
            var rt = bar.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0, 0); rt.anchorMax = new Vector2(1, 0);
            rt.pivot     = new Vector2(0.5f, 0);
            rt.sizeDelta = new Vector2(0, 70);
            rt.anchoredPosition = Vector2.zero;
            bar.GetComponent<Image>().color = Theme.BgElevated;

            float tabW = 1080f / tabs.Length;
            for (int i = 0; i < tabs.Length; i++)
            {
                var tab = Rect($"Tab_{tabs[i]}", bar.transform, tabW, 70, Theme.Transparent);
                var rt2 = tab.GetComponent<RectTransform>();
                rt2.anchorMin = new Vector2(0, 0); rt2.anchorMax = new Vector2(0, 1);
                rt2.pivot     = new Vector2(0, 0.5f);
                rt2.anchoredPosition = new Vector2(i * tabW, 0);
                rt2.sizeDelta        = new Vector2(tabW, 0);

                CenteredText($"Label_{tabs[i]}", tab.transform, tabs[i], Theme.FontXs, Theme.TextSecondary);
                tab.AddComponent<Button>();
            }

            return bar;
        }

        // ── Coin badge ───────────────────────────────────────────────────────

        public static GameObject CoinBadge(Transform parent, string value = "🪙 0")
        {
            var badge = Rect("CoinBadge", parent, 160, 44, Theme.BgElevated);
            RoundCorners(badge, 22f);
            Text("CoinText", badge.transform, value, Theme.FontSm,
                 Theme.Gold, TextAlignmentOptions.Center, 160, 44, bold: true);
            return badge;
        }

        // ── Empty state panel ─────────────────────────────────────────────────

        public static GameObject EmptyState(string message, Transform parent)
        {
            var root = new GameObject("EmptyState", typeof(RectTransform));
            root.transform.SetParent(parent, false);
            var rt = root.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.2f, 0.3f);
            rt.anchorMax = new Vector2(0.8f, 0.7f);
            rt.offsetMin = rt.offsetMax = Vector2.zero;

            CenteredText("Icon", root.transform, "♟", 72, Theme.Alpha(Theme.Gold, 0.3f));
            CenteredText("Message", root.transform, message, Theme.FontBody, Theme.TextDisabled);
            return root;
        }

        // ── Loading spinner (text-based placeholder) ──────────────────────────

        public static GameObject LoadingSpinner(string message, Transform parent)
        {
            var root = new GameObject("LoadingSpinner", typeof(RectTransform));
            root.transform.SetParent(parent, false);
            var rt = root.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.3f, 0.4f);
            rt.anchorMax = new Vector2(0.7f, 0.6f);
            rt.offsetMin = rt.offsetMax = Vector2.zero;

            CenteredText("SpinnerIcon", root.transform, "⟳", 60, Theme.Gold, bold: true);
            CenteredText("SpinnerMsg",  root.transform, message, Theme.FontSm, Theme.TextSecondary);
            return root;
        }

        // ── Scroll list container ─────────────────────────────────────────────

        public static (GameObject viewport, Transform content) ScrollList(
            string name, Transform parent,
            float left, float right, float top, float bottom)
        {
            var scroll = new GameObject(name, typeof(RectTransform), typeof(ScrollRect), typeof(Image));
            scroll.transform.SetParent(parent, false);
            var rt = scroll.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0, 0); rt.anchorMax = new Vector2(1, 1);
            rt.offsetMin = new Vector2(left, bottom); rt.offsetMax = new Vector2(-right, -top);
            scroll.GetComponent<Image>().color = Theme.Transparent;
            scroll.GetComponent<Image>().raycastTarget = false;

            var viewport = new GameObject("Viewport", typeof(RectTransform), typeof(Image), typeof(Mask));
            viewport.transform.SetParent(scroll.transform, false);
            var vrt = viewport.GetComponent<RectTransform>();
            vrt.anchorMin = Vector2.zero; vrt.anchorMax = Vector2.one;
            vrt.offsetMin = vrt.offsetMax = Vector2.zero;
            viewport.GetComponent<Image>().color = Theme.Transparent;
            viewport.GetComponent<Mask>().showMaskGraphic = false;

            var content = new GameObject("Content", typeof(RectTransform),
                typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
            content.transform.SetParent(viewport.transform, false);
            var crt = content.GetComponent<RectTransform>();
            crt.anchorMin = new Vector2(0, 1); crt.anchorMax = new Vector2(1, 1);
            crt.pivot     = new Vector2(0.5f, 1);
            crt.offsetMin = crt.offsetMax = Vector2.zero;

            var vlg = content.GetComponent<VerticalLayoutGroup>();
            vlg.spacing  = 12; vlg.padding = new RectOffset(16, 16, 16, 16);
            vlg.childControlWidth  = true; vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true; vlg.childForceExpandHeight = false;

            var csf = content.GetComponent<ContentSizeFitter>();
            csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var sr = scroll.GetComponent<ScrollRect>();
            sr.viewport  = vrt;
            sr.content   = crt;
            sr.horizontal = false; sr.vertical = true;

            return (viewport, content.transform);
        }

        // ── Settings row ─────────────────────────────────────────────────────

        public static GameObject SettingsRow(string label, Transform parent,
            bool withToggle = false, bool withChevron = true)
        {
            var row = Rect($"Row_{label}", parent, 1080, 72, Theme.BgCard);
            var hlg = row.AddComponent<HorizontalLayoutGroup>();
            hlg.padding = new RectOffset(24, 24, 0, 0);
            hlg.spacing = 16; hlg.childAlignment = TextAnchor.MiddleLeft;
            hlg.childControlHeight = true; hlg.childControlWidth = false;
            hlg.childForceExpandHeight = true; hlg.childForceExpandWidth = false;

            Text("Label", row.transform, label, Theme.FontBody, Theme.TextPrimary,
                 TextAlignmentOptions.Left, 400, 72);

            var spacer = new GameObject("Spacer", typeof(RectTransform), typeof(LayoutElement));
            spacer.transform.SetParent(row.transform, false);
            spacer.GetComponent<LayoutElement>().flexibleWidth = 1;

            if (withToggle)
            {
                var tog = Rect("Toggle", row.transform, 54, 32, Theme.Gold);
                RoundCorners(tog, 16);
                tog.AddComponent<Toggle>();
            }
            if (withChevron && !withToggle)
                Text("Chevron", row.transform, "›", Theme.FontTitle,
                     Theme.TextDisabled, TextAlignmentOptions.Center, 32, 72);

            return row;
        }

        // ── Tab bar ──────────────────────────────────────────────────────────

        public static GameObject TabBar(string name, Transform parent,
            string[] labels, float w = 600, float h = 48)
        {
            var bar = Rect(name, parent, w, h, Theme.BgSurface);
            RoundCorners(bar, 24);
            float tabW = w / labels.Length;
            for (int i = 0; i < labels.Length; i++)
            {
                bool active = i == 0;
                var tab = Rect($"Tab_{labels[i]}", bar.transform, tabW - 4, h - 8,
                               active ? Theme.Gold : Theme.Transparent);
                if (active) RoundCorners(tab, 20);
                Text($"TabLabel_{labels[i]}", tab.transform, labels[i], Theme.FontSm,
                     active ? Theme.BgPrimary : Theme.TextSecondary,
                     TextAlignmentOptions.Center, tabW - 4, h - 8, bold: active);
                tab.AddComponent<Button>();
                var rt = tab.GetComponent<RectTransform>();
                rt.anchorMin = new Vector2(0, 0.5f); rt.anchorMax = new Vector2(0, 0.5f);
                rt.pivot = new Vector2(0, 0.5f);
                rt.anchoredPosition = new Vector2(i * tabW + 2, 0);
            }
            return bar;
        }

        // ── Rounded corners via outline child ────────────────────────────────

        public static void RoundCorners(GameObject go, float radius)
        {
            // Unity's built-in Image doesn't support rounded corners without sprites.
            // We tag the object for the builder to note; real rounding uses a sprite or shader.
            go.name = go.name; // no-op — placeholder until custom sprite is added
            // In a full implementation, assign a rounded-corner sprite here.
        }
    }
}
#endif
