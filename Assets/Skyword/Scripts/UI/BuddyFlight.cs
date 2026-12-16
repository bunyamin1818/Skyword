using UnityEngine;
using UnityEngine.UI;
using static UnityEngine.Mathf;
using static Skyword.UI.HavenArt;
using Skyword.Core;

namespace Skyword.UI
{
    public sealed class BuddyFlight : MonoBehaviour
    {
        Vector2 home;
        float radius, phase, react, nap;
        int state;
        Image face;
        Text zzz;
        public static BuddyFlight Spawn(Transform p, SaveManager save, float x, float y, float size, float roam)
        {
            var face = Stamp(p, Buddy(save), x, y, size, size);
            var motion = face.gameObject.AddComponent<BuddyFlight>();
            motion.face = face;
            motion.home = face.rectTransform.anchoredPosition;
            motion.radius = roam;
            motion.nap = Time.unscaledTime + 15;
            if (save.Data.buddy >= 0 && size > 50)
            {
                motion.zzz = Caption(face.transform, "z Z", size * .66f, -9, size * .48f, 25, 16, Color.white);
                motion.zzz.enabled = false;
            }
            return motion;
        }
        public void React(int action, SaveManager save)
        {
            react = 1;
            state = action;
            nap = Time.unscaledTime + 15;
            if (action == 2)
                face.sprite = Buddy(save);
        }
        void Update()
        {
            bool rest = zzz && Time.unscaledTime > nap;
            if (zzz)
                zzz.enabled = rest;
            phase += Time.unscaledDeltaTime * (rest ? .46f : 1);
            react = Max(0, react - Time.unscaledDeltaTime * (state == 2 ? .6f : 1.3f));
            float a = phase * 2.6f, d = Sin(PI * react);
            float x = radius * (.45f * Sin(a * .49f) + .3f * Sin(a * .81f));
            float y = Min(radius * .52f, 10) * Sin(a) + radius * .13f * Sin(2 * a);
            float tilt = Cos(a) * 4;
            if (rest)
            {
                y -= 4;
                tilt -= 13;
            }
            if (state == 0)
            {
                y -= d * radius * .48f;
                tilt -= d * 19;
            }
            else
            {
                float t = 1 - react;
                y += d * Min(36, radius * 1.4f);
                x += radius * Sin(2 * PI * t) * d;
                tilt += d * 18 * Sin(PI * t * 2);
            }
            face.rectTransform.anchoredPosition = home + new Vector2(x, y);
            face.rectTransform.localRotation = Quaternion.Euler(0, 0, tilt);
            face.rectTransform.localScale = Vector3.one * (1 + d * (state == 2 ? .42f : .12f));
        }
    }

    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class Cascade : MaskableGraphic
    {
        float nextFrame;
        void Update()
        {
            if (Time.unscaledTime < nextFrame)
                return;
            nextFrame = Time.unscaledTime + .03f;
            SetVerticesDirty();
        }
        static void Pair(VertexHelper v, float x, float y, float w, Color c)
        {
            v.AddVert(new Vector2(x - w, y), c, Vector2.zero);
            v.AddVert(new Vector2(x + w, y), c, Vector2.zero);
        }
        static void Link(VertexHelper v)
        {
            int n = v.currentVertCount;
            v.AddTriangle(n - 4, n - 3, n - 2);
            v.AddTriangle(n - 2, n - 3, n - 1);
        }
        static void Mist(VertexHelper v, float x, float y, float w, float h, float alpha)
        {
            int n = v.currentVertCount;
            v.AddVert(new Vector2(x, y), new Color(.89f, 1, 1, alpha), Vector2.zero);
            for (int i = 0; i < 10; i++)
            {
                float a = i * PI * .2f;
                v.AddVert(new Vector2(x + Cos(a) * w, y + Sin(a) * h), new Color(.64f, .94f, 1, 0), Vector2.zero);
                v.AddTriangle(n, n + i + 1, n + (i + 1) % 10 + 1);
            }
        }
        protected override void OnPopulateMesh(VertexHelper v)
        {
            v.Clear();
            float time = Time.unscaledTime;
            for (int i = 0; i < 19; i++)
            {
                float lane = (i % 10 - 4.5f) / 4.5f, phase = 5.45f * i;
                float length = 164 + 22 * Sin(phase);
                for (int j = 0; j <= 22; j++)
                {
                    float t = j / 22f;
                    float u = 11 * Sqrt(t + .05f) - time * (4.7f + .12f * i) + phase;
                    float sway = Sin(7 * t - time * 1.9f) * t * t * 6;
                    float x = lane * (12 + t * 5) + 4 * Exp(-14 * t) - 1.7f - 7 * t * t + sway + Sin(u) * (.48f + t * 1.65f);
                    float y = 92 - length * t - lane * 2;
                    float strength = SmoothStep(0, 1, Min(1, t * 9)) * (1 - SmoothStep(0, 1, Clamp01((t - .38f) / .62f)));
                    Color c = i < 10 ? Color.Lerp(new Color(.04f, .64f, .83f), new Color(.48f, .95f, 1), .5f + .5f * Sin(phase)) : new Color(.87f, 1, 1);
                    c.a = strength * (i < 10 ? .61f : .52f + .35f * Sin(u * 2));
                    Pair(v, x, y, i < 10 ? 2.1f + t * 1.2f : .66f + .38f * Sin(u), c);
                    if (j > 0)
                        Link(v);
                }
            }
            for (int i = 0; i < 42; i++)
            {
                float t = Repeat(time * (.93f + .057f * (i % 9)) + i * .317f, 1);
                float x = Repeat(7.9f * i, 28) - 14 - 6 * t + Sin(i * 4) * 17 * t * t;
                Mist(v, x, 93 - 162 * t * t, .65f + t, 1.7f + 8 * t, Sin(t * PI) * .91f);
            }
            for (int i = 0; i < 20; i++)
            {
                float t = Repeat(time * .46f + i * .337f, 1);
                Mist(v, -5 + Sin(42 * i) * (12 + 28 * t) - 6 * t, 24 - 67 * t + 7 * Sin(i * 8), 14 + 20 * t, 9 + 19 * t, .23f * Sin(PI * t));
            }
        }
    }
}
