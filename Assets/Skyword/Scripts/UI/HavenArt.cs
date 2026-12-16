using UnityEngine;
using UnityEngine.UI;
using Skyword.Core;
using System.Collections.Generic;
namespace Skyword.UI
{
    public static class HavenArt
    {
        static readonly Dictionary<int, Sprite> cache = new Dictionary<int, Sprite>();
        // Pixel bounds measured in the original top-left artwork coordinate system.
        static readonly Rect[] rects ={
            new Rect(14,739,381,482),new Rect(413,750,418,485),new Rect(860,720,392,520),
            new Rect(31,4,351,408),new Rect(411,6,417,407),new Rect(840,14,404,397),
            new Rect(61,425,295,370),new Rect(442,448,354,348),new Rect(844,431,407,352),
            new Rect(8,799,398,424),new Rect(412,829,424,359),new Rect(870,795,358,449),
            new Rect(9,0,1234,729),
            new Rect(14,105,404,460),new Rect(422,76,406,493),new Rect(830,85,423,498),
            new Rect(0,663,412,526),new Rect(416,693,408,418),new Rect(825,688,429,423),
            new Rect(6,130,412,450),new Rect(420,121,400,454),new Rect(824,116,423,458),
            new Rect(0,667,411,515),new Rect(416,676,396,427),new Rect(815,671,438,467),
            new Rect(0,64,424,555),new Rect(425,60,408,536),new Rect(836,52,416,548),
            new Rect(0,635,413,567),new Rect(414,631,407,551),new Rect(824,633,430,544)};
        public static Sprite Art(int id)
        {
            if (cache.TryGetValue(id, out var sprite) && sprite)
                return sprite;
            string name = id < 3 || id == 12 ? "Haven" : id < 12 ? "Garden" : id < 19 ? "Friends" : id < 25 ? "Scouts" : "Royals";
            var tex = Resources.Load<Texture2D>("Art/" + name);
            var source = rects[id];
            var bounds = new Rect(source.x, 1254 - source.yMax, source.width, source.height);
            float k = tex.width / 1254f;
            bounds.position *= k;
            bounds.size *= k;
            sprite = Sprite.Create(tex, bounds, Vector2.one * .5f, 100, 0, SpriteMeshType.FullRect);
            sprite.name = name + "-" + id;
            return cache[id] = sprite;
        }
        static readonly Rect[] upgrades ={
            new Rect(35,2,317,350),new Rect(369,4,337,352),new Rect(733,0,318,353),
            new Rect(50,365,295,317),new Rect(350,366,368,316),new Rect(737,362,316,319),
            new Rect(17,689,347,355),new Rect(372,689,343,355),new Rect(721,685,351,359),
            new Rect(14,1055,332,378),new Rect(350,1053,366,379),new Rect(726,1054,342,375)};
        public static Sprite Site(int id, int rank)
        {
            if (id == 6)
            {
                int tier = Mathf.Clamp(rank - 1, 0, 2);
                if (cache.TryGetValue(100 + tier, out var hatchery) && hatchery)
                    return hatchery;
                var tex = Resources.Load<Texture2D>("Art/Hatchery");
                var crop = new Rect[] { new Rect(100, 145, 510, 538), new Rect(757, 45, 611, 644), new Rect(1460, 0, 706, 700) }[tier];
                float scale = tex.width / 2172f;
                var region = new Rect(crop.x * scale, tex.height - crop.yMax * scale, crop.width * scale, crop.height * scale);
                return cache[100 + tier] = Sprite.Create(tex, region, Vector2.one * .5f, 100, 0, SpriteMeshType.FullRect);
            }
            if (rank < 2)
                return Art(id);
            int index = id + (rank - 2) * 6;
            if (cache.TryGetValue(80 + index, out Sprite sprite) && sprite)
                return sprite;
            var atlas = Resources.Load<Texture2D>("Art/Palaces");
            var box = upgrades[index];
            box.y = 1448 - box.yMax;
            return cache[80 + index] = Sprite.Create(atlas, box, Vector2.one * .5f, 100, 0, SpriteMeshType.FullRect);
        }
        public static Sprite WeatherIcon(int i)
        {
            if (cache.TryGetValue(50 + i, out Sprite icon) && icon)
                return icon;
            var t = Resources.Load<Texture2D>("Art/Weathers");
            float w = t.width * .25f, h = t.height / 3f;
            var bounds = new Rect((i % 4) * w + 4, (2 - i / 4) * h + 6, w - 8, h - 12);
            return cache[50 + i] = Sprite.Create(t, bounds, Vector2.one * .5f, 100, 0, SpriteMeshType.FullRect);
        }
        public static Sprite Egg(int id)
        {
            if (id < 0 || id >= 6)
                return Art(6);
            int key = 120 + id;
            if (cache.TryGetValue(key, out var icon) && icon)
                return icon;
            var sheet = Resources.Load<Texture2D>("Art/Eggs");
            float w = sheet.width / 3f, h = sheet.height / 2f;
            var region = new Rect(id % 3 * w + 2, (1 - id / 3) * h + 2, w - 4, h - 4);
            icon = Sprite.Create(sheet, region, Vector2.one * .5f, 100, 0, SpriteMeshType.FullRect);
            icon.name = "Egg-" + id;
            return cache[key] = icon;
        }
        public static Image EggIcon(Transform p, int id, float x, float y, float size) => Stamp(p, Egg(id), x, y, size, size);
        public static Sprite Pet(int id, int stage) => id < 0 ? Art(6) : Art(13 + id + 6 * stage);
        public static Sprite Buddy(SaveManager s) => s.Data.buddy < 0 ? Egg(s.NextEgg) : Pet(s.Data.buddy, s.StageOf(s.Data.buddy));
        public static Image Stamp(Transform p, Sprite sprite, float x, float y, float w, float h)
        {
            var img = UiKit.Image(p, "Illustration", sprite, Color.white, x - w / 2, y - h / 2, w, h);
            img.rectTransform.pivot = Vector2.one * .5f;
            img.rectTransform.anchoredPosition = new Vector2(x, -y);
            img.preserveAspect = true;
            return img;
        }
        public static Image Mark(Transform p, int id, float x, float y, float size) => Stamp(p, Art(id), x, y, size, size);
        public static Text Caption(Transform p, string text, float x, float y, float w, float h, int size, Color ink)
        {
            var t = UiKit.Label(p, text, size, ink, TextAnchor.MiddleCenter, x, y, w, h, true);
            UiKit.Headline(t);
            UiKit.Outline(t, new Color(.065f, .09f, .22f, .94f), 1.45f);
            t.resizeTextMaxSize = size;
            t.resizeTextMinSize = 11;
            t.resizeTextForBestFit = true;
            return t;
        }
        public static readonly Color[] Dyes = { Color.white, UiKit.Hex("#A4EFFF"), UiKit.Hex("#FFB9DF") };
    }
}
