using System;
using UnityEngine;
using static Skyword.Core.GameData;

namespace Skyword.Core
{
    public sealed partial class SaveManager
    {
        public const int Victories = 12, Hearts = 3;
        // Never reorder previously awarded keys. 6,7,8 remain race-only.
        public static readonly string[] Prizes ={
            "panda","airship_scarlet","lanterns","leopard","airship_drake","polar_light",
            "airship_lunar","eagle","observatory",
            "otter","parakeet","raccoon","rabbit","panther","icewolf","firelion","skywyrm",
            "airship_acorn","airship_candy","airship_post","airship_manta","airship_raven","airship_frost","airship_blaze","airship_prism",
            "windmills","lagoon","rosecastle","faerie","seastars","aurora","autumn","sunportal"
        };
        static readonly string[] TitlesTr ={"Kızıl Pilot","Al Sancak","Fener Bahçesi","Kar Kaptanı","Gök Ejderi","Bulut Şelalesi",
            "Ay Yelkeni","Yıldız Kartalı","Gece Rasathanesi",
            "Su Samuru","Yeşil Kanat","Postacı Rakun","Pofuduk","Gece Pençesi","Buz Kurdu","Alev Yelesi","Gök Ejderhası",
            "Palamut","Şeker Rüzgârı","Hava Postası","Mavi Vatoz","Kuzgun","Buz Tacı","Kor Kanat","Işık Ejderi",
            "Yel Değirmeni","Saklı Koy","Gül Sarayı","Peri Ormanı","Deniz Feneri","Kutup Sarayı","Kızıl Vadi","Güneş Kapısı"};
        static readonly string[] TitlesEn ={"Red Pilot","Red Pennant","Lantern Gardens","Snow Captain","Sky Dragon","Cloud Falls",
            "Moon Sailer","Star Eagle","Night Observatory",
            "Sky Otter","Green Wing","Postmaster","Bunny","Night Paw","Frost Wolf","Blaze Mane","Astral Dragon",
            "Acorn","Candy Breeze","Sky Mail","Azure Ray","Raven","Frost Crown","Ember Wing","Prism Dragon",
            "Windmill","Hidden Cove","Rose Palace","Fairy Woods","Lighthouse","Polar Palace","Autumn Vale","Sun Gate"};
        public static readonly int[] Rarity ={0,1,0,1,2,2,5,5,5,
            0,1,2,2,3,3,3,4, 0,0,1,2,3,3,3,4, 0,1,1,2,3,3,3,4};
        public static bool IsEvent(int i) => i >= 6 && i <= 8;
        public static string PrizeName(int i) => (English ? TitlesEn : TitlesTr)[i];
        public static int Kind(int i) => i >= 9 ? (i - 9) / 8 : i == 0 || i == 3 || i == 7 ? 0 : i == 1 || i == 4 || i == 6 ? 1 : 2;
        public static string KindName(int i) => Kind(i) == 0 ? Say("Profil resmi", "Portrait") :
            Kind(i) == 1 ? Say("Gemi", "Airship") : Say("Arka plan", "Backdrop");
        public static string RankName(int rank) => rank switch
        {
            0 => Say("Sıradan", "Common"),
            1 => Say("Nadir", "Rare"),
            2 => Say("Destansı", "Epic"),
            3 => Say("Efsanevi", "Legendary"),
            4 => Say("Mitik", "Mythical"),
            _ => Say("Etkinlik", "Event")
        };
        public static string Tier(int i) => RankName(Rarity[i]);
        public bool Owned(int i) => Array.IndexOf(Kind(i) == 0 ? Data.ownedAvatars : Kind(i) == 1 ? Data.fleet : Data.skies, Prizes[i]) >= 0;
        public bool Equipped(int i) => Prizes[i] == (Kind(i) == 0 ? Data.avatar : Kind(i) == 1 ? Data.ship : Data.backdrop);
        void Grant(int i)
        {
            string key = Prizes[i];
            if (Kind(i) == 0)
                Data.ownedAvatars = AddOnce(Data.ownedAvatars, key);
            else if (Kind(i) == 1)
                Data.fleet = AddOnce(Data.fleet, key);
            else
                Data.skies = AddOnce(Data.skies, key);
        }
        public void Wear(int i)
        {
            if (!Owned(i))
                return;
            if (Kind(i) == 0)
                Data.avatar = Prizes[i];
            else if (Kind(i) == 1)
                Data.ship = Prizes[i];
            else
                Data.backdrop = Prizes[i];
            Save();
            Flush();
        }

