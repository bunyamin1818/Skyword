using System;
using UnityEngine;

namespace Skyword.Core
{
    [Serializable]
    public sealed class SaveState
    {
        public int version = 4;
        public int eggMask, shellPoints, islandGuide;
        public bool chestEggs, islandAccess;
        public int incubating = -1;
        public long eggEnd;
        public int[] eggRemaining = new int[6];
        public long[] islandCooldown = new long[6];
        public string[] eggWords = new string[6];
        public int dew, buddy = -1, friends, skyBook, weather = -1;
        public int[] lots = { 0, 1, 2, 3, 4, 5, 6 };
        public long[] buildEnd = new long[7];
        public int[] sites = new int[7], trim = new int[7], bond = new int[6];
        public int currentLevel = 1;
        public int gold = 150, crystals = 0;
        public int starBalance, highScore, chests;
        public int[] stars = new int[51], best = new int[51];
        public int[] stock = new int[5];
        public int kitVersion, gifts, practiced;
        public bool dayBonus, weekBonus;
        public string lastWinDay;
        public long raceEnd, raceNext;
        public int raceWins, raceLosses, racePrize = -1;
        public bool racing;
        public string avatar = "captain";
        public string[] ownedAvatars = { "captain" };
        public string ship = "airship";
        public string[] fleet = { "airship" };
        public bool muted;
        public int music = 65, effects = 85;
        public string profileName = "Kaptan";
        public bool english;
        public string backdrop = "menu_sky";
        public string[] skies = { "menu_sky" };
        public string[] englishAlbum = Array.Empty<string>();
        public int englishRewards;
        public string week;
        public int[] weekly = new int[5];
        public int weekClaim;
        public int[] records = new int[255];
        // Pre-2.1.1 scores have no move history. Keep them outside the new ladder.
        public int[] rankedBest = new int[51], rankedMoves = new int[51];
        public string day;
        public int[] daily = new int[5];
        public int claimed;
        public string[] album = Array.Empty<string>();
        public int albumRewards;
    }

    public sealed partial class SaveManager
    {
        const string Key = "skyword_save_v1";
        public static readonly int[] Goals = { 25, 4, 5, 12, 15000 };
        public static readonly int[] QuestGold = { 60, 60, 90, 75, 80 };
        public const int DailyBonus = 10, WeeklyBonus = 50;
        public int PendingBonus
        {
            get; private set;
        }
        public int TakeBonusNotice()
        {
            int amount = PendingBonus;
            PendingBonus = 0;
            return amount;
        }
        public SaveState Data
        {
            get; private set;
        }
        public string[] Collection => Data.english ? Data.englishAlbum : Data.album;
        public static readonly int[] WeeklyGoals = { 100, 20, 75, 250000, 5 };
        public static readonly int[] WeeklyGold = { 300, 300, 400, 450, 350 };
        const string PreviousKey = Key + "_previous";
        string lastSnapshot;
        bool dirty;
        static bool ValidSnapshot(string json)
        {
            if (string.IsNullOrEmpty(json) || json[0] != '{' || json[json.Length - 1] != '}' ||
                !json.Contains("\"currentLevel\"") || !json.Contains("\"stars\""))
                return false;
            try
            {
                var check = JsonUtility.FromJson<SaveState>(json);
                return check != null && check.version >= 1 && check.currentLevel >= 1 && check.stars != null;
            }
            catch (ArgumentException) { return false; }
        }
        public static string RecoverSnapshot(string current, string previous)
            => ValidSnapshot(current) ? current : ValidSnapshot(previous) ? previous : "";
        static string ReadSnapshot()
        {
            string current = PlayerPrefs.GetString(Key, "");
            string result = RecoverSnapshot(current, PlayerPrefs.GetString(PreviousKey, ""));
            if (result != current && result.Length > 0)
                Debug.LogWarning("Skyword restored the previous local save.");
            return result;
        }
        public void Flush()
        {
            if (!persist || !dirty)
                return;
            string snapshot = JsonUtility.ToJson(Data);
            if (snapshot == lastSnapshot)
            {
                dirty = false;
                return;
            }
            PlayerPrefs.SetString(PreviousKey, lastSnapshot ?? snapshot);
            PlayerPrefs.SetString(Key, snapshot);
            lastSnapshot = snapshot;
            PlayerPrefs.Save();
            dirty = false;
        }
        public void SetLanguage(bool en)
        {
            Data.english = en;
            GameData.English = en;
            Save();
            Flush();
        }
        public bool EquipSky(string id, int price)
        {
            if (Array.IndexOf(Data.skies, id) < 0)
            {
                if (Array.IndexOf(Prizes, id) >= 0 || price < 0 || Data.crystals < price)
                    return false;
                Data.crystals -= price;
                Array.Resize(ref Data.skies, Data.skies.Length + 1);
                Data.skies[Data.skies.Length - 1] = id;
            }
            Data.backdrop = id;
            Save();
            return true;
        }

