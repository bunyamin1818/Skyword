using System;
using UnityEngine;
using static Skyword.Core.GameData;

namespace Skyword.Core
{
    // Indexes are persistent. Extend the lists at the end when adding new discoveries.
    public static class Skies
    {
        public const int Count = 12;
        static readonly string[] tr ={
            "BAL ARI PETEK ALTIN", "GÜNEŞ SABAH SICAK IŞIK", "YAĞMUR DERE NEHİR ŞELALE", "GECE YILDIZ AKŞAM GEZEGEN",
            "KAR BUZ KIŞ BUZUL SOĞUK", "RÜZGAR RÜZGÂR HAVA BULUT PERVANE", "KUŞ KARTAL YUVA KANAT",
            "ŞİMŞEK FIRTINA GÖK GÜRÜLTÜ", "GEMİ YELKEN KAPTAN LİMAN DENİZ", "GÜL ÇİÇEK DAL AĞAÇ PAPATYA",
            "ATEŞ FENER LAMBA ALEV", "GÖKKUŞAĞI RENK GÖKYÜZÜ KRİSTAL ELMAS"};
        static readonly string[] en ={
            "HONEY BEE GOLD", "SUN WARM SUNRISE LIGHT", "RAIN RIVER STREAM WATER", "NIGHT STAR MOON PLANET GALAXY",
            "SNOW FROST WINTER ICE CHILL", "WIND BREEZE CLOUD SKY", "BIRD EAGLE WING NEST",
            "THUNDER STORM LIGHTNING", "SHIP AIRSHIP CAPTAIN HARBOR", "ROSE FLOWER TREE PALM MEADOW",
            "FIRE LAMP FLAME TORCH", "RAINBOW COLOR CRYSTAL MAGIC DIAMOND"};
        static readonly string[] namesTr = { "Bal bahçesi", "Gün doğumu", "Yağmur", "Yıldızlı gece", "Kar yağışı", "Meltem", "Göç kuşları", "Şimşek", "Hava filosu", "Bahar", "Dilek fenerleri", "Gökkuşağı" };
        static readonly string[] namesEn = { "Honey grove", "Sunrise", "Rain", "Starry night", "Snowfall", "Breeze", "Migration", "Lightning", "Air fleet", "Spring", "Sky lanterns", "Rainbow" };
        public static string Name(int i) => i < 0 ? Say("Açık gök", "Clear sky") : (English ? namesEn : namesTr)[i];
        public static string WordsFor(int i, bool enMode) => (enMode ? en : tr)[i];
        public static string Clue(int i)
        {
            string[] words = WordsFor(i, English).Split(' ');
            return words[0] + "  ·  " + words[1];
        }
        static readonly System.Collections.Generic.Dictionary<string, int> dictionaryTr = Index(tr), dictionaryEn = Index(en);
        static System.Collections.Generic.Dictionary<string, int> Index(string[] words)
        {
            var index = new System.Collections.Generic.Dictionary<string, int>(StringComparer.Ordinal);
            for (int i = 0; i < words.Length; i++)
            foreach (string w in words[i].Split(' '))
                index.Add(w, i);
            return index;
        }
        public static int Find(string word) => word != null && (English ? dictionaryEn : dictionaryTr).TryGetValue(word, out int i) ? i : -1;
        public static string Pet(int i) => Say(
            new[] { "Fıstık", "Kıvılcım", "Pamuk", "Kor", "Çark", "Atlas" }[i],
            new[] { "Pip", "Flint", "Cotton", "Ember", "Cog", "Atlas" }[i]);
        public static string Species(int i) => Say(
            new[] { "Minik ejderha", "Kanatlı tilki", "Bulut tavşanı", "Anka kuşu", "Saatçi baykuş", "Gök balinası" }[i],
            new[] { "Sky dragon", "Winged fox", "Cloud bunny", "Phoenix", "Clockwork owl", "Sky whale" }[i]);
        public static string Building(int i) => (English ?
            new[] { "Airship dock", "Word library", "Observatory", "Windmill", "Glass garden", "Sky nest", "Hatchery" } :
            new[] { "Hava limanı", "Kütüphane", "Gözlemevi", "Yel değirmeni", "Çiçek bahçesi", "Gök yuvası", "Kuluçkahane" })[i];
        public static string Stage(int n) => n == 2 ? Say("Efsane", "Legend") : n == 1 ? Say("Gezgin", "Explorer") : Say("Yavru", "Baby");
    }

