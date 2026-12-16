using System;
using System.Collections.Generic;
using UnityEngine;

namespace Skyword.Data
{
    [Serializable]
    public class LevelsDatabase
    {
        public int version;
        public int totalLevels;
        public int gridSize;
        public UnlockRule[] featureUnlockLevels;
        public UnlockRule[] boosterUnlockLevels;
        public LevelData[] levels;

        public LevelData GetLevel(int levelId)
        {
            if (levels == null || levels.Length == 0)
            {
                return null;
            }

            int index = Mathf.Clamp(levelId - 1, 0, levels.Length - 1);
            if (levels[index] != null && levels[index].id == levelId)
            {
                return levels[index];
            }

            for (int i = 0; i < levels.Length; i++)
            {
                if (levels[i] != null && levels[i].id == levelId)
                {
                    return levels[i];
                }
            }

            return null;
        }
    }

    [Serializable]
    public class UnlockRule
    {
        public string id;
        public int unlockLevel;
    }

    [Serializable]
    public class BoardBoundsData
    {
        public int minRow;
        public int maxRow;
        public int minCol;
        public int maxCol;
        public int rows;
        public int cols;
    }

    [Serializable]
    public class ObstacleData
    {
        public int row;
        public int col;
        /// <summary>One of: "ice", "chain", "shield".</summary>
        public string type;
    }

    [Serializable]
    public class LevelData
    {
        public int id;
        public int biomeIndex;
        public string biomeId;
        public string boardShape;
        /// <summary>7 rows of 7 characters: '#' = active cell, '.' = empty cell.</summary>
        public string[] boardMask;
        public BoardBoundsData boardBounds;
        public int activeCellCount;
        public int moves;
        public string[] wordsTr;
        public string[] wordsEn;
        public string[] lettersTr;
        public string[] lettersEn;
        /// <summary>Score thresholds for [1-star, 2-star, 3-star].</summary>
        public int[] starThresholds;
        public ObstacleData[] obstacles;
        public string[] unlockedMechanics;
        public string[] newlyUnlockedMechanics;
        public string[] unlockedBoosters;
        public string[] newlyUnlockedBoosters;

        public bool IsCellActive(int row, int col)
        {
            if (boardMask == null || row < 0 || row >= boardMask.Length)
            {
                return false;
            }

            string line = boardMask[row];
            if (string.IsNullOrEmpty(line) || col < 0 || col >= line.Length)
            {
                return false;
            }

            return line[col] == '#';
        }

        public string[] GetWords(string languageCode = "tr")
        {
            return string.Equals(languageCode, "en", StringComparison.OrdinalIgnoreCase)
                ? wordsEn
                : wordsTr;
        }

        public string[] GetLetters(string languageCode = "tr")
        {
            return string.Equals(languageCode, "en", StringComparison.OrdinalIgnoreCase)
                ? lettersEn
                : lettersTr;
        }
    }

    [Serializable]
    public class BiomesDatabase
    {
        public int version;
        public int totalBiomes;
        public int levelsPerBiome;
        public BiomeData[] biomes;

        public BiomeData GetBiomeForLevel(int levelId)
        {
            if (biomes == null || biomes.Length == 0)
            {
                return null;
            }

            int perBiome = levelsPerBiome > 0 ? levelsPerBiome : 10;
            int idx = Mathf.Clamp((levelId - 1) / perBiome, 0, biomes.Length - 1);
            return biomes[idx];
        }
    }

    [Serializable]
    public class BiomeData
    {
        public string id;
        public int index;
        public string nameTr;
        public string nameEn;
        public string subtitleTr;
        public string subtitleEn;
        public int levelStart;
        public int levelEnd;
        public string bgKey;
        public string puzzleBgKey;
        public string musicKey;
        public string bgAssetPath;
        public string puzzleBgAssetPath;
        public string musicAssetPath;
        public string primaryColorHex;
        public string accentColorHex;
        public string pathColorHex;
        public string blendHex;
        /// <summary>One of: "meadow", "desert", "snow", "crystal", "sky".</summary>
        public string particleType;

        public string GetName(string languageCode = "tr")
        {
            return string.Equals(languageCode, "en", StringComparison.OrdinalIgnoreCase)
                ? nameEn
                : nameTr;
        }

        public string GetSubtitle(string languageCode = "tr")
        {
            return string.Equals(languageCode, "en", StringComparison.OrdinalIgnoreCase)
                ? subtitleEn
                : subtitleTr;
        }

        public Color GetPrimaryColor() => ParseHex(primaryColorHex, Color.white);
        public Color GetAccentColor() => ParseHex(accentColorHex, Color.white);
        public Color GetPathColor() => ParseHex(pathColorHex, Color.white);
        public Color GetBlendColor() => ParseHex(blendHex, Color.white);

        private static Color ParseHex(string hex, Color fallback)
        {
            if (!string.IsNullOrEmpty(hex) && ColorUtility.TryParseHtmlString(hex, out Color parsed))
            {
                return parsed;
            }

            return fallback;
        }
    }

    [Serializable]
    public class WordDictionaryData
    {
        public int version;
        public string language;
        public int minWordLength;
        public int maxWordLength;
        public int wordCount;
        public string[] words;

        public HashSet<string> BuildWordSet()
        {
            var set = new HashSet<string>(StringComparer.Ordinal);
            if (words != null)
            {
                for (int i = 0; i < words.Length; i++)
                {
                    if (!string.IsNullOrEmpty(words[i]) && words[i].Length >= Skyword.Core.GameData.MinLetters)
                    {
                        set.Add(words[i]);
                    }
                }
            }

            return set;
        }
    }
}
