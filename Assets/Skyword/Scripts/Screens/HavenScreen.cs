using UnityEngine;
using UnityEngine.UI;
using System.Collections;
using Skyword.Core;
using Skyword.UI;
using static Skyword.Core.GameData;
using static Skyword.UI.HavenArt;
using static Skyword.UI.UiKit;
using static UnityEngine.Mathf;
using SystemAction = System.Action;

namespace Skyword.Core
{
    public partial class SkywordApp
    {
        public void ShowIsland()
        {
            if (!Save.IslandUnlocked)
            {
                Toast(Say("Yüzen Ada için 10. bölümü geç.", "Beat level 10 to unlock Sky Island."));
                return;
            }
            Travel("Skyword", () =>
            {
                Audio.PlayMusic("bgm_sky");
                var root = CreateScreen("Island");
                root.gameObject.AddComponent<Screens.HavenScreen>().Init(this, root);
            });
        }
    }
}

namespace Skyword.Screens
{
    public sealed class HavenScreen : MonoBehaviour
    {
        SkywordApp app;
        SaveManager save;
        SaveState data;
        RectTransform stage, land, structures, controls, hero;
        LivingSky sky;
        BuddyFlight buddy;
        int tab, site, pet, spell;
        bool revealing, moving;
        Text drops;
        readonly Vector2[] slots ={new Vector2(105,317),new Vector2(183,309),new Vector2(344,316),
            new Vector2(151,394),new Vector2(247,399),new Vector2(343,380),new Vector2(265,306)};
        readonly int[] order = { 1, 6, 0, 2, 5, 3, 4 };
        readonly Text[] timers = new Text[7];
        readonly int[] shown = new int[7];
        Text countdown, rushLabel;
        Image progress;
        long lastTick;
        Text eggClock, eggPrice, jobTimer, heroTime;
        bool hadEggTime, wasReady, worked;
        static string Duration(int sec) => sec >= 3600 && sec % 3600 == 0 ? sec / 3600 + Say(" sa", " h") :
            sec % 60 == 0 ? sec / 60 + Say(" dk", " min") : Clock(sec);
        static string Clock(int t) => t >= 3600 ? (t / 3600) + ":" + (t / 60 % 60).ToString("00") + ":" + (t % 60).ToString("00") :
            (t / 60).ToString("00") + ":" + (t % 60).ToString("00");
        void Update()
        {
            // A hot reload can restore the previous six-slot view before the owning app.
            if (save == null || !app || data != save.Data || data?.sites?.Length != 7 || revealing || moving || app.ModalOpen)
                return;
            long now = SaveManager.Now;
            if (now == lastTick)
                return;
            lastTick = now;
            int finished = -1;
            for (int i = 0; i < 7; i++)
            {
                if (shown[i] != data.sites[i])
                    finished = i;
                if (timers[i] && save.Building(i))
                    timers[i].text = Clock(save.SecondsLeft(i));
            }
            if (finished >= 0)
            {
                if (tab == 0 && site == 6 && shown[6] == 0 && data.sites[6] > 0 && save.Pets < 6)
                {
                    tab = 1;
                    pet = Max(0, save.NextEgg);
                }
                ShowBuddy();
                DrawSites(finished);
                DrawPanel();
                app.Toast(Skies.Building(finished) + Say(" hazır!", " is ready!"));
            }
            DrawTime();
            int active = data.incubating;
            bool waiting = active >= 0 && save.EggLeft(active) > 0;
            if ((hadEggTime && !waiting) || (save.EggReady && !wasReady))
            {
                ShowBuddy();
                DrawPanel();
                app.Audio.Cue("ready");
            }
            if (heroTime && waiting)
                heroTime.text = Clock(save.EggLeft(active));
            if (tab == 1 && jobTimer && worked && save.RechargeLeft(pet) == 0)
                DrawPanel();
            TickFriends();
        }
        void TickFriends()
        {
            if (tab != 1)
                return;
            if (eggClock)
            {
                int left = save.EggLeft(pet);
                eggClock.text = left > 0 ? Say("Kuluçka   ", "Incubation   ") + Clock(left) : Say("Süre tamam", "Timer complete");
                if (eggPrice)
                    eggPrice.text = SaveManager.GemCost(left).ToString();
            }
            if (jobTimer && save.RechargeLeft(pet) > 0)
                jobTimer.text = Clock(save.RechargeLeft(pet));
        }
        void AskEgg()
        {
            int id = pet;
            long deadline = data.eggEnd;
            int quote = SaveManager.GemCost(save.EggLeft(id));
            if (quote <= 0 || id != data.incubating)
                return;
            if (data.crystals < quote)
            {
                app.Toast(Say("Elmasın yetmiyor. Süre dolunca ücretsiz.", "Not enough diamonds. Wait to finish for free."));
                return;
            }
            string ask = Say("En fazla " + quote + " elmasla süreyi bitir?", "Finish the timer for up to " + quote + " diamonds?");
            if (!save.WordsDone(id))
                ask += Say("\nKelime hedefi devam eder.", "\nYou still need the words.");
            app.Confirm(Skies.Pet(id), ask, Say("Süreyi bitir", "Finish timer"), () =>
            {
                if (save.RushEgg(id, deadline, quote))
                    app.Audio.Cue("coin");
                ShowBuddy();
                DrawPanel();
                lastTick = 0;
            });
        }
        void IslandJob()
        {
            int id = pet;
            if (save.RechargeLeft(id) > 0)
            {
                app.Toast(Say("Tekrar kullanım  ", "Ready in  ") + Clock(save.RechargeLeft(id)));
                return;
            }
            if (!save.Work(id))
            {
                app.Toast(id == 5 ? Say("Önce bir inşaat başlat.", "Start a building project first.") :
                    Say("Önce bir yumurtayı kuluçkaya yatır.", "Start incubating an egg first."));
                return;
            }
            app.Audio.Cue("bonus");
            if (buddy && id == data.buddy)
                buddy.React(1, save);
            int pct = SaveManager.Cut(save.StageOf(id));
            app.Toast(Skies.Pet(id) + Say("  •  Kalan süre %" + pct + " azaldı", "  •  Time left cut by " + pct + "%"));
            ShowBuddy();
            DrawPanel();
            StartCoroutine(UiMotion.Burst(controls, new Vector2(316, -308), 21, 98));
            lastTick = 0;
        }
        void DrawTime()
        {
            if (!countdown || tab != 0 || !save.Building(site))
                return;
            int left = save.SecondsLeft(site);
            countdown.text = Say("Kalan süre  ", "Time left  ") + Clock(left);
            rushLabel.text = SaveManager.GemCost(left).ToString();
            progress.rectTransform.sizeDelta = new Vector2(352 * Clamp01(1f - (float)left / save.BuildTime(site)), 12);
        }
        void AskRush()
        {
            int id = site;
            long deadline = data.buildEnd[id];
            int quote = SaveManager.GemCost(save.SecondsLeft(id));
            if (quote == 0)
                return;
            if (data.crystals < quote)
            {
                app.Toast(Say("Yeterli elmas yok. Süre dolunca ücretsiz biter.", "Not enough diamonds. Wait to finish for free."));
                return;
            }
            app.Confirm(Skies.Building(id), Say("En fazla " + quote + " elmas harcayıp inşaatı hemen bitirmek ister misin?", "Finish construction now for up to " + quote + " diamonds?"),
                Say("Hemen bitir", "Finish now"), () =>
                {
                    if (save.Rush(id, deadline, quote))
                        app.Audio.Cue("coin");
                    lastTick = 0;
                });
        }
        static void Recycle(RectTransform rt)
        {
            if (rt)
            {
                rt.gameObject.SetActive(false);
                Destroy(rt.gameObject);
            }
        }
        static Button Hit(Transform p, string id, float x, float y, float w, float h, SystemAction tap)
            => Button(p, id, "", null, Color.clear, Color.white, x, y, w, h, 14, tap);
        static Text Txt(Transform p, string s, float x, float y, float w, float h, int sz, Color c)
        {
            var t = Label(p, s, sz, c, TextAnchor.MiddleCenter, x, y, w, h, true);
            t.resizeTextMinSize = 11;
            t.resizeTextMaxSize = sz;
            t.resizeTextForBestFit = true;
            return t;
        }
        static Button Key(Transform p, string id, string text, float x, float y, float w, float h, string shape, SystemAction action, int fs = 18)
            => Button(p, id, text, Shape(shape), Color.white, shape == "gold" ? BrownDark : Cream, x, y, w, h, fs, action);

