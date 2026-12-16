using System;
using System.Collections.Generic;
using Skyword.Board;
using Skyword.Core;
using Skyword.Screens;
using UnityEngine;
using Rand = UnityEngine.Random;

namespace Skyword.Editor
{
    public static class BalanceChecks
    {
        static void Require(bool check, string why)
        {
            if (!check)
                throw new InvalidOperationException(why);
        }
        public static void Run()
        {
            GameData.Load();
            bool lang = GameData.English;
            var state = Rand.state;
            try
            {
                foreach (bool en in new[] { false, true })
                {
                    GameData.English = en;
                    foreach (int errors in new[] { 0, 20, 40 })
                        Campaign(errors);
                }
                Chests();
                Ranking();
                PurchaseAndRecovery();
                SpendLoop();
                BankCoverage();
            }
            finally { GameData.English = lang; Rand.state = state; }
        }
        static void Campaign(int errors)
        {
            Rand.InitState(963);
            var rng = new System.Random(881);
            var save = new SaveManager(false);
            save.Data.english = GameData.English;
            int tries = 0, stars = 0, words = 0, threes = 0, maxAttempts = 0, failures = 0;
            for (int id = 1; id <= 100; id++)
            {
                var level = GameData.GetLevel(id);
                int attempt = 0;
                while (true)
                {
                    tries++;
                    attempt++;
                    Require(attempt <= 100, "Blocked " + id);
                    var b = new BoardLogic(level, id * 257 + attempt);
                    var left = new List<string>(GameData.GetWords(level));
                    int score = 0, streak = 0, charge = 0, drops = 0, outcome = -1, moves = level.moves, chain = 0;
                    char relay = (char)0;
                    while (outcome < 0)
                    {
                        moves--;
                        if (rng.Next(100) < errors)
                        {
                            streak = chain = 0;
                            relay = (char)0;
                        }
                        else
                        {
                            var path = b.FindHintPath(left, out string word);
                            Require(path != null && path.Count >= 3 && b.MatchesTargetWord(b.GetWordForPath(path), word), "Route " + id);
                            bool target = left.Remove(word);
                            streak++;
                            words++;
                            bool carry = relay == word[0];
                            chain = carry ? chain + 1 : 0;
                            relay = id >= 3 ? word[word.Length - 1] : (char)0;
                            charge = Math.Min(125, charge + (word.Length >= 5 ? 55 : word.Length == 4 ? 36 : 22) + (streak - 1) * 8 + (carry ? 15 : 0));
                            var step = b.ResolveWordPath(path, true, target, Math.Min(2, 1 + .25f * (streak - 1)));
                            int points = step.scoreGain + Math.Min(3, chain) * 100;
                            score += points;
                            int gold = 0;
                            if ((word.Length >= 5 || streak >= 3) && drops < 3)
                            {
                                gold = word.Length >= 5 ? 25 : 15;
                                drops++;
                            }
                            save.RecordWord(word, gold, target, points);
                            b.ApplyGravityAndRefill(left);
                            if (!b.HasStart(relay, left))
                                relay = (char)0;
                            if (charge >= 100)
                            {
                                charge -= 100;
                                score += save.WindPrize(false);
                                b.Upgrade(true);
                            }
                        }
                        outcome = PuzzleScreen.Outcome(level.starThresholds, score, moves, left.Count == 0);
                    }
                    if (outcome == 0)
                    {
                        failures++;
                        continue;
                    }
                    maxAttempts = Math.Max(attempt, maxAttempts);
                    save.CompleteLevel(id, outcome, score, level.moves - moves, moves);
                    stars += outcome;
                    if (outcome == 3)
                        threes++;
                    while (save.Data.starBalance >= 15)
                        save.OpenStarChest();
                    if (id == 50 || id == 100)
                    {
                        var data = save.Data;
                        Require(data.starBalance + 15 * data.chests == stars + id / 10 * 5, "Star leakage");
                        Debug.Log($"BAL {GameData.Lang} errors={errors} levels={id} tries={tries} fail={failures} max={maxAttempts} stars={stars} perfect={threes} words={words} unique={save.Collection.Length} gold={data.gold} gems={data.crystals} dew={data.dew} chests={data.chests}");
                    }
                    if (id % 10 == 0)
                        save = SaveManager.PreviewSave(JsonUtility.ToJson(save.Data));
                    break;
                }
            }
        }
        static void Ranking()
        {
            var save = SaveManager.PreviewSave(@"{""currentLevel"":2,""best"":[0,9000],""stars"":[0,3]}");
            Require(save.Data.best[1] == 9000 && save.Data.rankedBest[1] == 0, "Legacy score migration");
            foreach (int id in new[] { 1, 10, 41, 50, 51, 100, 151, 2500 })
            {
                var stage = GameData.GetLevel(id);
                int goal = stage.starThresholds[2];
                Require(SaveManager.RankScore(goal, 3, goal, 0) == goal &&
                    SaveManager.RankScore(1000000, 2, goal, 0) < goal, "Final move threshold");
                for (int left = 1; left <= stage.moves + 3; left++)
                    Require(SaveManager.RankScore(goal, 3, goal, left) > SaveManager.RankScore(1000000, 3, goal, left - 1), "Stalling exploit");
                save.CompleteLevel(id, 3, goal, 6, stage.moves - 6);
                int record = save.Data.rankedBest[id];
                save.CompleteLevel(id, 3, goal * 5, stage.moves, 0);
                save = SaveManager.PreviewSave(JsonUtility.ToJson(save.Data));
                Require(save.Data.rankedBest[id] == record && save.Data.rankedMoves[id] == 6, "Score and move pair");
                save.CompleteLevel(id, 3, goal, 5, stage.moves - 6);
                Require(save.Data.rankedMoves[id] == 5, "Tied score");
            }
            Debug.Log("PASS move multiplier, stalling, legacy scores, tie breaks and record reload");
        }
        static void PurchaseAndRecovery()
        {
            var s = new SaveManager(false);
            s.Data.gold = 5000;
            Require(!s.BuyToolPack(1) && !s.BuyToolPack(0) && !s.BuyToolPack(-1), "Locked purchase");
            s.CompleteLevel(10, 3, 5000);
            int stars = s.Data.starBalance, dew = s.Data.dew, coins = s.Data.gold;
            int quote = s.VictoryGold(10, 3);
            s.CompleteLevel(10, 3, 5000);
            Require(s.Data.starBalance == stars && s.Data.dew == dew && s.Data.gold - coins == quote && quote < 50, "Replay farming");
            for (int tool = 1; tool <= 4; tool++)
            {
                int cost = SaveManager.PackCost(tool), stock = s.Data.stock[tool];
                s.Data.gold = cost - 1;
                Require(!s.BuyToolPack(tool) && s.Data.stock[tool] == stock && s.Data.gold == cost - 1, "Unaffordable pack");
                s.Data.gold = cost;
                Require(s.BuyToolPack(tool) && !s.BuyToolPack(tool) && s.Data.gold == 0 && s.Data.stock[tool] == stock + 3, "Pack debit");
            }
            int[] limits = { 100, 200, 300 };
            Require(PuzzleScreen.Outcome(limits, 320, 1, false) == -1 && PuzzleScreen.Outcome(limits, 320, 0, false) == 2 &&
                PuzzleScreen.Outcome(limits, 320, 1, true) == 3, "Third star opportunity");
            string good = JsonUtility.ToJson(s.Data);
            string prior = SaveManager.RecoverSnapshot(good.Substring(0, good.Length / 2), good);
            Require(prior == good && SaveManager.RecoverSnapshot(good, "{}") == good &&
                SaveManager.PreviewSave(prior).Data.stock[4] == 3, "Recovery");
            Require(SaveManager.RecoverSnapshot("{}", "") == "", "Empty save");
            foreach (bool en in new[] { true, false })
            {
                var fixture = ReviewSession.Create(en);
                var review = SaveManager.PreviewSave(JsonUtility.ToJson(fixture.Data));
                Require(review.Data.currentLevel == 41 && review.Data.english == en && review.Data.incubating == 2 &&
                    review.Data.buddy == 1 && review.Data.sites[6] == 3 && review.Available, "Demo save");
            }
            Debug.Log("PASS shop boundaries, replay payouts, third star, save recovery, review fixtures");
        }

