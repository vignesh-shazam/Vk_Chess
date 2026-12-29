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
            tmp.textWrappingMode = TextWrappingModes.Normal;
            if (bold) tmp.fontStyle = FontStyles.Bold;
            return tmp;
        }

        public static TextMeshProUGUI CenteredText(string name, Transform parent,
            string content, float fontSize, Color color, bool bold = false)
            => Text(name, parent, content, fontSize, color,
                   TextAlignmentOptions.Center, 600, 60, bold);

        // ── Buttons ───────────────────────────────────────────────────────────

        public static Button PrimaryButton(string name, Transform parent,
            string label, float w = 260, float h = 56)
        {
            var bg = Rect(name, parent, w, h, Color.white);
            ApplySprite(bg, SpriteGen.PillGold, Color.white, Image.Type.Sliced);
            var txt = Text("Label", bg.transform, label, Theme.FontBody,
                             Theme.BgPrimary, TextAlignmentOptions.Center, w - 24, h, bold: true);
            var trt = txt.GetComponent<RectTransform>();
            trt.anchorMin = Vector2.zero; trt.anchorMax = Vector2.one;
            trt.offsetMin = new Vector2(12, 0); trt.offsetMax = new Vector2(-12, 0);
            var btn = bg.AddComponent<Button>();
            btn.colors = new ColorBlock {
                normalColor      = Color.white,
                highlightedColor = new Color(1.05f, 1.05f, 1.05f, 1f),
                pressedColor     = new Color(0.85f, 0.85f, 0.85f, 1f),
                selectedColor    = Color.white,
                disabledColor    = new Color(1f, 1f, 1f, 0.4f),
                colorMultiplier  = 1f,
                fadeDuration     = 0.1f
            };
            btn.targetGraphic = bg.GetComponent<Image>();
            return btn;
        }

        public static Button SecondaryButton(string name, Transform parent,
            string label, float w = 260, float h = 54)
        {
            var bg = Rect(name, parent, w, h, Color.white);
            ApplySprite(bg, SpriteGen.PillDarkGold, Color.white, Image.Type.Sliced);
            var txt = Text("Label", bg.transform, label, Theme.FontBody,
                            Theme.TextPrimary, TextAlignmentOptions.Center, w - 24, h, bold: true);
            var trt = txt.GetComponent<RectTransform>();
            trt.anchorMin = Vector2.zero; trt.anchorMax = Vector2.one;
            trt.offsetMin = new Vector2(12, 0); trt.offsetMax = new Vector2(-12, 0);
            var btn = bg.AddComponent<Button>();
            btn.colors = new ColorBlock {
                normalColor      = Color.white,
                highlightedColor = new Color(1.15f, 1.15f, 1.15f, 1f),
                pressedColor     = new Color(0.8f, 0.8f, 0.8f, 1f),
                selectedColor    = Color.white,
                disabledColor    = new Color(1f, 1f, 1f, 0.4f),
                colorMultiplier  = 1f,
                fadeDuration     = 0.1f
            };
            btn.targetGraphic = bg.GetComponent<Image>();
            return btn;
        }

        public static Button DangerButton(string name, Transform parent,
            string label, float w = 280, float h = 56)
        {
            var bg = Rect(name, parent, w, h, Color.white);
            ApplySprite(bg, SpriteGen.PillDanger, Color.white, Image.Type.Sliced);
            var txt = Text("Label", bg.transform, label, Theme.FontBody,
                            Theme.TextPrimary, TextAlignmentOptions.Center, w - 24, h, bold: true);
            var trt = txt.GetComponent<RectTransform>();
            trt.anchorMin = Vector2.zero; trt.anchorMax = Vector2.one;
            trt.offsetMin = new Vector2(12, 0); trt.offsetMax = new Vector2(-12, 0);
            var btn = bg.AddComponent<Button>();
            btn.targetGraphic = bg.GetComponent<Image>();
            return btn;
        }

        // ── Card ─────────────────────────────────────────────────────────────

        public static GameObject Card(string name, Transform parent, float w, float h, bool goldBorder = true)
        {
            var go = Rect(name, parent, w, h, Color.white);
            ApplySprite(go, goldBorder ? SpriteGen.CardDarkGold : SpriteGen.CardDarkSubtle,
                Color.white, Image.Type.Sliced);
            return go;
        }

        // ── Header bar ────────────────────────────────────────────────────────

        public static GameObject Header(string title, Transform parent, float screenW = Theme.RefW)
        {
            var bar = new GameObject("Header", typeof(RectTransform), typeof(Image));
            bar.transform.SetParent(parent, false);
            var rt  = bar.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0, 1);
            rt.anchorMax = new Vector2(1, 1);
            rt.pivot     = new Vector2(0.5f, 1);
            rt.sizeDelta = new Vector2(0, 76);
            rt.offsetMin = new Vector2(0, rt.offsetMin.y);
            rt.offsetMax = new Vector2(0, rt.offsetMax.y);
            bar.GetComponent<Image>().color = Theme.Alpha(Theme.BgSurface, 0.96f);

            var t = Text("Title", bar.transform, title, Theme.FontTitle,
                          Theme.TextPrimary, TextAlignmentOptions.Center, screenW, 76, bold: true);
            t.GetComponent<RectTransform>().anchorMin = new Vector2(0.12f, 0);
            t.GetComponent<RectTransform>().anchorMax = new Vector2(0.88f, 1);
            t.GetComponent<RectTransform>().offsetMin = Vector2.zero;
            t.GetComponent<RectTransform>().offsetMax = Vector2.zero;

            var backGO = Rect("BackButton", bar.transform, 48, 48, Color.white);
            ApplySprite(backGO, SpriteGen.CircleDarkGold, Color.white, Image.Type.Simple);
            var backIcon = Rect("Icon", backGO.transform, 24, 24, Theme.Gold);
            ApplySprite(backIcon, SpriteGen.IconBack, Theme.Gold, Image.Type.Simple);
            var back = backGO.AddComponent<Button>();
            back.targetGraphic = backGO.GetComponent<Image>();

            var brt = back.GetComponent<RectTransform>();
            brt.anchorMin = new Vector2(0, 0.5f);
            brt.anchorMax = new Vector2(0, 0.5f);
            brt.pivot     = new Vector2(0, 0.5f);
            brt.anchoredPosition = new Vector2(28, 0);

            var div = Divider(bar.transform);
            var drt = div.GetComponent<RectTransform>();
            drt.anchorMin = new Vector2(0, 0); drt.anchorMax = new Vector2(1, 0);
            drt.pivot = new Vector2(0.5f, 0);
            drt.anchoredPosition = Vector2.zero;
            div.GetComponent<Image>().color = Theme.Alpha(Theme.Gold, 0.25f);

            var headerComp = bar.AddComponent<VKing.UI.VKingHeader>();
            var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
            typeof(VKing.UI.VKingHeader).GetField("_titleText", flags)?.SetValue(headerComp, t);
            typeof(VKing.UI.VKingHeader).GetField("_backButton", flags)?.SetValue(headerComp, back);
            typeof(VKing.UI.VKingHeader).GetField("_ownerScreen", flags)?.SetValue(headerComp, parent.GetComponent<VKing.UI.UIScreen>());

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
            var bg   = Rect(name, parent, w, h, Color.white);
            ApplySprite(bg, SpriteGen.CardDarkSubtle, Color.white, Image.Type.Sliced);
            var field = bg.AddComponent<TMP_InputField>();

            var textArea = new GameObject("TextArea", typeof(RectTransform), typeof(RectMask2D));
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

            float tabW = Theme.RefW / tabs.Length;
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

        public static GameObject CoinBadge(Transform parent, string value = "12,540")
        {
            var badge = Rect("CoinBadge", parent, 190, 46, Color.white);
            ApplySprite(badge, SpriteGen.PillDarkGold, Color.white, Image.Type.Sliced);
            var icon = Rect("CoinIcon", badge.transform, 28, 28, Color.white);
            ApplySprite(icon, SpriteGen.IconCoin, Color.white, Image.Type.Simple);
            icon.GetComponent<RectTransform>().anchoredPosition = new Vector2(-64, 0);
            var txt = Text("CoinText", badge.transform, value, Theme.FontSm,
                 Theme.Gold, TextAlignmentOptions.Center, 130, 46, bold: true);
            txt.GetComponent<RectTransform>().anchoredPosition = new Vector2(14, 0);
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

            var icon = Rect("Icon", root.transform, 84, 84, Theme.Alpha(Theme.Gold, 0.35f));
            ApplySprite(icon, SpriteGen.IconKing, Theme.Alpha(Theme.Gold, 0.35f), Image.Type.Simple);
            icon.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, 48);
            CenteredText("Message", root.transform, message, Theme.FontBody, Theme.TextDisabled);
            return root;
        }

        // ── Loading spinner ──────────────────────────────────────────────────

        public static GameObject LoadingSpinner(string message, Transform parent)
        {
            var root = new GameObject("LoadingSpinner", typeof(RectTransform));
            root.transform.SetParent(parent, false);
            var rt = root.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.3f, 0.4f);
            rt.anchorMax = new Vector2(0.7f, 0.6f);
            rt.offsetMin = rt.offsetMax = Vector2.zero;

            var icon = Rect("SpinnerIcon", root.transform, 72, 72, Theme.Gold);
            ApplySprite(icon, SpriteGen.IconKnight, Theme.Gold, Image.Type.Simple);
            icon.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, 44);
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
            var row = Rect($"Row_{label}", parent, Theme.RefW, 68, Theme.BgCard);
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
            var bar = Rect(name, parent, w, h, Color.white);
            ApplySprite(bar, SpriteGen.PillDarkGold, Color.white, Image.Type.Sliced);
            float tabW = w / labels.Length;
            for (int i = 0; i < labels.Length; i++)
            {
                bool active = i == 0;
                var tab = Rect($"Tab_{labels[i]}", bar.transform, tabW - 6, h - 8,
                               active ? Color.white : Theme.Transparent);
                if (active) ApplySprite(tab, SpriteGen.PillGold, Color.white, Image.Type.Sliced);
                Text($"TabLabel_{labels[i]}", tab.transform, labels[i], Theme.FontSm,
                     active ? Theme.BgPrimary : Theme.TextSecondary,
                     TextAlignmentOptions.Center, tabW - 6, h - 8, bold: active);
                tab.AddComponent<Button>();
                var rt = tab.GetComponent<RectTransform>();
                rt.anchorMin = new Vector2(0, 0.5f); rt.anchorMax = new Vector2(0, 0.5f);
                rt.pivot = new Vector2(0, 0.5f);
                rt.anchoredPosition = new Vector2(i * tabW + 3, 0);
            }
            return bar;
        }

        // ── Sprite helpers ───────────────────────────────────────────────────

        public static void ApplySprite(GameObject go, Sprite sprite, Color tint,
            Image.Type type = Image.Type.Sliced)
        {
            var img = go.GetComponent<Image>();
            if (img == null) return;
            img.sprite = sprite;
            img.type   = sprite != null ? type : Image.Type.Simple;
            img.color  = tint;
        }

        public static void RoundCorners(GameObject go, float radius)
        {
            ApplySprite(go, SpriteGen.CardDarkGold, Color.white, Image.Type.Sliced);
        }
    }
}
#endif