        readonly bool persist;
        public SaveManager(bool persist = true) : this(persist, persist ? ReadSnapshot() : "") { }
        public static SaveManager PreviewSave(string json, Func<long> clock = null) => new SaveManager(false, json, clock);
        SaveManager(bool persist, string json, Func<long> clock = null)
        {
            this.persist = persist;
            if (persist && !string.IsNullOrEmpty(json))
                lastSnapshot = json;
            buildClock = clock;
            Data = new SaveState();
            if (!string.IsNullOrEmpty(json))
            {
                try
                {
                    JsonUtility.FromJsonOverwrite(json, Data);
                    if (persist && Data.version < 3 && !PlayerPrefs.HasKey("skyword_before_island"))
                    {
                        PlayerPrefs.SetString("skyword_before_island", json);
                        PlayerPrefs.Save();
                    }
                }
                catch (ArgumentException) { Data = new SaveState(); }
            }
            FixIsland();
            if (Data.ownedAvatars == null)
                Data.ownedAvatars = new SaveState().ownedAvatars;
            if (Data.album == null)
                Data.album = Array.Empty<string>();
            Data.currentLevel = Math.Max(1, Data.currentLevel);
            EnsureCapacity(Data.currentLevel);
            if (Data.currentLevel == 50 && Data.stars[50] > 0)
            {
                Data.currentLevel = 51;
                EnsureCapacity(51);
                Save();
            }
            Array.Resize(ref Data.stock, 5);
            Array.Resize(ref Data.daily, Goals.Length);
            for (int i = 1; i < Data.stars.Length; i++)
                Data.stars[i] = Mathf.Clamp(Data.stars[i], 0, 3);

            Data.gold = Mathf.Max(0, Data.gold);
            Data.crystals = Mathf.Max(0, Data.crystals);
            if (Data.englishAlbum == null)
                Data.englishAlbum = Array.Empty<string>();
            if (Data.skies == null || Data.skies.Length == 0)
                Data.skies = new[] { "menu_sky" };
            if (Array.IndexOf(Data.skies, Data.backdrop) < 0)
                Data.backdrop = "menu_sky";
            bool legacy = Data.weekly == null || Data.weekly.Length < WeeklyGoals.Length;
            Array.Resize(ref Data.weekly, WeeklyGoals.Length);
            if (legacy)
            {
                // The former perfect-level count is not a count of earned stars.
                Data.weekly[2] = 0;
                Data.weekClaim &= 3;
                Save();
            }
            for (int i = 1; i < Data.best.Length; i++)
                Data.records[5 * i] = Math.Max(Data.records[5 * i], Data.best[i]);
            if (persist)
                GameData.English = Data.english;
            if (Data.fleet == null || Array.IndexOf(Data.fleet, Data.ship) < 0)
                Data.fleet = new[] { "airship", Data.ship };
            if (Data.version < 2)
            {
                Data.starBalance = TotalStars;
                Data.version = 2;
            }
            if (Data.version < 4)
            {
                // Only a completely untouched 2.0 starter kit can lose its free items.
                if (Data.version == 3 && Data.currentLevel == 1 && TotalStars == 0 && Data.dew == 5 &&
                    Data.friends == 0 && Data.skyBook == 0 && Data.sites[5] == 1 && Structures == 1 &&
                    Data.album.Length == 0 && Data.englishAlbum.Length == 0 && Data.trim[5] == 0)
                {
                    Data.dew = 0;
                    Data.sites[5] = 0;
                }
                Data.incubating = -1;
                Data.version = 4;
                Save();
            }
            if (!Data.chestEggs)
            {
                if (!string.IsNullOrEmpty(json) && json.Contains("\"eggRemaining\""))
                {
                    int[] levels = { 1, 5, 10, 18, 28, 40 };
                    for (int i = 0; i < levels.Length; i++)
                    if (GetStars(levels[i]) > 0)
                        Data.eggMask |= 1 << i;
                }
                Data.chestEggs = true;
                Data.islandAccess = Structures > 0 || Pets > 0 || Data.incubating >= 0 || Array.Exists(Data.buildEnd, t => t > 0);
                if (Data.islandAccess && (HasPet(0) || HasEgg(0)))
                    Data.islandGuide = 3;
                Save();
            }
            UnlockIsland();
            if (Data.kitVersion == 0)
            {
                for (int i = 0; i < 5; i++)
                {
                    int unlock = GameData.Levels.boosterUnlockLevels[i].unlockLevel;
                    bool visited = Data.currentLevel > unlock || Data.stars[unlock] > 0;
                    if (visited)
                    {
                        Data.gifts |= 1 << i;
                        Data.practiced |= 1 << i;
                    }
                    else
                        Data.stock[i] = Math.Max(0, Data.stock[i] - (i == 0 ? 2 : 3));
                }
                Data.kitVersion = 1;
                Array.Clear(Data.weekly, 0, Data.weekly.Length);
                Save();
            }
            if (Data.racing && RaceUnlocked)
                EndRace(false);
            Refresh();
        }

