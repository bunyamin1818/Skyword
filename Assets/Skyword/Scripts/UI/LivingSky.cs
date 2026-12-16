using UnityEngine;
using UnityEngine.UI;
using Skyword.Core;
using static UnityEngine.Mathf;
using static Skyword.UI.HavenArt;
using static Skyword.UI.UiKit;

namespace Skyword.UI
{
    // One untextured mesh per moving weather layer. Coordinates in the 460 x 920 stage.
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class LivingSky : MaskableGraphic
    {
        float age;
        bool island;
        int kind = -1;
        Image shade, orb, vessel;
        Image[] clouds;
        static readonly Color[] tints ={
            new Color(1,.58f,.09f,.21f),new Color(1,.81f,.28f,.28f),new Color(.035f,.16f,.34f,.58f),
            new Color(.025f,.045f,.24f,.84f),new Color(.45f,.78f,1,.42f),new Color(.27f,.85f,.86f,.19f),
            new Color(.93f,.48f,.18f,.22f),new Color(.075f,.04f,.26f,.68f),new Color(.94f,.45f,.16f,.19f),
            new Color(1,.42f,.66f,.24f),new Color(.33f,.08f,.27f,.63f),new Color(.27f,.68f,.97f,.22f)};
        static readonly Color[] rainbow = { Hex("#FF6960"), Hex("#FFAB43"), Hex("#FFE769"), Hex("#71F1AD"), Hex("#63DDFF"), Hex("#AB9BFF"), Hex("#EB92FF") };
        public static LivingSky Add(Transform parent, bool permanent)
        {
            var baseLayer = Full(parent, "Sky layers");
            var bg = Full(baseLayer, "Weather light").gameObject.AddComponent<Image>();
            bg.raycastTarget = false;
            bg.color = Color.clear;
            var sun = Mark(baseLayer, 9, 337, 165, 91);
            sun.enabled = false;
            var mist = new Image[3];
            for (int j = 0; j < 3; j++)
            {
                mist[j] = Mark(baseLayer, 10, 0, 0, 124 + j * 51);
                mist[j].enabled = false;
            }
            var ship = Stamp(baseLayer, UiKit.Airship(SkywordApp.I.Save.Data.ship), 0, 0, 130, 100);
            ship.enabled = false;
            var sky = Full(baseLayer, "Atmosphere").gameObject.AddComponent<LivingSky>();
            sky.raycastTarget = false;
            sky.shade = bg;
            sky.island = permanent;
            sky.clouds = mist;
            sky.orb = sun;
            sky.vessel = ship;
            sky.Show(-1);
            return sky;
        }
        public void Show(int k)
        {
            kind = k;
            age = 0;
            SetVerticesDirty();
            orb.enabled = k == 1 || k == 3;
            if (orb.enabled)
                orb.sprite = Art(k == 3 ? 11 : 9);
            vessel.enabled = k == 8;
            foreach (var cloud in clouds)
                cloud.enabled = island || k == 5 || k == 7 || k == 2;
            Update();
        }
        void Update()
        {
            if (!shade)
                return;
            age += Time.unscaledDeltaTime;
            if (!island && kind >= 0 && age >= 6.5f)
            {
                Show(-1);
                return;
            }
            if (kind < 0 && !island)
            {
                shade.color = Color.clear;
                return;
            }
            float a = island ? 1 : Clamp01(age * 3) * Clamp01(6.5f - age);
            Color tone = kind >= 0 ? tints[kind] : Color.clear;
            tone.a *= a;
            shade.color = tone;
            if (orb.enabled)
            {
                orb.color = new Color(1, 1, 1, a);
                orb.rectTransform.anchoredPosition = new Vector2(island ? 359 : 374, (island ? -143 : -350) - 29 * Exp(-age * 2) + 4 * Sin(age));
                orb.rectTransform.localRotation = Quaternion.Euler(0, 0, kind == 1 ? age * 9 : Sin(age) * 7);
            }
            if (vessel.enabled)
            {
                float u = island ? Repeat(age / 10 + .28f, 1) : Clamp01(age / 5);
                vessel.rectTransform.anchoredPosition = new Vector2(-70 + 600 * u, -(island ? 170 : 400) + Sin(u * PI) * 65);
                vessel.rectTransform.localRotation = Quaternion.Euler(0, 0, 10 * Cos(PI * u));
                vessel.color = new Color(1, 1, 1, a);
            }
            for (int i = 0; i < 3; i++)
            if (clouds[i].enabled)
            {
                float x = Repeat(215 + i * 245 + age * (kind == 5 ? 45 : 7 + i * 4), 700) - 120;
                clouds[i].rectTransform.anchoredPosition = new Vector2(x, -(island ? 187 + i * 142 : 326 + i * 152) + 7 * Sin(age * .8f + i));
                clouds[i].color = new Color(1, 1, 1, a * (island ? .56f : .47f));
            }
            SetVerticesDirty();
        }
        static Vector2 Pt(float x, float y) => new Vector2(x - 230, 460 - y);
        static void Quad(VertexHelper v, Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color ink)
        {
            int n = v.currentVertCount;
            v.AddVert(a, ink, Vector2.zero);
            v.AddVert(b, ink, Vector2.zero);
            v.AddVert(c, ink, Vector2.zero);
            v.AddVert(d, ink, Vector2.zero);
            v.AddTriangle(n, n + 1, n + 2);
            v.AddTriangle(n + 2, n + 3, n);
        }
        static void Line(VertexHelper v, Vector2 a, Vector2 b, float w, Color c)
        {
            var d = b - a;
            var e = new Vector2(-d.y, d.x).normalized * w * .5f;
            Quad(v, a + e, b + e, b - e, a - e, c);
        }
        static void Gem(VertexHelper v, Vector2 p, float x, float y, Color c)
        {
            Quad(v, p + Vector2.up * y, p + Vector2.right * x, p - Vector2.up * y, p - Vector2.right * x, c);
        }
        protected override void OnPopulateMesh(VertexHelper v)
        {
            v.Clear();
            if (kind < 0)
                return;
            float t = age, a = island ? 1 : Clamp01(t * 3) * Clamp01(6.5f - t);
            float top = island ? 70 : 290, span = island ? 482 : 435;
            int count = kind == 2 || kind == 7 ? 96 : kind == 6 ? 11 : kind == 10 ? 18 : 49;
            if (kind == 11)
            {
                float y = island ? 355 : 565;
                for (int r = 0; r < 7; r++)
                {
                    Color c = rainbow[r];
                    c.a = .65f * a;
                    float radius = 231 - 7 * r;
                    var last = Pt(230 - radius, y);
                    for (int j = 1; j <= 48; j++)
                    {
                        float u = PI * j / 48;
                        var point = Pt(230 - radius * Cos(u), y - radius * Sin(u));
                        Line(v, last, point, 7.6f, c);
                        last = point;
                    }
                }
            }
            if (kind == 7)
            {
                float strength = Clamp01(1 - Abs(Repeat(t, 3.6f) - .6f) * 1.2f) * a;
                var p = Pt(127, top);
                for (int i = 1; i <= 11; i++)
                {
                    var q = Pt(127 - i * 6 + Sin(i * 32) * 16, top + i * 18);
                    Line(v, p, q, 9, new Color(.4f, .78f, 1, .35f * strength));
                    Line(v, p, q, 3, new Color(.87f, .96f, 1, strength));
                    p = q;
                }
            }
            for (int i = 0; i < count; i++)
            {
                float phase = i * 7.57f;
                float x = Repeat(i * 193.6f + 22 + 16 * Sin(t + phase), 460), y = top + Repeat(i * 73.16f, span);
                float k = 1 + i % 4 * .43f;
                var c = new Color(1, 1, 1, a * (.66f + .33f * Cos(t * 2 + phase)));
                if (kind == 2 || kind == 7)
                {
                    y = top + Repeat(i * 73.1f + t * (310 + 61 * k), span);
                    x = Repeat(i * 143f - y * .19f + 550, 460);
                    Line(v, Pt(x, y), Pt(x - 2 * k, y + 9 * k), .85f * k, new Color(.65f, .92f, 1, a * .72f));
                    continue;
                }
                if (kind == 6)
                {
                    x = Repeat(57 * i + t * 72, 530) - 35;
                    y = top + 84 + Abs(i - 5) * 19 + 9 * Sin(phase + t * 2);
                    float flap = Sin(t * 7 + i * .42f) * 6;
                    for (int d = -1; d <= 1; d += 2)
                    {
                        var joint = Pt(x + d * 5, y - 3 - flap * .42f);
                        Line(v, Pt(x, y), joint, 2.9f, new Color(.1f, .14f, .28f, a));
                        Line(v, joint, Pt(x + d * 11, y - flap), 1.65f, new Color(.1f, .14f, .28f, a));
                    }
                    continue;
                }
                if (kind == 4 || kind == 9)
                {
                    y = top + Repeat(i * 83 + t * 21 * k, span);
                    var pos = Pt(x, y);
                    if (kind == 4)
                    {
                        Gem(v, pos, 1.35f * k, 2 * k, c);
                        if (i % 4 == 0)
                        for (int j = 0; j < 3; j++)
                        {
                            var ray = new Vector2(Cos(t + j * PI / 3), Sin(t + j * PI / 3)) * 5;
                            Line(v, pos - ray, pos + ray, 1.25f, c);
                        }
                    }
                    else
                    {
                        float h = 2 + Sin(phase + t);
                        for (int j = 0; j < 5; j++)
                        {
                            float b = phase + t * 1.3f + j * PI * .4f;
                            Gem(v, pos + h * new Vector2(Cos(b), Sin(b)), h, h, new Color(1, .51f + .12f * (i % 4), .82f, a));
                        }
                        Gem(v, pos, 1.5f, 1.5f, new Color(1, .83f, .22f, a));
                    }
                    continue;
                }
                if (kind == 5)
                {
                    x = Repeat(i * 89 + t * 150, 545) - 55;
                    y += 6 * Sin(t * 3 + i);
                    Line(v, Pt(x, y), Pt(x + 14 * k, y - 2 * k), 1.35f, c);
                    continue;
                }
                if (kind == 10)
                {
                    y = top + span - Repeat(phase * 11 + t * 23, span);
                    var p = Pt(x, y);
                    Gem(v, p, 8 * k, 12 * k, new Color(1, .55f, .13f, .18f * a));
                    Line(v, p - Vector2.up * 3 * k, p + Vector2.up * 4 * k, 5 * k, new Color(1, .57f, .19f, a));
                    Gem(v, p, 2 * k, 4 * k, new Color(1, 1, .65f, a));
                    Line(v, p - Vector2.up * 4 * k, p - Vector2.up * 5 * k, 4 * k, new Color(.6f, .22f, .12f, a));
                    continue;
                }
                if (kind == 0 && i % 5 == 0)
                {
                    var bee = Pt(x + 12 * Cos(t * 2 + i), y + 9 * Sin(t * 3 + phase));
                    for (int d = -1; d <= 1; d += 2)
                        Gem(v, bee + new Vector2(d * 3, 4 + Sin(24 * t) * 2), 3, 4, c);
                    Line(v, bee - Vector2.right * 5, bee + Vector2.right * 5, 6, new Color(1, .7f, .06f, a));
                    Line(v, bee - Vector2.right, bee + Vector2.right, 6, new Color(.26f, .13f, .06f, a));
                    continue;
                }
                if (kind == 0 || kind == 1 || kind == 10)
                {
                    c.g = .87f;
                    c.b = .34f;
                }
                var star = Pt(x, y + Sin(t + phase) * 10);
                Gem(v, star, k, 3 * k, c);
                Gem(v, star, 2.65f * k, k, c);
            }
        }
    }
}
