using static Skyword.Core.GameData;
using System.Collections;
using System.Collections.Generic;
using Skyword.Board;
using Skyword.Core;
using Skyword.Data;
using Skyword.UI;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using static Skyword.UI.UiKit;

namespace Skyword.Screens
{
    public sealed partial class PuzzleScreen : MonoBehaviour
    {
        SkywordApp app;
        RectTransform screen, boardRect, labelLayer;
        LevelData level;
        BoardLogic board;
        int initialMoves, moves, score, charge, streak, goldDrops;
        bool[] done;
        bool busy, ended, dragging;
        int finger;
        bool tapping, moved;
        Cell pressed;
        Vector2 origin;
        Text targetTitle;
        Image previewBar;
        float step, centerRow, centerCol, hintUntil;
        string readyWord;
        Vector2 pointer;
        readonly List<Cell> path = new List<Cell>();
        readonly List<TileView> views = new List<TileView>();
        readonly List<Vector2> points = new List<Vector2>();
        LineGraphic line, glow, core;
        readonly List<Vector2> beamPoints = new List<Vector2>();
        Color border;
        char relay;
        int relayCount;
        bool RelayMatch(string word) => word != null && word.Length >= 3 && word[0] == relay;
        int RelayBonus => Mathf.Min(3, relayCount + 1) * 100;
        LivingSky world;
        WordTrail trail;
        BuddyFlight companion;
        int initialDew;
        Text eggProgress;
        string EggLabel()
        {
            int id = app.Save.Data.incubating;
            return id < 0 ? "" : app.Save.EggCount(id) + "/" + SaveManager.EggGoals[id];
        }
        int newSky = -1;
        bool evolved;
        Text movesText, scoreText, preview, streakText, tip, tipTitle, windText;
        RectTransform scoreFill, windFill;
        readonly Emblem[] stars = new Emblem[3];
        readonly List<Image[]> targets = new List<Image[]>();
        public bool Ended => ended;
        public int LevelId => level.id;
        public bool Locked => busy;
        public void UpdateStock() => RefreshBoosters();
        public bool Race
        {
            get; private set;
        }
        float raceTime;
        int[] raceLimits;
        int[] limits => Race ? raceLimits : level.starThresholds;
        int raceNumber;
        int lastTime = -1;
        void UpdateClock()
        {
            int t = Mathf.CeilToInt(raceTime);
            if (t == lastTime)
                return;
            lastTime = t;
            movesText.text = t.ToString();
            movesText.color = t <= 10 ? Hex("#FFF066") : Color.white;
            if (t <= 5 && t > 0)
                app.Audio.PlayConnect(6 - t);
        }
        void RaceTick()
        {
            if (!Race || ended || busy || app.ModalOpen)
                return;
            raceTime = Mathf.Max(0, raceTime - Time.unscaledDeltaTime);
            if (!app.Save.Available)
                raceTime = 0;
            UpdateClock();
            if (raceTime <= 0)
                Finish();
        }
        string[] words => board.targetWords;
        bool AllDone => System.Array.TrueForAll(done, b => b);
        static readonly Color Mint = Hex("#8CF670"), Sky = Hex("#81F1FA");

        public static void Build(SkywordApp app, RectTransform screen, int id, bool race = false)
        {
            var puzzle = screen.gameObject.AddComponent<PuzzleScreen>();
            puzzle.Race = race;
            puzzle.Setup(app, screen, id);
        }

        void Setup(SkywordApp game, RectTransform root, int id)
        {
            app = game;
            screen = root;
            level = GameData.GetLevel(id);
            board = new BoardLogic(level);
            lesson = Race ? -1 : app.Save.BeginLesson(id);
            if (Race)
            {
                raceNumber = app.Save.Data.raceWins;
                int goal = SaveManager.Target(raceNumber);
                raceTime = SaveManager.Seconds(raceNumber);
                raceLimits = new[] { goal / 3, 2 * goal / 3, goal };
            }
            initialMoves = moves = level.moves + app.Save.ExtraMoves(id, Race);
            charge = app.Save.WindStart(Race);
            done = new bool[words.Length];
            var biome = GameData.GetBiome(id);
            app.Audio.PlayMusic(biome.musicKey);
            Background(screen, "Art/Backgrounds/" + (Race ? "observatory" : biome.puzzleBgKey));
            UiMotion.Weather(screen, biome);
            initialDew = app.Save.Data.dew;
            world = LivingSky.Add(screen, false);
            border = Color.Lerp(Hex("#FFD275"), Hex(biome.accentColorHex), .63f);
            app.TopBar(screen, true);
            var levelName = Label(screen, Race ? Say("Yarış ", "Race ") + (raceNumber + 1) + "/12" : Say("Bölüm ", "Level ") + id, 16, Cream, TextAnchor.MiddleCenter, 58, 14, 121, 42, true);
            levelName.resizeTextMinSize = 11;
            levelName.resizeTextMaxSize = 16;
            levelName.resizeTextForBestFit = true;
            Outline(levelName, BrownDark, 2f);
            BuildHud();
            BuildBoard();
            BuildBoosters();
            trail = Full(screen, "Sky trail").gameObject.AddComponent<WordTrail>();
            RefreshHud();
            StartCoroutine(Enter());
        }

        IEnumerator Enter()
        {
            busy = true;
            yield return AnimateTiles(true);
            int count = app.Save.Power(1, Race);
            if (count > 0 && board.AllowsLineBreaker)
            {
                var gifts = board.PetTiles(count, Remaining());
                if (gifts.Count > 0)
                    yield return Enchant(gifts);
            }
            busy = false;
            if (lesson >= 0)
            {
                PromptLesson();
                yield break;
            }
            ShowLessonPath();
        }

        void BuildHud()
        {
            var badge = Image(screen, "Moves", Shape("red"), Color.white, 14, 68, 80, 83, true);
            movesText = Label(badge.transform, "", 32, Color.white, TextAnchor.MiddleCenter, 0, 6, 80, 40, true);
            Headline(movesText);
            Label(badge.transform, Race ? Say("SANİYE", "SEC") : Say("HAMLE", "MOVES"), 12, Cream, TextAnchor.MiddleCenter, 0, 45, 80, 24, true);
            var panel = Image(screen, "Targets", Shape("panel_dark"), Color.white, 101, 68, 345, 83, true);
            targetTitle = Label(panel.transform, "", 14, Gold, TextAnchor.MiddleCenter, 0, 5, 345, 24, true);
            int letters = 0;
            foreach (var word in words)
                letters += word.Length;
            float slot = Mathf.Min(33, 305f / letters);
            float x = (345 - letters * slot - 14 * (words.Length - 1)) / 2;
            foreach (var word in words)
            {
                var chips = new Image[word.Length];
                for (int j = 0; j < word.Length; j++)
                {
                    var chip = Image(panel.transform, "Goal", Shape("chip"), Color.white, x, 34, slot - 2, 34, true);
                    chips[j] = chip;
                    Label(chip.transform, word[j].ToString(), Mathf.Min(19, (int)slot - 3), BrownDark, TextAnchor.MiddleCenter, 0, -1, slot - 2, 34, true);
                    x += slot;
                }
                x += 14;
                targets.Add(chips);
            }
            var scoreBar = Image(screen, "Score", Shape("dark"), Color.white, 14, 158, 432, 40, true);
            scoreText = Label(scoreBar.transform, "", 14, Cream, TextAnchor.MiddleCenter, 4, 0, 126, 40, true);
            scoreFill = Meter(scoreBar.transform, 138, 13, 271, "green");
            for (int i = 0; i < 3; i++)
                stars[i] = Emblem.Draw(scoreBar.transform, "star", 125 + 271f * limits[i] / limits[2], 7, 26);
            var wind = Image(screen, "Wind", Shape("dark"), Color.white, 14, 203, 432, 34, true);
            Emblem.Draw(wind.transform, "wind", 4, 1, 32);
            Label(wind.transform, Say("Rüzgâr gücü", "Wind power"), 14, Sky, TextAnchor.MiddleLeft, 37, 0, 137, 34, true);
            windFill = Meter(wind.transform, 165, 10, 207, "blue");
            windText = Label(wind.transform, "", 13, Sky, TextAnchor.MiddleCenter, 373, 0, 54, 34, true);

            bool invite = !Race && app.Save.Available;
            if (invite)
                app.EventBadge(screen, 14, 245, true);
            var pill = Image(screen, "Preview", Shape("panel_dark"), Color.white, invite ? 92 : 38, 245, invite ? 354 : 384, 44, true);
            previewBar = pill;
            pill.raycastTarget = true;
            var send = pill.gameObject.AddComponent<Button>();
            send.targetGraphic = pill;
            send.onClick.AddListener(SubmitTaps);
            preview = Label(pill.transform, "", 17, Cream, TextAnchor.MiddleCenter, 8, 0, invite ? 338 : 368, 44, true);
            preview.resizeTextForBestFit = true;
            preview.resizeTextMinSize = 12;
            preview.resizeTextMaxSize = 17;
            var guide = Image(screen, "Guide", Shape("panel_dark"), new Color(1, 1, 1, .96f), 14, 733, 432, 75, true);
            tipTitle = Label(guide.transform, "", 15, Gold, TextAnchor.MiddleLeft, 14, 6, 300, 22, true);
            streakText = Label(guide.transform, "", 14, Mint, TextAnchor.MiddleRight, 298, 6, 120, 22, true);
            bool hasBuddy = app.Save.Data.buddy >= 0;
            bool warming = app.Save.Data.incubating >= 0;
            if (hasBuddy || warming)
            {
                if (hasBuddy)
                {
                    companion = BuddyFlight.Spawn(guide.transform, app.Save, 38, warming ? 26 : 37, warming ? 44 : 58, 5);
                    Button(guide.transform, "PetPower", "", null, Color.clear, Color.white, 3, 4, 64, 65, 14, UseBuddy);
                }
                else
                    HavenArt.EggIcon(guide.transform, app.Save.Data.incubating, 38, 24, 42);
                if (warming)
                    eggProgress = HavenArt.Caption(guide.transform, EggLabel(), 6, 43, 63, 24, 14, Gold);
                tipTitle.rectTransform.anchoredPosition += Vector2.right * 56;
                tipTitle.rectTransform.sizeDelta -= Vector2.right * 56;
                tipTitle.resizeTextForBestFit = true;
                tipTitle.resizeTextMinSize = 11;
                tipTitle.resizeTextMaxSize = 15;
            }
            tip = Label(guide.transform, "", 14, Cream, TextAnchor.MiddleLeft, hasBuddy || warming ? 70 : 14, 26, hasBuddy || warming ? 349 : 404, 43);
            tip.resizeTextMinSize = 11;
            tip.resizeTextMaxSize = 14;
            tip.resizeTextForBestFit = true;
            Guide();
        }