        void EnsureCapacity(int level)
        {
            int length = Math.Max(51, GameData.LapStart(level) + 51);
            length = Math.Max(length, Math.Max(Data.stars?.Length ?? 0, Data.best?.Length ?? 0));
            Array.Resize(ref Data.stars, length);
            Array.Resize(ref Data.best, length);
            Array.Resize(ref Data.rankedBest, length);
            Array.Resize(ref Data.rankedMoves, length);
            Array.Resize(ref Data.records, length * 5);
        }
        static T[] AddOnce<T>(T[] list, T item)
        {
            if (list == null)
                return new[] { item };
            if (Array.IndexOf(list, item) >= 0)
                return list;
            Array.Resize(ref list, list.Length + 1);
            list[list.Length - 1] = item;
            return list;
        }

        public int BeginLesson(int level)
        {
            for (int i = 0; i < 5; i++)
            {
                int unlock = GameData.Levels.boosterUnlockLevels[i].unlockLevel, bit = 1 << i;
                if (Data.currentLevel < unlock)
                    continue;
                if ((Data.gifts & bit) == 0)
                {
                    Data.gifts |= bit;
                    if (i != 0)
                        Data.stock[i] += 2;
                    Save();
                    Flush();
                }
                if (level == unlock && (Data.practiced & bit) == 0 && (i == 0 || Data.stock[i] > 0))
                    return i;
            }
            return -1;
        }
        public void Practice(int i)
        {
            Data.practiced |= 1 << i;
            Save();
            Flush();
        }

        public static int PagePrize(int page) => Mathf.Clamp(2 + page, 3, 7);
        public int Completed(bool weekly)
        {
            var goals = weekly ? WeeklyGoals : Goals;
            var values = weekly ? Data.weekly : Data.daily;
            int n = 0;
            for (int i = 0; i < goals.Length; i++)
            if (values[i] >= goals[i])
                n++;
            return n;
        }

        void AwardSets()
        {
            int amount = 0;
            if (!Data.dayBonus && Completed(false) == Goals.Length)
            {
                Data.dayBonus = true;
                amount += DailyBonus;
            }
            if (!Data.weekBonus && Completed(true) == WeeklyGoals.Length)
            {
                Data.weekBonus = true;
                amount += WeeklyBonus;
            }
            if (amount == 0)
                return;
            PendingBonus += amount;
            Data.crystals += amount;
            Save();
            Flush();
        }

