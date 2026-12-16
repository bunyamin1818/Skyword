using UnityEngine;
using UnityEngine.UI;
using Skyword.Core;
using static Skyword.UI.HavenArt;
using static UnityEngine.Mathf;

namespace Skyword.UI
{
    public sealed class Worksite : MonoBehaviour
    {
        // Top-left pixel bounds of the six independent parts in the Works atlas.
        static readonly Rect[] Bounds ={
            new Rect(20,186,463,308),new Rect(515,71,489,432),new Rect(1040,0,484,500),
            new Rect(46,558,418,410),new Rect(600,553,316,424),new Rect(1124,523,277,462)};
        static readonly Sprite[] parts = new Sprite[6];
        public static Sprite Part(int i)
        {
            if (parts[i])
                return parts[i];
            var tex = Resources.Load<Texture2D>("Art/Works");
            float k = tex.width / 1536f;
            var r = Bounds[i];
            return parts[i] = Sprite.Create(tex, new Rect(k * r.x, tex.height - k * r.yMax, k * r.width, k * r.height),
                Vector2.one * .5f, 100, 0, SpriteMeshType.FullRect);
        }
        SaveManager state;
        int id;
        float next, offset;
        Image newWall, oldWall, rope, dust;
        RectTransform hammer, load, scaffold;
        readonly RectTransform[] chips = new RectTransform[5];
        public static void Place(RectTransform parent, SaveManager save, int slot, float x, float y)
        {
            var p = UiKit.TopLeft(parent, "Workshop" + slot, x - 38, y - 94, 76, 94);
            var c = p.gameObject.AddComponent<Worksite>();
            c.Setup(p, save, slot);
        }
        void Setup(RectTransform p, SaveManager save, int slot)
        {
            state = save;
            id = slot;
            offset = slot * 1.79f;
            int tier = save.Data.sites[id];
            Stamp(p, Part(0), 37, 66, 76, 51);
            if (tier > 0)
                oldWall = Stamp(p, Site(id, tier), 37, 52, 62, 65);
            newWall = Stamp(p, Site(id, tier + 1), 37, 49, 64, 70);
            newWall.type = Image.Type.Filled;
            newWall.fillMethod = Image.FillMethod.Vertical;
            newWall.fillOrigin = (int)Image.OriginVertical.Bottom;
            newWall.color = Dyes[save.Data.trim[id]];
            scaffold = Stamp(p, Part(1), 37, 56, 69, 59).rectTransform;
            Stamp(p, Part(2), 47, 30, 58, 60);
            rope = UiKit.Image(p, "Cable", null, new Color(.32f, .14f, .03f, 1), 24, 11, 1.5f, 18);
            load = Stamp(p, Part(3), 25, 39, 20, 20).rectTransform;
            hammer = Stamp(p, Part(4), 14, 57, 23, 30).rectTransform;
            hammer.pivot = new Vector2(.5f, .1f);
            dust = Stamp(p, Art(10), 32, 59, 28, 21);
            for (int i = 0; i < chips.Length; i++)
                chips[i] = UiKit.Image(p, "Chip", null,
                i % 2 == 0 ? UiKit.Hex("#FFCA44") : UiKit.Hex("#FFFAAC"), 28, 58, 2, 4).rectTransform;
            Animate();
        }
        void Update()
        {
            if (Time.unscaledTime < next || state == null)
                return;
            next = Time.unscaledTime + .032f;
            Animate();
        }
        void Animate()
        {
            float t = Time.unscaledTime + offset;
            float progress = 1f - (float)state.SecondsLeft(id) / state.BuildTime(id);
            newWall.fillAmount = .09f + progress * .91f;
            if (oldWall)
                oldWall.color = new Color(1, 1, 1, 1 - SmoothStep(0, 1, progress * 1.5f));
            float lift = Sin(t * 2.4f) * .5f + .5f;
            float len = 7 + 23 * lift, angle = Sin(t * 3.1f) * 6;
            rope.rectTransform.sizeDelta = new Vector2(1.5f, len);
            rope.rectTransform.localRotation = Quaternion.Euler(0, 0, angle);
            load.anchoredPosition = new Vector2(24.75f + Sin(angle * Deg2Rad) * len, -20 - len);
            load.localRotation = Quaternion.Euler(0, 0, angle);
            float cycle = Repeat(t * 1.32f, 1f);
            float swing = cycle < .2f ? SmoothStep(1, 0, cycle * 5) : SmoothStep(0, 1, (cycle - .2f) * 2.3f);
            float hit = Clamp01((cycle - .16f) * 2.35f);
            float deck = 57 - 11 * progress;
            scaffold.anchoredPosition = new Vector2(37, -deck - 1.2f * Sin(PI * hit * 2) * (1 - hit));
            hammer.anchoredPosition = new Vector2(8, -deck - 9);
            hammer.localRotation = Quaternion.Euler(0, 0, Lerp(-67, 19, swing));
            dust.color = new Color(1, .86f, .67f, Sin(PI * hit) * .87f);
            dust.rectTransform.anchoredPosition = new Vector2(30, -deck + hit * 10);
            dust.rectTransform.localScale = Vector3.one * (.45f + hit);
            for (int i = 0; i < chips.Length; i++)
            {
                float dx = (i - 2) * 7;
                chips[i].anchoredPosition = new Vector2(29 + dx * hit, -deck + hit * (23 + 4 * i) - 36 * hit * hit);
                chips[i].localRotation = Quaternion.Euler(0, 0, dx * 5 + hit * 140);
                chips[i].localScale = Vector3.one * (1.2f * Sin(PI * hit));
            }
        }
    }
}
