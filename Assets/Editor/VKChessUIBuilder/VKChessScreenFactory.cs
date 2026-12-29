#if UNITY_EDITOR
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using VKing.UI;
using VKing.UI.Components;
using VKing.UI.Screens;

namespace VKing.Editor.UIBuilder
{
    /// <summary>
    /// Builds all VKing screen panels for Landscape Full HD 1920x1080 (16:9).
    /// Origin (0,0) = screen centre. Right = +x, Up = +y.
    /// </summary>
    public static partial class ScreenFactory
    {
        const float W = Theme.RefW;   // 1920
        const float H = Theme.RefH;   // 1080

        // â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•
        // Core helpers
        // â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•

        static T BuildScreen<T>(string name, Transform parent, string screenId) where T : UIScreen
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            var bg = go.AddComponent<Image>();
            bg.color = Theme.BgPrimary;
            var screen = go.AddComponent<T>();
            SetScreenId(screen, screenId);
            go.SetActive(false);
            return screen;
        }

        static void SetScreenId(UIScreen s, string id)
        {
            var f = typeof(UIScreen).GetField("_screenId",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            f?.SetValue(s, id);
        }

        static void SetField(object obj, string fieldName, object value)
        {
            if (obj == null) return;
            var t = obj.GetType();
            System.Reflection.FieldInfo f = null;
            while (f == null && t != null)
            {
                f = t.GetField(fieldName,
                    System.Reflection.BindingFlags.NonPublic |
                    System.Reflection.BindingFlags.Public |
                    System.Reflection.BindingFlags.Instance);
                t = t.BaseType;
            }
            if (f == null) Debug.LogWarning("[ScreenFactory] Field not found: " + fieldName);
            else f.SetValue(obj, value);
        }

        static void Place(GameObject go, Vector2 pos)
            => go.GetComponent<RectTransform>().anchoredPosition = pos;

        static void Stretch(GameObject go)
        {
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }

        static TextMeshProUGUI MakeGlyph(string name, Transform parent, string glyph,
            float size, Color color, Vector2 pos)
        {
            var tmp = UIComponents.Text(name, parent, glyph, size, color,
                TextAlignmentOptions.Center, size * 1.5f, size * 1.5f);
            tmp.GetComponent<RectTransform>().anchoredPosition = pos;
            return tmp;
        }

        static GameObject MakeIcon(string name, Transform parent, Sprite sprite,
            float size, Color color, Vector2 pos)
        {
            var go = UIComponents.Rect(name, parent, size, size, color);
            UIComponents.ApplySprite(go, sprite, color, Image.Type.Simple);
            go.GetComponent<Image>().raycastTarget = false;
            Place(go, pos);
            return go;
        }

        static GameObject MakeGlow(string name, Transform parent, float size, Vector2 pos, float alpha = 0.55f)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(size, size);
            rt.anchoredPosition = pos;
            var img = go.GetComponent<Image>();
            img.sprite = SpriteGen.GlowGold;
            img.color  = new Color(1f, 1f, 1f, alpha);
            img.raycastTarget = false;
            return go;
        }

        static GameObject MakeCircleBadge(string name, Transform parent, float size,
            Sprite iconSprite, float glyphSize, Color glyphColor, Vector2 pos, bool goldRing = true)
        {
            var go = UIComponents.Rect(name, parent, size, size, Color.white);
            UIComponents.ApplySprite(go, goldRing ? SpriteGen.CircleDarkGold : SpriteGen.CircleGold,
                Color.white, Image.Type.Simple);
            Place(go, pos);
            if (iconSprite != null)
                MakeIcon("Icon", go.transform, iconSprite, glyphSize, glyphColor, Vector2.zero);
            return go;
        }

        static GameObject MakeCircleLabel(string name, Transform parent, float size,
            string label, float fontSize, Color textColor, Vector2 pos)
        {
            var go = UIComponents.Rect(name, parent, size, size, Color.white);
            UIComponents.ApplySprite(go, SpriteGen.CircleDarkGold, Color.white, Image.Type.Simple);
            Place(go, pos);
            var txt = UIComponents.Text("Icon", go.transform, label, fontSize, textColor,
                TextAlignmentOptions.Center, size, size, bold: true);
            Stretch(txt.gameObject);
            return go;
        }

        static GameObject MakeProgressBar(string name, Transform parent, float w, float h,
            float fillRatio, Vector2 pos)
        {
            var track = UIComponents.Rect(name, parent, w, h, Color.white);
            UIComponents.ApplySprite(track, SpriteGen.PillDarkGold, Color.white, Image.Type.Sliced);
            Place(track, pos);

            var fill = UIComponents.Rect("Fill", track.transform, w * Mathf.Clamp01(fillRatio), h - 6, Color.white);
            UIComponents.ApplySprite(fill, SpriteGen.PillGold, Color.white, Image.Type.Sliced);
            var frt = fill.GetComponent<RectTransform>();
            frt.anchorMin = new Vector2(0, 0.5f);
            frt.anchorMax = new Vector2(0, 0.5f);
            frt.pivot     = new Vector2(0, 0.5f);
            frt.anchoredPosition = new Vector2(3, 0);
            return track;
        }

        static void MakeListCard(Transform parent, string name, float w, float h, Vector2 pos,
            Sprite icon, Color iconColor, string title, string subtitle, string rightText = ">",
            Color? rightColor = null, bool goldBorder = true)
        {
            var card = UIComponents.Card(name, parent, w, h, goldBorder);
            Place(card, pos);

            MakeCircleBadge("Badge", card.transform, h - 22, icon, (h - 22) * 0.52f, iconColor,
                new Vector2(-w * 0.5f + h * 0.5f + 6, 0));

            float textLeft = h + 20;
            var t = UIComponents.Text("Title", card.transform, title, Theme.FontH2,
                Theme.TextPrimary, TextAlignmentOptions.Left, w - textLeft - 140, 34, bold: true);
            t.GetComponent<RectTransform>().anchoredPosition = new Vector2(textLeft * 0.5f - 45, 13);

            var sub = UIComponents.Text("Subtitle", card.transform, subtitle, Theme.FontSm,
                Theme.TextSecondary, TextAlignmentOptions.Left, w - textLeft - 140, 28);
            sub.GetComponent<RectTransform>().anchoredPosition = new Vector2(textLeft * 0.5f - 45, -16);

            if (!string.IsNullOrEmpty(rightText))
            {
                var rt = UIComponents.Text("Right", card.transform, rightText, Theme.FontH2,
                    rightColor ?? Theme.TextSecondary, TextAlignmentOptions.Right, 140, 40, bold: true);
                rt.GetComponent<RectTransform>().anchoredPosition = new Vector2(w * 0.5f - 90, 0);
            }
            card.AddComponent<Button>().targetGraphic = card.GetComponent<Image>();
        }

    }
}
#endif