        public void RecordEffects(int obstacles, bool wind)
        {
            Refresh();
            Data.weekly[0] += obstacles;
            if (wind)
                Data.weekly[1]++;
            AwardSets();
            Save();
        }

        public void Save()
        {
            if (persist)
                dirty = true;
        }
        public void Reset()
        {
            PendingBonus = 0;
            lastSnapshot = null;
            Data = new SaveState { english = Data.english, kitVersion = 1, chestEggs = true };
            Refresh();
            Save();
            Flush();
        }

        public bool Refresh()
        {
            bool changed = FinishDue();
            DateTime now = DateTime.Today;
            string today = now.ToString("yyyyMMdd", System.Globalization.CultureInfo.InvariantCulture);
            if (Data.day != today)
            {
                Data.day = today;
                Data.claimed = 0;
                Data.dayBonus = false;
                Array.Clear(Data.daily, 0, Data.daily.Length);
                changed = true;
            }
            string week = now.AddDays(-(((int)now.DayOfWeek + 6) % 7)).ToString("yyyyMMdd", System.Globalization.CultureInfo.InvariantCulture);
            if (Data.week != week)
            {
                Data.week = week;
                Data.lastWinDay = null;
                Data.weekBonus = false;
                Data.weekClaim = 0;
                Array.Clear(Data.weekly, 0, Data.weekly.Length);
                changed = true;
            }
            changed |= RefreshRace();
            if (changed)
                Save();
            return changed;
        }

        public bool IsUnlocked(int level) => level >= 1 && level <= Data.currentLevel;
        public int GetStars(int level) => level >= 1 && level < Data.stars.Length ? Data.stars[level] : 0;
        public int TotalStars
        {
            get
            {
                int total = 0;
                for (int i = 1; i < Data.stars.Length; i++)
                    total += Data.stars[i];
                return total;
            }
        }

        public bool RecordWord(string word, int gold, bool target = false, int points = 0)
        {
            if (string.IsNullOrEmpty(word) || word.Length < GameData.MinLetters)
                return false;
            Refresh();
            VisitSky(word);
            if (target)
                Data.daily[3]++;
            Data.daily[4] += points;
            Data.daily[0]++;
            if (word.Length >= 5)
                Data.daily[1]++;
            Data.gold += gold;
            bool stamp = false;
            var list = Collection;
            if (word.Length >= 3 && Array.IndexOf(list, word) < 0)
            {
                Array.Resize(ref list, list.Length + 1);
                list[list.Length - 1] = word;
                if (Data.english)
                    Data.englishAlbum = list;
                else
                    Data.album = list;
                if (list.Length / 10 > (Data.english ? Data.englishRewards : Data.albumRewards))
                {
                    if (Data.english)
                        Data.englishRewards++;
                    else
                        Data.albumRewards++;
                    Data.crystals += PagePrize(list.Length / 10);
                    stamp = true;
                }
            }
            AwardSets();
            Save();
            return stamp;
        }

        public static int PackCost(int tool) => tool switch { 1 => 750, 3 => 900, 2 => 1050, 4 => 1200, _ => 0 };
        public bool BuyToolPack(int tool)
        {
            int price = PackCost(tool);
            if (price <= 0 || Data.gold < price || Data.currentLevel < GameData.Levels.boosterUnlockLevels[tool].unlockLevel)
                return false;
            Data.gold -= price;
            Data.stock[tool] += 3;
            Save();
            Flush();
            return true;
        }

        public bool Claim(int quest, bool weekly = false)
        {
            Refresh();
            if (quest < 0 || quest >= Goals.Length)
                return false;
            int mask = 1 << quest;
            if (weekly)
            {
                if ((Data.weekClaim & mask) != 0 || Data.weekly[quest] < WeeklyGoals[quest])
                    return false;
                Data.weekClaim |= mask;
                Data.gold += WeeklyGold[quest];
            }
            else
            {
                if ((Data.claimed & mask) != 0 || Data.daily[quest] < Goals[quest])
                    return false;
                Data.claimed |= mask;
                Data.gold += QuestGold[quest];
            }
            Save();
            return true;
        }