        static void SpendLoop()
        {
            int[] tools = { 1, 3, 2, 4 };
            foreach (int stars in new[] { 1, 2, 3 })
            {
                var save = new SaveManager(false);
                int packs = 0, spent = 0, earned = save.Data.gold, first = 0;
                for (int level = 1; level <= 100; level++)
                {
                    earned += save.VictoryGold(level, stars);
                    save.CompleteLevel(level, stars, GameData.GetLevel(level).starThresholds[stars - 1]);
                    if (level < 10)
                        continue;
                    while (save.BuyToolPack(tools[packs % 4]))
                    {
                        if (first == 0)
                            first = level;
                        spent += SaveManager.PackCost(tools[packs % 4]);
                        packs++;
                    }
                    Require(earned == spent + save.Data.gold && save.Data.gold >= 0, "Gold conservation");
                }
                Require(packs >= 12 && packs <= 25 && first == 10, "Tool affordability");
                Debug.Log($"SPEND stars={stars} gold={earned} packs={packs} spent={spent} left={save.Data.gold}");
            }
        }
        static void BankCoverage()
        {
            foreach (bool english in new[] { true, false })
            {
                GameData.English = english;
                var names = new HashSet<string>();
                for (int id = 1; id <= 50; id++)
                foreach (var w in GameData.GetWords(GameData.GetLevel(id)))
                    names.Add(w);
                int initial = names.Count;
                for (int id = 51; id <= 100; id++)
                foreach (var w in GameData.GetWords(GameData.GetLevel(id)))
                    Require(GameData.Words.Contains(w) && names.Add(w), "Duplicate or missing objective " + w);
                Require(names.Count - initial == 100, "Second lap bank");
            }
            Debug.Log("PASS 100 fresh second-lap objectives in each language");
        }
        static void Chests()
        {
            for (int box = -1; box < 3; box++)
            {
                Rand.InitState(7219 + box);
                var save = new SaveManager(false);
                save.CompleteLevel(10, 1, 800);
                int eggs = 0, items = 0, gems = 0;
                const int samples = 20000;
                for (int j = 0; j < samples; j++)
                {
                    save.Data.eggMask = 1;
                    save.Data.shellPoints = 0;
                    save.Data.starBalance = 15;
                    save.Data.crystals = 100;
                    var loot = box < 0 ? save.OpenStarChest() : save.OpenMarketChest(box);
                    Require(loot != null && loot.egg != 0 && save.Data.crystals == (box < 0 ? 100 + loot.diamonds : 100 - SaveManager.Prices[box]), "Chest debit");
                    if (loot.egg > 0)
                        eggs++;
                    items += loot.total;
                    gems += loot.diamonds;
                }
                double p = new[] { .005, .02, .05, .10 }[box + 1];
                Require(Math.Abs(eggs - samples * p) < 6 * Math.Sqrt(samples * p * (1 - p)), "Unexpected egg frequency");
                Debug.Log($"CHEST box={box} samples={samples} eggs={eggs} items={items} diamonds={gems}");
            }
        }
    }
}
