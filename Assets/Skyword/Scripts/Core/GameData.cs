using System;
using System.Collections.Generic;
using Skyword.Data;
using UnityEngine;

namespace Skyword.Core
{
    public static class GameData
    {
        public const int MinLetters = 3;
        public static LevelsDatabase Levels
        {
            get; private set;
        }
        public static BiomesDatabase Biomes
        {
            get; private set;
        }
        public static HashSet<string> TurkishWords
        {
            get; private set;
        }
        public static HashSet<string> EnglishWords
        {
            get; private set;
        }
        public static bool English;
        public static string Lang => English ? "en" : "tr";
        public static HashSet<string> Words => English ? EnglishWords : TurkishWords;
        static readonly Dictionary<char, List<string>> trIndex = new Dictionary<char, List<string>>(), enIndex = new Dictionary<char, List<string>>();
        static readonly Dictionary<int, List<string>> trLengths = new Dictionary<int, List<string>>(), enLengths = new Dictionary<int, List<string>>();
        static readonly List<string> empty = new List<string>();
        public static List<string> StartingWith(char c) => (English ? enIndex : trIndex).TryGetValue(c, out var list) ? list : empty;
        static void Index(HashSet<string> words, Dictionary<char, List<string>> index)
        {
            var lengths = index == trIndex ? trLengths : enLengths;
            foreach (var w in words)
            {
                if (w.Length >= MinLetters && w.Length <= 10)
                {
                    if (!lengths.TryGetValue(w.Length, out var group))
                        lengths.Add(w.Length, group = new List<string>());
                    group.Add(w);
                }
                if (w.Length < 3 || w.Length > 10)
                    continue;
                if (!index.TryGetValue(w[0], out var list))
                    index.Add(w[0], list = new List<string>());
                list.Add(w);
            }
            foreach (var list in index.Values)
                list.Sort((a, b) => a.Length.CompareTo(b.Length));
        }
        public static string Say(string tr, string en) => English ? en : tr;
        public static bool Loaded
        {
            get; private set;
        }

        static readonly string[] laterTr = "ORMANCI TOHUM YAPRAK ÇINAR MEŞE FİDAN KİRAZ BADEM CEVİZ FINDIK TAVŞAN SİNCAP KİRPİ PANDA SERÇE BAYKUŞ LEYLEK MARTI BÜLBÜL KANAT LİMAN İSKELE KÜREK ÇAPA DÜMEN GÜVERTE TEKNE VAPUR BALIK YUNUS BALİNA MERCAN İNCİ KABUK YOSUN KUMSAL ADALET UMUT SEVİNÇ NEŞE BULMACA CEVAP KALEM DEFTER SAYFA ROMAN MASAL ŞİİR MÜZİK KEMAN DAVUL PİYANO GİTAR ŞARKI SAHNE PERDE RENK FIRÇA RESİM ÇİZGİ DÜNYA YÖRÜNGE UYDU ROKET UZAY EVREN METEOR IŞIK GÖLGE AYNA BAHAR MEVSİM YAPRAKLI GÖK DOLU MELTEM HORTUM TUFAN ÇİY DAMLA VADİ YAYLA TEPE YAMAÇ PATİKA BİSİKLET TREN TÜNEL DURAK BİLET BALON SEPET YOLCU MOTOR ÇARK SAAT PUS ŞAFAK UFUK GECE".Split(' ');
        static readonly string[] laterEn = "RANGER SEED LEAF MAPLE ACORN SPROUT CHERRY ALMOND WALNUT HAZEL RABBIT BADGER OTTER PANDA SPARROW FALCON STORK HERON ROBIN FEATHER MARINA PIER PADDLE ANCHOR RUDDER VESSEL CANOE FERRY SALMON DOLPHIN WHALE CORAL PEARL SHELL ALGAE SHORE FAIRNESS PROMISE DELIGHT SMILE PUZZLE ANSWER PENCIL PAPER CHAPTER NOVEL FABLE POETRY MUSIC VIOLIN RHYTHM PIANO GUITAR MELODY STAGE CURTAIN COLOR BRUSH PICTURE PANEL EARTH ORBIT COMET ROCKET SPACE COSMOS METEOR BEACON SHADOW MIRROR SPRING SEASON AUTUMN SUMMER DRIZZLE GUST TORNADO FLOOD MIST DROPLET VALLEY PLATEAU RIDGE SLOPE PATH BICYCLE TRAIN TUNNEL STATION TICKET BALLOON BASKET PILOT ENGINE WHEEL CLOCK FOGGY DAWN SUNSET TWILIGHT".Split(' ');
        public static void Load()
        {
            if (Loaded)
                return;
            var levelsAsset = Resources.Load<TextAsset>("Data/levels");
            var biomesAsset = Resources.Load<TextAsset>("Data/biomes");
            var trAsset = Resources.Load<TextAsset>("Data/dictionary_tr");
            var enAsset = Resources.Load<TextAsset>("Data/dictionary_en");

            if (levelsAsset != null)
                Levels = JsonUtility.FromJson<LevelsDatabase>(levelsAsset.text);
            if (biomesAsset != null)
                Biomes = JsonUtility.FromJson<BiomesDatabase>(biomesAsset.text);
            if (trAsset != null)
            {
                var d = JsonUtility.FromJson<WordDictionaryData>(trAsset.text);
                TurkishWords = d != null ? d.BuildWordSet() : new HashSet<string>();
            }
            else
            {
                TurkishWords = new HashSet<string>();
            }
            if (enAsset != null)
            {
                var d = JsonUtility.FromJson<WordDictionaryData>(enAsset.text);
                EnglishWords = d != null ? d.BuildWordSet() : new HashSet<string>();
            }
            else
            {
                EnglishWords = new HashSet<string>();
            }
            for (int i = 0; i < Skies.Count; i++)
            {
                TurkishWords.UnionWith(Skies.WordsFor(i, false).Split(' '));
                EnglishWords.UnionWith(Skies.WordsFor(i, true).Split(' '));
            }
            TurkishWords.UnionWith(laterTr);
            EnglishWords.UnionWith(laterEn);
            Index(TurkishWords, trIndex);
            Index(EnglishWords, enIndex);
            Loaded = true;
            Debug.Log("Skyword data loaded: " + (Levels != null ? Levels.levels.Length : 0) + " levels, " +
                      (TurkishWords != null ? TurkishWords.Count : 0) + " Turkish words.");
        }

