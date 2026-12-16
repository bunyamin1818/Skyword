using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace Skyword.UI
{
    public sealed class UiMotion : MonoBehaviour
    {
        RectTransform rect;
        Vector2 origin;
        float start, amplitude, speed;
        bool pulse;
        public static void Float(RectTransform rt, float distance, float speed, bool pulse = false)
        {
            var f = rt.gameObject.AddComponent<UiMotion>();
            f.rect = rt;
            f.origin = rt.anchoredPosition;
            f.start = Time.time;
            f.amplitude = distance;
            f.speed = speed;
            f.pulse = pulse;
        }
        void Update()
        {
            float t = (Time.time - start) * speed;
            if (pulse)
                rect.localScale = Vector3.one * (1 + amplitude * Mathf.Sin(t));
            else
            {
                rect.anchoredPosition = origin + new Vector2(amplitude * .32f * Mathf.Sin(t * .63f), amplitude * Mathf.Sin(t));
                rect.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(t * .79f) * 1.7f);
            }
        }

        public static IEnumerator Open(RectTransform item)
        {
            var group = item.gameObject.AddComponent<CanvasGroup>();
            var resting = item.anchoredPosition;
            for (float t = 0; t < 1; t += Time.unscaledDeltaTime / .22f)
            {
                float u = 1 - t;
                item.anchoredPosition = resting - Vector2.up * (22 * u * u * u);
                item.localScale = Vector3.one * (1 - .07f * u * u + .017f * Mathf.Sin(t * Mathf.PI));
                group.alpha = 1 - u * u * u;
                yield return null;
            }
            group.alpha = 1;
            item.localScale = Vector3.one;
            item.anchoredPosition = resting;
        }

        public static void Weather(Transform parent, Data.BiomeData biome)
        {
            string kind = biome.particleType;
            string icon = kind == "snow" ? "flake" : kind == "meadow" ? "leaf" : kind == "desert" ? "dust" : kind == "crystal" ? "crystal" : "star";
            var ink = UiKit.Hex(biome.accentColorHex);
            ink.a = .8f;
            for (int i = 0; i < 19; i++)
            {
                float size = icon == "dust" ? 3 + i % 5 : 6 + i % 7;
                var mote = Emblem.Draw(parent, icon, 0, 0, size);
                mote.color = ink;
                mote.rectTransform.pivot = Vector2.one * .5f;
                mote.StartCoroutine(Fall(mote.rectTransform, kind, i));
            }
        }

        static IEnumerator Fall(RectTransform mote, string kind, int i)
        {
            float phase = i * 7.23f;
            while (true)
            {
                float t = Time.time * (.8f + i % 4 * .15f);
                float x = 16 + i * 103 % 420 + 16 * Mathf.Sin(t * .75f + phase);
                float y = Mathf.Repeat(i * 217 + t * 28, 920);
                if (kind == "crystal" || kind == "sky")
                    y = 920 - y;
                if (kind == "desert")
                {
                    x = Mathf.Repeat(i * 71 + t * 48, 460);
                    y = 75 + i * 103 % 774 + 12 * Mathf.Sin(t + phase);
                }
                mote.anchoredPosition = new Vector2(x, -y);
                mote.localRotation = Quaternion.Euler(0, 0, kind == "crystal" ? 8 * Mathf.Sin(t + phase) : t * 43 + i * 30);
                mote.localScale = Vector3.one * ((.77f + .23f * Mathf.Sin(t * 1.6f + phase)) * Mathf.Clamp01(Mathf.Min(Mathf.Min(x, 460 - x), Mathf.Min(y, 920 - y)) / 28));
                yield return null;
            }
        }

        public static void Motes(Transform parent, Color tint)
        {
            for (int i = 0; i < 17; i++)
            {
                float r = Random.Range(3f, 9f);
                var dot = Emblem.Draw(parent, "star", Random.Range(8f, 444f), Random.Range(78f, 824f), r);
                dot.color = tint;
                dot.StartCoroutine(Drift(dot, Random.Range(0f, 12f)));
            }
        }

        static IEnumerator Drift(Graphic dot, float t)
        {
            var p = dot.rectTransform.anchoredPosition;
            while (true)
            {
                t += Time.deltaTime;
                dot.rectTransform.anchoredPosition = p + new Vector2(13 * Mathf.Sin(t * .5f), 60 * Mathf.Sin(t * .24f));
                dot.rectTransform.localScale = Vector3.one * (.55f + .45f * Mathf.Sin(t * 1.9f));
                yield return null;
            }
        }

        public static IEnumerator Trace(Transform parent, Vector2 center, float step)
        {
            var dots = new RectTransform[4];
            var dirs = new Vector2[4];
            for (int j = 0; j < 4; j++)
            {
                float a = (j + .5f) * Mathf.PI * .5f;
                dirs[j] = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                var star = Emblem.Draw(parent, "star", 0, 0, Mathf.Clamp(step * .15f, 5, 11));
                var rt = star.rectTransform;
                rt.anchorMin = rt.anchorMax = rt.pivot = Vector2.one * .5f;
                dots[j] = rt;
            }
            for (float t = 0; t < 1; t += Time.unscaledDeltaTime / .28f)
            {
                for (int j = 0; j < dots.Length; j++)
                {
                    dots[j].anchoredPosition = center + dirs[j] * step * (.49f + .27f * t * (2 - t));
                    dots[j].localScale = Vector3.one * (1 - t * t);
                    dots[j].localRotation = Quaternion.Euler(0, 0, t * 100);
                }
                yield return null;
            }
            foreach (var dot in dots)
                Destroy(dot.gameObject);
        }

        public static IEnumerator Confetti(Transform parent)
        {
            var pieces = new RectTransform[42];
            Color[] inks = { UiKit.Gold, UiKit.Hex("#FF778C"), UiKit.Hex("#6FF6DC"), UiKit.Cream };
            for (int i = 0; i < pieces.Length; i++)
            {
                var piece = UiKit.CenteredImage(parent, "Confetti", UiKit.Shape("pill"), inks[i % 4], 0, 490, 5, 13);
                piece.preserveAspect = false;
                pieces[i] = piece.rectTransform;
            }
            for (float t = 0; t < 1.6f; t += Time.unscaledDeltaTime / 1.45f)
            {
                if (!parent)
                    yield break;
                for (int i = 0; i < pieces.Length; i++)
                {
                    float u = Mathf.Clamp01(t - (i % 8) * .069f);
                    var rect = pieces[i];
                    if (!rect)
                        continue;
                    float x = (i * 167 % 396) - 198 + 18 * Mathf.Sin(u * 8 + i);
                    rect.anchoredPosition = new Vector2(x, 480 - 960 * Mathf.Pow(u, 1.3f));
                    rect.localRotation = Quaternion.Euler(0, 0, i * 39 + u * 420);
                    rect.localScale = new Vector3(Mathf.Abs(Mathf.Sin(i + u * 16)), 1, 1) * (1 - u * u);
                }
                yield return null;
            }
            foreach (var piece in pieces)
            if (piece)
                Destroy(piece.gameObject);
        }

        public static IEnumerator Burst(Transform root, Vector2 center, int count, float radius)
        {
            if (!root.TryGetComponent<SparkLayer>(out var fx))
            {
                fx = root.gameObject.AddComponent<SparkLayer>();
            }
            fx.Emit(center, count, radius);
            yield break;
        }
    }
}
