using Skyword.UI;
using UnityEngine;
using UnityEngine.UI;

namespace Skyword.Board
{
    public sealed class TileView : MonoBehaviour
    {
        [System.NonSerialized] public Tile tile;
        public RectTransform rect;
        public Vector2 origin, destination;
        public float delay;
        public bool fresh, changed;
        public bool Represents(Tile expected, Vector2 pos)
        {
            if (tile != expected || (rect.anchoredPosition - pos).sqrMagnitude > .001f ||
                (caption.anchoredPosition - pos).sqrMagnitude > .001f)
                return false;
            return expected.special == SpecialType.Joker ? wild && letter.text == "" :
                !wild && letter.text == expected.letter.ToString();
        }

        string landingGlyph;
        public void HideChangeUntilTurn(string previous)
        {
            landingGlyph = letter.text;
            if (changed && !fresh && !string.IsNullOrEmpty(previous) && landingGlyph != "")
                letter.text = previous;
            else
                changed = false;
        }
        public string Glyph => letter.text;
        public void Turn(float u)
        {
            if (u >= .5f)
                letter.text = landingGlyph;
            var stretch = new Vector3(Mathf.Abs(Mathf.Cos(u * Mathf.PI)), 1, 1);
            rect.localScale = caption.localScale = stretch;
        }
        Image face, rim;
        Emblem relayMark;
        Text letter;
        Outline outline;
        RectTransform caption;
        Image[] links;
        float size;
        bool selected;
        float started, fromScale;
        CanvasGroup faceGroup, textGroup;
        public void Fade(float opacity) => faceGroup.alpha = textGroup.alpha = opacity;

        bool wild;
        public void Build(float width, Transform labels)
        {
            size = width;
            faceGroup = gameObject.AddComponent<CanvasGroup>();
            rect = (RectTransform)transform;
            rect.sizeDelta = Vector2.one * size;
            rim = UiKit.CenteredImage(transform, "Selection", UiKit.Shape("pill"), Color.white, 0, 0, size + 6, size + 6);
            face = UiKit.CenteredImage(transform, "Enamel", UiKit.Shape("tile"), Color.white, 0, 0, size, size);
            caption = UiKit.Center(labels, "Caption", 0, 0, size, size);
            textGroup = caption.gameObject.AddComponent<CanvasGroup>();
            letter = UiKit.CenteredLabel(caption, "", Mathf.RoundToInt(size * .64f), UiKit.BrownDark, TextAnchor.MiddleCenter, 0, 2, size, size, true);

            UiKit.Shadow(letter, new Color(1, 1, 1, .48f), new Vector2(0, -1.2f));
            outline = letter.gameObject.AddComponent<Outline>();
            outline.effectDistance = new Vector2(1.6f, -1.6f);
            relayMark = Emblem.Draw(caption, "star", size * .035f, size * .039f, size * .254f);
            relayMark.enabled = false;
            links = new Image[2];
            for (int i = 0; i < 2; i++)
            {
                var link = UiKit.CenteredImage(caption, "Chain", UiKit.Shape("pill"), UiKit.NavyDark, 0, (i == 0 ? 1 : -1) * size * .349f, size * .93f, 6);
                link.preserveAspect = false;
                link.rectTransform.localRotation = Quaternion.Euler(0, 0, -8);
                for (int k = -2; k <= 2; k++)
                {
                    var metal = UiKit.CenteredImage(link.transform, "Link", UiKit.Shape("pill"), UiKit.Hex("#c6d8e9"), k * size * .18f, 0, size * .14f, 3);
                    metal.preserveAspect = false;
                }
                links[i] = link;
            }
        }

        public void Bind(Tile value)
        {
            relayMark.enabled = false;
            tile = value;
            selected = false;
            started = -1;
            Fade(1);
            string glyph = value.special == SpecialType.Joker ? "" : value.letter.ToString();
            changed = letter.text != glyph;
            letter.text = glyph;
            letter.color = value.special == SpecialType.Joker ? UiKit.Hex("#275490") : UiKit.BrownDark;
            string key = value.special == SpecialType.LineH ? "tile_h" : value.special == SpecialType.LineV ? "tile_v" :
                value.special == SpecialType.Bomb ? "tile_b" : value.special == SpecialType.Joker ? "tile_j" :
                value.shield > 0 || value.bonusPurple ? "tile_purple" : "tile";
            string skin = value.special == SpecialType.LineH ? "row" : value.special == SpecialType.LineV ? "column" :
                value.special == SpecialType.Bomb ? "bomb" : value.special == SpecialType.Joker ? "rainbow" :
                value.shield > 0 ? "shield" : null;
            face.sprite = skin == null ? UiKit.Shape(key) : UiKit.LoadArt("Art/Pilot/" + skin);
            outline.enabled = key != "tile";
            if (outline.enabled)
            {
                letter.color = Color.white;
                outline.effectColor = key == "tile_purple" ? UiKit.Hex("#51267e") :
                    key == "tile_b" ? UiKit.Hex("#92261c") : key == "tile_h" ? UiKit.Hex("#833708") : UiKit.Hex("#105192");
            }
            wild = value.special == SpecialType.Joker;
            if (value.special == SpecialType.LineH || value.special == SpecialType.LineV)
            {
                letter.color = UiKit.Hex("#152D53");
                outline.effectColor = Color.white;
            }
            letter.rectTransform.anchoredPosition = value.shield > 0 ? new Vector2(-size * .07f, size * .06f) : new Vector2(0, 2);
            foreach (var link in links)
                link.gameObject.SetActive(value.chain);
            if (value.chain)
            {
                face.color = UiKit.Hex("#C5DAF4");
                letter.fontSize = Mathf.RoundToInt(size * .5f);
            }
            else
                letter.fontSize = Mathf.RoundToInt(size * (value.shield > 0 ? .54f : .64f));
            Select(false, Color.clear);
        }

        public void Select(bool selected, Color tint)
        {
            if (this.selected != selected)
            {
                fromScale = rect.localScale.x;
                started = Time.time;
                this.selected = selected;
                if (selected)
                {
                    rect.SetAsLastSibling();
                    caption.SetAsLastSibling();
                }
            }
            rim.enabled = selected;
            rim.color = tint;
            face.color = selected ? Color.Lerp(Color.white, tint, .52f) : tile != null && tile.chain ? UiKit.Hex("#C5DAF4") : Color.white;
        }

        public void MarkRelay(char key)
        {
            bool show = key != 0 && !tile.chain && tile.letter == key && tile.special != SpecialType.Joker;
            if (show != relayMark.enabled)
                relayMark.enabled = show;
        }

        public void AnimateSelection()
        {
            if (started < 0)
                return;
            float u = Mathf.Clamp01((Time.time - started) / (selected ? .13f : .10f));
            float k = u - 1;
            float ease = selected ? 1 + 2.70158f * k * k * k + 1.70158f * k * k : 1 - k * k;
            Scale(Mathf.LerpUnclamped(fromScale, selected ? 1.13f : 1, ease));
            if (u >= 1)
                started = -1;
        }

        public void Scale(float scale) => rect.localScale = caption.localScale = Vector3.one * scale;
        public void Place(Vector2 pos) => rect.anchoredPosition = caption.anchoredPosition = pos;
    }
}