        public static readonly int[] Prices = { 15, 35, 75 }, MinItems = { 2, 4, 8 }, MaxItems = { 3, 6, 11 };
        // Absolute chances in 1/10000 units. Finishing a tier never inflates Mythical odds.
        static readonly int[,] Odds = { { 900, 400, 150, 45, 5 }, { 1800, 1000, 500, 180, 20 }, { 2700, 2000, 1500, 1200, 100 } };
        public int RemainingRank(int rank)
        {
            int n = 0;
            for (int i = 0; i < Prizes.Length; i++)
            if (!IsEvent(i) && Rarity[i] == rank && !Owned(i))
                n++;
            return n;
        }
        public int Chance(int box, int rank) => RemainingRank(rank) == 0 ? 0 : Odds[box, rank];
        public int TotalChance(int box)
        {
            int n = 0;
            for (int r = 0; r < 5; r++)
                n += Chance(box, r);
            return n;
        }
        public sealed class Loot
        {
            public int prize = -1, egg = -1, shells, diamonds, total;
            public readonly int[] items = new int[5];
        }
        public const int ShellGoal = 100;
        // Star, bronze, silver, gold. Cosmetic and egg draws are independent.
        static readonly int[] EggOdds = { 50, 200, 500, 1000 }, Shells = { 1, 2, 4, 8 };
        public int ShellGain(int box) => Shells[box + 1];
        public int MissingEggs
        {
            get
            {
                int count = 0;
                for (int i = 1; i < 6; i++)
                if (!HasPet(i) && !HasEgg(i))
                    count++;
                return count;
            }
        }
        public int EggChance(int box)
        {
            if (!IslandUnlocked || MissingEggs == 0)
                return 0;
            return Data.shellPoints + ShellGain(box) >= ShellGoal ? 10000 : EggOdds[box + 1];
        }
        // Index zero is the island gift. Normalize only across missing species.
        static readonly int[] EggWeights = { 0, 45, 30, 15, 8, 2 };
        public static string EggTier(int id) => id == 0 ? Say("Başlangıç", "Starter") : RankName(id - 1);
        public int EggWeight(int id) => id > 0 && id < EggWeights.Length && !HasPet(id) && !HasEgg(id) ? EggWeights[id] : 0;
        public int EggPoolWeight
        {
            get
            {
                int sum = 0;
                for (int i = 1; i < 6; i++)
                    sum += EggWeight(i);
                return sum;
            }
        }
        public int EggForRoll(int roll)
        {
            if (roll < 0)
                return -1;
            for (int i = 1; i < 6; i++)
            {
                roll -= EggWeight(i);
                if (roll < 0)
                    return i;
            }
            return -1;
        }
        void DrawEgg(Loot loot, int box)
        {
            int chance = EggChance(box);
            if (chance == 0)
                return;
            if (UnityEngine.Random.Range(0, 10000) >= chance)
            {
                loot.shells = ShellGain(box);
                Data.shellPoints += loot.shells;
                return;
            }
            int id = EggForRoll(UnityEngine.Random.Range(0, EggPoolWeight));
            if (id < 1)
                return;
            Data.eggMask |= 1 << id;
            Data.shellPoints = 0;
            loot.egg = id;
        }
        void GiveTools(Loot loot, int amount)
        {
            loot.total = amount;
            for (int i = 0; i < amount; i++)
            {
                int k = UnityEngine.Random.Range(0, 5);
                loot.items[k]++;
                Data.stock[k]++;
            }
        }
        public int DrawRank(int box, int roll)
        {
            for (int rank = 0; rank < 5; rank++)
            {
                roll -= Chance(box, rank);
                if (roll < 0)
                    return rank;
            }
            return -1;
        }
        public Loot OpenMarketChest(int box)
        {
            if (box < 0 || box >= Prices.Length || Data.crystals < Prices[box])
                return null;
            var loot = new Loot();
            int rank = DrawRank(box, UnityEngine.Random.Range(0, 10000));
            if (rank >= 0)
            {
                int pick = UnityEngine.Random.Range(0, RemainingRank(rank));
                for (int i = 0; i < Prizes.Length; i++)
                    if (!IsEvent(i) && Rarity[i] == rank && !Owned(i) && pick-- == 0)
                    {
                        loot.prize = i;
                        Grant(i);
                        break;
                    }
            }
            DrawEgg(loot, box);
            Data.crystals -= Prices[box];
            GiveTools(loot, UnityEngine.Random.Range(MinItems[box], MaxItems[box] + 1));
            Save();
            Flush();
            return loot;
        }
        public Loot OpenStarChest()
        {
            if (Data.starBalance < 15)
                return null;
            Data.starBalance -= 15;
            Data.chests++;
            var loot = new Loot { diamonds = UnityEngine.Random.Range(5, 16) };
            DrawEgg(loot, -1);
            Data.crystals += loot.diamonds;
            GiveTools(loot, UnityEngine.Random.Range(1, 4));
            Save();
            Flush();
            return loot;
        }