    public sealed partial class SaveManager
    {
        public static readonly int[] Bonds = { 0, 15, 55 };
        public const int IslandLevel = 10;
        public static readonly int[] EggGoals = { 5, 10, 14, 18, 22, 30 };
        public static readonly int[] EggLengths = { 3, 3, 4, 4, 4, 5 };
        static readonly int[,] Plans = { { 2, 9, 25 }, { 4, 12, 30 }, { 12, 22, 42 }, { 6, 15, 32 }, { 9, 18, 36 }, { 3, 10, 26 }, { 1, 8, 24 } };
        static readonly string[] Portraits = { "explorer", "fox", "cloud", "cat", "owl" };
        public static int PortraitPet(string key) => Array.IndexOf(Portraits, key);
        public int PlanLevel(int id) => Plans[id, Math.Min(Data.sites[id], 2)];
        public bool CanBuild(int id) => IslandUnlocked && id >= 0 && id < 7 && !Building(id) && Data.sites[id] < 3 && Data.currentLevel > PlanLevel(id)
            && (id == 6 || Data.sites[6] > 0 || Data.sites[id] > 0);
        public static int NestRank(int id) => 1 + id / 2;
        public bool IslandUnlocked => Data.islandAccess || Data.currentLevel > IslandLevel;
        void UnlockIsland()
        {
            if (!IslandUnlocked)
                return;
            Data.islandAccess = true;
            if (!HasPet(0) && !HasEgg(0))
            {
                Data.eggMask |= 1;
                Save();
            }
        }
        public bool HasEgg(int id) => id >= 0 && id < 6 && !HasPet(id) &&
            ((Data.eggMask & (1 << id)) != 0 || Data.incubating == id || Data.eggRemaining[id] != 0 || EggCount(id) > 0);
        public bool EggOpen(int id) => IslandUnlocked && HasEgg(id) && Data.sites[6] >= NestRank(id);
        public int EggCount(int id)
        {
            if (id < 0 || id >= 6 || string.IsNullOrEmpty(Data.eggWords[id]))
                return 0;
            int count = 0;
            foreach (char c in Data.eggWords[id])
            if (c == '|')
                count++;
            return count;
        }
        public int NextEgg
        {
            get
            {
                if (Data.incubating >= 0)
                    return Data.incubating;
                for (int i = 0; i < 6; i++)
                if (HasEgg(i))
                    return i;
                for (int i = 0; i < 6; i++)
                if (!HasPet(i))
                    return i;
                return Data.buddy;
            }
        }
        public static readonly int[] EggTime = { 120, 600, 1200, 2400, 4500, 7200 };
        public bool WordsDone(int id) => EggOpen(id) && EggCount(id) >= EggGoals[id];
        public int EggLeft(int id)
        {
            if (id < 0 || id >= 6 || HasPet(id))
                return 0;
            if (id == Data.incubating && Data.eggEnd > 0)
                return (int)Math.Max(0, Math.Min(EggTime[id], Data.eggEnd - BuildNow));
            int left = Data.eggRemaining[id];
            return left == 0 ? EggTime[id] : Math.Max(0, left);
        }
        public bool Ready(int id) => WordsDone(id) && EggLeft(id) == 0;
        public bool RushEgg(int id, long expected, int quote)
        {
            if (id != Data.incubating || !EggOpen(id) || expected != Data.eggEnd)
                return false;
            int cost = GemCost(EggLeft(id));
            if (cost == 0 || cost > quote || Data.crystals < cost)
                return false;
            Data.crystals -= cost;
            Data.eggEnd = BuildNow;
            Data.eggRemaining[id] = -1;
            Save();
            Flush();
            return true;
        }
        public bool EggReady => Ready(Data.incubating);
        public bool Incubate(int id)
        {
            if (!EggOpen(id) || EggReady || Data.incubating == id)
                return false;
            int old = Data.incubating;
            if (old >= 0)
            {
                int left = EggLeft(old);
                Data.eggRemaining[old] = left > 0 ? left : -1;
            }
            int seconds = EggLeft(id);
            Data.incubating = id;
            Data.eggEnd = BuildNow + seconds;
            Save();
            Flush();
            return true;
        }
        void WarmEgg(string word)
        {
            int id = Data.incubating;
            if (!EggOpen(id) || word.Length < EggLengths[id] || WordsDone(id) || word.IndexOf('|') >= 0)
                return;
            string list = Data.eggWords[id] ?? "";
            string key = (Data.english ? "en:" : "tr:") + word + "|";
            if (("|" + list).IndexOf("|" + key, StringComparison.Ordinal) >= 0)
                return;
            Data.eggWords[id] = list + key;
        }
        public static int Cost(int rank) => rank == 0 ? 4 : rank == 1 ? 10 : 20;
        public int UpgradeDiscount => HasPet(4) ? Cut(StageOf(4)) : 0;
        public int SiteCost(int id)
        {
            int rank = Data.sites[id];
            if (rank == 0)
                return id == 6 ? 3 : Cost(0);
            return Cost(rank) * (100 - UpgradeDiscount) / 100;
        }
        public int StageOf(int pet) => Data.bond[pet] >= Bonds[2] ? 2 : Data.bond[pet] >= Bonds[1] ? 1 : 0;
        public int Structures => Array.FindAll(Data.sites, x => x > 0).Length;
        public int Discovered => CountBits(Data.skyBook);
        public int Pets => CountBits(Data.friends);
        static int CountBits(int n)
        {
            int count = 0;
            for (; n > 0; n >>= 1)
                count += n & 1;
            return count;
        }
        public bool Knows(int id) => id >= 0 && id < Skies.Count && (Data.skyBook & (1 << id)) != 0;
        public bool HasPet(int id) => id >= 0 && id < 6 && (Data.friends & (1 << id)) != 0;
        public bool ChoosePet(int id)
        {
            if (id < 0 || id >= 6)
                return false;
            if (!HasPet(id))
            {
                if (Data.incubating != id || !Ready(id))
                    return false;
                Data.friends |= 1 << id;
                Data.incubating = -1;
                Data.eggWords[id] = "";
                Data.eggEnd = 0;
                Data.eggRemaining[id] = 0;
                if (id < Portraits.Length)
                    Data.ownedAvatars = AddOnce(Data.ownedAvatars, Portraits[id]);
            }
            Data.buddy = id;
            Save();
            Flush();
            return true;
        }
        readonly Func<long> buildClock;
        long BuildNow => buildClock == null ? Now : buildClock();
        static readonly int[,] Durations ={
            {60,600,3600},{90,900,5400},{240,1800,7200},{120,1200,5400},
            {180,1500,7200},{75,900,3600},{20,600,2700}};
        public int BuildTime(int id) => Durations[id, Math.Min(2, Data.sites[id])];
        public bool Building(int id) => id >= 0 && id < 7 && Data.buildEnd[id] > 0;
        public int SecondsLeft(int id) => Building(id) ? (int)Math.Max(0, Math.Min(BuildTime(id), Data.buildEnd[id] - BuildNow)) : 0;
        public static int GemCost(int seconds) => seconds <= 0 ? 0 : (int)Math.Ceiling(Math.Sqrt(seconds / 20.0));
        public bool Upgrade(int i)
        {
            if (!CanBuild(i))
                return false;
            int price = SiteCost(i);
            if (Data.dew < price)
                return false;
            Data.dew -= price;
            Data.buildEnd[i] = BuildNow + BuildTime(i);
            Save();
            Flush();
            return true;
        }
        bool FinishDue()
        {
            bool changed = false;
            long now = BuildNow;
            for (int i = 0; i < 7; i++)
            if (Building(i) && Data.buildEnd[i] <= now)
            {
                Data.buildEnd[i] = 0;
                Data.sites[i] = Math.Min(3, Data.sites[i] + 1);
                changed = true;
            }
            if (changed)
                Save();
            return changed;
        }
        public bool Rush(int id, long deadline, int quote)
        {
            if (!Building(id) || deadline != Data.buildEnd[id])
                return false;
            int cost = GemCost(SecondsLeft(id));
            if (cost <= 0)
            {
                FinishDue();
                Flush();
                return false;
            }
            if (cost > quote || Data.crystals < cost)
                return false;
            Data.crystals -= cost;
            Data.buildEnd[id] = 0;
            Data.sites[id]++;
            Save();
            Flush();
            return true;
        }
        public int VictoryGold(int level, int stars)
        {
            if (level <= 0 || stars < 1 || stars > 3)
                return 0;
            int prior = GetStars(level);
            int baseGold = 40 + stars * 25 + Math.Min(level, 50) * 2;
            return (prior == 0 ? baseGold : baseGold / 4 + 25 * Math.Max(0, stars - prior)) + 10 * Data.sites[0];
        }
        public int DiscoveryDew => 2 + Data.sites[2];
        public int Power(int pet, bool race) => !race && pet >= 0 && pet <= 2 && Data.buddy == pet ? 1 + StageOf(pet) : 0;
        public int WordPower(int size, bool target, bool race) => race ? 0 :
            (target ? 20 * Power(0, false) : 10 * Data.sites[1]);
        public int WindStart(bool race) => race ? 0 : 5 * Data.sites[3];
        public int WindPrize(bool race) => 150;
        public int ExtraMoves(int level, bool race) => race || Data.buddy < 0 ? 0 :
            Power(2, race);
        public string CompanionLabel(int id, int level)
        {
            string effect = Skill(id, StageOf(id), false, level);
            return id <= 2 ? effect : Say("Ada gücü  •  ", "Island  •  ") + effect;
        }
        public static string Skill(int id, int tier, bool preview = false, int level = 0)
        {
            string V(int unit) => ((tier + 1) * unit).ToString() + (preview && tier < 2 ? " → " + ((tier + 2) * unit) : "");
            string n = V(1);
            if (level > 0 && id == 1 && level < 3)
                return Say("Özel taşlar 3. bölümde açılır.", "Special tiles unlock at level 3.");
            switch (id)
            {
                case 0:
                    return Say("Hedef başına +" + V(20) + " puan", "Per target +" + V(20) + " pts");
                case 1:
                    return Say("Başlangıçta " + n + " özel taş", "Start with " + n + " special tile" + (tier > 0 || preview ? "s" : ""));
                case 2:
                    return Say("Başlangıçta +" + n + " hamle", "Start with +" + n + (n == "1" ? " move" : " moves"));
                case 3:
                case 5:
                    return JobEffect(id, tier, preview);
                case 4:
                    return Say("Yükseltmede %" + V(10).Replace(" → ", " → %") + " indirim", "Upgrade discount " + V(10).Replace(" → ", "% → ") + "%");
                default:
                    return "";
            }
        }
        public static string SkillTip(int id)
        {
            switch (id)
            {
                case 5:
                    return Say("Bütün inşaatların kalan süresini tek dokunuşla kısaltır. 30 dakikada bir kullanabilirsin.", "Shortens every active build. Use once every 30 minutes.");
                case 1:
                    return Say("Her bölüm başında rastgele harflere ok, bomba veya joker verir. Sadece o bölümde açılmış türler çıkar.", "Random letters gain arrows, bombs or wildcards at the start. Only unlocked types can appear.");
                case 2:
                    return Say("Her bölüme fazladan hamleyle başlarsın. Kullanmadıkların sonraki bölüme taşınmaz.", "Start each level with extra moves. Unused moves do not carry over.");
                case 3:
                    return Say("Kuluçkadaki yumurtanın kalan süresini kısaltır. Saatte bir kullanabilirsin. Kelime hedefi değişmez.", "Shortens incubation once per hour. The word goal stays the same.");
                case 4:
                    return Say("Binaları 2. ve 3. seviyeye yükseltirken daha az çiy harcarsın. İlk inşaatın bedeli değişmez.", "Upgrading any building to rank 2 or 3 costs less dew. The initial build costs the same.");
                default:
                    return Say("Her hedef kelimeyi bulduğunda ek puan kazanırsın. Bonus kelimeler sayılmaz.", "Each target word earns extra points. Bonus words do not count.");
            }
        }
        public static string Benefit(int site, int rank)
        {
            string value(int unit) => rank == 0 ? "+" + unit : rank == 3 ? "+" + (unit * 3) : "+" + (unit * rank) + " → +" + (unit * (rank + 1));
            switch (site)
            {
                case 0:
                    return Say("Her zaferde ", "Each victory ") + value(10) + Say(" altın", " gold");
                case 1:
                    return Say("Bonus kelime başına ", "Per bonus word ") + value(10) + Say(" puan", " points");
                case 2:
                    return Say("Her yeni keşifte ", "Per new discovery ") + value(1) + Say(" damla", " dew");
                case 3:
                    return Say("Başlangıç rüzgârı ", "Starting wind ") + value(5);
                case 4:
                    return Say("İlk kez geçilen bölümde ", "First clear ") + value(1) + Say(" damla", " dew");
                case 5:
                    return Say("Her zaferde dostuna ", "Each win gives your pet ") + value(1) + Say(" bağ puanı", " bond");
                default:
                    return rank == 0 ? Say("İlk 2 türü kuluçkaya alır, dostlarını geliştirir.", "Incubates the first 2 species and enables growth.") :
                    Say("Kuluçkaya uygun tür sayısı ", "Supported egg types ") + (2 * rank) + (rank == 3 ? "" : " → " + (2 * rank + 2));
            }
        }
        public bool SetSky(int i)
        {
            if (i != -1 && !Knows(i))
                return false;
            Data.weather = i;
            Save();
            Flush();
            return true;
        }
        public bool Decorate(int id, int color)
        {
            if (id < 0 || id >= 7 || Data.sites[id] < 1 || color < 0 || color > 2)
                return false;
            Data.trim[id] = color;
            Save();
            Flush();
            return true;
        }
        public bool SwapSite(int site, int spot)
        {
            if (site < 0 || site >= 7 || Data.sites[site] == 0 || spot < 0 || spot >= 7 || InvalidLots())
                return false;
            int old = Array.IndexOf(Data.lots, site);
            Data.lots[old] = Data.lots[spot];
            Data.lots[spot] = site;
            Save();
            Flush();
            return true;
        }
        bool InvalidLots()
        {
            if (Data.lots == null || Data.lots.Length != 7)
                return true;
            for (int i = 0; i < 7; i++)
            if (Array.IndexOf(Data.lots, i) < 0)
                return true;
            return false;
        }
        void FixIsland()
        {
            if (Data.lots?.Length == 6)
            {
                Array.Resize(ref Data.lots, 7);
                Data.lots[6] = 6;
            }
            if (InvalidLots())
                Data.lots = new[] { 0, 1, 2, 3, 4, 5, 6 };
            Array.Resize(ref Data.buildEnd, 7);
            Array.Resize(ref Data.sites, 7);
            Array.Resize(ref Data.trim, 7);
            Array.Resize(ref Data.bond, 6);
            Array.Resize(ref Data.eggWords, 6);
            Array.Resize(ref Data.eggRemaining, 6);
            Array.Resize(ref Data.islandCooldown, 6);
            Data.friends &= 63;
            Data.skyBook &= 4095;
            if (!HasPet(Data.buddy))
                Data.buddy = -1;
            if (!Knows(Data.weather))
                Data.weather = -1;
            Data.dew = Mathf.Max(0, Data.dew);
            for (int i = 0; i < 7; i++)
            {
                Data.sites[i] = Mathf.Clamp(Data.sites[i], 0, 3);
                if (Data.sites[i] == 3 || Data.buildEnd[i] < 0)
                    Data.buildEnd[i] = 0;
                if (i < 6)
                    Data.bond[i] = Mathf.Clamp(Data.bond[i], 0, Bonds[2]);
                Data.trim[i] = Mathf.Clamp(Data.trim[i], 0, 2);
            }
            if (Data.incubating < 0 || Data.incubating >= 6 || HasPet(Data.incubating))
                Data.incubating = -1;
            int active = Data.incubating;
            if (active >= 0 && Data.eggEnd <= 0)
            {
                Data.eggEnd = BuildNow + (EggCount(active) >= EggGoals[active] ? 0 : EggTime[active]);
                Save();
            }
        }
        void VisitSky(string word)
        {
            WarmEgg(word);
            if (Data.sites[6] > 0 && Data.buddy >= 0 && Data.bond[Data.buddy] < Bonds[2])
                Data.bond[Data.buddy]++;
            int id = Skies.Find(word);
            if (id < 0 || Knows(id))
                return;
            Data.skyBook |= 1 << id;
            Data.dew += DiscoveryDew;

        }
    }
}
