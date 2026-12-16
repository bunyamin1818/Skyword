using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Skyword.UI
{
    public sealed class PressMotion : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerEnterHandler, IPointerExitHandler
    {
        bool down, over;
        float speed;
        public void OnPointerDown(PointerEventData e) => down = true;
        public void OnPointerUp(PointerEventData e) => down = false;
        public void OnPointerEnter(PointerEventData e) => over = true;
        public void OnPointerExit(PointerEventData e) => over = false;
        void OnDisable()
        {
            down = over = false;
            speed = 0;
            transform.localScale = Vector3.one;
        }
        void Update()
        {
            float goal = down ? .946f : over ? 1.024f : 1;
            float current = transform.localScale.x;
            if (current == goal)
                return;
            float scale = Mathf.SmoothDamp(current, goal, ref speed, .055f, 10, Time.unscaledDeltaTime);
            transform.localScale = Vector3.one * (Mathf.Abs(scale - goal) < .0005f ? goal : scale);
        }
    }

    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class Emblem : MaskableGraphic
    {
        string kind;
        VertexHelper mesh;
        public static Emblem Draw(Transform parent, string key, float x, float y, float size)
        {
            var rt = UiKit.TopLeft(parent, key, x, y, size, size);
            var icon = rt.gameObject.AddComponent<Emblem>();
            icon.raycastTarget = false;
            icon.kind = key;
            icon.SetVerticesDirty();
            return icon;
        }

        public void SetKind(string value)
        {
            kind = value;
            enabled = !string.IsNullOrEmpty(value);
            SetVerticesDirty();
        }
        Vector2 Point(float x, float y) => rectTransform.rect.center + new Vector2(x - 16, 16 - y) * (rectTransform.rect.width / 32f);

        void Poly(Color ink, params float[] coords)
        {
            int start = mesh.currentVertCount;
            for (int j = 0; j < coords.Length; j += 2)
            {
                mesh.AddVert(Point(coords[j], coords[j + 1]), ink * color, Vector2.zero);
                if (j >= 4)
                    mesh.AddTriangle(start, start + j / 2 - 1, start + j / 2);
            }
        }

        void Disc(Color ink, float x, float y, float radius)
        {
            int start = mesh.currentVertCount;
            mesh.AddVert(Point(x, y), ink * color, Vector2.zero);
            for (int j = 0; j <= 32; j++)
            {
                float a = j * Mathf.PI / 16;
                mesh.AddVert(Point(x + Mathf.Cos(a) * radius, y + Mathf.Sin(a) * radius), ink * color, Vector2.zero);
                if (j > 0)
                    mesh.AddTriangle(start, start + j, start + j + 1);
            }
        }

        void Bar(Color ink, float x, float y, float u, float v, float w)
        {
            var d = new Vector2(v - y, x - u).normalized * w * .5f;
            Poly(ink, x + d.x, y + d.y, u + d.x, v + d.y, u - d.x, v - d.y, x - d.x, y - d.y);
            Disc(ink, x, y, w * .5f);
            Disc(ink, u, v, w * .5f);
        }

        void Curve(Color shade, float w, params float[] line)
        {
            for (int i = 0; i < line.Length - 2; i += 2)
                Bar(shade, line[i], line[i + 1], line[i + 2], line[i + 3], w);
        }
        void Curl(Color shade, float x, float y, float r, int dir)
        {
            float a = x, b = y;
            for (int i = 1; i <= 13; i++)
            {
                float angle = i * .35f, size = r * (1 - i * .028f);
                float px = x + size * Mathf.Sin(angle), py = y + dir * (r - size * Mathf.Cos(angle));
                Bar(shade, a, b, px, py, 2.4f - i * .08f);
                a = px;
                b = py;
            }
        }
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            mesh = vh;
            vh.Clear();
            Color gold = UiKit.Hex("#ffcb36"), pale = UiKit.Hex("#fff9d9"), ochre = UiKit.Hex("#c66a0a"),
                ink = UiKit.Hex("#4D1B08"), red = UiKit.Hex("#ff5043"), blue = UiKit.Hex("#45baff"), light = UiKit.Hex("#abf5ff");
            Color sea = UiKit.Hex("#087E83"), aqua = UiKit.Hex("#5EDBC8"), copper = UiKit.Hex("#B85E24"), leather = UiKit.Hex("#F6B454"), walnut = UiKit.Hex("#783414");
            switch (kind)
            {
                case "coin":
                    Disc(ochre, 16, 17, 14);
                    Disc(gold, 16, 15, 14);
                    Disc(ochre, 16, 15, 10);
                    Disc(gold, 16, 16, 9);
                    Poly(pale, 16, 8, 21, 15, 16, 22, 11, 15);
                    Bar(pale, 6, 9, 10, 5, 2);
                    break;
                case "gem":
                    Poly(light, 2, 12, 9, 4, 23, 4, 30, 12, 16, 30);
                    Poly(blue, 2, 12, 30, 12, 16, 30);
                    Poly(UiKit.Hex("#1c78d2"), 22, 12, 30, 12, 16, 30);
                    Poly(light, 10, 12, 22, 12, 16, 29);
                    Poly(pale, 10, 12, 16, 4, 22, 12);
                    Poly(blue, 16, 4, 23, 4, 22, 12);
                    break;
                case "star":
                    for (int i = 0; i < 10; i++)
                    {
                        float a = i * Mathf.PI / 5, b = (i + 1) * Mathf.PI / 5;
                        float r = i % 2 == 0 ? 16 : 8, s = 24 - r;
                        Poly(i % 2 == 0 ? gold : UiKit.Hex("#ffed80"), 16, 16, 16 + Mathf.Sin(a) * r, 16 - Mathf.Cos(a) * r, 16 + Mathf.Sin(b) * s, 16 - Mathf.Cos(b) * s);
                    }
                    break;
                case "lock":
                    Disc(ink, 16, 12, 9);
                    Disc(UiKit.Hex("#8096b4"), 16, 12, 5);
                    Bar(ink, 9, 20, 23, 20, 12);
                    Disc(pale, 16, 19, 2);
                    Bar(pale, 16, 19, 16, 22, 2);
                    break;
                case "home":
                    Poly(ink, 4, 13, 16, 2, 28, 13, 28, 29, 4, 29);
                    Poly(pale, 6, 14, 16, 5, 26, 14, 26, 27, 6, 27);
                    Bar(walnut, 23, 6, 23, 11, 5);
                    Curve(ink, 6, 3, 15, 16, 4, 29, 15);
                    Curve(copper, 4, 3, 14, 16, 3, 29, 14);
                    Curve(leather, 1, 3, 13, 16, 2, 29, 13);
                    Bar(walnut, 16, 19, 16, 25, 10);
                    Bar(sea, 16, 19, 16, 25, 7);
                    Disc(gold, 18, 23, 1);
                    Disc(ink, 16, 12, 3);
                    Disc(aqua, 16, 12, 2);
                    break;
                case "shop":
                    Poly(ink, 3, 8, 29, 8, 29, 30, 3, 30);
                    Poly(walnut, 5, 10, 27, 10, 27, 28, 5, 28);
                    Poly(ink, 1, 12, 5, 2, 27, 2, 31, 12);
                    for (int i = 0; i < 5; i++)
                    {
                        Color c = i % 2 == 0 ? red : pale;
                        Poly(c, 5 + i * 4.4f, 4, 9.4f + i * 4.4f, 4, 7.6f + i * 5.6f, 12, 2 + i * 5.6f, 12);
                        Disc(c, 4.8f + 5.6f * i, 12, 2.8f);
                    }
                    Disc(gold, 10, 20, 4);
                    Disc(gold, 18, 19, 4);
                    Disc(leather, 23, 21, 3);
                    Bar(ink, 4, 24, 28, 24, 5);
                    Bar(leather, 4, 23, 28, 23, 3);
                    Bar(gold, 10, 27, 22, 27, 1);
                    break;
                case "hint":
                    Disc(ink, 16, 6, 5);
                    Disc(gold, 16, 6, 3.5f);
                    Disc(walnut, 16, 6, 2);
                    Poly(ink, 6, 9, 12, 5, 20, 5, 26, 9, 24, 27, 8, 27);
                    Poly(ochre, 8, 11, 24, 11, 22, 25, 10, 25);
                    Poly(gold, 10, 11, 22, 11, 20, 23, 12, 23);
                    Poly(pale, 16, 11, 18, 17, 16, 24, 14, 17);
                    Poly(pale, 10, 17, 16, 15, 22, 17, 16, 19);
                    Bar(ink, 8, 10, 24, 10, 5);
                    Bar(sea, 8, 10, 24, 10, 3);
                    Bar(aqua, 9, 9, 23, 9, 1);
                    Bar(ink, 8, 27, 24, 27, 5);
                    Bar(sea, 8, 27, 24, 27, 3);
                    Bar(leather, 10, 26, 22, 26, 1);
                    Bar(pale, 2, 12, 4, 14, 1.6f);
                    Bar(pale, 28, 14, 30, 12, 1.6f);
                    Bar(gold, 2, 20, 4, 19, 1.5f);
                    Bar(gold, 28, 19, 30, 20, 1.5f);
                    break;
                case "hammer":
                    Bar(ink, 7, 27, 18, 10, 7);
                    Bar(walnut, 7, 27, 18, 10, 5);
                    Bar(leather, 6, 26, 17, 9, 1.5f);
                    Bar(ink, 5, 25, 10, 29, 3);
                    Bar(gold, 5, 25, 10, 29, 1.4f);
                    Poly(ink, 6, 10, 12, 0, 31, 12, 25, 23);
                    Poly(copper, 8, 10, 13, 2, 29, 13, 24, 21);
                    Poly(leather, 9, 8, 13, 2, 29, 13, 26, 16);
                    for (int i = 0; i < 2; i++)
                    {
                        Bar(ink, 11 + i * 10, 12 + i * 6, 16 + i * 10, 4 + i * 6, 4);
                        Bar(gold, 11 + i * 10, 12 + i * 6, 16 + i * 10, 4 + i * 6, 2);
                    }
                    Disc(ink, 19, 11, 3.7f);
                    Disc(aqua, 19, 11, 2.6f);
                    Disc(pale, 18, 10, 1);
                    break;
                case "shuffle":
                    for (int j = 0; j < 2; j++)
                    {
                        float y = j == 0 ? 8 : 24;
                        Color c = j == 0 ? pale : gold;
                        Curve(ink, 7, 4, 32 - y, 9, 32 - y, 21, y, 24, y);
                        Curve(c, 4, 4, 32 - y, 9, 32 - y, 21, y, 24, y);
                        Poly(ink, 21, y - 7, 31, y, 21, y + 7);
                        Poly(c, 22, y - 4, 28, y, 22, y + 4);
                        Disc(walnut, 4, 32 - y, 2);
                        Disc(ochre, 4, 32 - y, 1);
                    }
                    break;
                case "glove":
                    for (int j = 0; j < 2; j++)
                    {
                        Color c = j == 0 ? ink : leather;
                        Disc(c, 17, 18, 10 - j * 1.4f);
                        Bar(c, 4, 14, 11, 22, 7 - 3 * j);
                        for (int i = 0; i < 4; i++)
                            Bar(c, 10 + 4.8f * i, 16, 10 + 5 * i, 4 + Mathf.Abs(i - 1) * 2, 6.5f - 3 * j);
                    }
                    Bar(ink, 11, 26, 23, 26, 9);
                    Bar(sea, 11, 26, 23, 26, 6);
                    Bar(aqua, 10, 24, 24, 24, 1);
                    Disc(gold, 17, 26, 3);
                    Disc(walnut, 17, 26, 1.5f);
                    Poly(copper, 11, 16, 17, 13, 23, 16, 17, 22);
                    Poly(pale, 17, 14, 19, 17, 17, 20, 15, 17);
                    break;
                case "rocket":
                    Poly(ink, 9, 18, 3, 31, 17, 24);
                    Poly(gold, 10, 19, 6, 28, 14, 23);
                    Poly(ink, 3, 18, 5, 9, 19, 7, 14, 15);
                    Poly(copper, 5, 15, 6, 11, 16, 9);
                    Poly(ink, 14, 29, 16, 19, 24, 13, 23, 26);
                    Poly(copper, 16, 26, 22, 17, 21, 24);
                    Poly(ink, 7, 18, 13, 7, 21, 3, 30, 2, 29, 12, 24, 20, 15, 25);
                    Poly(sea, 9, 17, 15, 8, 22, 5, 28, 4, 26, 14, 23, 18, 15, 23);
                    Poly(aqua, 10, 16, 16, 8, 23, 5, 15, 15);
                    Poly(leather, 19, 6, 28, 4, 26, 13);
                    Disc(ink, 18, 14, 5);
                    Disc(gold, 18, 14, 4);
                    Disc(sea, 18, 14, 3);
                    Disc(pale, 17, 13, 1.4f);
                    Bar(ink, 8, 17, 15, 24, 4);
                    Bar(gold, 8, 17, 15, 24, 2);
                    break;
                case "wind":
                    Bar(aqua, 5, 11, 16, 11, 2.5f);
                    Curl(aqua, 16, 11, 4.2f, -1);
                    Bar(pale, 2, 16, 25, 16, 2.7f);
                    Curl(pale, 25, 16, 4.6f, -1);
                    Bar(aqua, 7, 21, 19, 21, 2.4f);
                    Curl(aqua, 19, 21, 4.2f, 1);
                    break;
                case "gleam":
                    Poly(Color.white, 16, 0, 19, 16, 16, 32, 13, 16);
                    Poly(Color.white, 0, 16, 16, 13, 32, 16, 16, 19);
                    Disc(pale, 16, 16, 5);
                    break;
                case "fold":
                    Poly(UiKit.Hex("#971B26"), 0, 3, 32, 3, 32, 31, 0, 31, 8, 17);
                    Poly(UiKit.Hex("#591620"), 21, 23, 32, 19, 32, 31);
                    Bar(gold, 2, 5, 26, 5, 1);
                    Bar(gold, 2, 29, 23, 29, 1);
                    break;
                case "book":
                    Poly(ink, 2, 5, 25, 1, 30, 5, 30, 31, 5, 31, 2, 27);
                    Poly(pale, 4, 22, 28, 22, 28, 29, 5, 29);
                    Poly(UiKit.Hex("#059994"), 2, 4, 26, 1, 26, 24, 2, 27);
                    Poly(light, 4, 4, 7, 4, 7, 26, 4, 26);
                    Poly(gold, 16, 5, 18, 11, 23, 13, 18, 15, 16, 21, 13, 15, 9, 13, 13, 11);
                    break;
                case "leaf":
                    Poly(Color.white, 2, 27, 5, 13, 16, 6, 30, 3, 26, 18, 16, 25);
                    Poly(new Color(.53f, .85f, .64f, 1), 2, 27, 30, 3, 26, 18, 16, 25);
                    break;
                case "flake":
                    for (int j = 0; j < 3; j++)
                    {
                        float a = j * Mathf.PI / 3, dx = 13 * Mathf.Cos(a), dy = 13 * Mathf.Sin(a);
                        Bar(Color.white, 16 - dx, 16 - dy, 16 + dx, 16 + dy, 4);
                    }
                    break;
                case "crystal":
                    Poly(Color.white, 16, 0, 27, 16, 16, 32, 5, 16);
                    Poly(new Color(.62f, .69f, 1, 1), 16, 0, 27, 16, 16, 32);
                    break;
                case "dust":
                    Disc(Color.white, 16, 16, 14);
                    break;
                case "cross":
                    Bar(pale, 7, 7, 25, 25, 4);
                    Bar(pale, 7, 25, 25, 7, 4);
                    break;
                case "row":
                    Bar(ink, 4, 16, 28, 16, 4);
                    Poly(ink, 0, 16, 10, 7, 10, 25);
                    Poly(ink, 32, 16, 22, 7, 22, 25);
                    break;
                case "column":
                    Bar(ink, 16, 4, 16, 28, 4);
                    Poly(ink, 16, 0, 7, 10, 25, 10);
                    Poly(ink, 16, 32, 7, 22, 25, 22);
                    break;
                case "shield":
                    Poly(ink, 16, 1, 30, 7, 26, 22, 16, 31, 6, 22, 2, 7);
                    Poly(pale, 16, 6, 25, 10, 22, 20, 16, 26, 10, 20, 7, 10);
                    break;
                case "burst":
                    Disc(ink, 16, 16, 15);
                    for (int i = 0; i < 4; i++)
                    {
                        float a = i * Mathf.PI / 4;
                        float x = Mathf.Cos(a) * 11, y = Mathf.Sin(a) * 11;
                        Bar(pale, 16 - x, 16 - y, 16 + x, 16 + y, 3);
                    }
                    break;
                case "play":
                    Poly(pale, 7, 3, 29, 16, 7, 29);
                    break;
                case "settings":
                    for (int i = 0; i < 8; i++)
                        Disc(pale, 16 + 11 * Mathf.Sin(i * Mathf.PI / 4), 16 + 11 * Mathf.Cos(i * Mathf.PI / 4), 4);
                    Disc(pale, 16, 16, 12);
                    Disc(ink, 16, 16, 6);
                    break;
                case "back":
                    Bar(pale, 20, 6, 10, 16, 5);
                    Bar(pale, 10, 16, 20, 26, 5);
                    break;
            }
            mesh = null;
        }
    }
}
