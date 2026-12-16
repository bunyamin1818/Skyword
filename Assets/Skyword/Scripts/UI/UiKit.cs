using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Skyword.UI
{
    public static class UiKit
    {
        private static readonly Dictionary<string, Sprite> ArtCache = new Dictionary<string, Sprite>();
        private static readonly Dictionary<string, Sprite> ShapeCache = new Dictionary<string, Sprite>();
        public static Font Font
        {
            get; set;
        }

        public static readonly Color Cream = Hex("#FFF6DE");
        public static readonly Color CreamDark = Hex("#FFDFA3");
        public static readonly Color Brown = Hex("#7B350D");
        public static readonly Color BrownDark = Hex("#51210A");
        public static readonly Color Gold = Hex("#FFD86B");
        public static readonly Color GoldDark = Hex("#EB9853");
        public static readonly Color Green = Hex("#35D66B");
        public static readonly Color GreenDark = Hex("#138A3B");
        public static readonly Color Navy = Hex("#533019");
        public static readonly Color NavyDark = Hex("#331209");
        public static readonly Color Red = Hex("#E8483D");
        public static readonly Color Blue = Hex("#4EA5FF");

        static Font display;
        public static Font Display => display != null ? display : (display = Resources.Load<Font>("Fonts/LilitaOne-Regular") ?? Font);

        public static void Headline(Text t)
        {
            if (t.text.IndexOfAny(new[] { 'Ğ', 'İ', 'Ş', 'ğ', 'ş' }) >= 0)
                return;
            t.font = Display;
            t.fontStyle = FontStyle.Normal;
        }

        public static void Progress(Transform parent, string name, float x, float y, float w, float ratio)
        {
            Image(parent, name, Shape("pill"), Hex("#381608"), x, y, w, 6, true);
            if (ratio > 0)
                Image(parent, name + "Fill", Shape("pill"), Hex("#8FF649"), x, y, Mathf.Max(5, w * Mathf.Clamp01(ratio)), 6, true);
        }

        public static Color Hex(string hex)
        {
            Color c;
            return ColorUtility.TryParseHtmlString(hex, out c) ? c : Color.white;
        }

        public static RectTransform TopLeft(Transform parent, string name, float x, float y, float w, float h)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(x, -y);
            rt.sizeDelta = new Vector2(w, h);
            return rt;
        }

        public static RectTransform Center(Transform parent, string name, float x, float y, float w, float h)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(x, y);
            rt.sizeDelta = new Vector2(w, h);
            return rt;
        }

        public static RectTransform Full(Transform parent, string name)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            return rt;
        }

        public static Image Image(Transform parent, string name, Sprite sprite, Color color, float x, float y, float w, float h, bool sliced = false)
        {
            var rt = TopLeft(parent, name, x, y, w, h);
            var img = rt.gameObject.AddComponent<UnityEngine.UI.Image>();
            img.sprite = sprite;
            img.color = color;
            if (sliced)
                img.pixelsPerUnitMultiplier = h > 0 && h < 18 ? 64f / h : Mathf.Max(1.7f, 100 / h);
            img.type = sliced ? UnityEngine.UI.Image.Type.Sliced : UnityEngine.UI.Image.Type.Simple;
            img.raycastTarget = false;
            return img;
        }

        public static Image CenteredImage(Transform parent, string name, Sprite sprite, Color color, float x, float y, float w, float h)
        {
            var rt = Center(parent, name, x, y, w, h);
            var img = rt.gameObject.AddComponent<UnityEngine.UI.Image>();
            img.sprite = sprite;
            img.color = color;
            img.type = UnityEngine.UI.Image.Type.Simple;
            img.preserveAspect = true;
            img.raycastTarget = false;
            return img;
        }

        static Sprite shade;
        public static Sprite Fade()
        {
            if (shade != null)
                return shade;
            var tex = new Texture2D(2, 128, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            for (int y = 0; y < 128; y++)
                for (int x = 0; x < 2; x++)
                    tex.SetPixel(x, y, new Color(1, 1, 1, Mathf.SmoothStep(0, 1, y / 127f)));
            tex.Apply(false, true);
            return shade = Sprite.Create(tex, new Rect(0, 0, 2, 128), Vector2.one * .5f);
        }

        public static Image Background(Transform parent, string art)
        {
            var app = Core.SkywordApp.I;
            if (app != null)
                app.SetPanorama(LoadArt(art));
            var rt = Full(parent, "Background");
            var img = rt.gameObject.AddComponent<UnityEngine.UI.Image>();
            img.sprite = LoadArt(art);
            var top = Image(parent, "Shade", Fade(), new Color(.04f, .10f, .29f, .42f), 0, 0, 460, 170);
            var bottom = Image(parent, "Foot", Fade(), new Color(.04f, .08f, .24f, .58f), 0, 920, 460, 225);
            bottom.rectTransform.localScale = new Vector3(1, -1, 1);
            img.color = Color.white;
            img.type = UnityEngine.UI.Image.Type.Simple;
            img.raycastTarget = false;
            return img;
        }

        public static Text Label(Transform parent, string text, int size, Color color, TextAnchor align, float x, float y, float w, float h, bool bold = false)
        {
            var rt = TopLeft(parent, "Label", x, y, w, h);
            var t = rt.gameObject.AddComponent<Text>();
            t.font = Font;
            t.text = text;
            t.fontSize = size;
            t.fontStyle = bold && size >= 14 ? FontStyle.Bold : FontStyle.Normal;
            t.color = color;
            t.alignment = align;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            t.supportRichText = false;
            return t;
        }

        public static Text CenteredLabel(Transform parent, string text, int size, Color color, TextAnchor align, float x, float y, float w, float h, bool bold = false)
        {
            var rt = Center(parent, "Label", x, y, w, h);
            var t = rt.gameObject.AddComponent<Text>();
            t.font = Font;
            t.text = text;
            t.fontSize = size;
            t.fontStyle = bold && size >= 14 ? FontStyle.Bold : FontStyle.Normal;
            t.color = color;
            t.alignment = align;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            t.supportRichText = false;
            return t;
        }

        public static void Outline(Graphic g, Color color, float distance)
        {
            if (g == null)
                return;
            var o = g.gameObject.AddComponent<Outline>();
            o.effectColor = color;
            o.effectDistance = new Vector2(distance, -distance);
            o.useGraphicAlpha = true;
        }

        public static void Shadow(Graphic g, Color color, Vector2 distance)
        {
            if (g == null)
                return;
            var s = g.gameObject.AddComponent<Shadow>();
            s.effectColor = color;
            s.effectDistance = distance;
            s.useGraphicAlpha = true;
        }

        public static Button Button(Transform parent, string name, string label, Sprite sprite, Color color, Color textColor, float x, float y, float w, float h, int fontSize, Action onClick)
        {
            var rt = TopLeft(parent, name, x, y, w, h);
            var img = rt.gameObject.AddComponent<UnityEngine.UI.Image>();
            img.sprite = sprite;
            img.color = color;
            img.type = UnityEngine.UI.Image.Type.Sliced;
            img.pixelsPerUnitMultiplier = Mathf.Max(1.38f, 112f / h);
            img.raycastTarget = true;

            rt.pivot = Vector2.one * .5f;
            rt.anchoredPosition += new Vector2(w * .5f, -h * .5f);
            var btn = rt.gameObject.AddComponent<Button>();
            btn.targetGraphic = img;
            var cb = btn.colors;
            cb.normalColor = Color.white;
            cb.highlightedColor = new Color(1.08f, 1.08f, 1.08f, 1f);
            cb.pressedColor = new Color(0.86f, 0.86f, 0.86f, 1f);
            cb.selectedColor = Color.white;
            cb.disabledColor = new Color(0.7f, 0.7f, 0.7f, 0.65f);
            cb.fadeDuration = 0.08f;
            btn.colors = cb;
            if (onClick != null)
                btn.onClick.AddListener(() =>
            {
                if (name == "Play")
                    Core.SkywordApp.I.Audio.Cue("start");
                else
                    Core.SkywordApp.I.Audio.PlayButton();
                onClick();
            });
            rt.gameObject.AddComponent<PressMotion>();

            var t = Label(rt, label, fontSize, textColor, TextAnchor.MiddleCenter, 0f, 0f, w, h, true);
            if (fontSize >= 18 && label.Length > 1)
                Headline(t);
            if (fontSize >= 16 && label.Length > 1 && textColor != BrownDark)
                Outline(t, new Color(.22f, .06f, .014f, .62f), 1.1f);
            t.alignment = TextAnchor.MiddleCenter;
            t.rectTransform.anchoredPosition = new Vector2(0, 2);
            Shadow(t, new Color(0f, 0f, 0f, 0.19f), new Vector2(0f, -1.4f));
            return btn;
        }

        public static Button IconButton(Transform parent, string name, string label, float x, float y, float size, Action onClick)
        {
            return Button(parent, name, label, Shape("btn_dark"), Color.white, Cream, x, y, size, size, Mathf.RoundToInt(size * 0.48f), onClick);
        }

        public static Image Divider(Transform parent, float x, float y, float w, Color? color = null)
        {
            return Image(parent, "Divider", Shape("pill"), color ?? new Color(1f, 1f, 1f, 0.14f), x, y, w, 2f, true);
        }

        public static Sprite Shape(string key)
        {
            if (ShapeCache.TryGetValue(key, out var cached))
                return cached;
            Sprite sp;
            switch (key)
            {
                case "chip":
                    sp = Craft.Paint("#FFFDEE", "#FFE9B7", "#BF7332", 22, 2, 10);
                    break;
                case "tile":
                    sp = Craft.Paint("#FFFFF6", "#FFE6B2", "#C7833F", 28, 2, 14, false, true);
                    break;
                case "tile_purple":
                    sp = Craft.Paint("#F5AEFF", "#9E4DE2", "#572380", 28, 3, 13, false, true);
                    break;
                case "tile_h":
                    sp = Craft.Paint("#FFF798", "#FFAB17", "#A5550F", 28, 3, 13, false, true);
                    break;
                case "tile_v":
                    sp = Craft.Paint("#9AFFFF", "#25B2FB", "#175DB1", 28, 3, 13, false, true);
                    break;
                case "tile_b":
                    sp = Craft.Paint("#FFD56C", "#F45825", "#A02312", 28, 3, 13, false, true);
                    break;
                case "tile_j":
                    sp = Craft.Paint("#FFF7AC", "#51E4CE", "#158399", 28, 4, 13, false, true);
                    break;
                case "green":
                    sp = Craft.Paint("#88F25D", "#16AD45", "#06632D", 39, 5, 11, false, true);
                    break;
                case "gold":
                    sp = Craft.Paint("#FFF58F", "#FFAE1E", "#AB4805", 36, 5, 12, false, true);
                    break;
                case "red":
                    sp = Craft.Paint("#FF9274", "#E02A43", "#860B25", 38, 5, 11, false, true);
                    break;
                case "blue":
                    sp = Craft.Paint("#75F9E9", "#079FAD", "#055371", 38, 5, 11, false, true);
                    break;
                case "btn_dark":
                    sp = Craft.Paint("#D48942", "#783712", "#421504", 53, 7, 9, true, true);
                    break;
                case "lagoon":
                    sp = Craft.Paint("#348BA2", "#16405E", "#0E203E", 25, 4, 6);
                    break;
                case "sapphire":
                    sp = Craft.Paint("#507DDD", "#203D88", "#131944", 25, 4, 6);
                    break;
                case "amethyst":
                    sp = Craft.Paint("#AD60E3", "#55258D", "#271146", 25, 5, 6);
                    break;
                case "nav":
                    sp = Craft.Paint("#C97734", "#813C11", "#461804", 32, 5, 10, true, true);
                    break;
                case "cta":
                    sp = Craft.Paint("#80FF80", "#0EB446", "#036129", 46, 6, 13, false, true);
                    break;
                case "ribbon":
                    sp = Craft.Paint("#FF7850", "#C51936", "#78122A", 17, 5, 7);
                    break;
                case "panel":
                    sp = Craft.Paint("#9E5424", "#60290D", "#3B1508", 39, 7, 8, true);
                    break;
                case "panel_dark":
                    sp = Craft.Paint("#713511", "#451D0B", "#351007", 33, 5, 5, true);
                    break;
                case "dark":
                    sp = Craft.Paint("#4C1E0C", "#713910", "#301106", 46, 4, 4);
                    break;
                case "well":
                    sp = Craft.Paint("#52220E", "#8B491D", "#351006", 26, 3, 3);
                    break;
                case "medal":
                    sp = Craft.Paint("#FFE17A", "#F19C21", "#A84508", 58, 7, 11, false, true);
                    break;
                case "orb":
                    sp = Craft.Paint("#77F9DA", "#09A8AC", "#025264", 58, 7, 11, false, true);
                    break;
                case "locked":
                    sp = Craft.Paint("#E1B376", "#B6763D", "#683012", 58, 6, 11, true, true);
                    break;
                default:
                    sp = Rounded(Color.white, Color.white, Color.white, 30, 0);
                    break;
            }
            ShapeCache[key] = sp;
            return sp;
        }

        static Sprite Face(string top, string bottom, string lip, int radius)
            => Rounded(Hex(bottom), Hex(lip), Hex(top), radius, 4, true, true);

        public static Sprite Rounded(Color fill, Color border, Color highlight, int radius, int edge, bool gradient = false, bool raised = false)
        {
            const int size = 128;
            string key = $"r:{fill}:{border}:{highlight}:{radius}:{edge}:{gradient}:{raised}";
            if (ShapeCache.TryGetValue(key, out var cached))
                return cached;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            var px = new Color32[size * size];
            float Distance(float x, float y, float bottom)
            {
                float dx = Mathf.Abs(x - 64) - (64 - radius);
                float dy = Mathf.Abs(y - 64 - bottom * .5f) - (64 - radius - bottom * .5f);
                return Mathf.Sqrt(Mathf.Max(dx, 0) * Mathf.Max(dx, 0) + Mathf.Max(dy, 0) * Mathf.Max(dy, 0))
                    + Mathf.Min(Mathf.Max(dx, dy), 0) - radius;
            }
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float d = Distance(x + .5f, y + .5f, 0);
                    if (d > 1)
                        continue;
                    float t = y / 127f;
                    Color color = gradient ? Color.Lerp(fill, highlight, Mathf.SmoothStep(0, 1, t)) : fill;
                    if (raised)
                    {
                        float face = Distance(x + .5f, y + .5f, 9);
                        float glint = Mathf.SmoothStep(0, 1, Mathf.Clamp01((t - .68f) / .32f));
                        color = Color.Lerp(color, Color.white, glint * .13f);
                        color = Color.Lerp(color, Color.Lerp(color, Color.white, .35f), Mathf.Clamp01(face + 3));
                        color = Color.Lerp(color, border, Mathf.Clamp01(face + .8f));
                    }
                    else if (edge > 0)
                    {
                        color = Color.Lerp(color, Color.Lerp(border, Color.white, t * .23f), Mathf.Clamp01(d + edge + .4f));
                    }
                    color.a *= Mathf.Clamp01(.5f - d);
                    px[y * size + x] = color;
                }
            tex.SetPixels32(px);
            tex.Apply(false, true);
            int slice = radius + 2;
            var sp = Sprite.Create(tex, new Rect(0, 0, size, size), Vector2.one * .5f, 100, 0, SpriteMeshType.FullRect,
                new Vector4(slice, slice, slice, slice));
            ShapeCache[key] = sp;
            return sp;
        }

        public static Sprite Circle(Color fill, Color border, int edge = 5)
        {
            int size = 128;
            string key = "c:" + ColorUtility.ToHtmlStringRGBA(fill) + ColorUtility.ToHtmlStringRGBA(border) + edge;
            Sprite cached;
            if (ShapeCache.TryGetValue(key, out cached))
                return cached;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            var px = new Color32[size * size];
            float half = size * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(half, half));
                    if (d > half - 0.5f)
                    {
                        px[y * size + x] = new Color32(0, 0, 0, 0);
                    }
                    else if (d > half - edge)
                    {
                        px[y * size + x] = border;
                    }
                    else
                    {
                        px[y * size + x] = fill;
                    }
                }
            }
            tex.SetPixels32(px);
            tex.Apply(false, false);
            var sp = Sprite.Create(tex, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 100f);
            sp.name = "Circle";
            ShapeCache[key] = sp;
            return sp;
        }

        public static Sprite LoadArt(string path)
        {
            Sprite s;
            if (ArtCache.TryGetValue(path, out s))
                return s;
            int section = path switch
            {
                "Art/Backgrounds/observatory" => 0,
                "Art/Backgrounds/lanterns" => 1,
                "Art/Backgrounds/polar_light" => 2,
                "Art/Avatars/panda" => 3,
                "Art/Avatars/leopard" => 4,
                "Art/Avatars/eagle" => 5,
                "Art/Sprites/airship_scarlet" => 6,
                "Art/Sprites/airship_drake" => 7,
                "Art/Sprites/airship_lunar" => 8,
                _ => -1
            };
            int slot = -1;
            if (section < 0 && (path.StartsWith("Art/Avatars/") || path.StartsWith("Art/Sprites/") || path.StartsWith("Art/Backgrounds/")))
                slot = System.Array.IndexOf(Core.SaveManager.Prizes, path.Substring(path.LastIndexOf('/') + 1)) - 9;
            var tex = Resources.Load<Texture2D>(slot >= 16 ? "Art/Realms" : slot >= 0 ? "Art/Fleet" : section < 0 ? path : section < 3 ? "Art/EventSkies" : "Art/Rewards");
            if (tex == null)
            {
                Debug.LogWarning("Missing art: " + path);
                return Shape("pill");
            }
            Rect bounds = new Rect(0, 0, tex.width, tex.height);
            if (slot >= 0)
            {
                int n = slot % 16;
                float w = tex.width / 4f, h = tex.height / (slot >= 16 ? 2f : 4f);
                float pad = slot < 8 ? 18 : slot < 16 ? 1 : 5;
                bounds = new Rect(w * (n % 4) + pad, tex.height - (n / 4 + 1) * h + pad - (slot < 8 ? 6 : 0), w - 2 * pad, h - 2 * pad);
                if (slot >= 8 && slot < 16)
                {
                    float left = slot == 15 ? .738f : (n % 4) * .25f + .002f;
                    float right = slot == 14 ? .737f : (n % 4 + 1) * .25f - .002f;
                    bounds = new Rect(tex.width * left, tex.height * (slot < 12 ? .268f : .017f), tex.width * (right - left), tex.height * (slot < 12 ? .225f : .242f));
                }
            }
            else if (section >= 0)
            {
                float w = tex.width / 3f, h = tex.height / 2f;
                float pad = section >= 3 && section < 6 ? w * .055f : 1;
                bounds = new Rect(w * (section % 3) + pad, (section >= 3 && section < 6 ? h : 0) + pad, w - 2 * pad, (section < 3 ? tex.height : h) - 2 * pad);
            }
            s = Sprite.Create(tex, bounds, Vector2.one * .5f, 100f, 0, SpriteMeshType.FullRect);
            s.name = path;
            ArtCache[path] = s;
            return s;
        }

        public static Sprite Avatar(string id)
        {
            return LoadArt("Art/Avatars/" + id);
        }

        public static Sprite Airship(string id)
        {
            if (string.IsNullOrEmpty(id))
                id = "airship";
            return LoadArt("Art/Sprites/" + (id.StartsWith("airship") ? id : "airship_" + id));
        }

        public static Image AvatarCircle(Transform parent, string avatarId, float x, float y, float size)
        {
            var ring = Image(parent, "AvatarRing", Circle(Hex("#743613"), Hex("#FFD86B"), 6), Color.white, x, y, size, size);
            var maskRt = TopLeft(ring.transform, "AvatarMask", 4f, 4f, size - 8f, size - 8f);
            var maskImg = maskRt.gameObject.AddComponent<UnityEngine.UI.Image>();
            maskImg.sprite = Circle(Color.white, Color.white, 0);
            maskImg.type = UnityEngine.UI.Image.Type.Simple;
            maskImg.raycastTarget = false;
            var mask = maskRt.gameObject.AddComponent<Mask>();
            mask.showMaskGraphic = false;
            var picRt = Full(maskRt, "AvatarPic");
            var pic = picRt.gameObject.AddComponent<UnityEngine.UI.Image>();
            pic.sprite = Avatar(avatarId);
            pic.preserveAspect = false;
            pic.raycastTarget = false;
            return ring;
        }

        public static Text BadgeText(Transform parent, string text, int size, Color color, float x, float y, float w, float h, TextAnchor align = TextAnchor.MiddleCenter)
        {
            var t = Label(parent, text, size, color, align, x, y, w, h, true);
            Shadow(t, new Color(0f, 0f, 0f, 0.35f), new Vector2(0f, -1.5f));
            return t;
        }
    }
}
