using static Skyword.Core.GameData;
using System.Collections;
using System.Collections.Generic;
using Skyword.Board;
using Skyword.UI;
using UnityEngine;
using UnityEngine.UI;
using static Skyword.UI.UiKit;

namespace Skyword.Screens
{
    public sealed partial class PuzzleScreen
    {
        public static readonly int[] Order = { 1, 3, 2, 4, 0 };
        public static readonly string[] Icons = { "hint", "hammer", "shuffle", "glove", "rocket" };
        static readonly string[] Turkish = { "İpucu", "Çekiç", "Karıştır", "Eldiven", "Roket" };
        static readonly string[] EnglishNames = { "Hint", "Hammer", "Shuffle", "Glove", "Rocket" };
        public static string[] Names => Core.GameData.English ? EnglishNames : Turkish;
        readonly Image[] locks = new Image[5];
        int lesson = -1;
        readonly Image[] rims = new Image[5];
        readonly Text[] counts = new Text[5];
        int armed = -1;
        bool free = true;

        Cell? first;
        GameObject picker;

        void PromptLesson()
        {
            preview.text = Names[lesson] + Say(" düğmesine dokun", " • Tap to try");
            preview.color = Gold;
            tipTitle.text = Say("Yeni güç   •   ", "New tool   •   ") + Names[lesson];
            tip.text = lesson == 0 ? Say("Yolu görmek için ipucuna dokun. Her oyun 1 ücretsiz hak gelir. Kullanmazsan birikmez.", "Tap Hint to see a path. Each game gives one free hint. Unused free hints expire.") :
                Say("2 adet kazandın. Şimdi birini dene, diğeri sende kalsın.", "You got two. Try one now and save the other for later.");
        }

        void BuildBoosters()
        {
            var dock = TopLeft(screen, "Boosters", 10, 816, 440, 96);
            for (int slot = 0; slot < 5; slot++)
            {
                int i = Order[slot];
                float x = 5 + slot * 87;
                rims[i] = Image(dock, "Focus", Circle(Hex("#FFD13B"), Hex("#FFFBD1"), 6), Color.white, x - 2, 0, 86, 86);
                var btn = Button(dock, Icons[i], "", LoadArt("Art/Pilot/" + Icons[i]), Color.white, Cream, x, 2, 82, 82, 12, () => Use(i));
                btn.image.type = UnityEngine.UI.Image.Type.Simple;
                Shadow(btn.image, new Color(.09f, .035f, .02f, .46f), new Vector2(0, -3));
                locks[i] = Craft.Icon(btn.transform, "padlock", 53, -1.4f, 28.1f);
                var badge = Image(btn.transform, "Count", Circle(Hex("#143954"), Hex("#FFDD83"), 7), Color.white, 51, -1.6f, 31, 31);
                counts[i] = Label(badge.transform, "", 16, Cream, TextAnchor.MiddleCenter, 1, 0, 29, 30, true);
                counts[i].resizeTextMinSize = 9;
                counts[i].resizeTextMaxSize = 16;
                counts[i].resizeTextForBestFit = true;
            }
        }

        int Unlock(int i) => Core.GameData.Levels.boosterUnlockLevels[i].unlockLevel;
        void RefreshBoosters()
        {
            for (int i = 0; i < 5; i++)
            {
                bool locked = app.Save.Data.currentLevel < Unlock(i);
                counts[i].transform.parent.gameObject.SetActive(!locked);
                locks[i].enabled = locked;
                locks[i].transform.parent.GetComponent<Image>().color = locked ? Craft.LockedTint : Color.white;
                rims[i].enabled = !locked && (i == armed || i == lesson);
                int left = app.Save.Data.stock[i] + (i == 0 && free ? 1 : 0);
                counts[i].text = left.ToString();
                counts[i].color = left == 0 ? CreamDark : Color.white;
            }
        }