        static RectTransform Meter(Transform parent, float x, float y, float width, string color)
        {
            var track = Image(parent, "Track", Shape("pill"), Hex("#311303"), x, y, width, 14, true);
            return Image(track.transform, "Fill", Shape(color), Color.white, 0, 0, 0, 14, true).rectTransform;
        }

        void UseBuddy()
        {
            int id = app.Save.Data.buddy;
            if (id < 0 || Blocked || dragging || tapping)
                return;
            if (Race)
            {
                app.Toast(Say("Yarışta dost güçleri kapalı.", "Pet powers are off in races."));
                return;
            }
            companion.React(1, app.Save);
            app.Toast(Skies.Pet(id) + "  •  " + app.Save.CompanionLabel(id, level.id));
        }
        IEnumerator Enchant(List<Tile> gifts)
        {
            companion.React(1, app.Save);
            app.Audio.Cue("bonus");
            var sparks = new Image[gifts.Count];
            Vector2 origin = boardRect.InverseTransformPoint(companion.transform.position);
            for (int i = 0; i < gifts.Count; i++)
            {
                var special = gifts[i].special;
                string art = special == SpecialType.Joker ? "rainbow" : special == SpecialType.Bomb ? "bomb" : special == SpecialType.LineH ? "row" : "column";
                sparks[i] = CenteredImage(boardRect, "Gift", LoadArt("Art/Pilot/" + art), Color.white, 0, 0, step * .63f, step * .63f);
                sparks[i].raycastTarget = false;
            }
            for (float time = 0; ; time += Time.deltaTime)
            {
                for (int i = 0; i < gifts.Count; i++)
                {
                    var tile = gifts[i];
                    float t = time - i * .075f, u = Mathf.Clamp01(t / .34f);
                    var v = settled[tile.row, tile.col];
                    var end = Pos(tile.row, tile.col);
                    if (u < 1)
                    {
                        float arc = Mathf.Sin(Mathf.PI * u);
                        var spark = sparks[i].rectTransform;
                        spark.anchoredPosition = Vector2.Lerp(origin, end, u) + new Vector2(38 - i * 32, 64) * arc;
                        spark.localScale = Vector3.one * (u + .46f * arc);
                        spark.localRotation = Quaternion.Euler(0, 0, -22 * arc);
                    }
                    else
                    {
                        if (sparks[i])
                        {
                            Destroy(sparks[i].gameObject);
                            sparks[i] = null;
                            v.Bind(tile);
                            StartCoroutine(UiMotion.Burst(boardRect, end, 11, step));
                        }
                        v.Scale(1 + .2f * Mathf.Sin(Mathf.PI * Mathf.Clamp01((t - .34f) / .18f)));
                    }
                }
                if (time >= .53f + (gifts.Count - 1) * .075f)
                    break;
                yield return null;
            }
            foreach (var tile in gifts)
                settled[tile.row, tile.col].Scale(1);
        }

        void RefreshHud()
        {
            if (eggProgress)
                eggProgress.text = EggLabel();
            int found = 0;
            foreach (bool solved in done)
            if (solved)
                found++;
            targetTitle.text = AllDone ? Say("Tüm hedefler tamamlandı", "All targets found") : Say("Hedef kelimeler    ", "Target words    ") + found + " / " + done.Length;
            targetTitle.color = AllDone ? Mint : Gold;
            if (Race)
                UpdateClock();
            else
            {
                movesText.text = moves.ToString();
                movesText.color = moves <= 3 ? Hex("#fff196") : Color.white;
            }
            scoreText.text = score + " / " + limits[2];
            scoreFill.sizeDelta = new Vector2(271 * Mathf.Clamp01((float)score / limits[2]), 14);
            windFill.sizeDelta = new Vector2(207 * Mathf.Clamp01(charge * .01f), 14);
            windText.text = GameData.English ? Mathf.Min(100, charge) + "%" : "%" + Mathf.Min(100, charge);
            for (int i = 0; i < 3; i++)
                stars[i].color = score >= limits[i] && (i < 2 || AllDone) ? Color.white : new Color(.53f, .61f, .7f, 1);
            if (Race)
            foreach (var star in stars)
                star.enabled = false;
            for (int i = 0; i < words.Length; i++)
                foreach (var chip in targets[i])
                    chip.sprite = Shape(done[i] ? "green" : "chip");
            streakText.text = streak > 1 ? Say("Seri ", "Streak ") + streak + "   ×" + Multiplier.ToString("0.##") : "";
            app.RefreshStats();
            RefreshBoosters();
            if (!dragging && !tapping)
                ShowProgress();
        }

        float Multiplier => Mathf.Clamp(1 + (streak - 1) * .25f, 1, 2);
        void ShowProgress()
        {
            if (Race)
            {
                preview.text = Say("Kalan hedef   •   ", "Still needed   •   ") + Mathf.Max(0, limits[2] - score) + Say(" puan", " points");
                preview.color = Gold;
                return;
            }
            if (!AllDone && score >= limits[1])
            {
                preview.color = Gold;
                preview.text = Say("3 yıldız için hedefleri tamamla", "Finish targets for 3 stars");
                return;
            }
            int goal = AllDone ? limits[2] : score < limits[0] ? limits[0] : limits[1];
            preview.color = AllDone ? Mint : Cream;
            preview.text = score >= goal ? Say("Hedefe ulaştın!", "Goal reached!") : (AllDone ? Say("3 yıldız", "3 stars") : goal == limits[0] ? Say("İlk yıldız", "First star") : Say("2 yıldız", "2 stars")) + Say(" için ", " • ") + (goal - score) + Say(" puan", " points");
        }