        public static LevelData GetLevel(int id)
        {
            if (Levels == null || Levels.levels == null || Levels.levels.Length == 0)
                return null;
            if (id > 50)
                return Voyage(id);
            id = Mathf.Clamp(id, 1, Levels.levels.Length);
            for (int i = 0; i < Levels.levels.Length; i++)
            {
                if (Levels.levels[i] != null && Levels.levels[i].id == id)
                    return Levels.levels[i];
            }
            return Levels.levels[Mathf.Clamp(id - 1, 0, Levels.levels.Length - 1)];
        }

        public static int Local(int level) => 1 + (level - 1) % 50;
        public static int LapStart(int level) => level - Local(level);

        static LevelData Voyage(int id)
        {
            int extra = id - 50;
            var template = GetLevel(31 + (int)((extra * 7L + 3) % 20));
            int lap = (extra - 1) / 50, slot = (extra - 1) % 50;
            int first = (slot * 17 + lap * 7) % 50, second = (slot * 17 + lap * 18) % 50;
            string[] Pair(string[] pool) => new[] { pool[first * 2], pool[second * 2 + 1] };
            var tr = Pair(laterTr);
            var en = Pair(laterEn);
            string[] Letters(string[] targets, string baseLetters)
            {
                var chars = new List<string>(24);
                foreach (char c in targets[0] + targets[1] + baseLetters)
                    chars.Add(c.ToString());
                return chars.ToArray();
            }
            float progress = 1f - 1f / (1 + extra / 140f);
            int goal = 4475 + Mathf.RoundToInt(2950 * progress);
            return new LevelData
            {
                id = id,
                biomeIndex = (Local(id) - 1) / 10,
                biomeId = GetBiome(id).id,
                boardShape = template.boardShape,
                boardMask = template.boardMask,
                boardBounds = template.boardBounds,
                activeCellCount = template.activeCellCount,
                obstacles = template.obstacles,
                moves = 16 - Mathf.FloorToInt(progress * 3),
                wordsTr = tr,
                wordsEn = en,
                lettersTr = Letters(tr, "AEİIORNSTULK"),
                lettersEn = Letters(en, "AEIOURSTLNED"),
                starThresholds = new[] { goal, 7384 + Mathf.RoundToInt(progress * 3600), 10069 + Mathf.RoundToInt(progress * 4100) }
            };
        }

        public static BiomeData GetBiome(int levelId)
        {
            if (Biomes == null || Biomes.biomes == null || Biomes.biomes.Length == 0)
                return null;
            int idx = Mathf.Clamp((Local(levelId) - 1) / Mathf.Max(1, Biomes.levelsPerBiome), 0, Biomes.biomes.Length - 1);
            return Biomes.biomes[idx];
        }

        public static string[] GetWords(LevelData level)
        {
            if (level == null)
                return new string[0];
            if (English)
                return level.wordsEn;
            if (level.wordsTr != null && level.wordsTr.Length > 0)
                return level.wordsTr;
            return level.wordsEn ?? new string[0];
        }

        public static string[] GetLetters(LevelData level)
        {
            if (level == null)
                return new string[0];
            if (English)
                return level.lettersEn;
            if (level.lettersTr != null && level.lettersTr.Length > 0)
                return level.lettersTr;
            return level.lettersEn ?? new string[0];
        }

        public static string BonusMatch(string word)
        {
            if (string.IsNullOrEmpty(word) || word.Length < MinLetters || word.Length > 10)
                return null;
            if (!word.Contains("*"))
                return Words.Contains(word) ? word : null;
            if (!(English ? enLengths : trLengths).TryGetValue(word.Length, out var possible))
                return null;
            foreach (var candidate in possible)
            {
                int i = 0;
                while (i < word.Length && (word[i] == '*' || word[i] == candidate[i]))
                    i++;
                if (i == word.Length)
                    return candidate;
            }
            return null;
        }
    }
}