        void Spend(int i)
        {
            if (i == 0 && free)
                free = false;
            else
            {
                app.Save.Data.stock[i]--;
                app.Save.Save();
            }
            bool firstUse = lesson == i;
            if (firstUse)
            {
                rims[i].transform.localScale = Vector3.one;
                app.Save.Practice(i);
                lesson = -1;
            }
            if (relay != 0 && !board.HasStart(relay, Remaining()))
                relay = (char)0;
            Cancel();
            if (firstUse)
                tipTitle.text = i == 0 ? Say("Her oyunda 1 ücretsiz ipucu", "1 free hint per game") :
                    Names[i] + Say("   •   Kalan ", "   •   Left ") + app.Save.Data.stock[i];
        }

        public bool Cancel()
        {
            bool active = armed >= 0 || dragging || tapping || picker != null;
            if (picker != null)
                Destroy(picker);
            picker = null;
            first = null;
            armed = -1;
            if (!busy)
            {
                ClearPath();
                Guide();
                RefreshBoosters();
            }
            return active;
        }

        void Use(int index)
        {
            if (Blocked || dragging)
                return;
            if (lesson >= 0 && lesson != index)
            {
                if (armed < 0)
                    PromptLesson();
                return;
            }
            if (app.Save.Data.currentLevel < Unlock(index))
            {
                app.Toast(Names[index] + Say(" ", " unlocks at level ") + Unlock(index) + Say(". bölümde açılır.", "."));
                return;
            }
            bool same = armed == index;
            Cancel();
            if (same)
                return;
            if ((index != 0 || !free) && app.Save.Data.stock[index] <= 0)
            {
                if (index == 0)
                    app.Toast(Say("Ek ipucu sandıklardan çıkabilir.", "Chests can contain extra hints."));
                else if (Race)
                    app.Toast(Say("Yarıştan sonra markete uğra.", "Visit the market after the race."));
                else
                    app.OpenMarket();
                return;
            }
            if (index == 0)
            {
                var hint = board.FindHintPath(Remaining(), out string word);
                if (hint == null)
                {
                    app.Toast(Say("İpucu bulunamadı.", "No hint available."));
                    return;
                }
                Spend(index);
                app.Audio.Cue("ready");
                ShowHint(hint, word, 6.5f);
            }
            else if (index == 2)
            {
                board.ShuffleUnlocked(Remaining());
                Spend(index);
                StartCoroutine(MoveTiles(true));
            }
            else if (index == 4)
            {
                var upgraded = board.Upgrade(false);
                if (upgraded == null)
                {
                    app.Toast(Say("Uygun taş kalmadı.", "No suitable tile."));
                    return;
                }
                Spend(index);
                foreach (var v in views)
                if (v.tile == upgraded)
                    v.Bind(upgraded);
                app.Audio.Cue("beam");
                StartCoroutine(UiMotion.Burst(boardRect, Pos(upgraded.row, upgraded.col), 14, 75));
                preview.text = Say("Özel taşı kelimede kullan!", "Use the special tile in a word!");
            }
            else
            {
                armed = index;
                RefreshBoosters();
                preview.text = index == 1 ? Say("Harfini değiştireceğin taşı seç", "Select the letter to change") : Say("Yer değiştirecek iki taşı seç", "Choose two tiles to swap");
                tipTitle.text = Names[index] + Say(" seçildi", " selected");
                tip.text = Say("İptal etmek için aynı düğmeye tekrar dokun.", "Tap the same button again to cancel.");
            }
        }

        IEnumerator MoveTiles(bool shuffle = false)
        {
            busy = true;
            app.Audio.Cue(shuffle ? "pop3" : "swap");
            yield return AnimateTiles(false, true);
            busy = false;
        }