        void Guide()
        {
            if (Race)
            {
                tipTitle.text = Say("Saat Yarışı   •   ", "Clock Race   •   ") + (3 - app.Save.Data.raceLosses) + Say(" kalp", " hearts");
                tip.text = Say("Süre dolmadan " + limits[2] + " puana ulaş. Her geçerli kelime puan verir. Hedef kelimeler daha değerli.", "Score " + limits[2] + " before time runs out. Any word scores. Target words are worth more.");
                return;
            }
            if (lesson >= 0)
            {
                PromptLesson();
                return;
            }
            int pet = app.Save.Data.buddy;
            if (score == 0 && level.id > 12 && pet >= 0 && pet <= 2)
            {
                tipTitle.text = Skies.Pet(pet) + "  •  " + Skies.Stage(app.Save.StageOf(pet));
                tip.text = pet == 1 ? Say("Özel taşları kelimene kat. Oklar ve bombalar patlar, joker her harfin yerine geçer.", "Use special tiles in words. Arrows and bombs clear tiles. A wildcard can stand for any letter.") :
                    app.Save.CompanionLabel(pet, level.id);
                return;
            }
            if (board.fallingExample != null && !done[1])
            {
                tipTitle.text = Say("Gökten bir sütun oku düştü!", "A column arrow just fell!");
                tip.text = Say("Oklar kelimelerin içinde de gelebilir. " + words[1] + " yolunu izle. Mavi ok satırı, yeşil ok sütunu siler.", "Arrows can drop inside words too. Trace " + words[1] + ". Blue clears a row, green clears a column.");
                return;
            }
            if (level.id == 4 && done[0] && !done[1])
            {
                tipTitle.text = Say("Bombayı kullan", "Use the bomb");
                tip.text = Say("Kırmızı harfi bir kelimeye kat. Patlama, çevresindeki sekiz kareye kadar ulaşır.", "Include the red letter in a word to blast up to eight surrounding tiles.");
                return;
            }
            if (relay != 0)
            {
                tipTitle.text = Say("Harf Bayrağı   •   ", "Letter Relay   •   ") + relay + "   +" + RelayBonus;
                tip.text = Say("Yıldızlı ", "Start with ") + relay + Say(" ile başla, en az 3 harf bağla. +15 rüzgâr kazan. Başka bir kelime de seçebilirsin.", " and link at least 3 letters for +15 wind. You can also choose another word.");
                return;
            }
            if (AllDone)
            {
                tipTitle.text = Say("Hedefler tamam!", "All targets found!");
                tip.text = Say("Yeni kelimeler kurarak üçüncü yıldıza ulaş. Bulduğun kelimeleri tekrar kullanabilirsin.", "Make more words for a third star. You can reuse words.");
                return;
            }
            string[] titles = { "", Say("İlk uçuş", "First flight"), Say("Çapraz bağlantı", "Diagonal moves"), Say("Satır ve sütun", "Rows and columns"), Say("Patlama", "Blast"), Say("Mor kalkan", "Purple shield"), Say("İpucu", "Hint"), Say("Çekiç", "Hammer"), Say("Karıştır", "Shuffle"), Say("Eldiven", "Glove"), Say("Roket", "Rocket"), Say("Zincir", "Chain"), Say("Joker", "Wildcard") };
            string[] tips ={"",Say("B, A ve L’yi sürükleyerek bağla. Tek tek seçersen son harfe tekrar dokun.","Drag through C, A and T. If you tap letters, tap the final letter again to submit."),
                Say("Artık çapraz gidebilirsin. Son harfi silmek için bir önceki taşa geri dön.","You can move diagonally. Go back one tile to undo a letter."),
                Say("KAPI yolunu izle. Son harfte mavi bir satır oku oluşur. Dikey bitirirsen sütun oku çıkar.","Trace GOLD. Finish across to create a blue row arrow, or down for a green column arrow."),
                Say("ÇİÇEK gibi 5+ harfle bomba yap. Bomba gökten düşmez. Harfini kullanınca çevresi patlar.","Link 5+ letters like HOUSE to craft a bomb. It never drops. Use its letter to blast nearby tiles."),
                Say("ELMA içindeki mor taşı kullanıp kalkanı kır. Tekrar kullanınca ek puan verir. Yenileri de düşebilir.","Break the shield in MOON, then reuse the purple letter for bonus points. More can fall."),
                Say("İpucu bir kelimenin yolunu gösterir. Yol üzerindeki harfleri sırayla bağla.","A hint reveals a word. Follow the highlighted letters in order."),
                Say("Çekici seç, sonra bir taşa dokun ve harfini değiştir.","Select the hammer and tap a tile to change its letter."),
                Say("Karıştır ile hedefleri koruyarak taşları yeniden diz.","Shuffle to rearrange tiles while keeping targets playable."),
                Say("Eldiveni seç ve yerlerini değiştirmek istediğin iki taşa dokun.","Choose the glove and tap two tiles to swap them."),
                Say("Roket rastgele bir taşı özel taşa dönüştürür.","The rocket turns a random tile into a special one."),
                Say("Zincirli taşın yanından bir kelime geçirerek kilidi aç.","Form a word beside a chain to break it."),
                Say("Gökkuşağı her harf olabilir. VAHA için onu H olarak kullan. Yukarıdan da gelebilir.","The rainbow can be any letter. Use it for L in PALM. More can fall from above.")};
            int id = level.id;
            if (done[0] && (id == 3 || id == 5 || id == 12))
            {
                tipTitle.text = Say("Sıradaki hedef", "Next target");
                tip.text = Say("Şimdi " + words[1] + " kelimesini bul. Özel taşların üzerindeki harfleri de kullanabilirsin.", "Find " + words[1] + " next. You can use the letters on special tiles too.");
                return;
            }
            bool first = id == 1 && done[0];
            tipTitle.text = first ? Say("Sıradaki hedef", "Next target") : id < titles.Length ? titles[id] : Say("Gökyüzü Rüzgârı", "Sky Wind");
            tip.text = id == 1 && score > 0 && !first ? Say("Hedef kelimeleri bul. İlk yıldız için ", "Find the targets. Score ") + limits[0] + Say(" puana ulaş.", " points for one star.") : first ? Say("Şimdi KUM kelimesini bul. Diğer geçerli kelimeler de puan kazandırır.", "Now find SUN. Other valid words also earn points.") :
                id < tips.Length ? tips[id] : Say("Rüzgârı doldurunca " + app.Save.WindPrize(Race) + " puan kazanırsın.", "Fill the wind meter for " + app.Save.WindPrize(Race) + " points.");
        }

        Vector2 Pos(int row, int col) => new Vector2((col - centerCol) * step, (centerRow - row) * step);
        Vector2 Pos(Cell p) => Pos(p.row, p.col);

        void BuildBoard()
        {
            int rows = board.maxRow - board.minRow + 1, cols = board.maxCol - board.minCol + 1;
            centerCol = (board.maxCol + board.minCol) * .5f;
            centerRow = (board.maxRow + board.minRow) * .5f;
            step = Mathf.Min(72, Mathf.Floor(406f / Mathf.Max(rows, cols)));
            boardRect = Center(screen, "Board", 0, -50, step * cols + 22, step * rows + 22);
            for (int pass = 0; pass < 3; pass++)
                foreach (var tile in board.grid)
                {
                    if (tile == null)
                        continue;
                    var pos = Pos(tile.row, tile.col);
                    float size = step + (pass == 2 ? 14 : 22);
                    var tint = pass == 0 ? new Color(.03f, .03f, .1f, .54f) : pass == 1 ? border : Hex("#53250F");
                    CenteredImage(boardRect, "Tray", Shape("pill"), tint, pos.x, pos.y - (pass == 0 ? 6 : 0), size, size);
                }
            var faces = Full(boardRect, "Faces");
            glow = Full(boardRect, "Glow").gameObject.AddComponent<LineGraphic>();
            line = Full(boardRect, "Stroke").gameObject.AddComponent<LineGraphic>();
            core = Full(boardRect, "Core").gameObject.AddComponent<LineGraphic>();
            core.raycastTarget = glow.raycastTarget = line.raycastTarget = false;
            core.width = 3.5f;
            core.color = new Color(1, 1, 1, .94f);
            line.nodes = true;
            glow.width = 21;
            line.width = 11;
            labelLayer = Full(boardRect, "Letters");
            foreach (var t in board.grid)
            {
                if (t == null)
                    continue;
                var view = Center(faces, "Tile", 0, 0, step, step).gameObject.AddComponent<TileView>();
                view.Build(step - 6, labelLayer);
                views.Add(view);
            }
            var input = Full(boardRect, "Input");
            input.gameObject.AddComponent<Image>().color = Color.clear;
            input.gameObject.AddComponent<PuzzleInput>().owner = this;
        }

