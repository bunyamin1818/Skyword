using UnityEngine;
using UnityEngine.UI;
using Skyword.UI;
using Skyword.Screens;
using static Skyword.Core.GameData;
using static Skyword.Core.SaveManager;
using static Skyword.UI.UiKit;

namespace Skyword.Core
{
    public partial class SkywordApp
    {
        static string BoxTitle(int b) => b == 0 ? Say("Bronz", "Bronze") : b == 1 ? Say("Gümüş", "Silver") : Say("Altın", "Gold");
        static string BoxSkin(int b) => b == 0 ? "lagoon" : b == 1 ? "sapphire" : "amethyst";
        static Sprite BoxArt(int b) => LoadArt("Art/Sprites/chest_" + (b == 0 ? "bronze" : b == 1 ? "silver" : "gold"));
        static string OddsText(int n)
        {
            var value = (n / 100f).ToString("0.##", System.Globalization.CultureInfo.InvariantCulture);
            return English ? value + "%" : "%" + value.Replace('.', ',');
        }
        static void ShopHeading(Transform p, string text, float y)
        {
            foreach (int x in new[] { 18, 320 })
                Image(p, "Trim", Shape("gold"), Color.white, x, y + 17, 82, 5, true);
            var t = Print(p, text, 99, y, 222, 39, 21, Gold);
            Outline(t, BrownDark, 1.4f);
        }
        static void ToolFace(Transform p, int k, float x, float y, float size, bool locked, string number)
        {
            var face = Craft.Icon(p, PuzzleScreen.Icons[k], x, y, size);
            if (locked)
            {
                face.color = Craft.LockedTint;
                Craft.Icon(p, "padlock", x + .647f * size, y - .017f * size, .342f * size);
            }
            else
            {
                float d = .39f * size;
                var count = Image(p, "Qty", Circle(Hex("#173052"), Hex("#FFDF89"), 7), Color.white, x + .613f * size, y - .02f * size, d, d);
                Print(count.transform, number, 0, 0, d, d - 1, 14, Cream);
            }
        }
        public void OpenMarket()
        {
            var p = ModalRoot(Say("Gök Pazarı", "Sky Market"), 817).Item2;
            var bar = Image(p, "Wallet", Shape("panel_dark"), Color.white, 16, 59, 388, 50, true).transform;
            Emblem.Draw(bar, "coin", 44, 8, 32);
            Print(bar, Save.Data.gold.ToString(), 80, 1, 91, 45, 18, Gold);
            Emblem.Draw(bar, "gem", 214, 7, 34);
            Print(bar, Save.Data.crystals.ToString(), 247, 1, 103, 45, 18, Color.white);
            ShopHeading(p, Say("Özel güçler", "Special tools"), 112);
            for (int j = 0; j < 4; j++)
            {
                int k = PuzzleScreen.Order[j], cost = PackCost(k);
                int at = Levels.boosterUnlockLevels[k].unlockLevel;
                bool locked = Save.Data.currentLevel < at;
                string name = PuzzleScreen.Names[k];
                var item = Button(p, "Offer" + k, "", Shape("well"), Color.white, Cream, 15 + j * 99, 153, 93, 154, 15, () =>
                {
                    if (locked)
                    {
                        Toast(Say(at + ". bölümde açılır.", "Unlocks at level " + at + "."));
                        return;
                    }
                    if (Save.Data.gold < cost)
                    {
                        Toast(Say("Yeterli altın yok.", "Not enough gold."));
                        return;
                    }
                    Confirm(name, Say(cost + " altına 3 adet " + name + " almak ister misin?", "Buy 3 × " + name + " for " + cost + " gold?"), Say("Satın al", "Buy"), () =>
                    {
                        if (!Save.BuyToolPack(k))
                            return;
                        Audio.Cue("coin");
                        OpenMarket();
                        Toast(name + "  +3");
                    });
                }).transform;
                Print(item, name, 2, 4, 89, 26, 15, Cream);
                ToolFace(item, k, 12, 34, 69, locked, "×3");
                var price = Image(item, "Price", Shape(locked ? "nav" : "green"), Color.white, 6, 110, 81, 36, true).transform;
                if (!locked)
                    Emblem.Draw(price, "coin", 8, 6, 22);
                Print(price, locked ? Say("Bölüm ", "Level ") + at : "    " + cost, 1, 0, 79, 33, locked ? 13 : 16, Color.white);
            }
            var hero = Image(p, "Mythic", Shape("gold"), Color.white, 15, 318, 390, 139, true).transform;
            var window = Image(hero, "Window", Shape("well"), Color.white, 4, 4, 382, 129, true);
            window.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            Vista(window.transform, Prizes[32], 0, 0, 382, 129);
            Image(window.transform, "Shadow", null, new Color(.12f, .03f, .26f, .42f), 0, 0, 382, 129);
            var shipArt = CenteredImage(window.transform, "Prism", Airship(Prizes[24]), Color.white, 85, 2, 211, 123);
            UiMotion.Float(shipArt.rectTransform, 2.5f, 1.6f);
            AvatarCircle(window.transform, Prizes[16], 153, 56, 66);
            var heading = Print(window.transform, Say("Mitik ödüller", "Mythical prizes"), 10, 10, 190, 33, 21, Gold, TextAnchor.MiddleLeft);
            Outline(heading, BrownDark, 1.6f);
            var sub = Print(window.transform, Say("30 özel parça", "30 exclusive items"), 11, 42, 157, 24, 15, Color.white, TextAnchor.MiddleLeft);
            Outline(sub, BrownDark, 1);
            Button(hero, "ShowPool", Say("Tüm ödüller", "All rewards"), Shape("blue"), Color.white, Cream, 13, 81, 133, 44, 14, () => Pool(0));
            ShopHeading(p, Say("Sandıklar", "Chests"), 462);
            for (int j = 0; j < 3; j++)
            {
                int b = j;
                var card = Button(p, "Box" + b, "", Shape(BoxSkin(b)), Color.white, Cream, 14 + b * 132, 505, 127, 240, 17, () => ChestDetails(b)).transform;
                var heading2 = Print(card, BoxTitle(b), 5, 6, 117, 33, 19, Color.white);
                Outline(heading2, Hex("#201543"), 1.1f);
                var chest = CenteredImage(card, "Treasure", BoxArt(b), Color.white, 0, 42, 111, 84);
                UiMotion.Float(chest.rectTransform, 2.2f, 1.55f + .15f * b);
                Craft.Shine(card, 93, 38, 18);
                Print(card, MinItems[b] + "–" + MaxItems[b] + Say(" güç", " tools"), 4, 121, 119, 32, 16, Gold);
                Print(card, OddsText(Save.TotalChance(b)) + Say(" özel", " special"), 3, 150, 121, 26, 14, Color.white);
                var price = Image(card, "Cost", Shape("green"), Color.white, 8, 183, 111, 46, true).transform;
                Emblem.Draw(price, "gem", 16, 8, 28);
                Print(price, Prices[b].ToString(), 42, 1, 56, 39, 20, Color.white);
            }
            Print(p, Say("İçeriği ve olasılıkları görmek için sandığa dokun.", "Tap a chest to see its contents and odds."), 18, 750, 384, 39, 14, Cream);
        }
        void Pool(int page)
        {
            var p = ModalRoot(Say("Sandık ödülleri", "Chest rewards"), 814).Item2;
            Print(p, Say("Her sandıktan bu ödüller çıkabilir.", "All three chests can drop these rewards."), 15, 58, 390, 33, 16, Gold);
            for (int j = 0; j < 3; j++)
            {
                int tab = j;
                Button(p, "Pool" + j, KindName(j), Shape(page == j ? "gold" : "well"), Color.white, page == j ? BrownDark : Cream, 14 + j * 132, 99, 128, 50, 15, () => Pool(tab));
            }
            int n = 0;
            for (int r = 4; r >= 0; r--)
                for (int j = 0; j < Prizes.Length; j++)
                {
                    int i = j;
                    if (Kind(i) != page || Rarity[i] != r)
                        continue;
                    var t = Image(p, "Reward" + i, Shape(r >= 3 ? "amethyst" : r == 2 ? "sapphire" : "well"), Color.white, 15 + n % 2 * 197, 161 + n / 2 * 113, 193, 107, true).transform;
                    ShowPrize(t, i, 7, 11, 81, 80);
                    Print(t, PrizeName(i), 90, 10, 96, 41, 15, Color.white);
                    Print(t, Tier(i), 89, 49, 97, 23, 14, RarityColor(i));
                    if (Save.Owned(i))
                        Print(t, Say("Sende", "Owned"), 89, 73, 97, 21, 12, Gold);
                    n++;
                }
            ActionButton(p, Say("Markete dön", "Back to shop"), 80, 737, 260, "green", OpenMarket);
        }
        void EggPool(int box)
        {
            var p = ModalRoot(Say("Dost yumurtaları", "Companion eggs"), 774).Item2;
            Print(p, (box < 0 ? Say("Yıldız", "Star") : BoxTitle(box)) + Say(" sandığı  •  Yumurta ", " chest  •  Egg ") + OddsText(Save.EggChance(box)), 18, 59, 384, 38, 19, Gold);
            Print(p, Say("Yumurta çıkarsa hangi dost gelir?", "If an egg drops, which friend will you get?"), 15, 98, 390, 34, 16, Cream);
            int sum = Save.EggPoolWeight;
            for (int id = 1; id < 6; id++)
            {
                int weight = Save.EggWeight(id);
                var row = Image(p, "Egg" + id, Shape(id == 5 ? "amethyst" : id == 4 ? "sapphire" : "well"), Color.white, 17, 138 + (id - 1) * 96, 386, 91, true).transform;
                HavenArt.EggIcon(row, id, 50, 44, 83);
                Print(row, Skies.Pet(id), 103, 9, 156, 37, 21, Color.white, TextAnchor.MiddleLeft);
                Print(row, EggTier(id), 103, 45, 156, 32, 16, EggColor(id), TextAnchor.MiddleLeft);
                string share = weight == 0 ? Say("Sende", "Owned") : OddsText(Mathf.RoundToInt(10000f * weight / sum));
                Print(row, share, 253, 19, 115, 49, 21, weight == 0 ? CreamDark : Gold, TextAnchor.MiddleRight);
            }
            Print(p, Say("Aynı yumurta tekrar çıkmaz. Kabukla kazanılan yumurtalarda da bu oranlar geçerli.", "No duplicate eggs. Guaranteed eggs use these same odds."), 20, 622, 380, 60, 15, Cream);
            ActionButton(p, Say("Sandığa dön", "Back to chest"), 75, 691, 270, "green", () => { if (box < 0) OpenChest(); else ChestDetails(box); });
        }
        void EggMeter(Transform parent, int box, int y)
        {
            int chance = Save.EggChance(box);
            var strip = Image(parent, "EggMeter", Shape("well"), Color.white, 17, y, 386, 70, true).transform;
            if (chance > 0)
            {
                var info = Button(strip, "EggOdds", "", Shape("blue"), Color.white, Cream, 5, 4, 62, 62, 16, () => EggPool(box));
                HavenArt.EggIcon(info.transform, Save.EggForRoll(0), 29, 26, 44);
                Print(info.transform, Say("Oranlar", "Odds"), 0, 38, 62, 21, 12, Cream);
            }
            else
                HavenArt.Mark(strip, 6, 36, 34, 56);
            string label = !Save.IslandUnlocked ? Say("Yumurta için 10. bölümü geç", "Beat level 10 to unlock eggs") :
                chance == 0 ? Say("Tüm yumurtalar sende", "All eggs collected") :
                chance == 10000 ? Say("Bu sandıkta yumurta garanti!", "Guaranteed egg in this chest!") :
                Say("Yumurta ", "Egg ") + OddsText(chance) + Say(" • Yoksa +", " • Or +") + Save.ShellGain(box) + Say(" kabuk", " shells");
            Print(strip, label, 69, chance > 0 ? 3 : 17, 310, 32, 16, Gold);
            if (chance == 0)
                return;
            Progress(strip, "ShellProgress", 75, 45, 113, Save.Data.shellPoints / (float)ShellGoal);
            Print(strip, Save.Data.shellPoints + Say("/100  •  Garantili yumurta", "/100  •  Egg guarantee"), 191, 33, 190, 29, 13, Cream);
        }
        void ChestDetails(int b)
        {
            var p = ModalRoot(BoxTitle(b) + Say(" Sandık", " Chest"), 804).Item2;
            var stage = Image(p, "Stage", Shape(BoxSkin(b)), Color.white, 16, 66, 388, 158, true).transform;
            var lid = CenteredImage(stage, "Chest", BoxArt(b), Color.white, -105, 1, 151, 122);
            UiMotion.Float(lid.rectTransform, 3, 1.7f);
            Print(stage, MinItems[b] + "–" + MaxItems[b] + Say(" güçlendirici", " boosters"), 167, 21, 207, 36, 19, Gold);
            Print(stage, Say("Özel eşya şansı", "Special item chance"), 168, 58, 206, 29, 16, Cream);
            Print(stage, OddsText(Save.TotalChance(b)), 166, 88, 209, 46, 29, Color.white);
            for (int r = 0; r < 5; r++)
            {
                int k = 4 - r;
                var row = Image(p, "Odds" + k, Shape("well"), Color.white, 17, 235 + r * 55, 386, 51, true).transform;
                Emblem.Draw(row, "star", 9, 10, 27).color = RankColor(k);
                Print(row, RankName(k), 44, 1, 134, 46, 16, RankColor(k), TextAnchor.MiddleLeft);
                Print(row, Save.RemainingRank(k) + Say(" kaldı", " left"), 174, 2, 85, 44, 14, Cream);
                Print(row, OddsText(Save.Chance(b, k)), 265, 1, 107, 46, 17, Color.white, TextAnchor.MiddleRight);
            }
            Print(p, Say("Güçler garantili. En fazla bir özel eşya çıkar. Aynı nadirlikte kalan parçaların şansı eşittir. Kazandığın parça tekrar çıkmaz.", "Boosters guaranteed. Up to one cosmetic. Unowned items of the same rarity have equal odds. No duplicates."), 21, 512, 378, 78, 15, Cream);
            EggMeter(p, b, 591);
            Print(p, Say("Bakiyen  •  ", "Balance  •  ") + Save.Data.crystals + Say(" elmas", " diamonds"), 20, 667, 380, 34, 16, Gold);
            ActionButton(p, Say("Geri", "Back"), 17, 722, 130, "nav", OpenMarket);
            var open = Button(p, "OpenBox", Say("Aç     ", "Open     ") + Prices[b], Shape("green"), Color.white, Color.white, 157, 715, 246, 63, 21, () =>
            {
                if (!p || !p.gameObject.activeInHierarchy)
                    return;
                var loot = Save.OpenMarketChest(b);
                if (loot == null)
                {
                    Toast(Say("Yeterli elmas yok.", "Not enough diamonds."));
                    return;
                }
                RefreshStats();
                RevealLoot(loot, b);
            });
            Emblem.Draw(open.transform, "gem", 25, 13, 32);
        }
        void RevealLoot(Loot loot, int box)
        {
            if (activeScreen && activeScreen.TryGetComponent<HavenScreen>(out var haven))
                haven.RefreshChestRewards();
            bool special = loot.prize >= 0;
            int height = (special ? 639 : 498) + (loot.egg >= 0 ? 101 : loot.shells > 0 ? 50 : 0);
            var modal = ModalRoot(Say("Ödüllerin", "Your rewards"), height);
            var p = modal.Item2;
            Audio.Cue("chest");
            var stage = Image(p, "Stage", Shape(special ? "amethyst" : "sapphire"), Color.white, 17, 69, 386, 196, true).transform;
            if (special)
            {
                int i = loot.prize;
                ShowPrize(stage, i, 12, 7, 362, 130);
                Print(stage, PrizeName(i) + "  •  " + Tier(i), 4, 143, 378, 42, 19, RarityColor(i));
            }
            else
            {
                var boxImage = CenteredImage(stage, "Chest", BoxArt(box < 0 ? 2 : box), Color.white, 0, 22, 177, 125);
                UiMotion.Float(boxImage.rectTransform, 3, 1.4f);
                Print(stage, box < 0 ? "+" + loot.diamonds + Say(" elmas", " diamonds") : "+" + loot.total + Say(" güçlendirici", " boosters"), 10, 140, 366, 44, 22, Gold);
            }
            int count = 0;
            foreach (int q in loot.items)
            if (q > 0)
                count++;
            int col = 0;
            foreach (var k in PuzzleScreen.Order)
            {
                if (loot.items[k] == 0)
                    continue;
                float x = 210 - count * 39 + col++ * 78;
                ToolFace(p, k, x + 6, 289, 65, Save.Data.currentLevel < Levels.boosterUnlockLevels[k].unlockLevel, "+" + loot.items[k]);
                Print(p, PuzzleScreen.Names[k] + " ×" + loot.items[k], x, 358, 78, 29, 13, Cream);
            }
            if (special)
            {
                Print(p, Say("Yeni eşyan profiline eklendi.", "Your new item is in your profile."), 17, 400, 386, 36, 16, Gold);
                ActionButton(p, Say("Hemen kullan", "Equip now"), 62, 453, 296, "green", () =>
                {
                    Save.Wear(loot.prize);
                    Audio.Cue("swap");
                    PrizePage(loot.prize);
                });
            }
            int y = special ? 528 : 390;
            if (loot.egg >= 0)
            {
                var gift = Image(p, "NewEgg", Shape("lagoon"), Color.white, 17, y, 386, 98, true).transform;
                var egg = HavenArt.EggIcon(gift, loot.egg, 50, 46, 86);
                UiMotion.Float(egg.rectTransform, 4, 2);
                Craft.Shine(gift, 12, 6, 23);
                Print(gift, Skies.Pet(loot.egg) + Say(" yumurtası!", " egg!"), 95, 9, 278, 38, 22, Gold);
                Print(gift, EggTier(loot.egg) + Say("  •  Dostlar", "  •  Friends"), 95, 47, 278, 33, 17, EggColor(loot.egg));
            }
            else if (loot.shells > 0)
            {
                Print(p, "+" + loot.shells + Say(" kabuk  •  Yumurta ", " shells  •  Egg ") + Save.Data.shellPoints + "/100", 19, y, 382, 43, 17, Gold);
            }
            ActionButton(p, Say("Tamam", "Done"), 80, height - 83, 260, special ? "nav" : "green", () => { if (box < 0) CloseModal(modal.Item1); else OpenMarket(); });
            StartCoroutine(UiMotion.Confetti(p));
        }
    }
}