        void Pick(Cell p)
        {
            var tile = board.grid[p.row, p.col];
            if (armed == 3)
            {
                if (!first.HasValue || first.Value.Equals(p))
                {
                    first = first.HasValue ? (Cell?)null : p;
                    foreach (var v in views)
                        v.Select(first.HasValue && v.tile == tile, Gold);
                    preview.text = first.HasValue ? Say("Şimdi ikinci taşı seç", "Now select the second tile") : Say("Yer değiştirecek iki taşı seç", "Choose two tiles to swap");
                    app.Audio.PlayConnect(1);
                    return;
                }
                if (!board.Swap(first.Value, p))
                    return;
                board.EnsureTargetWords(Remaining(), 1, new List<Cell> { first.Value, p });
                Spend(3);
                StartCoroutine(MoveTiles());
                return;
            }
            if (armed != 1 || picker != null)
                return;
            if (tile.special == SpecialType.Joker)
            {
                app.Toast(Say("Joker zaten her harfin yerine geçer.", "A wildcard already stands for any letter."));
                return;
            }
            var layer = Full(screen, "LetterPicker");
            picker = layer.gameObject;
            layer.gameObject.AddComponent<Image>().color = new Color(.02f, .01f, .06f, .68f);
            var panel = Image(layer, "Pick", Shape("panel"), Color.white, 20, 303, 420, 313, true);
            panel.StartCoroutine(UiMotion.Open(panel.rectTransform));
            Label(panel.transform, Say("Yeni harfi seç", "Choose a new letter"), 21, Cream, TextAnchor.MiddleCenter, 0, 12, 420, 38, true);
            string alphabet = Core.GameData.English ? "ABCDEFGHIJKLMNOPQRSTUVWXYZ" : "ABCÇDEFGĞHIİJKLMNOÖPRSŞTUÜVYZ";
            for (int i = 0; i < alphabet.Length; i++)
            {
                char val = alphabet[i];
                var btn = Button(panel.transform, "Letter", val.ToString(), Shape("tile"), Color.white, BrownDark,
                    20 + (i % 8) * 48, 58 + (i / 8) * 46, 44, 42, 19, () =>
                {
                    if (armed != 1 || val == tile.letter)
                        return;
                    tile.letter = val;
                    board.EnsureTargetWords(Remaining(), 1, new List<Cell> { p });
                    foreach (var v in views)
                        v.Bind(v.tile);
                    Spend(1);
                    app.Audio.Cue("complete");
                    StartCoroutine(UiMotion.Burst(boardRect, Pos(p), 10, 60));
                });
                btn.interactable = tile.letter != val;
            }
            Button(panel.transform, "Cancel", Say("Vazgeç", "Cancel"), Shape("nav"), Color.white, Cream, 135, 252, 150, 44, 16, () => Cancel());
        }

        float resumeGuide = float.PositiveInfinity;
        void ShowLessonPath()
        {
            if (Race || app.Save.GetStars(level.id) > 0 || lesson >= 0 || tapping || dragging || armed >= 0 || ended)
                return;
            if (board.fallingExample != null && !done[1])
                ShowHint(board.fallingExample, words[1], float.PositiveInfinity);
            else if ((level.id <= 5 || level.id == 12) && score == 0 && !done[0] && board.tutorialPath != null &&
                    board.MatchesTargetWord(board.GetWordForPath(board.tutorialPath), words[0]))
                ShowHint(board.tutorialPath, words[0], float.PositiveInfinity);
        }

        void ShowHint(List<Cell> route, string word, float time)
        {
            if (route == null || route.Count == 0)
                return;
            ClearPath();
            path.AddRange(route);
            resumeGuide = float.PositiveInfinity;
            hintUntil = Time.time + time;
            preview.text = word + "   •   " + word[0] + Say(" ile başla", " first");
            preview.color = Gold;
            Highlight();
        }

        void Update()
        {
            RaceTick();
            if (Blocked || dragging || armed >= 0)
                return;
            if (lesson < 0 && !tapping && hintUntil == 0 && Time.time > resumeGuide)
            {
                resumeGuide = float.PositiveInfinity;
                ShowLessonPath();
            }
            if (lesson >= 0)
                rims[lesson].transform.localScale = Vector3.one * (1.02f + .042f * Mathf.Sin(Time.time * 5));
            if (hintUntil > 0)
            {
                if (Time.time >= hintUntil)
                {
                    ClearPath();
                    return;
                }
                float t = Mathf.Repeat(Time.time * 2, path.Count + 1);
                line.width = 5 + Mathf.Sin(Time.time * 5) * 1.5f;
                line.SetVerticesDirty();
                int active = Mathf.Min(path.Count - 1, (int)t);
                foreach (var v in views)
                {
                    var cell = new Cell(v.tile.row, v.tile.col);
                    if (path.Contains(cell))
                        v.Scale(cell.Equals(path[active]) ? 1.09f : 1);
                }
                return;
            }
            line.width = 11;
        }
    }
}