        readonly TileView[,] settled = new TileView[BoardLogic.GridSize, BoardLogic.GridSize];

        bool ValidCell(Cell p)
        {
            var tile = board.grid[p.row, p.col];
            var view = settled[p.row, p.col];
            if (tile == null || view == null || view.tile != tile)
                return false;
            if (!view.Represents(tile, Pos(p)))
            {
                view.Bind(tile);
                view.Place(Pos(p));
                view.Scale(1);
                return false;
            }
            return true;
        }

        IEnumerator AnimateTiles(bool enter = false, bool swap = false)
        {
            var spare = new Queue<TileView>();
            var live = new Dictionary<int, TileView>();
            foreach (var v in views)
            {
                var t = v.tile;
                if (t == null || board.grid[t.row, t.col] != t)
                    spare.Enqueue(v);
                else
                    live.Add(t.id, v);
            }
            // Recycled pieces queue above their own column, in final row order.
            // Old letters stay on the falling pieces until the small refill flip.
            int[] incoming = new int[BoardLogic.GridSize];
            int[] first = new int[BoardLogic.GridSize];
            for (int c = 0; c < first.Length; c++)
                first[c] = BoardLogic.GridSize;
            foreach (var t in board.grid)
            {
                if (t == null)
                    continue;
                first[t.col] = Mathf.Min(first[t.col], t.row);
                if (!live.ContainsKey(t.id))
                    incoming[t.col]++;
            }
            float duration = enter ? .38f : swap ? .28f : .34f;
            bool turn = false;
            float total = 0;
            foreach (var t in board.grid)
            {
                if (t == null)
                    continue;
                bool found = live.TryGetValue(t.id, out var v);
                if (!found)
                    v = spare.Dequeue();
                v.fresh = !found;
                string old = v.Glyph;
                v.Bind(t);
                v.HideChangeUntilTurn(old);
                turn |= v.changed;
                v.destination = Pos(t.row, t.col);
                int spawn = first[t.col] - incoming[t.col];
                v.origin = found ? v.rect.anchoredPosition : enter ? v.destination + Vector2.up * 65 : Pos(spawn, t.col);
                if (!found)
                    incoming[t.col]--;
                v.delay = enter ? (board.maxRow - t.row) * .03f + t.col * .014f : swap ? 0 : t.col * .009f;
                total = Mathf.Max(total, v.delay + duration);
                v.Place(v.origin);
                v.Fade(found ? 1 : 0);
                settled[t.row, t.col] = v;
            }
            for (float time = 0; time < total; time += Time.deltaTime)
            {
                foreach (var v in views)
                {
                    float u = Mathf.Clamp01((time - v.delay) / duration);
                    float z = Mathf.Min(1, u / .81f);
                    float ease = swap ? u * u * (3 - 2 * u) : z * z;
                    Vector2 pos = Vector2.Lerp(v.origin, v.destination, ease);
                    if (!swap && u > .81f)
                        pos.y += Mathf.Min(4, (v.origin.y - v.destination.y) * .044f) * Mathf.Sin((u - .81f) * Mathf.PI / .19f);
                    if (v.fresh)
                    {
                        float top = Pos(first[v.tile.col], v.tile.col).y;
                        v.Fade(enter ? Mathf.Clamp01(u * 4) : Mathf.Clamp01(1 - (pos.y - top) / step));
                    }
                    v.Place(pos);
                    v.Scale(enter ? .74f + .26f * z : 1);
                }
                yield return null;
            }
            foreach (var v in views)
            {
                v.Place(v.destination);
                v.Scale(1);
                v.Fade(1);
            }
            if (turn)
            {
                for (float t = 0; t < 1; t += Time.deltaTime / .16f)
                {
                    foreach (var v in views)
                    if (v.changed)
                        v.Turn(t);
                    yield return null;
                }
                foreach (var v in views)
                if (v.changed)
                    v.Turn(1);
            }
            foreach (var t in board.grid)
            {
                if (t == null)
                    continue;
                var v = settled[t.row, t.col];
                Debug.Assert(v.Represents(t, Pos(t.row, t.col)), "Tile binding mismatch at " + t.row + "," + t.col);
            }
        }

        bool Blocked => busy || ended || app.ModalOpen;
        public void Down(PointerEventData e)
        {
            if (Blocked || dragging || e.button != PointerEventData.InputButton.Left)
                return;
            if (lesson >= 0 && armed < 0)
            {
                PromptLesson();
                return;
            }
            pointer = Local(e.position);
            if (!CellAt(pointer, out var p, true))
            {
                if (tapping)
                    ClearPath();
                return;
            }
            if (!ValidCell(p))
                return;
            if (!board.CanIncludeInPath(p.row, p.col))
            {
                app.Toast(Say("Yanında kelime kurarak zinciri kır.", "Form a word next to the chain to break it."));
                return;
            }
            if (armed >= 0)
            {
                Pick(p);
                return;
            }
            if (tapping && path.Count > 0)
            {
                var last = path[path.Count - 1];
                if (last.Equals(p))
                {
                    if (path.Count > 1)
                        SubmitTaps();
                    else
                        ClearPath();
                    return;
                }
                if (path.Count > 1 && path[path.Count - 2].Equals(p))
                {
                    path.RemoveAt(path.Count - 1);
                    app.Audio.PlayConnect(path.Count);
                    Highlight();
                    return;
                }
                if (path.Contains(p) || !board.AreNeighbors(last.row, last.col, p.row, p.col))
                    ClearPath();
            }
            else
                ClearPath();
            finger = e.pointerId;
            dragging = true;
            tapping = false;
            pressed = p;
            moved = false;
            origin = pointer;
            Append(p);
        }

        public void Drag(PointerEventData e)
        {
            if (Blocked || !dragging || finger != e.pointerId)
                return;
            Vector2 from = pointer;
            pointer = Local(e.position);
            int samples = Mathf.Clamp(Mathf.CeilToInt(Vector2.Distance(from, pointer) / (step * .24f)), 1, 64);
            for (int i = 1; i <= samples; i++)
            {
                if (!CellAt(Vector2.Lerp(from, pointer, (float)i / samples), out var p) || !ValidCell(p))
                    continue;
                Cell last = path[path.Count - 1];
                if (last.Equals(p))
                    continue;
                moved = true;
                if (path.Count > 1 && p.Equals(path[path.Count - 2]))
                {
                    path.RemoveAt(path.Count - 1);
                    app.Audio.PlayConnect(path.Count);
                    Highlight();
                }
                else if (!path.Contains(p) && board.AreNeighbors(last.row, last.col, p.row, p.col) && board.CanIncludeInPath(p.row, p.col))
                    Append(p);
            }
            DrawLine();
        }

        public void Up(PointerEventData e)
        {
            if (!dragging || finger != e.pointerId)
                return;
            if (Blocked)
            {
                ClearPath();
                return;
            }
            Drag(e);
            if (!moved && (pointer - origin).sqrMagnitude < step * step * .16f)
            {
                dragging = false;
                tapping = true;
                pointer = Pos(pressed);
                Highlight();
                if (path.Count == 1)
                {
                    var t = board.grid[pressed.row, pressed.col];
                    if (t.IsSpecial)
                        app.Toast(t.special == SpecialType.Joker ? Say("Joker her harfin yerine geçer.", "A wildcard can be any letter.") : Say("Özel taşı bir kelimede kullan.", "Use this special tile in a word."));
                    else if (t.shield > 0)
                        app.Toast(Say("Bu taşı kullanarak kalkanını kır.", "Use this tile to break the shield."));
                }
                return;
            }
            SubmitPath();
        }

        void SubmitTaps()
        {
            if (Blocked || !tapping || dragging)
                return;
            if (path.Count < 2)
            {
                ClearPath();
                return;
            }
            SubmitPath();
        }

        void SubmitPath()
        {
            foreach (var p in path)
            if (!ValidCell(p))
            {
                ClearPath();
                return;
            }
            var selected = new List<Cell>(path);
            ClearPath();
            if (selected.Count >= MinLetters)
                StartCoroutine(Resolve(selected));
            else if (selected.Count == 2)
                app.Toast(Say("En az 3 harf birleştir.", "Connect at least 3 letters."), true);
        }

        void Append(Cell p)
        {
            path.Add(p);
            StartCoroutine(UiMotion.Trace(boardRect, Pos(p), step));
            app.Audio.PlayConnect(path.Count);
            Highlight();
        }

