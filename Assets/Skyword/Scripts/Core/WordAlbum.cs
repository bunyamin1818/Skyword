using System.Collections.Generic;
using UnityEngine;
using Skyword.UI;
using static Skyword.UI.UiKit;
using static Skyword.Core.GameData;

namespace Skyword.Core
{
    public partial class SkywordApp
    {
        static readonly Dictionary<string, string> glossary = new Dictionary<string, string>();
        static string Definition(string word)
        {
            if (glossary.Count == 0)
            {
                foreach (var row in Resources.Load<TextAsset>("Data/glossary").text.Split('\n'))
                {
                    int i = row.IndexOf('|');
                    if (i > 0)
                        glossary[row.Substring(0, i).Trim('\uFEFF')] = row.Substring(i + 1).Trim();
                }
            }
            return glossary.TryGetValue(Lang + word, out var text) ? text : null;
        }

        public void OpenAlbum(int page = -1)
        {
            var p = ModalRoot(Say("Kelime Albümü", "Word Album"), 690).Item2;
            var words = Save.Collection;
            int total = words.Length, pages = Mathf.Max(1, (total + 9) / 10);
            page = page < 0 ? pages - 1 : Mathf.Clamp(page, 0, pages - 1);
            Vista(p, Save.Data.backdrop, 19, 64, 382, 111);
            Image(p, "Shade", null, new Color(.05f, .08f, .16f, .65f), 19, 64, 382, 111);
            Emblem.Draw(p, "book", 38, 81, 75);
            Print(p, English ? "English" : "Türkçe", 125, 68, 242, 40, 18, Gold);
            Print(p, total + Say(" kelime", " words"), 125, 104, 242, 52, 27, Cream);
            Emblem.Draw(p, "gem", 26, 189, 31);
            int prize = SaveManager.PagePrize(total / 10 + 1);
            Print(p, Say("10 yeni kelimeyle bir sayfa doldur", "Fill a page with 10 new words"), 58, 174, 335, 29, 16, Cream);
            Print(p, (total % 10) + " / 10   •   +" + prize + Say(" elmas", " diamonds"), 58, 200, 335, 26, 17, Gold);
            Progress(p, "Album", 27, 229, 364, total % 10 / 10f);
            Print(p, total == 0 ? Say("En az üç harfli bir kelime bul.", "Find a word of at least three letters.") : Say("Anlamı için bir kelimeye dokun.", "Tap a word to see its meaning."), 14, 246, 392, 39, 15, Cream);
            for (int i = 0; i < 10; i++)
            {
                int index = 10 * page + i;
                if (index >= total)
                    index = -1;
                string entry = index >= 0 ? words[index] : "·";
                var b = Button(p, "Word" + i, entry, Shape(index >= 0 ? "chip" : "well"), Color.white, index >= 0 ? BrownDark : CreamDark, 19 + 193 * (i % 2), 292 + 59 * (i / 2), 187, 53, 18, () => Meaning(entry, page));
                b.interactable = index >= 0;
                var caption = b.GetComponentInChildren<UnityEngine.UI.Text>();
                caption.resizeTextForBestFit = true;
                caption.resizeTextMinSize = 11;
                caption.resizeTextMaxSize = 18;
            }
            Button(p, "Prev", "‹", Shape("nav"), Color.white, Cream, 26, 606, 60, 53, 27, () => OpenAlbum(page - 1)).interactable = page > 0;
            Print(p, (page + 1) + " / " + pages, 90, 605, 240, 53, 18, Gold);
            Button(p, "Next", "›", Shape("nav"), Color.white, Cream, 334, 606, 60, 53, 27, () => OpenAlbum(page + 1)).interactable = page < pages - 1;
        }

        void Meaning(string word, int page)
        {
            var p = ModalRoot(word, 431).Item2;
            Emblem.Draw(p, "book", 174, 68, 72);
            string meaning = Definition(word);
            Print(p, meaning ?? Say("Bu bonus kelimenin anlamını TDK sözlüğünde açabilirsin.", "Look up this bonus word in the Cambridge Dictionary."), 23, 149, 374, 95, 19, Cream);
            ActionButton(p, English ? "Cambridge Dictionary ↗" : "TDK Sözlük ↗", 39, 258, 342, "blue", () =>
            {
                string key = English ? word.ToLowerInvariant() : word.Replace('I', 'ı').Replace('İ', 'i').ToLowerInvariant();
                Application.OpenURL((English ? "https://dictionary.cambridge.org/dictionary/english/" : "https://sozluk.gov.tr/?ara=") + System.Uri.EscapeDataString(key));
            });
            Print(p, Say("Tarayıcıda açılır. İnternet gerekir.", "Opens in your browser. Internet required."), 15, 310, 390, 31, 13, CreamDark);
            ActionButton(p, Say("Albüme dön", "Back to album"), 85, 353, 250, "gold", () => OpenAlbum(page));
        }
    }
}
