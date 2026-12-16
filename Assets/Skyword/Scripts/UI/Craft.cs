using UnityEngine;
using UnityEngine.UI;
using static Skyword.UI.UiKit;

namespace Skyword.UI
{
    public static class Craft
    {
        public static readonly Color LockedTint = new Color(.46f, .45f, .51f, 1);
        static readonly Color honey = Hex("#F7B64D"), light = Hex("#FFF4B9"), low = Hex("#AB541A"), ink = Hex("#552007");
        static float Ease(float v) => Mathf.Clamp01(v);
        static float Box(float x, float y, float r, float rise)
        {
            float u = Mathf.Abs(x) - 64 + r, v = Mathf.Abs(y - rise * .5f) - 64 + r + rise * .5f;
            if (u <= 0 || v <= 0)
                return Mathf.Max(u, v) - r;
            return Mathf.Sqrt(u * u + v * v) - r;
        }
        public static Sprite Paint(string a, string b, string c, int radius, int rim = 5, int height = 11, bool wood = false, bool gem = false)
        {
            var tex = new Texture2D(128, 128, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color32[16384];
            Color top = Hex(a), mid = Hex(b), lip = Hex(c);
            for (int j = 0; j < 128; j++)
                for (int i = 0; i < 128; i++)
                {
                    float x = i - 63.5f, y = j - 63.5f, t = j / 127f;
                    float d = Box(x, y, radius, 0);
                    if (d > 1)
                        continue;
                    float f = Box(x, y, radius, height);
                    float u = Ease((j - height) / (128f - height));
                    float noise = wood ? .047f * Mathf.Sin(.68f * j + .7f * Mathf.Sin(i * .11f + j * .06f)) + .022f * Mathf.Sin(j * 2.3f) : 0;
                    Color color = Color.Lerp(mid, top, Ease(u * .98f + noise));
                    if (gem)
                    {
                        float streak = Ease((u - .53f + .038f * Mathf.Cos(x * .044f)) * 36);
                        color = Color.Lerp(color, Color.white, .14f * streak + .09f * Ease((u - .76f) * 5));
                        color = Color.Lerp(color, Color.white, .7f * Ease(1 - ((x + 36) * (x + 36) / 102 + (y - 43) * (y - 43) / 20)));
                        color = Color.Lerp(color, Color.white, .68f * Ease(1 - ((x + 49) * (x + 49) / 11 + (y - 35) * (y - 35) / 18)));
                    }
                    float band = f + rim;
                    color = Color.Lerp(color, Color.white, Ease(band + 3) * (.12f + .46f * u));
                    color = Color.Lerp(color, lip, Ease(band + .5f));
                    if (rim > 2)
                    {
                        Color metal = Color.Lerp(honey, light, .08f + .9f * u * u);
                        metal = Color.Lerp(metal, low, Ease(f + 2) * .85f);
                        color = Color.Lerp(color, metal, Ease(band - 1.5f));
                    }
                    color = Color.Lerp(color, lip, Ease(f + .85f));
                    if (rim > 2)
                        color = Color.Lerp(color, ink, Ease(d + 1.35f));
                    color.a = Ease(.5f - d);
                    pixels[j * 128 + i] = color;
                }
            tex.SetPixels32(pixels);
            tex.Apply(false, true);
            int slice = Mathf.Min(61, radius + height + 2);
            return Sprite.Create(tex, new Rect(0, 0, 128, 128), Vector2.one * .5f, 100, 0, SpriteMeshType.FullRect,
                new Vector4(slice, slice, slice, slice));
        }
        public static Image Icon(Transform parent, string key, float x, float y, float size)
            => UiKit.Image(parent, key, LoadArt("Art/Pilot/" + key), Color.white, x, y, size, size);

        public static Image Banner(Transform parent, float x, float y, float w, float h)
        {
            UiKit.Image(parent, "Silk", LoadArt("Art/Pilot/ribbon"), Color.white, x - w * .14f, y, w * 1.28f, h * 1.35f);
            return UiKit.Image(parent, "Ribbon", null, Color.clear, x, y, w, h);
        }

        public static void Shine(Transform parent, float x, float y, float size)
        {
            var spark = Emblem.Draw(parent, "gleam", x, y, size);
            spark.rectTransform.pivot = Vector2.one * .5f;
            UiMotion.Float(spark.rectTransform, .55f, 2.9f, true);
        }
    }
}