        void ClearPath()
        {
            hintUntil = 0;
            if (board != null && (board.fallingExample != null || (score == 0 && (level.id <= 5 || level.id == 12))))
                resumeGuide = Time.time + 2;
            tapping = false;
            previewBar.sprite = Shape("panel_dark");
            line.width = 11;
            dragging = false;
            path.Clear();
            readyWord = null;
            foreach (var view in views)
            {
                view.Select(false, Color.clear);
                view.MarkRelay((char)0);
            }
            DrawLine();
            ShowProgress();
        }

        Vector2 Local(Vector2 point)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(boardRect, point, null, out var local);
            return local;
        }

        bool CellAt(Vector2 pos, out Cell p, bool initial = false)
        {
            p = new Cell(Mathf.RoundToInt(centerRow - pos.y / step), Mathf.RoundToInt(centerCol + pos.x / step));
            // Take the full tile on contact. Keep a small gutter during diagonal swipes.
            if (!board.IsActive(p.row, p.col))
                return false;
            var d = pos - Pos(p);
            return initial || (Mathf.Max(Mathf.Abs(d.x), Mathf.Abs(d.y)) <= step * .455f &&
                d.sqrMagnitude <= step * step * .276f);
        }

        int Target(string word)
        {
            for (int i = 0; i < words.Length; i++)
                if (!done[i] && board.MatchesTargetWord(word, words[i]))
                    return i;
            return -1;
        }

        void Highlight()
        {
            string raw = board.GetWordForPath(path);
            int index = Target(raw);
            string valid = index >= 0 ? words[index] : GameData.BonusMatch(raw);
            Color tint = index >= 0 ? Mint : valid != null ? Sky : Hex("#ffd95c");
            if (!dragging && !tapping)
                tint = Gold;
            if ((dragging || tapping) && valid != null && readyWord == null)
                app.Audio.Cue(index >= 0 ? "ready" : "bonus");
            readyWord = valid;
            if (dragging || tapping)
            {
                string word = valid ?? raw.Replace('*', '?');
                if (word.Length > 14)
                    word = "…" + word.Substring(word.Length - 13);
                int n = path.Count;
                int estimated = Mathf.RoundToInt(n * 50 * Mathf.Min(2, 1 + streak * .25f)) +
                    (index >= 0 ? 370 + n * 40 : 80 + n * 35) + (RelayMatch(valid) ? RelayBonus : 0) + app.Save.WordPower(n, index >= 0, Race);
                string special = n >= 5 && board.AllowsBomb ? Say("PATLAMA", "BLAST") : n >= 4 && board.AllowsLineBreaker ? Say("ÇİZGİ", "LINE") : "";
                string kind = RelayMatch(valid) ? Say("BAYRAK", "RELAY") : index >= 0 ? Say("HEDEF", "TARGET") : "BONUS";
                var last = path[n - 1];
                var finalTile = board.grid[last.row, last.col];
                if (word.Length > 7 || finalTile.IsSpecial || finalTile.shield > 0)
                    special = "";
                preview.text = valid == null ? word : word + "   •   " + kind + "   +" + estimated + (special == "" ? "" : "   " + special);
                preview.color = tint;
                if (tapping)
                {
                    previewBar.sprite = Shape(valid != null ? "green" : "nav");
                    preview.color = Color.white;
                    preview.text = word + (n < MinLetters ? Say("     •     Sonraki harfi seç", "     •     Pick another letter") : valid == null ? Say("     •     Onayla", "     •     Confirm") : Say("     •     Gönder   +", "     •     Submit   +") + estimated);
                }
            }
            foreach (var v in views)
                v.Select(path.Contains(new Cell(v.tile.row, v.tile.col)), tint);
            glow.color = new Color(tint.r, tint.g, tint.b, .28f);
            line.color = new Color(tint.r, tint.g, tint.b, .65f);
            DrawLine();
        }

        void DrawLine()
        {
            points.Clear();
            foreach (var p in path)
                points.Add(Pos(p));
            beamPoints.Clear();
            if (dragging || tapping)
                beamPoints.AddRange(points);
            core.SetPoints(beamPoints);
            line.nodeCount = dragging || tapping ? path.Count : 0;
            if (dragging && points.Count > 0)
            {
                var end = points[points.Count - 1];
                points.Add(end + Vector2.ClampMagnitude(pointer - end, step * 1.42f));
            }
            line.SetPoints(points);
            glow.SetPoints(points);
        }

        List<string> Remaining()
        {
            var list = new List<string>();
            for (int i = 0; i < words.Length; i++)
            if (!done[i])
                list.Add(words[i]);
            return list;
        }

        IEnumerator Resolve(List<Cell> selected)
        {
            busy = true;
            string raw = board.GetWordForPath(selected);
            int target = Target(raw);
            string word = target >= 0 ? words[target] : GameData.BonusMatch(raw);
            if (!Race)
                moves--;
            if (word == null)
            {
                streak = 0;
                relay = (char)0;
                relayCount = 0;
                Guide();
                RefreshHud();
                preview.color = Hex("#ff9d88");
                preview.text = (raw.Length > 12 ? raw.Substring(0, 12) + "…" : raw) + Say("   •   Geçersiz", "   •   Invalid");
                if (companion)
                    companion.React(0, app.Save);
                app.Audio.PlayInvalid();
                for (float t = 0; t < .26f; t += Time.deltaTime)
                {
                    foreach (var v in views)
                        if (selected.Contains(new Cell(v.tile.row, v.tile.col)))
                            v.Place(v.destination + Vector2.right * (5 * Mathf.Sin(t * 75) * (1 - t / .26f)));
                    yield return null;
                }
                foreach (var v in views)
                    v.Place(v.destination);
                Finish();
                yield break;
            }
            app.ClearNotice();
            if (target >= 0)
                done[target] = true;
            streak++;
            charge = Mathf.Min(125, charge + (selected.Count >= 5 ? 55 : selected.Count == 4 ? 36 : 22) + (streak - 1) * 8);
            var result = board.ResolveWordPath(selected, true, target >= 0, Multiplier);
            bool carried = RelayMatch(word);
            int bonus = carried ? RelayBonus : 0;
            relayCount = carried ? relayCount + 1 : 0;
            relay = level.id >= 3 ? word[word.Length - 1] : (char)0;
            if (carried)
                charge = Mathf.Min(125, charge + 15);
            int power = app.Save.WordPower(word.Length, target >= 0, Race);
            result.scoreGain += bonus + power;
            score += result.scoreGain;
            int gold = 0;
            if ((word.Length >= 5 || streak >= 3) && goldDrops < 3)
            {
                gold = word.Length >= 5 ? 25 : 15;
                goldDrops++;
            }
            if (result.obstacleHits.Count > 0)
                app.Save.RecordEffects(result.obstacleHits.Count, false);
            int skyId = Skies.Find(word);
            bool discovered = skyId >= 0 && !app.Save.Knows(skyId);
            int buddyId = app.Save.Data.buddy;
            int form = buddyId < 0 ? 0 : app.Save.StageOf(buddyId);
            int egg = app.Save.Data.incubating, progress = app.Save.EggCount(egg);
            bool stamp = app.Save.RecordWord(word, gold, target >= 0, result.scoreGain);
            bool changed = buddyId >= 0 && form < app.Save.StageOf(buddyId);
            if (companion)
                companion.React(changed ? 2 : 1, app.Save);
            if (changed)
                evolved = true;
            if (skyId >= 0)
            {
                world.Show(skyId);
                trail.Begin(skyId);
            }
            if (discovered)
                newSky = skyId;
            if (discovered || changed)
            {
                app.Audio.Discover(skyId, changed);
                StartCoroutine(Discovery(changed ? -1 : skyId, word));
            }
            if (app.Save.EggCount(egg) > progress)
            {
                if (eggProgress)
                    eggProgress.text = EggLabel();
                if (app.Save.EggReady)
                    app.Audio.Cue("bonus");
                if (!discovered && !changed && app.Save.WordsDone(egg))
                    StartCoroutine(Discovery(-2, word));
                else if (eggProgress)
                    StartCoroutine(UiMotion.Burst(eggProgress.rectTransform, Vector2.zero, 6, 31));
            }
            int prize = SaveManager.PagePrize(app.Save.Collection.Length / 10);
            if (stamp)
                app.Toast(Say("10 yeni kelime! +" + prize + " elmas", "10 new words! +" + prize + " diamonds"));
            if (result.mega)
                app.Audio.Cue("mega");
            else if (result.cleared.Exists(t => t.special == SpecialType.Bomb))
                app.Audio.Cue("boom");
            else if (result.cleared.Exists(t => t.special == SpecialType.LineH || t.special == SpecialType.LineV))
                app.Audio.Cue("beam");
            else
                app.Audio.PlayClear(streak);
            if (result.obstacleHits.Count > 0)
                app.Audio.Cue(result.obstacleHits[0].bonusPurple ? "shield" : "chain");
            if (target >= 0)
                app.Audio.Cue("complete");
            foreach (var destroyed in result.cleared)
            {
                if (destroyed.special == SpecialType.Bomb)
                    StartCoroutine(UiMotion.Burst(boardRect, Pos(destroyed.row, destroyed.col), 18, step * 1.6f));
                if (destroyed.special == SpecialType.LineH || destroyed.special == SpecialType.LineV)
                    StartCoroutine(Sweep(destroyed));
            }
            if (gold > 0 || carried || stamp)
                app.Audio.Cue("coin");
            RefreshHud();
            Guide();
            preview.color = target >= 0 ? Mint : Sky;
            preview.text = (result.mega ? Say("SÜPER  ", "SUPER  ") : "") + word + "   +" + result.scoreGain + (gold > 0 ? "   +" + gold + Say(" altın", " gold") : "");
            StartCoroutine(UiMotion.Burst(boardRect, Pos(selected[selected.Count - 1]), result.mega ? 24 : 10, result.mega ? 195 : 80));
            var delivery = target >= 0 ? StartCoroutine(FlyLetters(selected, target)) : null;
            StartCoroutine(Popup(Pos(selected[selected.Count / 2]), result.scoreGain, bonus));
            foreach (var t in result.cleared)
                StartCoroutine(UiMotion.Burst(boardRect, Pos(t.row, t.col), 4, step * .71f));
            for (float time = 0; time < .23f; time += Time.deltaTime)
            {
                float t = Mathf.Clamp01(time / .185f);
                foreach (var v in views)
                {
                    if (result.cleared.Contains(v.tile))
                    {
                        v.Scale(1 + .32f * t * t * (2.7f * t - 1.7f));
                        v.Fade(1 - t * t);
                    }
                    else if (result.obstacleHits.Contains(v.tile) || result.spawnedSpecials.Contains(v.tile))
                        v.Scale(1 + .16f * Mathf.Sin(Mathf.PI * t));
                }
                yield return null;
            }
            bool demo = !Race && level.id == 3 && target == 0 && !done[1] && app.Save.GetStars(3) == 0 &&
                selected.Count == 4 && selected.TrueForAll(p => board.tutorialPath.Contains(p));
            board.ApplyGravityAndRefill(Remaining(), demo);
            yield return AnimateTiles();
            if (delivery != null)
                yield return delivery;
            if (relay != 0 && !board.HasStart(relay, Remaining()))
                relay = (char)0;
            Guide();
            if (charge >= 100)
            {
                charge -= 100;
                int gustPoints = app.Save.WindPrize(Race);
                score += gustPoints;
                board.Upgrade(true, out bool opened);
                app.Save.RecordEffects(opened ? 1 : 0, true);
                foreach (var v in views)
                    v.Bind(v.tile);
                app.Audio.Cue("wind");
                RefreshHud();
                preview.text = Say("Gökyüzü Rüzgârı   +", "Sky Wind   +") + gustPoints;
                preview.color = Sky;
                yield return Gust();
            }
            Finish();
            if (!ended && board.fallingExample != null)
                ShowHint(board.fallingExample, words[1], float.PositiveInfinity);
        }

