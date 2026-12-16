using UnityEngine;
using UnityEngine.UI;
using Skyword.UI;
using static Skyword.Core.GameData;
using static Skyword.Core.SaveManager;
using static Skyword.UI.UiKit;

namespace Skyword.Core
{
    public partial class SkywordApp
    {
        // Negative prices are reserved for earned items. Their source is the prize ID.
        void Profile(int tab, int page = 0)
        {
            var p = ModalRoot(Say("Profil", "Profile"), 810).Item2;
            var panel = Full(p, "Outfit");
            void Redraw(int category, int number)
            {
                panel.gameObject.SetActive(false);
                Destroy(panel.gameObject);
                panel = Full(p, "Outfit");
                DrawProfile(panel, category, number, Redraw);
            }
            DrawProfile(panel, tab, page, Redraw);
        }

        void DrawProfile(RectTransform p, int tab, int page, System.Action<int, int> draw)
        {
            var player = Save.Data;
            var sample = Image(p, "Frame", Shape("gold"), Color.white, 15, 59, 390, 163, true).transform;
            var glass = Image(sample, "Window", Shape("well"), Color.white, 4, 4, 382, 154, true);
            glass.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            Vista(glass.transform, player.backdrop, 0, 0, 382, 154);
            var flagship = CenteredImage(sample, "Flagship", Airship(player.ship), Color.white, 92, 3, 197, 156);
            UiMotion.Float(flagship.rectTransform, 3, 1.4f);
            Image(sample, "Shade", Shape("dark"), new Color(1, 1, 1, .89f), 10, 38, 185, 89, true);
            AvatarCircle(sample, player.avatar, 14, 44, 75);
            Print(sample, Pilot, 90, 43, 99, 29, 17, Cream, TextAnchor.MiddleLeft);
            Print(sample, Say("Bölüm ", "Level ") + player.currentLevel, 90, 70, 99, 24, 14, Gold, TextAnchor.MiddleLeft);
            Emblem.Draw(sample, "gem", 91, 97, 21);
            Print(sample, player.crystals.ToString(), 117, 94, 70, 25, 15, Color.white, TextAnchor.MiddleLeft);
            string[] tabs = { Say("Profil resmi", "Portrait"), Say("Gemi", "Airship"), Say("Arka plan", "Backdrop") };
            for (int j = 0; j < 3; j++)
            {
                int next = j;
                Button(p, "ProfileTab" + j, tabs[j], Shape(tab == j ? "gold" : "well"), Color.white, tab == j ? BrownDark : Cream, 14 + j * 132, 231, 128, 53, 16, () => { if (tab != next) draw(next, 0); });
            }
            string[] ships ={"airship","airship_emerald","airship_courier","airship_desert","airship_glacier","airship_royal",

                "airship_clockwork","airship_crystal","airship_storm","airship_sunset","airship_aurora","airship_phoenix","airship_flagship"};

            string[] names ={Say("Klasik Zeplin","Classic Airship"),Say("Zümrüt Kâşif","Emerald Scout"),Say("Posta Balonu","Mail Balloon"),Say("Çöl Rüzgârı","Desert Wind"),Say("Buzul Gemisi","Glacier Ship"),Say("Kraliyet Kalyonu","Royal Galleon"),

                Say("Pirinç Çarklı","Brass Cogs"),Say("Kristal Gemisi","Crystal Ship"),Say("Fırtına Kruvazörü","Storm Cruiser"),Say("Gün Batımı Yatı","Sunset Yacht"),Say("Kutup Yıldızı","Polar Star"),Say("Anka","Phoenix"),Say("Gök Amiral Gemisi","Sky Flagship")};

            int[] prices = { 0, 15, 20, 30, 45, 55, 65, 85, 100, 115, 150, 175, 200 };

            var list = new System.Collections.Generic.List<(string key, string title, int price, int prize)>();
            if (tab == 0)
            {
                var titles = ProfileAvatarNames;
                for (int n = 0; n < ProfileAvatars.Length; n++)
                    list.Add((ProfileAvatars[n], titles[n], ProfileAvatarPrices[n], -1));
            }
            else if (tab == 1)
            {
                for (int n = 0; n < ships.Length; n++)
                    list.Add((ships[n], names[n], prices[n], -1));
            }
            else
            for (int n = 0; n < 6; n++)
            {
                var biome = GetBiome(1 + Mathf.Max(0, n - 1) * 10);
                list.Add((n == 0 ? "menu_sky" : biome.puzzleBgKey, n == 0 ? Say("Gün doğumu", "Sunrise") : biome.GetName(Lang), n * 7, -1));
            }
            int insert = tab == 0 ? 5 : 3;
            for (int k = 0; k < Prizes.Length; k++)
                if (Kind(k) == tab)
                    list.Insert(insert++, (Prizes[k], PrizeName(k), -1, k));
            int cols = tab == 0 ? 4 : 3, perPage = cols * 3, pages = (list.Count + perPage - 1) / perPage;
            page = Mathf.Clamp(page, 0, pages - 1);
            var equipped = tab == 0 ? player.avatar : tab == 1 ? player.ship : player.backdrop;
            var ownedKeys = tab == 0 ? player.ownedAvatars : tab == 1 ? player.fleet : player.skies;
            float step = 396f / cols, w = step - 6;
            var shelf = TopLeft(p, "Styles", 12, 291, 396, 447);
            for (int j = 0; j < perPage && page * perPage + j < list.Count; j++)
            {
                var item = list[page * perPage + j];
                bool selected = item.key == equipped;
                bool owned = item.price == 0 || System.Array.IndexOf(ownedKeys, item.key) >= 0;
                bool special = item.prize >= 0;
                int pet = tab == 0 ? SaveManager.PortraitPet(item.key) : -1;
                void Apply()
                {
                    if (special)
                    {
                        if (!Save.Owned(item.prize))
                            return;
                        Save.Wear(item.prize);
                    }
                    else
                    {
                        bool ok = tab == 0 ? Save.SelectPortrait(item.key, item.price) : tab == 1 ? Save.SelectShip(item.key, item.price) : Save.EquipSky(item.key, item.price);
                        if (!ok)
                            return;
                        Save.Flush();
                    }
                    Audio.Cue(owned ? "swap" : "coin");
                    RefreshStats();
                    if (p && p.gameObject.activeInHierarchy)
                        draw(tab, page);
                    else
                        Profile(tab, page);
                }
                void Pick()
                {
                    if (selected)
                        return;
                    if (owned)
                    {
                        Apply();
                        return;
                    }
                    if (pet >= 0)
                    {
                        Toast(Say("Bu portre için " + Skies.Pet(pet) + " yumurtasını çatlat.", "Hatch " + Skies.Pet(pet) + " to earn this portrait."));
                        return;
                    }
                    if (special)
                    {
                        Inspect(item.prize);
                        return;
                    }
                    if (player.crystals < item.price)
                    {
                        Toast(Say("Sandıktan veya albümden elmas kazan.", "Earn diamonds from chests or your album."));
                        return;
                    }
                    Confirm(item.title, Say(item.price + " elmasa alıp kullanmak ister misin?", "Buy and equip for " + item.price + " diamonds?"), Say("Satın al", "Buy"), Apply);
                }
                var card = Button(shelf, "Wear_" + item.key, "", Shape(selected ? "gold" : "well"), Color.white, Cream, 3 + j % cols * step, j / cols * 149, w, 142, 14, Pick).transform;
                if (tab == 0)
                    AvatarCircle(card, item.key, (w - 76) / 2, 6, 76);
                else if (tab == 1)
                    CenteredImage(card, "Vessel", Airship(item.key), Color.white, 0, 26, w - 12, 81);
                else
                    Vista(card, item.key, 7, 8, w - 14, 73);
                Print(card, item.title, 3, 83, w - 6, 22, 13, selected ? BrownDark : Cream);
                string label = selected ? Say("Seçili", "Equipped") : owned ? Say("Kullan", "Equip") : pet >= 0 ? Skies.Pet(pet) : special ? Say("Özel", "Special") : "     " + item.price;
                string tone = selected ? "green" : owned || special ? "blue" : "dark";
                var pill = Image(card, "Status", Shape(tone), !owned && special ? new Color(1f, .56f, .98f) : Color.white, 7, 106, w - 14, 29, true);
                Print(pill.transform, label, 0, 0, w - 14, 27, 14, owned || special ? Color.white : Gold);
                if (special)
                {
                    var mark = Image(card, "Rarity", Circle(Hex("#302043"), RankColor(Rarity[item.prize]), 8), Color.white, w - 26, 3, 24, 24);
                    var star = Emblem.Draw(mark.transform, IsEvent(item.prize) ? "gleam" : "star", 3, 3, 18);
                    star.color = RankColor(Rarity[item.prize]);
                }
                if (!owned && !special && pet < 0)
                    Emblem.Draw(pill.transform, "gem", (w - 14) * .5f - 24, 4, 20);
            }
            if (pages > 1)
            {
                void Move(int delta) => draw(tab, (pages + page + delta) % pages);
                shelf.gameObject.AddComponent<ProfileSwipe>().turn = Move;
                for (int side = 0; side < 2; side++)
                {
                    int dir = side == 0 ? -1 : 1;
                    var arrow = Button(p, dir < 0 ? "PrevStyles" : "NextStyles", "", Shape("nav"), Color.white, Cream, side == 0 ? 34 : 309, 742, 77, 50, 15, () => Move(dir));
                    var chevron = Emblem.Draw(arrow.transform, "back", dir > 0 ? 53 : 24, 8, 29);
                    if (dir > 0)
                        chevron.rectTransform.localScale = new Vector3(-1, 1, 1);
                }
                Print(p, (page + 1) + " / " + pages, 130, 744, 160, 40, 18, Gold);
            }
            else
                Print(p, Say("Arka planın pilot kartında görünür.", "Your backdrop appears on your pilot card."), 16, 741, 388, 44, 14, Cream);
        }
    }
}
