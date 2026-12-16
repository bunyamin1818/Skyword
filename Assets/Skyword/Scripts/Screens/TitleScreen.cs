using static Skyword.Core.GameData;
using Skyword.Core;
using Skyword.Data;
using Skyword.UI;
using UnityEngine;
using UnityEngine.UI;

namespace Skyword.Screens
{
    public static class TitleScreen
    {
        public static void Build(SkywordApp app, RectTransform screen)
        {
            UiKit.Background(screen, "Art/Backgrounds/menu_sky");
            UiMotion.Motes(screen, Color.white);
            app.TopBar(screen);

            var logo = UiKit.Center(screen, "Wordmark", 0, 284, 450, 166);
            const string name = "SKYWORD";
            float[] widths = { 52, 54, 53, 76, 56, 53, 54 };
            float left = -199;
            for (int i = 0; i < name.Length; i++)
            {
                float dx = left + widths[i] * .5f;
                float dy = 22 - dx * dx * .00082f;
                var glyph = UiKit.Center(logo, "Glyph", dx, dy, widths[i], 114);
                glyph.localRotation = Quaternion.Euler(0, 0, -dx * .098f);
                for (int pass = 0; pass < 2; pass++)
                {
                    var fill = pass == 0 ? UiKit.Hex("#D05D0A") : i < 3 ? UiKit.Hex("#FFE666") : Color.white;
                    var letter = UiKit.CenteredLabel(glyph, name[i].ToString(), 87, fill, TextAnchor.MiddleCenter, 0, pass == 0 ? -5 : 0, 116, 115);
                    UiKit.Headline(letter);
                    UiKit.Outline(letter, UiKit.Hex("#682207"), pass == 0 ? 5 : 3);
                }
                left += widths[i];
            }
            UiMotion.Float(logo, 4, 1.6f);
            var ribbon = Craft.Banner(screen, 116, 228, 228, 42);
            Craft.Shine(screen, 108, 129, 25);
            Craft.Shine(screen, 384, 142, 18);
            UiKit.CenteredLabel(ribbon.transform, Say("HARF DİYARI", "LAND OF WORDS"), 17, UiKit.Cream, TextAnchor.MiddleCenter, 0, 1, 175, 34, true);
            Emblem.Draw(ribbon.transform, "star", 14, 10, 18);
            Emblem.Draw(ribbon.transform, "star", 196, 10, 18);
            var ship = UiKit.CenteredImage(screen, "Airship", UiKit.Airship(app.Save.Data.ship), Color.white, 0, 26, 381, 381);
            UiMotion.Float(ship.rectTransform, 10, 1.44f);
            foreach (int side in new[] { -1, 1 })
                for (int k = 0; k < 3; k++)
                {
                    float d = 14 + k * 5;
                    var spark = Emblem.Draw(screen, "star", 230 + side * (171 - 27 * k) - d / 2, 402 + side * 68 + 60 * k, d);
                    UiMotion.Float(spark.rectTransform, 5 + k, 1.75f + k * .34f);
                }

            var level = app.Save.Data.currentLevel;
            var biome = GameData.GetBiome(level);
            string biomeName = biome != null ? biome.GetName(GameData.Lang) : Say("Zümrüt Vadiler", "Emerald Valleys");
            app.EventBadge(screen, 12, 300);
            var album = UiKit.Button(screen, "Album", "", UiKit.Shape("medal"), Color.white, Color.white, 16, 536, 70, 68, 15, () => app.OpenAlbum());
            Emblem.Draw(album.transform, "book", 14, 8, 42);
            var caption = UiKit.CenteredLabel(album.transform, Say("Albüm", "Album"), 16, Color.white, TextAnchor.MiddleCenter, 0, -25, 84, 27, true);
            UiKit.Outline(caption, UiKit.BrownDark, 1.8f);
            var haven = UiKit.Button(screen, "VisitIsland", "", UiKit.Shape("orb"), Color.white, Color.white, 354, 519, 91, 86, 15, app.ShowIsland);
            var home = HavenArt.Stamp(haven.transform, HavenArt.Art(12), 46, 34, 98, 66);
            UiMotion.Float(home.rectTransform, 2.7f, 2);
            HavenArt.Caption(haven.transform, Say("Yüzen Ada", "My island"), -4, 56, 99, 31, 17, Color.white);
            if (!app.Save.IslandUnlocked)
            {
                home.color = Craft.LockedTint;
                Craft.Icon(haven.transform, "padlock", 33, 16, 29);
            }
            else if (app.Save.EggReady || app.Save.Data.islandGuide == 0)
            {
                var egg = HavenArt.EggIcon(haven.transform, app.Save.EggReady ? app.Save.Data.incubating : 0, 78, 3, 40);
                UiMotion.Float(egg.rectTransform, .064f, 3, true);
            }
            else if (app.Save.Data.incubating >= 0)
            {
                int eggId = app.Save.Data.incubating;
                HavenArt.Caption(haven.transform, app.Save.EggCount(eggId) + "/" + SaveManager.EggGoals[eggId], 19, 16, 55, 30, 17, UiKit.Gold);
            }
            if (app.Save.Data.buddy >= 0)
            {
                var friend = BuddyFlight.Spawn(screen, app.Save, 114, 498, 108, 20);
                var pat = UiKit.Button(screen, "PetFriend", "", null, Color.clear, Color.white, 60, 449, 107, 80, 14, () => friend.React(1, app.Save));
            }
            var route = UiKit.Image(screen, "LevelPill", UiKit.Shape("panel_dark"), Color.white, 63, 629, 334, 58, true);
            UiKit.Label(route.transform, Say("Bölüm ", "Level ") + level + "   •   " + biomeName, 16, UiKit.Cream, TextAnchor.MiddleCenter, 5, 6, 324, 31, true);
            UiKit.Progress(route.transform, "Route", 37, 41, 260, ((level - 1) % 10 + 1) / 10f);
            UiKit.Image(screen, "PlayRim", UiKit.Rounded(UiKit.NavyDark, UiKit.NavyDark, UiKit.NavyDark, 54, 0), new Color(1, 1, 1, .32f), 71, 705, 318, 86, true).pixelsPerUnitMultiplier = 1.24f;
            var play = UiKit.Button(screen, "Play", Say("OYNA", "PLAY"), UiKit.Shape("cta"), Color.white, Color.white, 65, 694, 330, 89, 40, app.ShowMap);
            var arrow = Emblem.Draw(play.transform, "play", 66, 26, 28);
            arrow.color = Color.white;
            Craft.Shine(play.transform, 300, 13, 18);
            play.GetComponentInChildren<Text>().rectTransform.anchoredPosition += Vector2.right * 10;
            var nav = UiKit.Image(screen, "Nav", UiKit.Shape("panel"), Color.white, 10f, 810f, 440f, 98f, true);
            float bx = 12f;
            var profileBtn = UiKit.Button(nav.transform, "Profile", Say("Profil", "Profile"), UiKit.Shape("nav"), Color.white, UiKit.Cream, bx, 9f, 96f, 76f, 11, app.OpenProfile);
            var questsBtn = UiKit.Button(nav.transform, "Quests", Say("Görevler", "Quests"), UiKit.Shape("nav"), Color.white, UiKit.Cream, bx + 104f, 9f, 96f, 76f, 11, app.OpenQuests);
            var chestBtn = UiKit.Button(nav.transform, "Chest", Say("Sandık", "Chest"), UiKit.Shape("nav"), Color.white, UiKit.Cream, bx + 208f, 9f, 96f, 76f, 9, app.OpenChest);
            var marketBtn = UiKit.Button(nav.transform, "Market", Say("Market", "Shop"), UiKit.Shape("nav"), Color.white, UiKit.Cream, bx + 312f, 9f, 96f, 76f, 11, app.OpenMarket);
            DecorateNav(profileBtn, "profile", app, 96f);
            DecorateNav(questsBtn, "quests", app, 96f);
            DecorateNav(chestBtn, "chest", app, 96f);
            DecorateNav(marketBtn, "market", app, 96f);
            app.SetTitleArt(ship);
        }

        private static void DecorateNav(Button btn, string kind, SkywordApp app, float w)
        {
            var label = btn.GetComponentInChildren<Text>();
            if (label != null)
            {
                label.rectTransform.anchoredPosition = new Vector2(0f, -43f);
                label.fontSize = 15;
                label.rectTransform.sizeDelta = new Vector2(w, 26f);
            }
            switch (kind)
            {
                case "profile":
                    UiKit.AvatarCircle(btn.transform, app.Save.Data.avatar, (w - 39f) * 0.5f, 5f, 39f);
                    break;
                case "quests":
                    Emblem.Draw(btn.transform, "book", 25, 4, 46);
                    Emblem.Draw(btn.transform, "star", 48, 18, 25);
                    break;
                case "chest":
                    UiKit.Image(btn.transform, "NavIcon", UiKit.LoadArt("Art/Sprites/chest_gold"), Color.white, (w - 48f) * 0.5f, 8f, 48f, 34f);
                    break;
                case "market":
                    Craft.Icon(btn.transform, "shop", 23, -2, 50);
                    break;
            }
        }
    }

}
