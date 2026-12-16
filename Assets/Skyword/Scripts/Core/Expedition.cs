using UnityEngine;
using UnityEngine.UI;
using Skyword.Screens;
using Skyword.UI;
using static Skyword.UI.UiKit;
using static Skyword.Core.GameData;

namespace Skyword.Core
{
    public partial class SkywordApp
    {
        static void Vista(Transform body, string id, float x, float y, float w, float h)
        {
            var frame = TopLeft(body, "Vista", x, y, w, h);
            frame.gameObject.AddComponent<RectMask2D>();
            var scene = LoadArt("Art/Backgrounds/" + id);
            CenteredImage(frame, "Scenery", scene, Color.white, 0, 0, w, w * scene.rect.height / scene.rect.width);
        }
        static Text Print(Transform p, string text, float x, float y, float w, float h, int size, Color ink, TextAnchor align = TextAnchor.MiddleCenter)
        {
            var label = Label(p, text, size, ink, align, x, y, w, h, true);
            label.resizeTextForBestFit = true;
            label.resizeTextMinSize = 10;
            label.resizeTextMaxSize = size;
            return label;
        }
        void Tabs(Transform p, string first, string second, bool right, System.Action<bool> next, float y = 64)
        {
            for (int i = 0; i < 2; i++)
            {
                bool b = i == 1;
                var tab = Button(p, "Tab" + i, b ? second : first, Shape(b == right ? "gold" : "well"), Color.white, b == right ? BrownDark : Cream, 16 + 196 * i, y, 192, 48, 16, () => { if (right != b) next(b); });
                var caption = tab.GetComponentInChildren<Text>();
                caption.resizeTextMinSize = 12;
                caption.resizeTextMaxSize = 17;
                caption.resizeTextForBestFit = true;
            }
        }
        public void PetInfo(int id)
        {
            int rank = Save.StageOf(id);
            var modal = ModalRoot(Skies.Pet(id), 400);
            var p = modal.Item2;
            HavenArt.Stamp(p, HavenArt.Pet(id, rank), 210, 107, 86, 84);
            Print(p, SaveManager.Skill(id, rank), 18, 151, 384, 34, 19, Gold);
            Print(p, SaveManager.SkillTip(id), 26, 187, 368, 86, 16, Cream);
            string note = id == 1 ? Say("Oklar 3. bölümde, bomba 4’te, joker 12’de açılır.", "Arrows from level 3, bombs from 4, wildcards from 12. ") :
                id == 4 ? Say("Adada otomatik çalışır. Yanına alman gerekmez.", "Always active on the island. No need to equip this pet.") :
                Say("Süreli yarışlarda dost güçleri kapalıdır.", "Pet powers are off in timed races.");
            Print(p, note, 24, 268, 372, 53, 14, CreamDark);
            ActionButton(p, Say("Anladım", "Got it"), 83, 329, 254, "green", () => CloseModal(modal.Item1));
        }