        public static long Now => DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        public const int LastTutorial = 12;
        public bool RaceUnlocked => Data.currentLevel > LastTutorial;
        public bool Available => RaceUnlocked && Data.raceEnd > Now && Data.raceLosses < Hearts && Data.raceWins < Victories && IsEvent(Data.racePrize);
        public static int Target(int wins) => 1000 + wins * 250 + wins * wins * 9;
        public static int Seconds(int wins) => 90 - wins * 2;
        public static readonly int[] Courses = { 2, 3, 7, 10, 13, 15, 18, 20, 23, 27, 32, 37 };
        public static string Clock(long t)
        {
            t = Math.Max(0, t);
            return t >= 3600 ? (t / 3600).ToString("00") + ":" + ((t / 60) % 60).ToString("00") + ":" + (t % 60).ToString("00") :
                (t / 60).ToString("00") + ":" + (t % 60).ToString("00");
        }
        bool RefreshRace()
        {
            if (!RaceUnlocked)
            {
                if (!Data.racing && Data.raceEnd == 0 && Data.raceNext == 0)
                    return false;
                Data.racing = false;
                if (Data.raceEnd <= Now || Data.raceWins >= Victories || Data.raceLosses >= Hearts)
                    Data.raceWins = Data.raceLosses = 0;
                Data.raceEnd = Data.raceNext = 0;
                return true;
            }
            if (Data.racing || Available)
                return false;
            long now = Now;
            if (Data.raceEnd > 0)
            {
                Data.raceNext = Data.raceEnd + 86400;
                Data.raceEnd = 0;
                if (Data.raceNext > now)
                    return true;
            }
            if (now < Data.raceNext)
                return false;
            for (int i = 6; i <= 8; i++)
            {
                if (Owned(i))
                    continue;
                if (Data.raceNext != 0 || Data.racePrize != i || Data.raceLosses >= Hearts || Data.raceWins >= Victories)
                    Data.raceWins = Data.raceLosses = 0;
                Data.racePrize = i;
                Data.raceEnd = now + 48 * 3600;
                Data.raceNext = 0;
                return true;
            }
            return false;
        }
        public bool StartRace()
        {
            if (!Available || Data.racing)
                return false;
            Data.racing = true;
            Save();
            Flush();
            return true;
        }
        public int EndRace(bool won)
        {
            if (!Data.racing)
                return -1;
            Data.racing = false;
            int prize = -1;
            if (won && Available)
            {
                if (++Data.raceWins == Victories)
                {
                    prize = Data.racePrize;
                    Grant(prize);
                }
            }
            else
                Data.raceLosses++;
            if (!Available)
            {
                Data.raceEnd = 0;
                Data.raceNext = Now + 86400;
            }
            Save();
            Flush();
            return prize;
        }
    }
}