        IEnumerator Gust()
        {
            var veil = Full(boardRect, "Breeze");
            var trails = new LineGraphic[7];
            var arcs = new List<Vector2>[7];
            for (int i = 0; i < 7; i++)
            {
                trails[i] = Full(veil, "Stream").gameObject.AddComponent<LineGraphic>();
                trails[i].raycastTarget = false;
                arcs[i] = new List<Vector2>(26);
            }
            for (float t = 0; t < 1; t += Time.deltaTime / .83f)
            {
                for (int i = 0; i < 7; i++)
                {
                    var pts = arcs[i];
                    pts.Clear();
                    float u = (t - (i % 4) * .047f) * 1.19f;
                    float wave = Mathf.Sin(Mathf.PI * Mathf.Clamp01(u));
                    for (int k = 0; k <= 24; k++)
                    {
                        float a = k / 24f, x = -292 + u * 735 - 173 * (1 - a), y = (i - 3) * 39 + 24 * Mathf.Sin(x * .018f + i * .94f);
                        if (k > 16)
                        {
                            float angle = (k - 16) * .68f;
                            float rad = (24 - k) * 2.5f;
                            x -= 173 * (a - .667f) - rad * Mathf.Sin(angle);
                            y += 18 - rad * Mathf.Cos(angle);
                        }
                        pts.Add(new Vector2(x, y));
                    }
                    trails[i].width = (3 + i % 3) * wave;
                    trails[i].color = new Color(i % 2 == 0 ? .46f : 1f, 1, 1, .89f * wave);
                    trails[i].SetPoints(pts);
                }
                yield return null;
            }
            Destroy(veil.gameObject);
        }

        IEnumerator Sweep(Tile tile)
        {
            bool vertical = tile.special == SpecialType.LineV;
            var center = Pos(tile.row, tile.col);
            Vector2 axis = vertical ? Vector2.up : Vector2.right;
            Vector2 ClampBeam(Vector2 point) => Vector2.Min(boardRect.rect.max, Vector2.Max(boardRect.rect.min, point));
            var beam = Full(boardRect, "Beam").gameObject.AddComponent<LineGraphic>();
            beam.raycastTarget = false;
            var pts = new List<Vector2>(2);
            Color tint = vertical ? Sky : Gold;
            for (float elapsed = 0; elapsed < .24f; elapsed += Time.deltaTime)
            {
                float u = elapsed / .24f;
                float range = step * 7 * Mathf.Min(1, u * 2);
                pts.Clear();
                pts.Add(ClampBeam(center - axis * range));
                pts.Add(ClampBeam(center + axis * range));
                beam.width = step * .48f * (1 - u);
                beam.color = new Color(tint.r, tint.g, tint.b, 1 - u * u);
                beam.SetPoints(pts);
                yield return null;
            }
            Destroy(beam.gameObject);
        }

        void LateUpdate()
        {
            if (busy || ended || hintUntil > 0)
                return;
            foreach (var v in views)
            {
                v.AnimateSelection();
                v.MarkRelay(dragging || tapping || armed >= 0 ? (char)0 : relay);
            }
        }

        IEnumerator Popup(Vector2 source, int total, int bonus)
        {
            string mult = streak > 1 ? "   ×" + Multiplier.ToString("0.##") : "";
            string caption = bonus > 0 ? Say("BAYRAK  +", "RELAY  +") + total : "+" + total + mult;
            var label = CenteredLabel(boardRect, caption, 25, bonus > 0 ? Gold : Cream, TextAnchor.MiddleCenter, 0, 0, 240, 48, true);
            Outline(label, BrownDark, 2.4f);
            var group = label.gameObject.AddComponent<CanvasGroup>();
            source.x = Mathf.Clamp(source.x, -116, 116);
            for (float t = 0; t < 1; t += Time.deltaTime / .76f)
            {
                float k = 1 - (1 - t) * (1 - t);
                label.rectTransform.anchoredPosition = source + Vector2.up * (21 + 54 * k);
                label.rectTransform.localScale = Vector3.one * (1 + .26f * Mathf.Sin(Mathf.PI * Mathf.Clamp01(t * 3)));
                group.alpha = Mathf.Clamp01((1 - t) * 4);
                yield return null;
            }
            Destroy(label.gameObject);
        }

        IEnumerator FlyLetters(List<Cell> submitted, int index)
        {
            for (int i = 0; i < submitted.Count; i++)
            {
                var slot = targets[index][i];
                slot.sprite = Shape("chip");
                StartCoroutine(FlyOne(slot, words[index][i], Pos(submitted[i]) + boardRect.anchoredPosition, i * .065f));
            }
            yield return new WaitForSeconds(.38f + (submitted.Count - 1) * .065f);
        }

