using UnityEngine;
using UnityEngine.UI;
using static UnityEngine.Mathf;
using static Skyword.UI.UiKit;
using static Skyword.UI.HavenArt;

namespace Skyword.UI
{
    public sealed class WordTrail : MonoBehaviour
    {
        readonly Image[] sprites = new Image[6];
        readonly Image[] glow = new Image[2];
        static readonly Color[] colors ={
            Hex("#FFC444"),Hex("#FFD561"),Hex("#55D4FF"),Hex("#988AFF"),Hex("#E1FAFF"),Hex("#4EEED0"),
            Hex("#DDE8FF"),Hex("#BD92FF"),Hex("#FFAE6C"),Hex("#FF8ECB"),Hex("#FF8137"),Hex("#99EFFF")};
        float time;
        int effect;
        public void Begin(int id)
        {
            effect = id;
            time = 0;
            for (int i = 0; i < 2; i++)
            {
                if (!glow[i])
                {
                    glow[i] = CenteredImage(transform, "Edge light", Fade(), Color.clear, i == 0 ? -207 : 207, -50, 426, 47);
                    glow[i].preserveAspect = false;
                    glow[i].rectTransform.localRotation = Quaternion.Euler(0, 0, i == 0 ? 90 : -90);
                }
                glow[i].enabled = true;
            }
            for (int i = 0; i < sprites.Length; i++)
            {
                if (!sprites[i])
                    sprites[i] = Mark(transform, 6, 0, 0, 27 - i / 2 * 5);
                sprites[i].enabled = true;
                sprites[i].sprite = WeatherIcon(id);
            }
            enabled = true;
            Update();
        }
        void Awake() => enabled = false;
        void Update()
        {
            time += Time.unscaledDeltaTime;
            if (time > 4.1f)
            {
                foreach (var ob in sprites)
                    ob.enabled = false;
                foreach (var ob in glow)
                    ob.enabled = false;
                enabled = false;
                return;
            }
            var tone = colors[effect];
            tone.a = Clamp01(time * 4) * Clamp01(4.1f - time) * (.42f + .09f * Cos(time * 6));
            foreach (var ob in glow)
                ob.color = tone;
            for (int i = 0; i < sprites.Length; i++)
            {
                int side = i % 2 == 0 ? -1 : 1;
                float u = Clamp01((time - i * .23f) / 2.9f);
                float w = Sin(PI * u), v = effect == 2 || effect == 4 || effect == 7 || effect == 9 ? 1 - u : u;
                float x = 230 + side * (211 - 3 * Cos(17 * u + i) - 108 * Pow(1 - w, 8));
                float y = 713 - 406 * v + 6 * Sin(u * PI * 6 + i);
                float opacity = Clamp01(w * 4);
                var ob = sprites[i];
                ob.rectTransform.anchoredPosition = new Vector2(x, -y);
                ob.color = new Color(1, 1, 1, .95f * opacity);
                ob.rectTransform.localRotation = Quaternion.Euler(0, 0, 14 * Sin(PI * 5 * u + i));
                ob.rectTransform.localScale = Vector3.one * (.56f + .43f * opacity);
            }
        }
    }
}