        public void PreviewLevel(int id, bool ranking = false)
        {
            if (!Save.IsUnlocked(id))
                return;
            var level = GetLevel(id);
            bool withPets = !ranking && Save.Pets > 0;
            var modal = ModalRoot(Say("Bölüm ", "Level ") + id, withPets ? 760 : 651);
            var p = modal.Item2;
            Tabs(p, Say("Hedefler", "Goals"), Say("Skor tablosu", "Scores"), ranking, b => PreviewLevel(id, b));
            if (!ranking)
            {
                Vista(p, GetBiome(id).puzzleBgKey, 20, 127, 380, 136);
                var shade = Image(p, "Shade", null, new Color(.025f, .08f, .16f, .5f), 20, 127, 380, 136);
                Print(p, Say("Hedef kelimeler", "Target words"), 26, 129, 368, 32, 20, Gold);
                var goals = GetWords(level);
                float gap = 8, span = Mathf.Min(155, (364 - gap * (goals.Length - 1)) / goals.Length);
                for (int j = 0; j < goals.Length; j++)
                {
                    float x = 210 - (span + gap) * goals.Length / 2 + gap / 2 + j * (span + gap);
                    var chip = Image(p, "Target", Shape("chip"), Color.white, x, 163, span, 42, true);
                    Print(chip.transform, goals[j], 3, 0, span - 6, 37, 20, BrownDark);
                    chip.StartCoroutine(UiMotion.Open(chip.rectTransform));
                }
                Print(p, Say("Tahtada komşu harfleri sırayla birleştir.", "Link adjacent letters in order on the board."), 26, 207, 368, 26, 16, Cream);
                var movesLabel = Print(p, "", 24, 230, 372, 28, 15, Gold);
                void UpdateMoves() => movesLabel.text = GetBiome(id).GetName(Lang) + "   •   " + (level.moves + Save.ExtraMoves(id, false)) + Say(" hamle", " moves");
                UpdateMoves();
                for (int i = 0; i < 3; i++)
                {
                    int y = 278 + i * 68;
                    Image(p, "Goal", Shape("well"), Color.white, 20, y, 380, 61, true);
                    for (int j = 0; j <= i; j++)
                        Emblem.Draw(p, "star", 45 + j * 29, y + 15, 31);
                    Print(p, level.starThresholds[i] + Say(" puan", " points"), 143, y + (i == 2 ? 2 : 12), 227, 34, 19, Cream);
                    if (i == 2)
                        Print(p, Say("+ tüm hedef kelimeler", "+ all target words"), 141, y + 31, 229, 23, 14, Gold);
                }
                if (!Save.IslandUnlocked && id == SaveManager.IslandLevel)
                    Print(p, Say("Zafer ödülü  •  Yüzen Ada", "Win to unlock Sky Island"), 25, 477, 370, 39, 17, Gold);
                else
                    Print(p, Save.Data.rankedBest[id] > 0 ? Say("En iyi skor  ", "Best score  ") + Save.Data.rankedBest[id] :
                    Save.Data.best[id] > 0 ? Say("Önceki puan  ", "Previous points  ") + Save.Data.best[id] : Say("İlk skorunu yap!", "Set your first score!"), 25, 477, 370, 39, 17, Gold);
                if (withPets)
                {
                    var team = new Image[6];
                    var desc = Print(p, "", 19, 606, 382, 44, 16, Cream);
                    void ShowPick()
                    {
                        int selected = Save.Data.buddy;
                        for (int j = 0; j < 6; j++)
                            team[j].sprite = Shape(j == selected ? "gold" : "well");
                        desc.text = selected < 0 ? Say("Dostunu seç", "Choose a companion") : Skies.Pet(selected) + "  •  " + Save.CompanionLabel(selected, id);
                        UpdateMoves();
                    }
                    Print(p, Say("Yol arkadaşını seç", "Choose your companion"), 30, 513, 360, 28, 16, Gold);
                    for (int i = 0; i < 6; i++)
                    {
                        int pet = i;
                        bool owned = Save.HasPet(i);
                        var b = Button(p, "PickBuddy" + i, "", Shape("well"), Color.white, Cream, 22 + i * 63, 544, 60, 60, 15, () =>
                        {
                            if (!owned)
                            {
                                Toast(Save.HasEgg(pet) ? Say("Yumurtan adada. Kuluçkahaneye git.", "Your egg is on the island. Visit the hatchery.") : Say("Bu yumurta sandıklardan çıkabilir.", "Find this egg in chests."));
                                return;
                            }
                            if (Save.ChoosePet(pet))
                            {
                                ShowPick();
                                Audio.Cue("ready");
                            }
                        });
                        team[i] = b.GetComponent<Image>();
                        var icon = HavenArt.Stamp(b.transform, HavenArt.Pet(i, Save.StageOf(i)), 30, 30, 53, 53);
                        if (!owned)
                        {
                            icon.color = Craft.LockedTint;
                            Craft.Icon(b.transform, "padlock", 34, 32, 22);
                        }
                    }
                    ShowPick();
                }
            }
            else
            {
                Print(p, Say("Pilot", "Pilot"), 74, 122, 128, 34, 16, Gold);
                Print(p, Say("Hamle", "Moves"), 211, 122, 65, 34, 16, Gold);
                Print(p, Say("Skor", "Score"), 275, 122, 103, 34, 16, Gold);
                string[] names = { "Piko", "Mira", "Luna", Pilot };
                string[] faces = { "cat", "fox", "owl", Save.Data.avatar };
                string[] labels = { Say("Kolay", "Easy"), Say("Orta", "Medium"), Say("Zor", "Hard") };
                int goal = level.starThresholds[2], budget = level.moves;
                int hard = Mathf.Clamp(Mathf.CeilToInt(goal / 1400f), 2, budget - 2);
                int[] used = { budget, (budget + hard) / 2, hard, Save.Data.rankedMoves[id] };
                int[] scores ={level.starThresholds[1],SaveManager.RankScore(goal,3,goal,budget-used[1]),
                    SaveManager.RankScore(goal,3,goal,budget-hard),Save.Data.rankedBest[id]};
                int[] order = { 0, 1, 2, 3 };
                System.Array.Sort(order, (a, b) =>
                {
                    int diff = scores[b].CompareTo(scores[a]);
                    if (diff != 0)
                        return diff;
                    diff = used[a].CompareTo(used[b]);
                    return diff != 0 ? diff : b.CompareTo(a);
                });
                for (int i = 0; i < order.Length; i++)
                {
                    int j = order[i], y = 159 + i * 75;
                    bool me = j == 3;
                    var row = me ? Button(p, "Score0", "", Shape("blue"), Color.white, Cream, 20, y, 380, 70, 16, () => PilotCard(id)).transform :
                        Image(p, "Bot" + j, Shape("well"), Color.white, 20, y, 380, 70, true).transform;
                    Print(row, scores[j] > 0 ? "#" + (i + 1) : "—", 3, 5, 41, 56, 17, Gold);
                    AvatarCircle(row, faces[j], 44, 9, 47);
                    Print(row, names[j], 98, 5, 104, 31, 18, Cream, TextAnchor.MiddleLeft);
                    Print(row, me ? Say("SEN", "YOU") : "BOT · " + labels[j], 98, 34, 106, 23, 13, me ? Color.white : Gold, TextAnchor.MiddleLeft);
                    Print(row, used[j] > 0 ? used[j].ToString() : "—", 191, 6, 65, 53, 19, Cream);
                    Print(row, scores[j] > 0 ? scores[j].ToString() : "—", 257, 6, 97, 53, 20, Color.white);
                    if (me)
                        Print(row, "›", 349, 5, 25, 52, 23, Gold);
                }
                Print(p, Say("Kalan her hamle skora +%10 ekler.", "Each unused move adds 10% to your score."), 15, 460, 390, 31, 17, Gold);
                Print(p, Say("Çarpan en fazla " + goal + " puana uygulanır.", "The multiplier applies to up to " + goal + " points."), 15, 491, 390, 28, 15, Cream);
                Print(p, Save.Data.rankedBest[id] == 0 && Save.Data.best[id] > 0 ?
                    Say("Eski puan: ", "Previous points: ") + Save.Data.best[id] + Say("  •  Sıralama için tekrar oyna.", "  •  Replay to rank.") :
                    Say("Pilot kartını açmak için kendi satırına dokun.", "Tap your row to open your pilot card."), 20, 522, 380, 28, 13, CreamDark);
            }
            Button(p, "Launch", Say("OYNA", "PLAY"), Shape("cta"), Color.white, Color.white, 70, withPets ? 670 : 563, 280, 67, 25, () =>
            {
                CloseModal(modal.Item1);
                if (activeScreen.TryGetComponent<MapScreen>(out var map))
                    map.Depart(id);
                else
                    StartLevel(id);
            });
        }
        string Pilot => Save.Data.profileName == "Kaptan" ? Say("Kaptan", "Captain") : Save.Data.profileName;
        void PilotCard(int id)
        {
            var p = ModalRoot(Say("Pilot kartı", "Pilot card"), 571).Item2;
            Vista(p, Save.Data.backdrop, 18, 64, 384, 328);
            var vessel = CenteredImage(p, "Showcase", Airship(Save.Data.ship), Color.white, 0, 66, 300, 300);
            UiMotion.Float(vessel.rectTransform, 5, 1.5f);
            AvatarCircle(p, Save.Data.avatar, 24, 345, 108);
            Print(p, Pilot, 136, 398, 260, 32, 20, Cream);
            Print(p, Save.TotalStars + Say(" yıldız   •   Bölüm ", " stars   •   Level ") + Save.Data.currentLevel, 133, 433, 263, 29, 16, Gold);
            ActionButton(p, Say("Skorlar", "Scores"), 20, 488, 179, "nav", () => PreviewLevel(id, true));
            ActionButton(p, Say("Arka plan", "Backdrop"), 212, 488, 187, "blue", () => Profile(2));
        }