        IEnumerator FlyOne(Image slot, char letter, Vector2 start, float delay)
        {
            var tile = CenteredImage(screen, "Collected", Shape("tile"), Color.white, start.x, start.y, 44, 44).rectTransform;
            CenteredLabel(tile, letter.ToString(), 25, BrownDark, TextAnchor.MiddleCenter, 0, 1, 44, 44, true);
            var rt = slot.rectTransform;
            Vector2 goal = screen.InverseTransformPoint(rt.TransformPoint(rt.rect.center));
            var mid = new Vector2((start.x + goal.x) * .5f + (start.x < goal.x ? -64 : 64), Mathf.Max(start.y, goal.y) + 36);
            var trail = Full(screen, "Stardust").gameObject.AddComponent<LineGraphic>();
            trail.raycastTarget = false;
            trail.transform.SetSiblingIndex(tile.GetSiblingIndex());
            trail.color = new Color(.5f, 1, .89f, .8f);
            var curve = new List<Vector2>(8);
            Vector2 At(float t)
            {
                float k = 1 - t;
                return start * k * k + mid * (2 * k * t) + goal * t * t;
            }
            for (float t = -delay; t < .38f; t += Time.deltaTime)
            {
                float u = Mathf.Clamp01(t / .38f);
                float progress = 1 - (1 - u) * (1 - u);
                curve.Clear();
                for (int j = 0; j < 8; j++)
                    curve.Add(At(Mathf.Max(0, progress - .024f * (7 - j))));
                trail.width = 9 * Mathf.Sin(u * Mathf.PI);
                trail.SetPoints(curve);
                tile.anchoredPosition = At(progress);
                tile.localRotation = Quaternion.Euler(0, 0, Mathf.Sign(start.x - goal.x) * 13 * Mathf.Sin(Mathf.PI * u));
                tile.localScale = Vector3.one * (1.16f - .42f * u + .21f * Mathf.Sin(u * Mathf.PI));
                yield return null;
            }
            Destroy(trail.gameObject);
            StartCoroutine(UiMotion.Trace(screen, goal, 36));
            Destroy(tile.gameObject);
            slot.sprite = Shape("green");
            var label = slot.GetComponentInChildren<Text>();
            for (float t = 0; t < 1; t += Time.deltaTime / .18f)
            {
                label.rectTransform.localScale = Vector3.one * (1 + .33f * Mathf.Sin(t * Mathf.PI));
                yield return null;
            }
            label.rectTransform.localScale = Vector3.one;
        }

        public static int Outcome(int[] thresholds, int total, int left, bool all)
        {
            if (all && total >= thresholds[2])
                return 3;
            if (left > 0)
                return -1;
            return total >= thresholds[1] ? 2 : total >= thresholds[0] ? 1 : 0;
        }

        void Finish()
        {
            if (ended)
                return;
            if (Race)
            {
                busy = false;
                if (score < limits[2] && raceTime > 0 && app.Save.Available)
                {
                    ShowProgress();
                    return;
                }
                ended = true;
                Cancel();
                bool raceWon = score >= limits[2] && app.Save.Available;
                Button(screen, "Return", Say("Haritaya dön", "Return to map"), Shape("green"), Color.white, Color.white, 90, 418, 280, 72, 22, app.ShowMap);
                app.RaceResult(raceWon, score, limits[2]);
                return;
            }
            int count = Outcome(limits, score, moves, AllDone);
            if (count < 0)
            {
                busy = false;
                ShowProgress();
                return;
            }
            ended = true;
            int used = initialMoves - moves;
            int ranked = SaveManager.RankScore(score, count, limits[2], moves);
            int basis = SaveManager.RankBase(score, count, limits[2]);
            int reward = app.Save.VictoryGold(level.id, count);
            bool won = count > 0;
            bool newIsland = won && !app.Save.IslandUnlocked && level.id == SaveManager.IslandLevel;
            bool region = level.id % 10 == 0 && app.Save.GetStars(level.id) == 0;
            if (won)
            {
                int friend = app.Save.Data.buddy;
                int before = friend < 0 ? 0 : app.Save.StageOf(friend);
                app.Save.CompleteLevel(level.id, count, score, used, moves);
                if (friend >= 0 && app.Save.StageOf(friend) > before)
                    evolved = true;
                app.Audio.PlayWin();
            }
            else
            {

                app.Audio.Cue("lose");
            }
            RefreshHud();
            if (note)
                Destroy(note.gameObject);
            var overlay = Full(screen, "Result");
            overlay.gameObject.AddComponent<Image>().color = new Color(.035f, .05f, .14f, .7f);
            var panel = Center(overlay, "Reward", 0, 0, 410, 388);
            StartCoroutine(Reveal(panel));
            int gain = app.Save.Data.dew - initialDew;
            if (companion)
            {
                var pet = BuddyFlight.Spawn(panel, app.Save, 205, -62, 115, 14);
                pet.React(won ? 1 : 0, app.Save);
            }
            if (app.Save.IslandUnlocked)
            {
                var island = Button(panel, "ResultIsland", "", Shape("lagoon"), Color.white, Cream, 15, 402, 380, 71, 16, app.ShowIsland);
                bool warming = app.Save.Data.incubating >= 0;
                var prizeIcon = HavenArt.Stamp(island.transform, newIsland || warming ? HavenArt.Egg(newIsland ? 0 : app.Save.Data.incubating) : HavenArt.Art(12), 44, 33, 84, 60);
                string titleLine = evolved ? Skies.Pet(app.Save.Data.buddy) + Say(" büyüdü!", " evolved!") : newSky >= 0 ? Skies.Name(newSky) :
                    app.Save.EggReady ? Say("Yumurtan hazır!", "Your egg is ready!") : Say("Yüzen Ada", "Sky Island");
                if (app.Save.Building(6))
                    titleLine = Say("Kuluçkahane inşaatı", "Hatchery in progress");
                else if (app.Save.EggReady)
                    titleLine = Say("Yumurta hazır!", "Egg ready!");
                else if (app.Save.Data.sites[6] == 0 && app.Save.CanBuild(6) && app.Save.Data.dew >= 3)
                    titleLine = Say("Kuluçkahaneyi kur", "Build hatchery");
                else if (warming && app.Save.WordsDone(app.Save.Data.incubating))
                    titleLine = Say("Kuluçka sürüyor", "Incubating");
                else if (warming && !evolved)
                    titleLine = Skies.Pet(app.Save.Data.incubating) + "  " + EggLabel();
                else if (!warming && app.Save.EggOpen(app.Save.NextEgg))
                    titleLine = Say("Yumurta seç", "Choose an egg");
                if (newIsland)
                {
                    titleLine = Say("Yüzen Ada açıldı!", "Sky Island unlocked!");
                    UiMotion.Float(prizeIcon.rectTransform, 4, 1.5f);
                    Craft.Shine(island.transform, 12, 6, 24);
                }
                HavenArt.Caption(island.transform, titleLine, 92, 3, 198, 32, 18, Gold);
                HavenArt.Caption(island.transform, newIsland ? Say("İlk yumurtanı gör", "Meet your first egg") : app.Save.EggReady ? Say("Şimdi çatlat", "Hatch now") : Say("Adana git", "Visit island"), 91, 32, 197, 28, 15, Cream);
                HavenArt.Mark(island.transform, 7, 308, 33, 39);
                HavenArt.Caption(island.transform, "+" + gain, 328, 13, 45, 38, 17, Cream);
            }
            var bg = panel.gameObject.AddComponent<Image>();
            bg.sprite = Shape("panel");
            bg.type = UnityEngine.UI.Image.Type.Sliced;
            string title = won ? level.id % 50 == 0 ? Say("Tur tamam!", "Lap complete!") : count == 3 ? Say("Kusursuz uçuş!", "Perfect flight!") : Say("Bölüm tamam!", "Level complete!") : Say("Hamle kalmadı", "Out of moves");
            Craft.Banner(panel, 60, -5, 290, 64);
            var heading = Label(panel, title, 25, Cream, TextAnchor.MiddleCenter, 0, 4, 410, 44, true);
            Headline(heading);
            Outline(heading, BrownDark, 2);
            bg.pixelsPerUnitMultiplier = 1.5f;
            Image(panel, "Summary", Shape("dark"), Color.white, 22, 185, 366, won && !AllDone ? 96 : 81, true);
            Label(panel, Say("Bölüm ", "Level ") + level.id + "   •   " + (won ? Say("Skor ", "Score ") + ranked : score + Say(" puan", " points")), 19, Cream, TextAnchor.MiddleCenter, 0, 67, 410, 32, true);
            if (!won)
            {
                var rescue = CenteredImage(panel, "RetryShip", UiKit.Airship(app.Save.Data.ship), Color.white, 0, 51, 104, 104);
                UiMotion.Float(rescue.rectTransform, 3, 2);
            }
            for (int i = 0; i < 3 && won; i++)
            {
                var star = Emblem.Draw(panel, "star", 100 + i * 75, i == 1 ? 103 : 118, 61);
                if (i >= count)
                    star.color = new Color(.59f, .37f, .2f, .78f);
                else
                    StartCoroutine(Award(star, i));
            }
            if (won)
            {
                Label(panel, used + Say(" hamle kullanıldı  •  ", " moves used  •  ") + moves + Say(" kaldı", " left"), 15, Cream, TextAnchor.MiddleCenter, 17, 186, 376, 25);
                Label(panel, basis + " " + SaveManager.MultiplierLabel(moves) + " = " + ranked, 19, Gold, TextAnchor.MiddleCenter, 18, 208, 374, 26, true);
                Label(panel, "+" + reward + Say(" altın", " gold") + (region ? Say("   +5 sandık yıldızı", "   +5 chest stars") : ""), 15, Cream, TextAnchor.MiddleCenter, 16, 233, 378, 25);
                if (!AllDone)
                    Label(panel, Say("3 yıldız için tüm hedefleri de bul.", "Find all targets for three stars."), 14, Gold, TextAnchor.MiddleCenter, 10, 254, 390, 25);
            }
            else
            {
                string summary = Say("İlk yıldız için ", "You need ") + (limits[0] - score) + Say(" puan daha gerekli.\nYeniden deneyebilirsin.", " more points for a star.\nTry again.");
                Label(panel, summary, 17, Cream, TextAnchor.MiddleCenter, 15, 191, 380, 65);
            }
            Button(panel, "Map", Say("HARİTA", "MAP"), Shape("nav"), Color.white, Cream, 24, 296, 170, 61, 18, app.ShowMap);
            Button(panel, "Next", won ? Say("DEVAM", "NEXT") : Say("TEKRAR", "RETRY"), Shape("green"), Color.white, Color.white, 216, 296, 170, 61, 18, () =>
            {
                if (won)
                    app.NextLevel(level.id);
                else
                    app.StartLevel(level.id);
            });
            if (won)
            {
                StartCoroutine(UiMotion.Burst(overlay, new Vector2(0, 85), 20, 230));
                StartCoroutine(UiMotion.Confetti(overlay));
            }
        }