        public bool SelectPortrait(string id, int price)
        {
            if (Array.IndexOf(Data.ownedAvatars, id) < 0)
            {
                if (PortraitPet(id) >= 0 || Array.IndexOf(Prizes, id) >= 0 || price < 0 || Data.crystals < price)
                    return false;
                Data.crystals -= price;
                Data.ownedAvatars = AddOnce(Data.ownedAvatars, id);
            }
            Data.avatar = id;
            Save();
            return true;
        }

        public bool SelectShip(string ship, int cost)
        {
            if (string.IsNullOrEmpty(ship) || cost < 0)
                return false;
            if (Array.IndexOf(Data.fleet, ship) < 0)
            {
                if (Array.IndexOf(Prizes, ship) >= 0 || Data.crystals < cost)
                    return false;
                Data.crystals -= cost;
                Array.Resize(ref Data.fleet, Data.fleet.Length + 1);
                Data.fleet[Data.fleet.Length - 1] = ship;
            }
            Data.ship = ship;
            Save();
            return true;
        }

        public static int RankBase(int raw, int stars, int goal)
        {
            if (stars < 1 || stars > 3 || goal <= 0)
                return 0;
            return Math.Min(Math.Max(0, raw), stars == 3 ? goal : goal - 1);
        }
        public static int RankScore(int raw, int stars, int goal, int left)
        {
            // Integer tenths, rounded once. Delaying the last target cannot grow the base.
            long points = RankBase(raw, stars, goal);
            return (int)Math.Min(int.MaxValue, (points * (10L + Math.Max(0, left)) + 5) / 10);
        }
        public static string MultiplierLabel(int left)
        {
            int n = 10 + Math.Max(0, left);
            return "×" + (n / 10) + (GameData.English ? "." : ",") + (n % 10);
        }
        public void CompleteLevel(int level, int stars, int score, int used = -1, int left = 0)
        {
            if (level < 1 || stars < 1 || stars > 3 || score < 0)
                return;
            Refresh();
            EnsureCapacity(level + 1);
            if (used > 0 && left >= 0)
            {
                int goal = GameData.GetLevel(level).starThresholds[2];
                int ranked = RankScore(score, stars, goal, left);
                if (ranked > Data.rankedBest[level] || (ranked == Data.rankedBest[level] && used < Data.rankedMoves[level]))
                {
                    Data.rankedBest[level] = ranked;
                    Data.rankedMoves[level] = used;
                }
            }
            int previous = GetStars(level);
            int victoryGold = VictoryGold(level, stars);
            if (stars > previous)
            {
                Data.starBalance += stars - previous;
                Data.dew += stars - previous + (previous == 0 ? 2 + Data.sites[4] : 0);
                Data.stars[level] = stars;
            }
            Data.daily[2]++;
            Data.weekly[2] += Math.Max(0, stars - previous);
            Data.weekly[3] += score;
            if (Data.lastWinDay != Data.day)
            {
                Data.lastWinDay = Data.day;
                Data.weekly[4]++;
            }
            for (int i = level * 5; i < level * 5 + 5; i++)
            {
                if (score <= Data.records[i])
                    continue;
                for (int j = level * 5 + 4; j > i; j--)
                    Data.records[j] = Data.records[j - 1];
                Data.records[i] = score;
                break;
            }
            if (previous == 0 && level % 10 == 0)
                Data.starBalance += 5;
            Data.currentLevel = Mathf.Max(Data.currentLevel, level + 1);
            UnlockIsland();
            Data.gold += victoryGold;
            if (Data.buddy >= 0 && Data.sites[6] > 0)
                Data.bond[Data.buddy] = Math.Min(Bonds[2], Data.bond[Data.buddy] + Data.sites[5]);
            RefreshRace();
            Data.highScore = Mathf.Max(Data.highScore, score);
            Data.best[level] = Mathf.Max(Data.best[level], score);
            AwardSets();
            Save();
            Flush();
        }
    }
}