        public void OpenQuests() => Quests(false);
        void Quests(bool week)
        {
            Save.Refresh();
            var p = ModalRoot(Say("Görevler", "Quests"), 772).Item2;
            Tabs(p, Say("Günlük", "Daily"), Say("Haftalık", "Weekly"), week, Quests);
            var data = Save.Data;
            var goals = week ? SaveManager.WeeklyGoals : SaveManager.Goals;
            var tasks = week ? new[]{
                Say("100 kalkan veya zincir kır","Break 100 shields or chains"),
                Say("Rüzgârı 20 kez etkinleştir","Activate wind 20 times"),
                Say("Bölümlerde 75 yeni yıldız kazan","Earn 75 new level stars"),
                Say("Kazandığın bölümlerde 250.000 puan topla","Score 250,000 points in won levels"),
                Say("5 farklı günde bölüm bitir","Win a level on 5 different days")
            } : new[]{
                Say("25 kelime kur","Make 25 words"),Say("5+ harfli 4 kelime kur","Make 4 words of 5+ letters"),
                Say("5 bölüm tamamla","Win 5 levels"),Say("12 hedef kelime bul","Find 12 target words"),
                Say("Kelimelerle 15.000 puan topla","Score 15,000 from words")
            };
            int complete = Save.Completed(week);
            bool rewarded = week ? data.weekBonus : data.dayBonus;
            var banner = Image(p, "QuestPrize", Shape(rewarded ? "lagoon" : "sapphire"), Color.white, 15, 127, 390, 102, true).transform;
            Emblem.Draw(banner, "gem", 17, 18, 48);
            Print(banner, "+" + (week ? SaveManager.WeeklyBonus : SaveManager.DailyBonus), 9, 61, 65, 27, 19, Color.white);
            Print(banner, rewarded ? Say("Elmaslar hesabında!", "Diamonds received!") : Say("5 görevi tamamla", "Complete all 5 quests"), 84, 10, 277, 35, 20, Cream, TextAnchor.MiddleLeft);
            for (int i = 0; i < 5; i++)
                Image(banner, "Step", Shape(i < complete ? "gold" : "panel_dark"), Color.white, 85 + i * 57, 51, 53, 16, true);
            Print(banner, week ? Say("Pazartesi 00.00’da yenilenir", "Resets Monday at midnight") : Say("Gece yarısı yenilenir", "Resets at midnight"), 85, 68, 286, 24, 13, Cream, TextAnchor.MiddleLeft);
            for (int i = 0; i < goals.Length; i++)
            {
                int slot = i, goal = goals[i], amount = Mathf.Min(goal, (week ? data.weekly : data.daily)[i]);
                int coins = (week ? SaveManager.WeeklyGold : SaveManager.QuestGold)[i];
                bool used = ((week ? data.weekClaim : data.claimed) & (1 << i)) != 0;
                var card = Image(p, "Task", Shape("well"), Color.white, 14, 238 + i * 101, 392, 95, true).transform;
                Print(card, tasks[i], 14, 4, 246, 39, 16, Cream, TextAnchor.MiddleLeft);
                Progress(card, "Track", 15, 47, 231, amount / (float)goal);
                Print(card, amount + " / " + goal, 16, 62, 231, 25, 14, Gold, TextAnchor.MiddleLeft);
                var b = Button(card, "Claim" + i, used ? Say("Alındı", "Claimed") : amount == goal ? Say("Al", "Claim") : "", Shape(used ? "dark" : amount == goal ? "green" : "nav"), Color.white, Cream, 260, 20, 118, 55, 16, () =>
                {
                    if (Save.Claim(slot, week))
                    {
                        Audio.Cue("coin");
                        RefreshStats();
                        Quests(week);
                    }
                    else
                        Toast(used ? Say("Bu ödülü aldın.", "Already claimed.") : Say("Önce görevi tamamla.", "Finish the quest first."));
                });
                if (!used)
                {
                    if (amount == goal)
                        b.GetComponentInChildren<Text>().text = "";
                    Emblem.Draw(b.transform, "coin", 12, 11, 26);
                    Print(b.transform, "+" + coins, 38, 5, 71, 37, 17, Color.white);
                }
            }
        }
    }
}