        RectTransform note;
        IEnumerator Discovery(int id, string word)
        {
            if (note)
                Destroy(note.gameObject);
            var tray = Center(screen, "Discovery", 0, -308, 432, 74);
            note = tray;
            var shield = tray.gameObject.AddComponent<CanvasGroup>();
            shield.blocksRaycasts = false;
            Image(tray, "Card", Shape(id >= 0 ? "lagoon" : "amethyst"), Color.white, 0, 0, 432, 74, true);
            HavenArt.Stamp(tray, id >= 0 ? HavenArt.WeatherIcon(id) : id == -2 ? HavenArt.Egg(app.Save.Data.incubating) : HavenArt.Buddy(app.Save), 41, 36, 61, 61);
            string first = id == -2 ? Skies.Pet(app.Save.Data.incubating) + "  •  " + EggLabel() : id >= 0 ? word + "  •  " + Skies.Name(id) : Skies.Pet(app.Save.Data.buddy) + Say(" büyüdü!", " evolved!");
            HavenArt.Caption(tray, first, 76, 5, 340, 32, 19, Gold);
            Label(tray, id == -2 ? (app.Save.EggReady ? Say("Yumurtan hazır! Adanda çatlat.", "Egg ready! Hatch it on your island.") :
                Say("Kelimeler tamam! Kuluçka sürüyor.", "Words complete! Incubation continues.")) : id >= 0 ? Say("Adanda açıldı!   +" + app.Save.DiscoveryDew + " çiy damlası", "Unlocked on your island!   +" + app.Save.DiscoveryDew + " dew") :
                Skies.Stage(app.Save.StageOf(app.Save.Data.buddy)), 15, Cream, TextAnchor.MiddleCenter, 74, 35, 344, 29, true);
            for (float t = 0; t < 1; t += Time.unscaledDeltaTime / (id == -2 ? 1.15f : 1.9f))
            {
                if (!tray)
                    yield break;
                shield.alpha = Mathf.Clamp01(Mathf.Min(t * 9, (1 - t) * 7));
                tray.anchoredPosition = Vector2.down * (308 + 14 * (1 - shield.alpha));
                yield return null;
            }
            if (tray)
                Destroy(tray.gameObject);
        }

        IEnumerator Reveal(RectTransform panel)
        {
            for (float t = 0; t < 1; t += Time.unscaledDeltaTime / .32f)
            {
                float u = t - 1;
                panel.localScale = Vector3.one * (1 + .38f * u * u * (2.7f * u + 1.7f));
                panel.anchoredPosition = Vector2.down * (64 * u * u);
                yield return null;
            }
            panel.localScale = Vector3.one;
            panel.anchoredPosition = Vector2.zero;
        }

        IEnumerator Award(Emblem star, int index)
        {
            var rt = star.rectTransform;
            rt.pivot = Vector2.one * .5f;
            rt.anchoredPosition += new Vector2(30.5f, -30.5f);
            rt.localScale = Vector3.zero;
            yield return new WaitForSeconds(.2f + index * .18f);
            app.Audio.PlayStar(index);
            StartCoroutine(UiMotion.Trace((RectTransform)rt.parent, rt.anchoredPosition + new Vector2(-205, 194), 68));
            for (float t = 0; t < 1; t += Time.deltaTime / .24f)
            {
                rt.localScale = Vector3.one * (t + .5f * Mathf.Sin(t * Mathf.PI));
                yield return null;
            }
            rt.localScale = Vector3.one;
        }

        void OnApplicationFocus(bool focused)
        {
            if (!focused && (dragging || tapping))
                ClearPath();
        }
    }

    public sealed class PuzzleInput : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler, IInitializePotentialDragHandler
    {
        public void OnInitializePotentialDrag(PointerEventData e) => e.useDragThreshold = false;
        public PuzzleScreen owner;
#if ENABLE_INPUT_SYSTEM
        UnityEngine.InputSystem.InputAction press;
        Vector2 start;
        int startFrame=-1;
        bool priorMergeSetting;
        void OnEnable()
        {
            // Keep the mouse-down position when several samples arrive before the UI update.
            var settings=UnityEngine.InputSystem.InputSystem.settings;
            priorMergeSetting=settings.disableRedundantEventsMerging;
            settings.disableRedundantEventsMerging=true;
            press=new UnityEngine.InputSystem.InputAction(type:UnityEngine.InputSystem.InputActionType.Button,binding:"<Mouse>/leftButton");
            press.performed+=Capture;
            press.Enable();
        }
        void Capture(UnityEngine.InputSystem.InputAction.CallbackContext ctx)
        {
            start=((UnityEngine.InputSystem.Mouse)ctx.control.device).position.ReadValue();
            startFrame=Time.frameCount;
        }
        void OnDisable()
        {
            UnityEngine.InputSystem.InputSystem.settings.disableRedundantEventsMerging=priorMergeSetting;
            press?.Dispose();
            press=null;
            startFrame=-1;
        }
#endif
        public void OnPointerDown(PointerEventData e)
        {
#if ENABLE_INPUT_SYSTEM
            // A short swipe can be processed as a single UI update at the release point.
            if(startFrame==Time.frameCount && e is UnityEngine.InputSystem.UI.ExtendedPointerEventData ext &&
                ext.device is UnityEngine.InputSystem.Mouse && RectTransformUtility.RectangleContainsScreenPoint((RectTransform)transform,start))
            {
                var final=e.position;
                try { e.position=start; owner.Down(e); }
                finally { e.position=final; }
                owner.Drag(e);
                return;
            }
#endif
            owner.Down(e);
        }
        public void OnDrag(PointerEventData e) => owner.Drag(e);
        public void OnPointerUp(PointerEventData e) => owner.Up(e);
    }
}
