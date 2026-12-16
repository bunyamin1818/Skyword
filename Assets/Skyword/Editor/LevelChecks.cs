using System;
using System.Collections.Generic;
using Skyword.Board;
using Skyword.Data;
using Skyword.Core;
using Skyword.Screens;
using UnityEngine;

namespace Skyword.Editor
{
    public static class LevelChecks
    {
        static void TestIsland()
        {
            GameData.Load();
            bool language = GameData.English;
            try
            {
                GameData.English = false;
                var prev = SaveManager.PreviewSave(@"{""version"":2,""kitVersion"":1,""currentLevel"":4,""stars"":[0,3,2,1],""best"":[0,8300,5200,1700],""gold"":1601,""crystals"":54,""starBalance"":11,""stock"":[3,4,5,6,7],""album"":[""BAL""],""englishAlbum"":[""CAT""],""english"":true,""profileName"":""Ada""}");
                var fromOld = prev.Data;
                if (fromOld.currentLevel != 4 || fromOld.gold != 1601 || fromOld.crystals != 54 || fromOld.starBalance != 11 ||
                    fromOld.best[1] != 8300 || fromOld.stock[3] != 6 || fromOld.profileName != "Ada" || !fromOld.english ||
                    fromOld.englishAlbum[0] != "CAT" || fromOld.album[0] != "BAL" || fromOld.dew != 0 || fromOld.buddy != -1 ||
                    prev.Structures != 0 || prev.ChoosePet(1) || prev.Upgrade(0))
                    throw new InvalidOperationException("1.9 migration granted unearned island content");
                var legacy = SaveManager.PreviewSave(@"{""version"":3,""kitVersion"":1,""currentLevel"":14,""dew"":13,""friends"":8,""buddy"":3,""sites"":[1,0,0,0,0,1],""bond"":[0,0,0,18,0,0],""weather"":1,""skyBook"":2}");
                var restored = SaveManager.PreviewSave(JsonUtility.ToJson(legacy.Data));
                if (restored.Data.dew != 13 || restored.Data.buddy != 3 || restored.Data.sites[0] != 1 || restored.Data.version != 4 ||
                    restored.StageOf(3) != 1 || restored.Data.weather != 1 || restored.EggReady || restored.Data.incubating != -1)
                    throw new InvalidOperationException("2.0 reload failed");
                var six = SaveManager.PreviewSave(@"{""version"":4,""kitVersion"":1,""currentLevel"":12,""dew"":8,""friends"":1,""buddy"":0,""sites"":[1,0,0,0,0,1],""lots"":[5,1,2,3,4,0],""trim"":[1,0,0,0,0,2],""incubating"":1,""eggWords"":["""",""tr:BAL|""]}");
                six.RecordWord("KUM", 0);
                if (six.Data.lots.Length != 7 || six.Data.lots[0] != 5 || six.Data.lots[6] != 6 || six.Data.sites[5] != 1 ||
                    six.Data.trim[5] != 2 || six.EggCount(1) != 1 || six.Data.bond[0] != 0 || six.Incubate(2) || six.EggReady)
                    throw new InvalidOperationException("Six plot migration");
                Debug.Log("PASS 1.9 and 2.0 saves, six lots, no retroactive prizes");
                long clock = 1800000000;
                var eggs = SaveManager.PreviewSave("", () => clock);
                eggs.Data.starBalance = 150;
                eggs.Data.crystals = 500;
                eggs.CompleteLevel(9, 1, 1000);
                if (eggs.IslandUnlocked || eggs.OpenStarChest().egg != -1 || eggs.OpenMarketChest(2).shells != 0 ||
                    eggs.Data.eggMask != 0 || eggs.Upgrade(6))
                    throw new InvalidOperationException("Early egg");
                eggs.CompleteLevel(10, 1, 1000);
                eggs.CompleteLevel(40, 1, 1000);
                if (!eggs.IslandUnlocked || eggs.Data.eggMask != 1 || eggs.EggChance(-1) != 50 ||
                    eggs.EggChance(0) != 200 || eggs.EggChance(1) != 500 || eggs.EggChance(2) != 1000)
                    throw new InvalidOperationException("Island gift or odds");
                var weights = new[] { 0, 45, 30, 15, 8, 2 };
                for (int mask = 0; mask < 64; mask += 2)
                {
                    eggs.Data.eggMask = mask | 1;
                    int sum = 0;
                    for (int id = 1; id < 6; id++)
                    if ((mask & (1 << id)) == 0)
                        sum += weights[id];
                    if (sum != eggs.EggPoolWeight || eggs.EggForRoll(sum) != -1)
                        throw new InvalidOperationException("Egg pool size");
                    var hits = new int[6];
                    for (int r = 0; r < sum; r++)
                        hits[eggs.EggForRoll(r)]++;
                    for (int id = 0; id < 6; id++)
                    if (hits[id] != ((mask & (1 << id)) == 0 ? weights[id] : 0))
                        throw new InvalidOperationException("Weighted egg roll " + mask);
                }
                eggs.Data.eggMask = 1;
                Debug.Log("PASS weighted eggs across 32 collections");
                for (int i = 0; i < 5; i++)
                {
                    int box = i % 4 - 1;
                    eggs.Data.shellPoints = 100 - eggs.ShellGain(box);
                    eggs = SaveManager.PreviewSave(JsonUtility.ToJson(eggs.Data), () => clock);
                    if (eggs.EggChance(box) != 10000)
                        throw new InvalidOperationException("Shell reload");
                    var drop = box < 0 ? eggs.OpenStarChest() : eggs.OpenMarketChest(box);
                    if (drop.egg <= 0 || !eggs.HasEgg(drop.egg) || eggs.MissingEggs != 4 - i || eggs.Data.shellPoints != 0)
                        throw new InvalidOperationException("Duplicate egg or bad reset");
                }
                if (eggs.OpenStarChest().egg != -1 || eggs.OpenMarketChest(1).shells != 0)
                    throw new InvalidOperationException("Completed collection");
                var oldEggs = SaveManager.PreviewSave(@"{""version"":4,""currentLevel"":6,""stars"":[0,1,1,1,1,1],""eggRemaining"":[0,0,0,0,0,0]}");
                if (!oldEggs.HasEgg(0) || !oldEggs.HasEgg(1))
                    throw new InvalidOperationException("Legacy eggs");
                Debug.Log("PASS island gate, first gift, odds, shells, all chests, no duplicates, legacy eggs");
                var s = SaveManager.PreviewSave("", () => clock);
                bool Build(int id)
                {
                    if (!s.Upgrade(id))
                        return false;
                    clock += s.SecondsLeft(id);
                    s.Refresh();
                    return !s.Building(id);
                }
                if (s.ChoosePet(3) || s.Incubate(0) || s.SetSky(9) || s.Structures + s.Discovered + s.Pets + s.Data.dew != 0 ||
                    s.Data.incubating != -1 || s.Data.ownedAvatars.Length != 1 || s.SelectPortrait("fox", 0))
                    throw new InvalidOperationException("Free starters");
                s.Data.dew = 500;
                for (int i = 0; i < 7; i++)
                if (s.Upgrade(i) || s.ChoosePet(i) || s.Incubate(i))
                    throw new InvalidOperationException("Early unlock");
                s.Data.dew = 0;
                s.CompleteLevel(1, 1, 900);
                s.CompleteLevel(1, 1, 900);
                s.Data.islandAccess = true;
                s.Data.eggMask = 1;
                if (s.Data.dew != 3 || !s.Upgrade(6) || s.Data.dew != 0 || s.Incubate(0) || s.SecondsLeft(6) != 20 ||
                    s.Upgrade(6) || s.Rush(6, s.Data.buildEnd[6], 1))
                    throw new InvalidOperationException("Timed hatchery");
                clock += 19;
                s = SaveManager.PreviewSave(JsonUtility.ToJson(s.Data), () => clock);
                if (s.Incubate(0) || s.SecondsLeft(6) != 1)
                    throw new InvalidOperationException("Early building");
                clock += 2;
                s = SaveManager.PreviewSave(JsonUtility.ToJson(s.Data), () => clock);
                if (s.Data.sites[6] != 1 || s.Incubate(1) || !s.Incubate(0) || s.ChoosePet(0))
                    throw new InvalidOperationException("Offline finish");
                s.RecordWord("BAL", 0);
                s.RecordWord("BAL", 0);
                s.RecordWord("AL", 0);
                if (!s.Knows(0) || s.Data.dew != 2 || s.Data.weather != -1 || s.EggCount(0) != 1)
                    throw new InvalidOperationException("Duplicate sky or word");
                s = SaveManager.PreviewSave(JsonUtility.ToJson(s.Data), () => clock);
                foreach (string w in new[] { "BAL", "KUM", "KEDİ", "KAPI", "YOL" })
                    s.RecordWord(w, 0);
                if (!s.WordsDone(0) || s.EggReady || s.ChoosePet(0) || s.RushEgg(0, s.Data.eggEnd, 4))
                    throw new InvalidOperationException("Words cannot bypass the timer");
                s.RecordWord("KİTAP", 0);
                clock += 119;
                s = SaveManager.PreviewSave(JsonUtility.ToJson(s.Data), () => clock);
                if (s.EggReady || s.EggLeft(0) != 1 || s.EggCount(0) != 5)
                    throw new InvalidOperationException("Saved egg clock");
                clock++;
                if (s.RushEgg(0, s.Data.eggEnd, 1))
                    throw new InvalidOperationException("No charge after expiry");
                if (!s.EggReady || s.ChoosePet(3) || s.Pets > 0 || !s.ChoosePet(0) || s.EggReady || s.Pets != 1 ||
                    !s.SelectPortrait("explorer", -1) || s.SelectPortrait("fox", 0))
                    throw new InvalidOperationException("Manual hatch");
                if (s.HasEgg(0))
                    throw new InvalidOperationException("Hatched egg awarded twice");
                for (int n = 0; n < 55; n++)
                {
                    s.RecordWord("KUM", 0);
                    if (s.StageOf(0) != (n == 54 ? 2 : n >= 14 ? 1 : 0))
                        throw new InvalidOperationException("Evolution");
                }
                s.Data.eggMask = 63;
                for (int i = 2; i <= 5; i++)
                    s.CompleteLevel(i, 3, 4200);
                if (!Build(0) || s.Upgrade(0) || s.Data.dew != 18 || !s.SwapSite(0, 5) || s.Data.lots[5] != 0 || !s.Incubate(1))
                    throw new InvalidOperationException("Construction");
                s.RecordWord("YOL", 0);
                for (int i = 6; i <= 50; i++)
                    s.CompleteLevel(i, 3, 4200);
                if (s.Incubate(2) || !Build(6) || !s.Incubate(2))
                    throw new InvalidOperationException("Nest lock");
                s.RecordWord("YOL", 0);
                s.RecordWord("KAPI", 0);
                if (!s.Incubate(1) || s.EggCount(1) != 1 || s.EggCount(2) != 1 || !Build(6))
                    throw new InvalidOperationException("Egg memory");
                for (int i = 1; i < 6; i++)
                {
                    if (i > 1 && !s.Incubate(i))
                        throw new InvalidOperationException("Select egg");
                    if (i == 3)
                    {
                        s.Data.crystals = 50;
                        long until = s.Data.eggEnd;
                        int price = SaveManager.GemCost(s.EggLeft(3));
                        if (s.RushEgg(3, until + 1, price) || s.RushEgg(3, until, price - 1) || !s.RushEgg(3, until, price) ||
                            s.RushEgg(3, until, price) || s.ChoosePet(3) || s.Data.crystals != 50 - price)
                            throw new InvalidOperationException("Egg quote / double charge / word gate");
                    }
                    else
                        clock += s.EggLeft(i);
                    for (int j = 0; j < SaveManager.EggGoals[i]; j++)
                        s.RecordWord("UÇUŞ" + (char)('A' + j), 0);
                    if (!s.EggReady || s.Incubate(5) || !s.ChoosePet(i) || s.Pets != i + 1)
                        throw new InvalidOperationException("Earned egg " + i);
                }
                if (s.Data.ownedAvatars.Length != 6 || s.NextEgg != 5)
                    throw new InvalidOperationException("Portrait progression");
                var q = SaveManager.PreviewSave(JsonUtility.ToJson(s.Data), () => clock);
                q.Data.crystals = 20;
                if (!q.Upgrade(1) || !q.Upgrade(2))
                    throw new InvalidOperationException("Parallel jobs");
                long deadline = q.Data.buildEnd[1];
                if (q.Rush(1, deadline - 1, 8) || q.Rush(1, deadline, 1))
                    throw new InvalidOperationException("Stale quote");
                clock += 75;
                if (!q.Rush(1, deadline, 3) || q.Rush(1, deadline, 3) || q.Data.crystals != 19 || q.Data.sites[1] != 1)
                    throw new InvalidOperationException("Diamond charge");
                clock += 500;
                if (q.Rush(2, q.Data.buildEnd[2], 10) || q.Data.sites[2] != 1 || q.Data.crystals != 19)
                    throw new InvalidOperationException("Late charge");
                for (int n = 1; n <= 3; n++)
                {
                    for (int i = 0; i < 7; i++)
                        q.Data.sites[i] = n;
                    for (int i = 0; i < 6; i++)
                    {
                        q.ChoosePet(i);
                        q.Data.bond[i] = SaveManager.Bonds[n - 1];
                        if (q.Power(i, true) != 0 || q.Power(i, false) != (i <= 2 ? n : 0) || q.Power((i + 1) % 6, false) != 0 ||
                            q.WordPower(5, true, true) != 0 || q.WordPower(5, true, false) != (i == 0 ? 20 * n : 0) ||
                            q.WordPower(3, false, false) != 10 * n || q.WindPrize(false) != 150 || q.ExtraMoves(40, false) != (i == 2 ? n : 0) || q.ExtraMoves(40, true) != 0 || q.WindPrize(true) != 150)
                            throw new InvalidOperationException("Pet power " + i);
                    }
                    q.Data.bond[5] = 0;
                    int gold = q.Data.gold, dew = q.Data.dew;
                    q.CompleteLevel(50 + n, 1, 1000);
                    if (q.Data.gold - gold != 165 + 10 * n || q.Data.dew - dew != 3 + n || q.Data.bond[5] != n || q.DiscoveryDew != 2 + n ||
                        q.WindStart(false) != 5 * n || q.WindStart(true) != 0)
                        throw new InvalidOperationException("Site perk");
                }
                q.Data.sites[6] = 0;
                q.RecordWord("KUM", 0);
                if (q.Data.bond[5] != 3)
                    throw new InvalidOperationException("No growth without hatchery");
                Debug.Log("PASS 7 site perks, 6 pet powers, race isolation, timed construction, offline and rush");
                for (int rank = 0; rank < 3; rank++)
                {
                    var island = SaveManager.PreviewSave("", () => clock);
                    island.Data.currentLevel = 51;
                    island.Data.sites[6] = 3;
                    island.Data.sites[0] = 1;
                    island.Data.sites[1] = 2;
                    island.Data.friends = 1;
                    island.Data.buddy = 0;
                    if (island.SiteCost(0) != 10)
                        throw new InvalidOperationException("Locked passive");
                    island.Data.friends = 63;
                    island.Data.bond[4] = island.Data.bond[5] = SaveManager.Bonds[rank];
                    island.Data.dew = 9 - rank;
                    if (island.SiteCost(2) != 4 || island.SiteCost(0) != 9 - rank || island.SiteCost(1) != 18 - 2 * rank ||
                        !island.Upgrade(0) || island.Data.dew != 0)
                        throw new InvalidOperationException("Cog upgrade discount");
                    island.CompleteLevel(50, 1, 1000);
                    if (island.Data.bond[0] != 0 || island.Work(0) || island.ExtraMoves(1, false) != 0)
                        throw new InvalidOperationException("No second powers");
                    foreach (int pet in new[] { 3, 4, 5 })
                    {
                        island.ChoosePet(pet);
                        if (island.ExtraMoves(1, false) != 0 || island.Power(pet, false) != 0)
                            throw new InvalidOperationException("Island-only pet");
                    }
                    var pets = SaveManager.PreviewSave("", () => clock);
                    pets.Data.currentLevel = 50;
                    pets.Data.sites[6] = 3;
                    pets.Data.friends = 47;
                    pets.Data.dew = 80;
                    pets.Data.eggMask = 16;
                    for (int i = 0; i < 6; i++)
                        pets.Data.bond[i] = SaveManager.Bonds[rank];
                    if (!pets.Upgrade(0) || !pets.Upgrade(2) || !pets.Incubate(4))
                        throw new InvalidOperationException("Speed setup");
                    clock += 17;
                    int Left(int seconds) => (seconds - 17) * (90 - 10 * rank) / 100;
                    if (!pets.Work(5) || !pets.Work(3) || pets.Work(3) ||
                        pets.SecondsLeft(0) != Left(60) || pets.SecondsLeft(2) != Left(240) ||
                        pets.EggLeft(4) != Left(4500) || pets.RechargeLeft(5) != 1800 || pets.RechargeLeft(3) != 3600)
                        throw new InvalidOperationException("Remaining percentage rank " + rank);
                    pets = SaveManager.PreviewSave(JsonUtility.ToJson(pets.Data), () => clock);
                    if (pets.SecondsLeft(2) != Left(240) || pets.EggLeft(4) != Left(4500) || pets.Work(5))
                        throw new InvalidOperationException("Speed reload");
                    pets.Data.friends = 63;
                    foreach (int i in new[] { 0, 1, 2, 4 })
                    if (pets.Work(i))
                        throw new InvalidOperationException("Obsolete reward");
                    for (int id = 1; id <= 50; id++)
                    {
                        var board = new BoardLogic(GameData.GetLevel(id), 100 * rank + id);
                        var remaining = new List<string>(board.targetWords);
                        var gifts = board.PetTiles(rank + 1, remaining);
                        if (gifts.Count != (id < 3 ? 0 : rank + 1))
                            throw new InvalidOperationException("Opening gifts " + id);
                        foreach (var t in gifts)
                        {
                            if (!t.IsSpecial || t.chain || t.shield > 0 || t.bonusPurple || t.special == SpecialType.Joker && !board.AllowsJoker ||
                                t.special == SpecialType.Bomb && !board.AllowsBomb)
                                throw new InvalidOperationException("Gift type");
                        }
                        var route = board.FindHintPath(remaining, out string match);
                        if (route == null || !board.MatchesTargetWord(board.GetWordForPath(route), match))
                            throw new InvalidOperationException("Gift hint");
                        board.ResolveWordPath(route, true, true);
                        remaining.Remove(match);
                        board.ApplyGravityAndRefill(remaining);
                        for (int r = 0; r < 7; r++)
                        for (int c = 0; c < 7; c++)
                        if (board.active[r, c] && board.grid[r, c] == null)
                            throw new InvalidOperationException("Gift refill");
                    }
                }
                Debug.Log("PASS 150 pet boards, rank scaling, refill, island timers and removed rewards");
                var pause = SaveManager.PreviewSave("", () => clock);
                pause.CompleteLevel(1, 1, 1000);
                pause.CompleteLevel(5, 1, 1000);
                pause.Data.sites[6] = 1;
                pause.Data.islandAccess = true;
                pause.Data.eggMask = 3;
                pause.Incubate(0);
                clock += 29;
                pause.Incubate(1);
                clock += 110;
                pause = SaveManager.PreviewSave(JsonUtility.ToJson(pause.Data), () => clock);
                if (pause.EggLeft(0) != 91 || !pause.Incubate(0) || pause.EggLeft(0) != 91 || pause.EggLeft(1) != 490)
                    throw new InvalidOperationException("Paused egg");
                Debug.Log("PASS timed eggs, paid skips, paused timers, pet powers, target checks and recharge");
                int before = s.Data.dew;
                Debug.Log("PASS empty start, manual build, distinct word incubation, nest gates, 6 eggs and portraits");
                for (int lang = 0; lang < 2; lang++)
                {
                    GameData.English = lang == 1;
                    for (int i = 0; i < Skies.Count; i++)
                    {
                        foreach (string word in Skies.WordsFor(i, GameData.English).Split(' '))
                        {
                            if (GameData.BonusMatch(word) != word || Skies.Find(word) != i)
                                throw new InvalidOperationException("Missing sky word " + word);
                            s.RecordWord(word, 0);
                        }
                        if (!s.SetSky(i))
                            throw new InvalidOperationException("Sky selection");
                    }
                }
                if (s.Discovered != 12 || s.Data.dew != before + 22)
                    throw new InvalidOperationException("Language rewards");
                UnityEngine.Debug.Log("PASS island, 12 skies, both languages, unique rewards, 3 stages, eggs and lots");
            }
            finally { GameData.English = language; }
        }
#if UNITY_EDITOR
        [UnityEditor.MenuItem("Skyword/Validate levels")]
#endif
        public static void Run()
        {
            TestIsland();
            GameData.Load();
            bool prior = GameData.English;
            try
            {
                GameData.English = false;
                Verify();
                GameData.English = true;
                Verify();
            }
            finally { GameData.English = prior; }
        }
        static void Verify()
        {
            bool lang = GameData.English;
            int boards = 0, turns = 0, refills = 0;
            var save = new SaveManager(false);
            if (save.Data.crystals != 0)
                throw new InvalidOperationException("Starting crystals");
            foreach (string word in new[] { "BAL", "KUM", "KUM", "ÇİÇEK", "KEDİ", "GÜL", "OKUL", "YOL", "YILDIZ", "KUŞ", "KAPI" })
                save.RecordWord(word, 0);
            if (save.Data.album.Length != 10 || save.Data.starBalance != 0 || save.Data.crystals != 3)
                throw new InvalidOperationException("Album");
            save.SetLanguage(true);
            if (save.Collection.Length != 0)
                throw new InvalidOperationException("Language separation");
            save.RecordWord("SUN", 0);
            save.SetLanguage(false);
            if (save.Collection.Length != 10)
                throw new InvalidOperationException("Album retention");
            save.CompleteLevel(10, 3, 9000);
            save.CompleteLevel(10, 2, 2500);
            if (save.Data.records[50] != 9000 || save.Data.records[51] != 2500)
                throw new InvalidOperationException("Ranking order");
            save.CompleteLevel(10, 3, 3500);
            if (save.Data.weekly[2] != 3 || save.Data.weekly[0] != 0 || save.Data.weekly[1] != 0)
                throw new InvalidOperationException("Weekly objectives");
            save.RecordEffects(100, true);
            if (save.Data.weekly[1] != 1)
                throw new InvalidOperationException("Wind progress");
            for (int i = 0; i < 5; i++)
            {
                int id = GameData.Levels.boosterUnlockLevels[i].unlockLevel;
                if (save.BeginLesson(id) != i || save.BeginLesson(id) != i || save.Data.stock[i] != (i == 0 ? 0 : 2))
                    throw new InvalidOperationException("Unlock " + i);
                save.Practice(i);
                if (save.BeginLesson(id) != -1)
                    throw new InvalidOperationException("Repeat lesson");
            }
            if (!save.Claim(0, true) || save.Claim(0, true))
                throw new InvalidOperationException("Weekly claim");
            save.Data.day = "old";
            save.Refresh();
            if (save.Data.weekly[0] != 100 || save.Data.daily[0] != 0)
                throw new InvalidOperationException("Daily reset");
            save.Data.week = "old";
            save.Refresh();
            if (save.Data.weekly[0] != 0 || save.Data.weekClaim != 0)
                throw new InvalidOperationException("Weekly reset");
            save.Claim(0);
            save.Claim(1);
            if (save.Data.crystals != 3 || save.Claim(1))
                throw new InvalidOperationException("Reward source");
            if (GameData.BonusMatch("AL") != null || GameData.BonusMatch("**") != null || GameData.Words.Contains("AL"))
                throw new InvalidOperationException("Short word");
            int priorGold = save.Data.gold;
            save.RecordWord("AL", 100, true, 1000);
            if (save.Data.daily[0] != 0 || save.Data.gold != priorGold)
                throw new InvalidOperationException("Short word reward");
            for (int n = 0; n < 60; n++)
            {
                save.Data.starBalance = 16;
                int gems = save.Data.crystals;
                var star = save.OpenStarChest();
                if (star == null || star.total < 1 || star.total > 3 || star.diamonds < 5 || star.diamonds > 15 || star.prize != -1 ||
                    save.Data.crystals != gems + star.diamonds || save.Data.gold != priorGold || save.Data.starBalance != 1 || save.OpenStarChest() != null)
                    throw new InvalidOperationException("Star chest");
            }
            var tasks = new SaveManager(false);
            for (int j = 0; j < 25; j++)
                tasks.RecordWord("KİTAP", 0, true, 650);
            for (int j = 1; j <= 25; j++)
                tasks.CompleteLevel(j, 3, 10000);
            for (int j = 0; j < 20; j++)
                tasks.RecordEffects(5, true);
            if (tasks.Data.crystals != 10 || tasks.Completed(true) != 4 || tasks.Data.weekly[4] != 1)
                throw new InvalidOperationException("Daily set or duplicate day");
            for (int j = 0; j < 4; j++)
            {
                tasks.Data.lastWinDay = "earlier";
                tasks.CompleteLevel(1, 2, 5000);
            }
            tasks.RecordWord("KİTAP", 0);
            tasks.CompleteLevel(2, 1, 5000);
            if (tasks.Data.crystals != 60 || tasks.Data.weekly[2] != 75 || tasks.TakeBonusNotice() != 60)
                throw new InvalidOperationException("Weekly set");
            tasks.Data.day = "old";
            tasks.Refresh();
            if (tasks.Data.dayBonus || !tasks.Data.weekBonus || tasks.Completed(false) != 0)
                throw new InvalidOperationException("Day rollover");
            tasks.Data.week = "old";
            tasks.Refresh();
            if (tasks.Data.weekBonus || tasks.Completed(true) != 0)
                throw new InvalidOperationException("Week rollover");
            var albumTest = new SaveManager(false);
            for (int i = 0; i < 30; i++)
            {
                albumTest.RecordWord("ABC" + i, 0);
                albumTest.RecordWord("ABC" + i, 0);
            }
            if (albumTest.Data.crystals != 12 || albumTest.Collection.Length != 30)
                throw new InvalidOperationException("Page prizes");
            GameData.English = lang;
            var gate = new SaveManager(false);
            gate.Data.crystals = 200;
            if (gate.SelectPortrait("eagle", 0) || gate.SelectShip("airship_lunar", 1) || gate.EquipSky("observatory", 1))
                throw new InvalidOperationException("Event item sale");
            if (gate.SelectPortrait("panda", 0) || gate.SelectShip("airship_drake", 1) || gate.EquipSky("lanterns", 1))
                throw new InvalidOperationException("Chest item sale");
            if (!gate.SelectPortrait("star", 10) || !gate.SelectPortrait("star", 10) || !gate.SelectShip("airship_emerald", 15)
                || !gate.EquipSky("menu_sky", 0) || gate.Data.crystals != 175)
                throw new InvalidOperationException("Cosmetics");
            gate.Data.raceEnd = SaveManager.Now + 3600;
            gate.Data.racePrize = 6;
            gate.Data.raceWins = 4;
            gate.Data.raceLosses = 1;
            if (gate.StartRace())
                throw new InvalidOperationException("Legacy race bypass");
            for (int l = 1; l <= SaveManager.LastTutorial; l++)
            {
                gate.Refresh();
                if (gate.Available || gate.StartRace() || gate.Data.raceEnd != 0)
                    throw new InvalidOperationException("Early race " + l);
                gate.CompleteLevel(l, 1, 4000);
            }
            if (!gate.Available || gate.Data.raceEnd < SaveManager.Now + 172798 || gate.Data.raceWins != 4 || gate.Data.raceLosses != 1)
                throw new InvalidOperationException("Race unlock and legacy progress");
            var unlocks = new SaveManager(false);
            unlocks.CompleteLevel(50, 3, 11000);
            if (!unlocks.Available || unlocks.Data.currentLevel != 51 || unlocks.GetStars(51) != 0)
                throw new InvalidOperationException("Lap boundary");
            unlocks.CompleteLevel(51, 3, 12345);
            unlocks.CompleteLevel(115, 3, 14500);
            if (unlocks.Data.weekly[2] != 9 || unlocks.Data.best[50] != 11000 || unlocks.Data.best[51] != 12345)
                throw new InvalidOperationException("Lap records");
            for (int k = 0; k < 3; k++)
            {
                if (!unlocks.StartRace() || unlocks.StartRace())
                    throw new InvalidOperationException("Start race");
                unlocks.EndRace(false);
                unlocks.EndRace(false);
                if (unlocks.Data.raceLosses != k + 1)
                    throw new InvalidOperationException("Double loss");
            }
            if (unlocks.Available || unlocks.StartRace())
                throw new InvalidOperationException("Out of hearts");
            for (int eventId = 6; eventId <= 8; eventId++)
            {
                unlocks.Data.raceNext = 0;
                unlocks.Refresh();
                for (int win = 1; win <= 12; win++)
                {
                    if (!unlocks.StartRace())
                        throw new InvalidOperationException("Start " + win);
                    if (unlocks.EndRace(true) != (win == 12 ? eventId : -1))
                        throw new InvalidOperationException("Prize timing");
                }
                if (unlocks.Available || !unlocks.Owned(eventId))
                    throw new InvalidOperationException("Race reward");
            }
            unlocks.Data.raceNext = 0;
            unlocks.Refresh();
            if (unlocks.Available)
                throw new InvalidOperationException("Chest reward in event");
            for (int kind = 0; kind < 3; kind++)
            {
                int count = 0, legend = 0, myth = 0;
                for (int i = 0; i < SaveManager.Prizes.Length; i++)
                {
                    if (SaveManager.IsEvent(i) || SaveManager.Kind(i) != kind)
                        continue;
                    count++;
                    if (SaveManager.Rarity[i] == 3)
                        legend++;
                    if (SaveManager.Rarity[i] == 4)
                        myth++;
                }
                if (count != 10 || legend != 3 || myth != 1)
                    throw new InvalidOperationException("Prize list");
            }
            var rng = UnityEngine.Random.state;
            UnityEngine.Random.InitState(735);
            for (int b = 0; b < 3; b++)
            {
                var buyer = new SaveManager(false);
                if (buyer.OpenMarketChest(b) != null)
                    throw new InvalidOperationException("Insufficient gems");
                int step = 0;
                for (int r = 0; r < 5; r++)
                {
                    if (buyer.DrawRank(b, step) != r)
                        throw new InvalidOperationException("Roll start");
                    step += buyer.Chance(b, r);
                    if (buyer.DrawRank(b, step - 1) != r)
                        throw new InvalidOperationException("Roll end");
                }
                if (step != new[] { 1500, 3500, 7500 }[b] || buyer.DrawRank(b, step) != -1)
                    throw new InvalidOperationException("Drop chance");
                int gold = buyer.Data.gold;
                buyer.Data.crystals = SaveManager.Prices[b] * 200;
                var seen = new HashSet<int>();
                for (int n = 0; n < 200; n++)
                {
                    var loot = buyer.OpenMarketChest(b);
                    if (loot == null || loot.total < SaveManager.MinItems[b] || loot.total > SaveManager.MaxItems[b])
                        throw new InvalidOperationException("Booster roll");
                    if (loot.prize >= 0 && (!seen.Add(loot.prize) || !buyer.Owned(loot.prize) || SaveManager.IsEvent(loot.prize)))
                        throw new InvalidOperationException("Exclusive prize");
                }
                if (buyer.Data.crystals != 0 || buyer.Data.gold != gold || seen.Count == 0)
                    throw new InvalidOperationException("Chest cost");
            }
            UnityEngine.Random.state = rng;
            for (int round = 0; round < 12; round++)
                for (int seed = 0; seed < 12; seed++)
                {
                    var course = new BoardLogic(GameData.GetLevel(SaveManager.Courses[round]), seed);
                    var rest = new List<string>(course.targetWords);
                    int earned = 0;
                    for (int step = 0; step < SaveManager.Seconds(round) / 6 && earned < SaveManager.Target(round); step++)
                    {
                        var hint = course.FindHintPath(rest, out string word);
                        if (hint == null)
                            throw new InvalidOperationException("Race path " + round);
                        earned += course.ResolveWordPath(hint, true, rest.Remove(word), Math.Min(2, 1 + .25f * step)).scoreGain;
                        course.ApplyGravityAndRefill(rest);
                    }
                    if (earned < SaveManager.Target(round))
                        throw new InvalidOperationException("Race goal " + round);
                }
            var suite = new List<LevelData>(GameData.Levels.levels);
            for (int i = 51; i <= 150; i++)
                suite.Add(GameData.GetLevel(i));
            foreach (int sample in new[] { 201, 350, 500, 1001, 2500 })
                suite.Add(GameData.GetLevel(sample));
            foreach (var level in suite)
            {
                for (int seed = 0; seed < 12; seed++)
                {
                    int id = level.id;
                    void Assert(bool ok, string reason)
                    {
                        if (!ok)
                            throw new InvalidOperationException($"Level {id}, seed {seed}: {reason}");
                    }
                    var board = new BoardLogic(level, seed);
                    var remaining = new List<string>(GameData.GetWords(level));
                    foreach (string target in remaining)
                    {
                        Assert(GameData.BonusMatch(target) == target, "Missing dictionary word " + target);
                        Assert(board.FindWordPath(target) != null, "Missing initial path " + target);
                    }
                    if (id == 3 || id == 4 || id == 5 || id == 12)
                    {
                        var model = new BoardLogic(level, seed);
                        var path = model.tutorialPath;
                        Assert(model.MatchesTargetWord(model.GetWordForPath(path), remaining[0]), "Tutorial route");
                        var first = model.ResolveWordPath(path, true, true);
                        if (id == 3)
                        {
                            Assert(first.spawnedSpecials[0].special == SpecialType.LineH, "Created arrow");
                            model.ApplyGravityAndRefill(new List<string> { remaining[1] }, true);
                            Assert(model.GetWordForPath(model.fallingExample) == remaining[1] && model.grid[2, 3].special == SpecialType.LineV, "Falling example");
                            Assert(model.ResolveWordPath(model.fallingExample, true, true).cleared.Count >= 5, "Column did not clear");
                        }
                        if (id == 4)
                            Assert(first.spawnedSpecials[0].special == SpecialType.Bomb, "Craft bomb");
                        if (id == 5)
                            Assert(first.obstacleHits.Count > 0, "Shield lesson");
                        if (id == 12)
                            Assert(first.cleared.Exists(t => t.special == SpecialType.Joker), "Rainbow lesson");
                    }
                    if (id == 1)
                    {
                        var tutorial = new BoardLogic(level, seed);
                        Assert(tutorial.GetWordForPath(tutorial.tutorialPath) == GameData.Say("BAL", "CAT"), "Opening word changed");
                        Assert(tutorial.ResolveWordPath(tutorial.tutorialPath, true, true).scoreGain == 640, "HTML target score");
                    }
                    Assert(!board.HasStart('!', remaining), "Invalid relay letter");
                    if (seed % 2 != 0)
                        board.ShuffleUnlocked(remaining);
                    int score = 0, outcome = -1;
                    for (int move = 1; move <= level.moves && outcome < 0; move++)
                    {
                        var used = new HashSet<int>();
                        for (int r = 0; r < 7; r++)
                            for (int c = 0; c < 7; c++)
                            {
                                Tile t = board.grid[r, c];
                                Assert((t != null) == level.IsCellActive(r, c), "Invalid board mask");
                                if (t != null)
                                    Assert(used.Add(t.id) && t.row == r && t.col == c, "Misplaced tile");
                            }
                        Assert(used.Count == level.activeCellCount, "Cell count mismatch");
                        foreach (string target in remaining)
                            Assert(board.FindWordPath(target) != null, "Unreachable target " + target);
                        var route = board.FindHintPath(remaining, out var word);
                        Assert(route != null && route.Count > 1, "No playable word");
                        Assert(route.Count >= 3 && board.MatchesTargetWord(board.GetWordForPath(route), word), "Wrong route");
                        for (int j = 1; j < route.Count; j++)
                            Assert(board.AreNeighbors(route[j - 1].row, route[j - 1].col, route[j].row, route[j].col), "Skipped cell");
                        bool targetWord = remaining.Remove(word);
                        var step = board.ResolveWordPath(route, true, targetWord, Math.Min(2, 1 + .25f * (move - 1)));
                        score += step.scoreGain;
                        var old = new Queue<int>[BoardLogic.GridSize];
                        for (int col = 0; col < BoardLogic.GridSize; col++)
                        {
                            old[col] = new Queue<int>();
                            for (int row = BoardLogic.GridSize - 1; row >= 0; row--)
                                if (board.grid[row, col] != null)
                                    old[col].Enqueue(board.grid[row, col].id);
                        }
                        board.ApplyGravityAndRefill(remaining);
                        var after = new HashSet<int>();
                        int spawned = 0;
                        for (int col = 0; col < BoardLogic.GridSize; col++)
                        {
                            for (int row = BoardLogic.GridSize - 1; row >= 0; row--)
                            {
                                var t = board.grid[row, col];
                                Assert((t != null) == level.IsCellActive(row, col), "Hole after refill");
                                if (t == null)
                                    continue;
                                Assert(t.row == row && t.col == col && after.Add(t.id), "Duplicate tile or invalid coordinates");
                                if (old[col].Count > 0)
                                    Assert(t.id == old[col].Dequeue(), "Column order");
                                else
                                {
                                    Assert(!used.Contains(t.id), "Reused cleared tile");
                                    Assert(t.special != SpecialType.Bomb, "Bomb fell from above");
                                    spawned++;
                                }
                                var actual = board.GetWordForPath(new List<Cell> { new Cell(row, col) });
                                Assert(actual == (t.special == SpecialType.Joker ? "*" : t.letter.ToString()), "Letter mismatch");
                            }
                            Assert(old[col].Count == 0, "Lost survivor");
                        }
                        Assert(spawned == step.cleared.Count, "Refill count");
                        refills += spawned;
                        outcome = PuzzleScreen.Outcome(level.starThresholds, score, level.moves - move, remaining.Count == 0);
                        turns++;
                    }
                    Assert(outcome > 0, "Could not clear with legal words");
                    boards++;
                }
            }
            Debug.Log($"PASS {boards} boards, {turns} moves, {refills} new tiles, {GameData.Lang}, albums, quests, scores and currency");
        }
    }
}