        public void Init(SkywordApp owner, RectTransform screen)
        {
            app = owner;
            stage = screen;
            save = owner.Save;
            data = save.Data;
            pet = Max(0, save.NextEgg);
            site = data.sites[6] == 0 ? 6 : 0;
            if (data.sites[6] > 0 && save.EggOpen(pet))
                tab = 1;
            else if (data.sites[6] > 0 && data.buddy >= 0)
                pet = data.buddy;
            spell = Max(0, data.weather);
            Background(stage, "Art/Dawn");
            sky = LivingSky.Add(stage, true);
            sky.Show(data.weather);
            land = Center(stage, "Floating island", 0, 0, 460, 920);
            Stamp(land, Art(12), 230, 372, 456, 270);
            var water = Center(land, "Waterfall", -164, -22, 114, 204).gameObject.AddComponent<Cascade>();
            water.raycastTarget = false;
            UiMotion.Float(land, 4, .93f);
            DrawSites();
            var heading = Craft.Banner(stage, 98, 14, 235, 53);
            Caption(heading.transform, Say("Yüzen Ada", "Sky Island"), 9, 3, 217, 40, 23, Cream);
            var back = Key(stage, "IslandBack", "", 12, 15, 50, 50, "btn_dark", app.ShowTitle);
            Emblem.Draw(back.transform, "back", 11, 10, 25);
            var currency = Key(stage, "Dew", "", 366, 17, 87, 44, "lagoon", () => app.Toast(Say("Çiy, adanın yapı malzemesi. Yeni yıldız ve keşiflerle kazan.", "Build with dew. Earn it from new stars and discoveries.")));
            Mark(currency.transform, 7, 15, 19, 36);
            drops = Txt(currency.transform, "", 30, 2, 53, 36, 17, Cream);
            Key(stage, "IslandMap", Say("Harita", "Map"), 159, 469, 142, 49, "green", app.ShowMap, 17);
            ShowBuddy();
            DrawPanel();
            StartCoroutine(Arrival());
            if (data.islandGuide < 3)
                Guide();
        }
        void Guide()
        {
            int step = data.islandGuide;
            var shade = Full(stage, "IslandGuide");
            shade.gameObject.AddComponent<Image>().color = new Color(.04f, .03f, .16f, .62f);
            var card = Center(shade, "Welcome", 0, 14, 406, 432);
            Image(card, "Frame", Shape("panel"), Color.white, 0, 0, 406, 432, true);
            var banner = Craft.Banner(card, 42, -8, 322, 62);
            string title = step == 0 ? Say("Adaya hoş geldin!", "Welcome aboard!") : step == 1 ?
                Say("İlk yumurtan", "Your first egg") : Say("Yeni dostlar", "More friends");
            Caption(banner.transform, title, 16, 7, 290, 43, 23, Cream);
            var art = Stamp(card, step == 0 ? Art(12) : step == 1 ? Egg(0) : LoadArt("Art/Sprites/chest_gold"), 203, 136, step == 0 ? 240 : 154, 137);
            UiMotion.Float(art.rectTransform, 5, 1.8f);
            Craft.Shine(card, 118, 74, 28);
            Craft.Shine(card, 267, 143, 25);
            string hint = step == 0 ? Say("Yeni yıldızlar kazanarak çiy topla. Çiy ile adana binalar kurabilir ve onları geliştirebilirsin.", "Earn dew from new stars. Use it to build and upgrade your island.") :
                step == 1 ? Say("Fıstık’ın yumurtası senin! Kuluçkahaneyi kur ve Dostlar’dan kuluçkayı başlat. 2 dakika geçip 5 farklı kelime bulduğunda Fıstık’ı çıkarabilirsin.", "Pip’s egg is yours! Build the hatchery and start incubation in Friends. Wait 2 minutes and find 5 different words. Words still count after the timer ends.") :
                Say("Diğer yumurtalar sandıklarda saklı. Yumurta çıkmazsa kabuk kazanırsın. 100 kabukta yeni bir yumurta garanti! Her yeni yumurtada sayaç sıfırlanır.", "Find more eggs in chests. Miss an egg and earn shells. At 100 shells you’re guaranteed a new egg. Each egg resets the meter.");
            Txt(card, hint, 30, 204, 346, 104, 17, Cream);
            for (int i = 0; i < 3; i++)
                Emblem.Draw(card, "star", 163 + i * 29, 308, 22).color = i <= step ? Gold : Craft.LockedTint;
            Key(card, "GuideNext", step < 2 ? Say("Devam", "Next") : Say("Kuluçkahaneye git", "Go to hatchery"), 61, 342, 284, 63, "green", () =>
            {
                if (data.islandGuide != step)
                    return;
                Recycle(shade);
                data.islandGuide++;
                save.Save();
                save.Flush();
                app.Audio.Cue(step == 0 ? "chest" : "ready");
                if (step < 2)
                    Guide();
                else if (data.sites[6] == 0)
                    Select(6);
            });
            if (step == 1)
                StartCoroutine(UiMotion.Confetti(card));
            StartCoroutine(UiMotion.Open(card));
        }
        IEnumerator Arrival()
        {
            for (float t = 0; t < 1; t += Time.unscaledDeltaTime / .65f)
            {
                land.localScale = Vector3.one * (1 - .3f * Pow(1 - t, 3) + .03f * Sin(PI * t));
                yield return null;
            }
            land.localScale = Vector3.one;
        }
        void ShowBuddy()
        {
            Recycle(hero);
            heroTime = null;
            wasReady = save.EggReady;
            hadEggTime = data.incubating >= 0 && save.EggLeft(data.incubating) > 0;
            hero = Full(stage, "Companion");
            int id = data.buddy;
            if (data.incubating >= 0 || id < 0)
            {
                int target = save.NextEgg;
                bool nest = data.sites[6] > 0;
                var egg = Stamp(hero, nest ? Egg(target) : Site(6, 1), 230, 127, 97, 97);
                UiMotion.Float(egg.rectTransform, 4, 2.2f);
                if (!nest)
                {
                    if (!save.CanBuild(6) && !save.Building(6))
                        egg.color = Craft.LockedTint;
                    Caption(hero, save.Building(6) ? Say("Kuluçkahane yapılıyor", "Building the hatchery") : save.CanBuild(6) ? Say("Kuluçkahaneyi kur", "Build the hatchery") : Say("Kuluçkahane", "Hatchery"), 78, 173, 304, 29, 18, Cream);
                }
                else
                {
                    Craft.Shine(hero, 250, 83, 26);
                    string goal = save.EggReady ? Say("Yumurtayı çatlat!", "Hatch your egg!") :
                        data.incubating < 0 ? Say("Yumurtanı seç", "Choose an egg") :
                        Skies.Pet(target) + "   " + save.EggCount(target) + "/" + SaveManager.EggGoals[target];
                    Caption(hero, goal, 93, 173, 274, 29, 18, Cream);
                    if (hadEggTime)
                    {
                        var plate = Image(hero, "HatchClock", Shape("lagoon"), Color.white, 303, 108, 126, 43, true);
                        Stamp(plate.transform, Worksite.Part(5), 19, 19, 25, 34);
                        heroTime = Txt(plate.transform, Clock(save.EggLeft(target)), 32, 2, 86, 32, 16, Cream);
                    }
                }
            }
            else
            {
                buddy = BuddyFlight.Spawn(hero, save, 229, 125, 101, 24);
                Caption(hero, Skies.Pet(id) + "  ·  " + Skies.Stage(save.StageOf(id)), 86, 175, 288, 27, 17, Cream);
            }
            Hit(hero, "VisitPet", 146, 76, 168, 123, () =>
            {
                if (data.sites[6] == 0)
                {
                    Select(6);
                    return;
                }
                if (buddy)
                    buddy.React(1, save);
                pet = Max(0, save.NextEgg);
                Page(1);
            });
        }
        void DrawSites(int built = -1)
        {
            Recycle(structures);
            structures = Full(land, "Districts");
            foreach (int i in order)
            {
                int k = data.lots[i];
                int tier = data.sites[k];
                shown[k] = tier;
                timers[k] = null;
                float x = slots[i].x, y = slots[i].y;
                if (!moving && save.Building(k))
                {
                    Worksite.Place(structures, save, k, x, y);
                    Hit(structures, "WorkArea" + k, x - 32, y - 77, 64, 66, () => Select(k));
                    var timer = Key(structures, "Plot" + k, "", x - 34, y - 12, 68, 26, "lagoon", () => Select(k));
                    timers[k] = Txt(timer.transform, Clock(save.SecondsLeft(k)), 1, 0, 66, 22, 13, Cream);
                    continue;
                }
                if (tier == 0 || moving)
                {
                    Image(structures, "Grass", Circle(Hex("#4C863F"), Hex("#E6DF81")), new Color(1, 1, 1, .66f), x - 30, y - 18, 60, 20);
                    var add = Key(structures, "Plot" + k, moving ? (k == site ? "×" : "+") : "+", x - 21, y - 46, 42, 42, "medal", () => Pick(i), 22);
                    if (!moving && !save.CanBuild(k))
                    {
                        add.image.color = Craft.LockedTint;
                        add.GetComponentInChildren<Text>().text = "";
                        Craft.Icon(add.transform, "padlock", 9, 6, 24);
                    }
                    else if (k == site && tab == 0)
                        Craft.Shine(add.transform, 25, 0, 15);
                    continue;
                }
                float h = (k == 5 ? 65 : i == 6 ? 84 : i < 3 ? 76 : 82) + 5 * (tier - 1);
                var node = Center(structures, "Landmark" + i, x - 230, 460 - y + h * .5f, h, h);
                Image(node, "Shadow", Circle(Color.black, Color.black), new Color(.08f, .15f, .14f, .3f), h * .11f, h * .81f, h * .78f, h * .2f);
                var art = Stamp(node, Site(k, tier), h * .5f, h * .5f, h, h);
                art.color = Dyes[data.trim[k]];
                if (tier >= 2)
                {
                    Craft.Shine(node, h * .73f, h * .28f, 19);
                }
                if (tier == 3)
                    Craft.Shine(node, h * .14f, h * .64f, 16);
                Hit(node, "Plot" + k, h * .14f, h * .27f, h * .72f, h * .64f, () => Select(k));
                if (k == built)
                    StartCoroutine(Construct(node));
            }
            if (data.sites[0] > 0 && !moving)
            {
                var dock = Stamp(structures, Airship(data.ship), 70, 146, 117, 82);
                UiMotion.Float(dock.rectTransform, 5, 1.57f);
            }
        }
        IEnumerator Construct(RectTransform rt)
        {
            app.Audio.Cue("landing");
            for (float t = 0; t < 1 && rt; t += Time.unscaledDeltaTime / .55f)
            {
                rt.localScale = Vector3.one * (1 - Pow(1 - t, 3) * Cos(7 * t));
                yield return null;
            }
            if (!rt)
                yield break;
            rt.localScale = Vector3.one;
            app.Audio.Cue("bonus");
            yield return UiMotion.Burst(rt, Vector2.zero, 22, 106);
        }
        void Pick(int index)
        {
            if (!moving)
            {
                Select(data.lots[index]);
                return;
            }
            save.SwapSite(site, index);
            moving = false;
            DrawPanel();
            DrawSites(site);
        }
        void Select(int i)
        {
            site = i;
            Page(0);
        }
        void Page(int n)
        {
            if (revealing)
                return;
            moving = false;
            tab = n;
            DrawSites();
            DrawPanel();
        }
        public void RefreshChestRewards()
        {
            if (tab == 1 && !revealing)
                DrawPanel();
        }
        void DrawPanel()
        {
            Recycle(controls);
            countdown = null;
            eggClock = null;
            eggPrice = null;
            jobTimer = null;
            worked = false;
            controls = TopLeft(stage, "Island menu", 0, 529, 460, 391);
            drops.text = data.dew.ToString();
            Image(controls, "Tray", Shape("panel"), Color.white, 8, 39, 444, 341, true);
            for (int i = 0; i < 3; i++)
            {
                int k = i;
                var b = Key(controls, "Page" + i, "", 12 + 146 * i, 0, 143, 64, tab == i ? "gold" : "nav", () => Page(k));
                Stamp(b.transform, k == 0 ? Art(12) : k == 1 ? Buddy(save) : Art(8), 29, 27, 51, 52);
                Txt(b.transform, k == 0 ? Say("Yapılar", "Build") : k == 1 ? Say("Dostlar", "Friends") : Say("Keşifler", "Discover"), 54, 5, 84, 44, 16, tab == k ? BrownDark : Cream);
                if (i == 1 && save.EggReady)
                    Craft.Shine(b.transform, 7, 1, 22);
            }
            if (tab == 0)
                SitesPanel();
            else if (tab == 1)
                PetsPanel();
            else
                SkyPanel();
            if (save.Pets == 0 && data.incubating < 0 && data.islandGuide >= 3)
            {
                var target = controls.Find(data.sites[6] == 0 ? "BuildSite" : "ChoosePet");
                if (target && ((tab == 0 && site == 6 && data.sites[6] == 0) || (tab == 1 && pet == 0 && save.EggOpen(0))))
                {
                    var glow = EggIcon(target, 0, 26, 29, 40);
                    glow.raycastTarget = false;
                    UiMotion.Float(glow.rectTransform, 4, 2);
                }
            }
        }
        void SitesPanel()
        {
            var p = controls;
            int rank = data.sites[site];
            for (int i = 0; i < 7; i++)
            {
                int k = i;
                var b = Key(p, "Site" + i, "", 17 + 61 * i, 76, 59, 74, site == i ? "gold" : "well", () => Select(k));
                var icon = Stamp(b.transform, Site(i, data.sites[i]), 29, 31, 51, 51);
                if (save.Building(i))
                {
                    Stamp(b.transform, Worksite.Part(4), 44, 50, 24, 28);
                    Craft.Shine(b.transform, 34, 2, 22);
                }
                else if (data.sites[i] == 0 && !save.CanBuild(i))
                {
                    icon.color = Craft.LockedTint;
                    Craft.Icon(b.transform, "padlock", 34, 39, 23);
                }
                if (data.sites[i] > 0)
                for (int j = 0; j < data.sites[i]; j++)
                    Emblem.Draw(b.transform, "star", 26 - (data.sites[i] - 1) * 7 + j * 14, 50, 15);
            }
            Caption(p, Skies.Building(site) + "   " + rank + "/3", 18, 153, rank > 0 ? 297 : 424, 35, 23, Gold);
            Txt(p, SaveManager.Benefit(site, rank), 20, 186, 420, 31, 16, Cream);
            if (save.Building(site))
            {
                countdown = Txt(p, "", 28, 215, 404, 31, 18, Gold);
                Image(p, "TimeTrack", Shape("pill"), Hex("#351732"), 54, 250, 352, 12, true);
                progress = Image(p, "TimeLeft", Shape("green"), Color.white, 54, 250, 0, 12, true);
                var rush = Key(p, "Rush", "", 42, 274, 376, 65, "blue", AskRush);
                Caption(rush.transform, Say("Hemen bitir", "Finish now"), 15, 6, 222, 43, 21, Cream);
                Emblem.Draw(rush.transform, "gem", 242, 11, 37);
                rushLabel = Caption(rush.transform, "", 282, 7, 61, 42, 22, Cream);
                Txt(p, Say("Elmasın  ", "Diamonds  ") + data.crystals + Say("   •   Beklersen ücretsiz", "   •   Free if you wait"), 20, 338, 420, 30, 14, CreamDark);
                DrawTime();
                return;
            }
            bool needNest = site != 6 && data.sites[6] == 0 && rank == 0;
            int unlock = save.PlanLevel(site);
            int cost = save.SiteCost(site);
            bool locked = !save.CanBuild(site);
            if (rank < 1)
            {
                string help = needNest ? Say("Önce Kuluçkahaneyi kur.", "Build the hatchery first.") :
                    locked ? Say(unlock + ". bölümü geçince inşa edebilirsin.", "Clear level " + unlock + " to start building.") :
                    site == 6 ? Say("İlk yumurtanı seç ve 5 farklı kelime bul.", "Pick your first egg and find 5 different words.") :
                    Say("İlk zaferde 2 damla, her yeni yıldızda 1 damla kazan.", "Earn 2 dew for a first win and 1 per new star.");
                Txt(p, help, 28, 219, 404, 54, 15, CreamDark);
            }
            else
            for (int i = 0; i < 3; i++)
            {
                int k = i;
                var b = Key(p, "Paint" + i, (English ? new[] { "Classic", "Ice", "Rose" } : new[] { "Klasik", "Buz", "Gül" })[i], 33 + 133 * i, 226, 125, 44, data.trim[site] == i ? "gold" : "lagoon", () =>
                {
                    if (save.Decorate(site, k))
                    {
                        DrawSites();
                        DrawPanel();
                    }
                }, 15);
                b.image.color = Dyes[i];
            }
            if (rank > 0)
            {
                Key(p, "MoveSite", moving ? Say("Vazgeç", "Cancel") : Say("Taşı", "Move"), 318, 151, 105, 39, "blue", () =>
                {
                    moving = !moving;
                    DrawSites();
                    DrawPanel();

                }, 14);
            }
            if (moving)
            {
                Txt(p, Say("Yeni yer için adadaki + işaretine dokun.", "Tap a + on the island to swap spots."), 30, 275, 400, 68, 17, Gold);
                return;
            }

            if (rank == 3)
            {
                Key(p, "FinishSite", Say("Tamamlandı  •  Haritaya git", "Complete  •  Visit map"), 43, 285, 374, 66, "green", app.ShowMap);
                return;
            }
            if (needNest)
            {
                Key(p, "GoNest", Say("Kuluçkahaneye git", "Go to hatchery"), 42, 284, 376, 70, "blue", () => Select(6));
                return;
            }
            if (rank > 0 && save.UpgradeDiscount > 0)
            {
                Txt(p, Say("Çark indirimi  •  ", "Cog discount  •  ") + SaveManager.Cost(rank) + " → " + cost + Say(" çiy", " dew"), 20, 350, 420, 23, 13, Gold);
            }
            if (locked || data.dew < cost)
            {
                string goal = locked ? Say(unlock + ". bölümü geç", "Clear level " + unlock) :
                    Say((cost - data.dew) + " damla daha topla", "Collect " + (cost - data.dew) + " more dew");
                Key(p, "EarnDew", goal + Say("  •  Oyna", "  •  Play"), 42, 284, 376, 70, "green", app.ShowMap, 18);
                return;
            }
            var buy = Key(p, "BuildSite", "", 42, 284, 376, 70, data.dew >= cost ? "green" : "nav", () =>
            {
                if (save.Building(site))
                    return;
                if (!save.Upgrade(site))
                {
                    app.Toast(Say("Önce biraz daha çiy damlası topla.", "Collect more dew first."));
                    return;
                }
                moving = false;
                ShowBuddy();
                DrawSites();
                DrawPanel();
                app.Audio.Cue("landing");
            });
            Caption(buy.transform, rank == 0 ? Say("İnşa et", "Build") : Say("Geliştir", "Upgrade"), 24, 3, 202, 30, 20, Cream);
            Caption(buy.transform, Clock(save.BuildTime(site)), 24, 32, 202, 24, 15, Gold);
            Mark(buy.transform, 7, 249, 30, 40);
            Caption(buy.transform, cost.ToString(), 270, 8, 61, 43, 23, Cream);
        }
        void PetsPanel()
        {
            var p = controls;
            bool owned = save.HasPet(pet), open = save.EggOpen(pet), active = open && data.incubating == pet, ready = save.Ready(pet);
            int level = save.StageOf(pet);
            for (int i = 0; i < 6; i++)
            {
                int k = i;
                var b = Key(p, "Pet" + i, "", 20 + 70 * i, 76, 66, 75, pet == i ? "gold" : "well", () => { pet = k; DrawPanel(); });
                var pic = Stamp(b.transform, save.HasPet(i) ? Pet(i, save.StageOf(i)) : Egg(i), 33, 32, 56, 58);
                if (!save.HasPet(i))
                {
                    if (!save.HasEgg(i))
                    {
                        pic.color = Craft.LockedTint;
                        Craft.Icon(b.transform, "padlock", 39, 39, 24);
                    }
                    else
                        Emblem.Draw(b.transform, "star", 44, 45, 19).color = SkywordApp.EggColor(i);
                    if (data.incubating == i)
                        Craft.Shine(b.transform, 0, 0, 21);
                }
                else
                {
                    if (data.buddy == i)
                        Emblem.Draw(b.transform, "star", 44, 45, 21);
                    if (save.CanWork(i))
                        Craft.Shine(b.transform, 2, 0, 18);
                }
            }
            var large = Stamp(p, owned ? Pet(pet, level) : Egg(pet), 93, 202, 97, 96);
            if (active || ready)
                UiMotion.Float(large.rectTransform, 3, 2.4f);
            if (!owned && !save.HasEgg(pet))
                Craft.Icon(p, "padlock", 121, 226, 26);
            Caption(p, SaveManager.EggTier(pet), 27, 251, 129, 27, 16, SkywordApp.EggColor(pet));
            Caption(p, Skies.Pet(pet) + "  ·  " + Skies.Species(pet), 154, 152, 277, 40, 19, Gold);
            int limit = owned ? SaveManager.Bonds[Min(2, level + 1)] : SaveManager.EggGoals[pet];
            int count = owned ? data.bond[pet] : save.EggCount(pet);
            int length = SaveManager.EggLengths[pet], nest = SaveManager.NestRank(pet);
            bool needNest = save.HasEgg(pet) && data.sites[6] < nest;
            string line = owned ? Skies.Stage(level) + "  •  " + count + "/" + limit + Say(" bağ", " bond") :
                !open ? (needNest ? Say("Yumurta sende", "Egg collected") : Say("Yumurta henüz kazanılmadı", "Egg not earned yet")) :
                ready ? Say("Yumurtan hazır!", "Your egg is ready!") : count + "/" + limit + Say(" farklı kelime", " different words");
            Txt(p, line, 155, 191, 274, 26, 15, Cream);
            Progress(p, "Bond", 175, 223, 235, owned || open ? (float)count / limit : needNest ? (float)data.sites[6] / nest : (float)data.shellPoints / SaveManager.ShellGoal);
            string hint = owned ? level < 2 ? Say("Birlikte kelime kurdukça büyür.", "Form words together to grow.") : Say("Son evrime ulaştı!", "Fully evolved!") :
                !open ? needNest ? Say("Kuluçkahane seviyesi " + nest + " gerekli.", "Requires hatchery rank " + nest + ".") :
                    Say("Sandıklarda  •  Kabuk ", "Chests  •  Shells ") + data.shellPoints + "/100" :
                ready ? Say("Yeni dostunu karşıla.", "Meet your new friend.") :
                Say("En az " + length + " harfli kelimeler bul.", "Find words with " + length + " or more letters.");
            if (owned)
            {
                bool preview = data.sites[6] > 0;
                bool manual = SaveManager.HasIslandPower(pet);
                string main = manual ? SaveManager.JobEffect(pet, level, preview) : SaveManager.Skill(pet, level, preview);
                Txt(p, (manual || pet >= 4 ? Say("Ada  •  ", "Island  •  ") : Say("Bölüm  •  ", "Level  •  ")) + main, 138, 229, 300, 25, 14, Gold);
                if (manual)
                {
                    string detail = pet == 5 ? Say("Tüm inşaatların kalan süresi", "Time left on all builds") :
                        Say("Etkin yumurtanın kalan süresi", "Active egg’s remaining time");
                    Txt(p, detail, 138, 253, 300, 25, 14, Cream);
                    var act = Key(p, "IslandJob", "", 220, 283, 213, 72, save.CanWork(pet) ? "blue" : "nav", IslandJob);
                    worked = save.RechargeLeft(pet) > 0;
                    Caption(act.transform, worked ? Say("Tekrar kullanım", "Ready in") : pet == 5 ? Say("İnşaatı hızlandır", "Speed up builds") : Say("Kuluçkayı hızlandır", "Speed up egg"), 5, 4, 203, 30, 16, Gold);
                    jobTimer = Txt(act.transform, pet == 5 ? Say("30 dakikada bir", "Every 30 minutes") : Say("Saatte bir", "Once per hour"), 7, 31, 199, 26, 14, Cream);
                }
                else
                {
                    string note = pet == 1 ? Say("Ok, bomba veya gökkuşağı", "Arrows, bombs or wildcards") :
                        pet == 2 ? Say("Her bölümde otomatik", "Automatic every level") :
                        pet == 4 ? Say("Çiy indirimi otomatik uygulanır", "Automatic dew discount") :
                        Say("Bonus kelimeler hariç", "Excludes bonus words");
                    Txt(p, note, 138, 253, 300, 25, 14, Cream);
                    Key(p, "SkillInfo", Say("Nasıl çalışır?", "How it works"), 220, 283, 213, 72, "blue", () => app.PetInfo(pet));
                }
                if (data.sites[6] == 0)
                    Txt(p, Say("Gelişim için Kuluçkahane gerekli.", "Build a hatchery for growth."), 25, 350, 410, 24, 13, CreamDark);
                else if (level < 2)
                    Txt(p, Say("Birlikte kelime kur  •  " + (limit - count) + " bağ sonra " + Skies.Stage(level + 1), "Play together  •  " + (limit - count) + " bond to " + Skies.Stage(level + 1)), 20, 350, 420, 24, 13, CreamDark);
                else
                    Txt(p, hint, 20, 350, 420, 24, 13, CreamDark);
            }
            else if (active)
            {
                eggClock = Txt(p, "", 146, 229, 286, 25, 16, Gold);
                Txt(p, save.WordsDone(pet) ? Say("Kelime hedefi tamam!", "Word goal complete!") : hint, 142, 253, 294, 25, 14, Cream);
                if (save.EggLeft(pet) > 0)
                {
                    var speed = Key(p, "EggRush", "", 225, 283, 208, 72, "blue", AskEgg);
                    Caption(speed.transform, Say("Hızlandır", "Speed up"), 5, 9, 134, 41, 18, Cream);
                    Emblem.Draw(speed.transform, "gem", 132, 16, 31);
                    eggPrice = Caption(speed.transform, "", 162, 10, 39, 40, 17, Gold);
                    Txt(p, Say("Elmasın  ", "Diamonds  ") + data.crystals + Say("   •   Yalnızca süreyi bitirir", "   •   Skips only the timer"), 12, 350, 436, 24, 13, CreamDark);
                }
            }
            else
            {
                Txt(p, SaveManager.HasIslandPower(pet) ? SaveManager.JobEffect(pet, level) : SaveManager.Skill(pet, level), 145, 229, 290, 25, 14, Gold);
                Txt(p, hint, 145, 253, 290, 25, 13, CreamDark);
                if (open)
                    Txt(p, Say("Kuluçka süresi  ", "Incubation time  ") + Duration(save.EggLeft(pet)), 16, 350, 428, 24, 13, CreamDark);
            }
            TickFriends();
            bool chosen = data.buddy == pet;
            string label = chosen ? Say("Birlikte oyna", "Play together") : owned ? Say("Yanıma al", "Choose companion") :
                save.EggReady ? ready ? Say("Yumurtayı çatlat", "Hatch egg") : Say("Hazır yumurtaya git", "See ready egg") :
                !open ? needNest ? Say("Kuluçkahaneye git", "Go to hatchery") : Say("Sandıkları gör", "View chests") :
                active ? (save.WordsDone(pet) ? Say("Haritaya git", "Visit map") : Say("Kelime bul", "Find words")) : count > 0 ? Say("Kaldığın yerden sürdür", "Resume egg") : Say("Kuluçkaya yatır", "Start incubation");
            bool split = owned || eggPrice != null;
            Key(p, "ChoosePet", label, split ? 26 : 42, 284, split ? 188 : 376, 70, chosen ? "blue" : "green", () =>
            {
                if (chosen)
                {
                    app.ShowMap();
                    return;
                }
                if (!owned)
                {
                    if (save.EggReady && !ready)
                    {
                        pet = data.incubating;
                        DrawPanel();
                        return;
                    }
                    if (!open)
                    {
                        if (needNest)
                            Select(6);
                        else
                            app.OpenMarket();
                        return;
                    }
                    if (!active)
                    {
                        if (save.Incubate(pet))
                        {
                            app.Audio.Cue("landing");
                            ShowBuddy();
                            DrawPanel();
                        }
                        return;
                    }
                    if (!ready)
                    {
                        app.ShowMap();
                        return;
                    }
                }
                if (!save.ChoosePet(pet))
                    return;
                if (owned)
                {
                    ShowBuddy();
                    buddy.React(1, save);
                    DrawPanel();
                    app.Audio.Cue("flight");
                }
                else
                    StartCoroutine(Hatch());
            }, split ? 17 : 21);
        }
        IEnumerator Hatch()
        {
            revealing = true;
            var curtain = Full(stage, "Hatching");
            var shade = curtain.gameObject.AddComponent<Image>();
            shade.color = new Color(.012f, .032f, .14f, .79f);
            var egg = EggIcon(curtain, pet, 230, 411, 212);
            var stars = new RectTransform[12];
            for (int i = 0; i < stars.Length; i++)
            {
                var star = Emblem.Draw(curtain, "star", 230, 411, 12 + (i % 3) * 5);
                star.color = i % 2 == 0 ? SkywordApp.EggColor(pet) : Gold;
                star.rectTransform.pivot = Vector2.one * .5f;
                stars[i] = star.rectTransform;
            }
            app.Audio.Cue("chest");
            for (float t = 0; t < 1; t += Time.unscaledDeltaTime / .87f)
            {
                for (int i = 0; i < stars.Length; i++)
                {
                    float angle = i * PI / 6 + 9 * t * t, r = 176 - 125 * t * t;
                    stars[i].anchoredPosition = new Vector2(230 + r * Cos(angle), -411 + Sin(angle) * r * .76f);
                    stars[i].localScale = Vector3.one * (.75f + .32f * Sin(angle));
                    stars[i].localRotation = Quaternion.Euler(0, 0, -angle * Rad2Deg);
                }
                egg.rectTransform.localRotation = Quaternion.Euler(0, 0, Sin(t * t * 46) * t * 14);
                egg.rectTransform.anchoredPosition = new Vector2(230, -411 + Abs(Sin(t * PI * 3)) * t * 32);
                egg.rectTransform.localScale = Vector3.one * (1 + t * t * .3f);
                yield return null;
            }
            foreach (var item in stars)
                item.gameObject.SetActive(false);
            egg.enabled = false;
            app.Audio.Cue("bonus");
            StartCoroutine(UiMotion.Burst(curtain, Vector2.up * 40, 47, 304));
            var reveal = Stamp(curtain, Buddy(save), 230, 405, 260, 260);
            Caption(curtain, Say("Hoş geldin, ", "Welcome, ") + Skies.Pet(pet) + "!", 15, 563, 430, 60, 32, Gold);
            Caption(curtain, SaveManager.EggTier(pet), 32, 218, 396, 42, 26, SkywordApp.EggColor(pet));
            if (pet < 5)
                Caption(curtain, Say("Profil resmi açıldı", "Portrait unlocked"), 32, 622, 396, 43, 21, Cream);
            for (float t = 0; t < 1; t += Time.unscaledDeltaTime / 1.65f)
            {
                reveal.rectTransform.localScale = Vector3.one * (1 - Pow(1 - t, 9) * Cos(t * 18));
                reveal.rectTransform.anchoredPosition = new Vector2(230, -405 + 14 * Sin(t * PI * 2));
                yield return null;
            }
            Recycle(curtain);
            revealing = false;
            ShowBuddy();
            DrawPanel();
        }
        void SkyPanel()
        {
            var p = controls;
            for (int i = 0; i < Skies.Count; i++)
            {
                int k = i;
                var b = Key(p, "Sky" + i, "", 20 + 70 * (i % 6), 72 + 65 * (i / 6), 65, 62, spell == i ? "gold" : "well", () => { spell = k; DrawPanel(); });
                var icon = Stamp(b.transform, WeatherIcon(i), 32, 28, 48, 48);
                if (!save.Knows(i))
                {
                    icon.color = Craft.LockedTint;
                    Craft.Icon(b.transform, "padlock", 41, 32, 21);
                }
                if (i == data.weather)
                    Emblem.Draw(b.transform, "star", 41, 32, 22);
            }
            bool known = save.Knows(spell);
            Caption(p, Skies.Name(spell) + "   •   " + save.Discovered + "/12", 24, 202, 412, 33, 21, Gold);
            Txt(p, (known ? Say("Keşif kelimeleri", "Example words") : Say("Bu kelimelerden birini kur", "Find one in a level")) + "   " + Skies.Clue(spell), 18, 236, 424, 40, 15, Cream);
            Key(p, "ClearSky", Say("Açık gök", "Clear sky"), 22, 284, 143, 68, "nav", () => { save.SetSky(-1); sky.Show(-1); DrawPanel(); }, 16);
            Key(p, "UseSky", known ? Say("Adada göster", "Show on island") : Say("Kelime ara", "Find words"), 176, 284, 259, 68, "blue", () =>
            {
                if (!known)
                {
                    app.ShowMap();
                    return;
                }
                if (save.SetSky(spell))
                {
                    sky.Show(spell);
                    app.Audio.Cue("ready");
                    DrawPanel();
                }
            }, 18);
        }
    }
}
