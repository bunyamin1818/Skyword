using System;
using System.Collections.Generic;
using Skyword.Core;
using Skyword.Data;
using UnityEngine;

namespace Skyword.Board
{
    public enum SpecialType
    {
        None,
        LineH,
        LineV,
        Bomb,
        Joker
    }

    public struct Cell : IEquatable<Cell>
    {
        public int row;
        public int col;

        public Cell(int row, int col)
        {
            this.row = row;
            this.col = col;
        }

        public bool Equals(Cell other) => row == other.row && col == other.col;

        public override bool Equals(object obj)
        {
            return obj is Cell other && other.row == row && other.col == col;
        }

        public override int GetHashCode()
        {
            return row * 31 + col;
        }
    }

    public class Tile
    {
        public int id;
        public int row;
        public int col;
        public char letter;
        public int colorIndex;
        public SpecialType special;
        public bool ice;
        public bool chain;
        public int shield;
        public bool bonusPurple;

        public bool IsSpecial
        {
            get
            {
                return special != SpecialType.None;
            }
        }
    }

    public class ResolveResult
    {
        public List<Tile> cleared = new List<Tile>();
        public List<Tile> obstacleHits = new List<Tile>();
        public List<Tile> spawnedSpecials = new List<Tile>();
        public int scoreGain;
        public bool mega;
    }

    public class BoardLogic
    {
        public const int GridSize = 7;
        private static readonly int[,] Dirs4 = { { -1, 0 }, { 1, 0 }, { 0, -1 }, { 0, 1 } };
        private static readonly int[,] Dirs8 =
        {
            { -1, -1 }, { -1, 0 }, { -1, 1 }, { 0, -1 }, { 0, 1 }, { 1, -1 }, { 1, 0 }, { 1, 1 }
        };

        public readonly Tile[,] grid = new Tile[GridSize, GridSize];
        public readonly bool[,] active = new bool[GridSize, GridSize];
        public readonly LevelData level;
        public readonly string[] targetWords;
        public readonly string[] letterPool;
        public List<Cell> tutorialPath = new List<Cell>();
        public int minRow, maxRow, minCol, maxCol;

        private readonly System.Random random;
        private int nextTileId = 1;
        private string bonusRoute;

        public BoardLogic(LevelData level, int? seed = null)
        {
            random = seed.HasValue ? new System.Random(seed.Value) : new System.Random();
            this.level = level;
            targetWords = GameData.GetWords(level);
            letterPool = GameData.GetLetters(level);
            BuildMask();
            InitBoard();
        }

        private void BuildMask()
        {
            minRow = GridSize - 1;
            maxRow = 0;
            minCol = GridSize - 1;
            maxCol = 0;
            for (int r = 0; r < GridSize; r++)
            {
                for (int c = 0; c < GridSize; c++)
                {
                    bool on = false;
                    if (level.boardMask != null && r < level.boardMask.Length && level.boardMask[r] != null && c < level.boardMask[r].Length)
                    {
                        on = level.boardMask[r][c] == '#';
                    }
                    active[r, c] = on;
                    if (on)
                    {
                        minRow = Mathf.Min(minRow, r);
                        maxRow = Mathf.Max(maxRow, r);
                        minCol = Mathf.Min(minCol, c);
                        maxCol = Mathf.Max(maxCol, c);
                    }
                }
            }
            if (minRow > maxRow)
            {
                minRow = 0;
                maxRow = GridSize - 1;
                minCol = 0;
                maxCol = GridSize - 1;
                for (int r = 0; r < GridSize; r++)
                    for (int c = 0; c < GridSize; c++)
                        active[r, c] = true;
            }
        }

        public bool IsActive(int row, int col)
        {
            return row >= 0 && row < GridSize && col >= 0 && col < GridSize && active[row, col];
        }

        public bool AllowsDiagonal
        {
            get
            {
                return level.id >= 2;
            }
        }

        public bool AllowsLineBreaker
        {
            get
            {
                return level.id >= 3;
            }
        }

        public bool AllowsBomb
        {
            get
            {
                return level.id >= 4;
            }
        }

        public bool AllowsJoker
        {
            get
            {
                return level.id >= 12;
            }
        }

        public bool CanIncludeInPath(int row, int col)
        {
            if (!IsActive(row, col))
                return false;
            var t = grid[row, col];
            return t != null && !t.chain;
        }

        public bool AreNeighbors(int r1, int c1, int r2, int c2)
        {
            int dr = Math.Abs(r1 - r2);
            int dc = Math.Abs(c1 - c2);
            if (AllowsDiagonal)
                return dr <= 1 && dc <= 1 && (dr != 0 || dc != 0);
            return dr + dc == 1;
        }

        public string GetWordForPath(List<Cell> path)
        {
            var chars = new System.Text.StringBuilder();
            for (int i = 0; i < path.Count; i++)
            {
                var t = grid[path[i].row, path[i].col];
                if (t == null)
                    continue;
                chars.Append(t.special == SpecialType.Joker ? '*' : t.letter);
            }
            return chars.ToString();
        }

        public bool MatchesTargetWord(string pathWord, string targetWord)
        {
            if (pathWord == null || pathWord.Length < GameData.MinLetters || targetWord == null || pathWord.Length != targetWord.Length)
                return false;
            for (int i = 0; i < targetWord.Length; i++)
            {
                if (pathWord[i] != '*' && pathWord[i] != targetWord[i])
                    return false;
            }
            return true;
        }

        public List<Cell> FindWordPath(string word, bool preferDiagonal = false)
        {
            if (string.IsNullOrEmpty(word) || word.Length < GameData.MinLetters)
                return null;
            var visited = new bool[GridSize, GridSize];
            var path = new List<Cell>();
            int steps = 0;
            int maxSteps = 5000;
            int[,] dirs = !AllowsDiagonal ? Dirs4 : (preferDiagonal ? new int[,] { { 1, 1 }, { -1, -1 }, { 1, -1 }, { -1, 1 }, { 0, 1 }, { 1, 0 }, { 0, -1 }, { -1, 0 } } : Dirs8);

            Func<int, int, int, bool> dfs = null;
            dfs = (r, c, idx) =>
            {
                if (++steps > maxSteps)
                    return false;
                var t = grid[r, c];
                if (t == null || t.chain)
                    return false;
                if (t.special != SpecialType.Joker && t.letter != word[idx])
                    return false;
                visited[r, c] = true;
                path.Add(new Cell(r, c));
                if (idx == word.Length - 1)
                    return true;
                for (int d = 0; d < dirs.GetLength(0); d++)
                {
                    int nr = r + dirs[d, 0];
                    int nc = c + dirs[d, 1];
                    if (IsActive(nr, nc) && !visited[nr, nc] && dfs(nr, nc, idx + 1))
                        return true;
                }
                path.RemoveAt(path.Count - 1);
                visited[r, c] = false;
                return false;
            };

            for (int r = minRow; r <= maxRow; r++)
            {
                for (int c = minCol; c <= maxCol; c++)
                {
                    if (!IsActive(r, c))
                        continue;
                    if (dfs(r, c, 0))
                        return new List<Cell>(path);
                }
            }
            return null;
        }

        private void InitBoard()
        {
            var incomplete = new List<string>(targetWords);
            for (int r = 0; r < GridSize; r++)
            {
                for (int c = 0; c < GridSize; c++)
                {
                    if (!active[r, c])
                        continue;
                    grid[r, c] = CreateTile(r, c, RandomLetter(incomplete), SpecialType.None);
                }
            }

            ApplyObstacles();
            if (level.id <= 4)
            {
                for (int i = 0; i < targetWords[0].Length; i++)
                {
                    var p = level.id == 2 ? new Cell(2 + i, 2 + i) : new Cell(3, (level.id == 4 ? 1 : 2) + i);
                    grid[p.row, p.col].letter = targetWords[0][i];
                    tutorialPath.Add(p);
                }
            }
            EnsureTargetWords(incomplete, 1, tutorialPath);
            if (level.id > 4)
                tutorialPath = FindWordPath(targetWords[0]);
            if (level.id == 5 && tutorialPath != null)
            {
                var p = tutorialPath[1];
                var tile = grid[p.row, p.col];
                if (tile.shield == 0)
                {
                    foreach (var other in grid)
                        if (other != null && other.shield > 0)
                        {
                            other.shield = 0;
                            other.bonusPurple = false;
                            tile.shield = 1;
                            tile.bonusPurple = true;
                            break;
                        }
                }
            }
            if (level.id == 12 && tutorialPath != null)
            {
                var p = tutorialPath[tutorialPath.Count / 2];
                var tile = grid[p.row, p.col];
                tile.shield = 0;
                tile.bonusPurple = false;
                tile.special = SpecialType.Joker;
                tile.letter = '★';
            }
        }

        private void ApplyObstacles()
        {
            if (level.obstacles == null)
                return;
            var used = new HashSet<string>();
            for (int i = 0; i < level.obstacles.Length; i++)
            {
                var obs = level.obstacles[i];
                var cell = NearestActive(obs.row, obs.col, used);
                if (!cell.HasValue)
                    continue;
                var t = grid[cell.Value.row, cell.Value.col];
                if (t == null)
                    continue;
                used.Add(cell.Value.row + "," + cell.Value.col);
                if (obs.type == "chain")
                {
                    t.chain = true;
                }
                else
                {
                    t.ice = false;
                    t.shield = 1;
                    t.bonusPurple = true;
                }
            }
        }

        private Cell? NearestActive(int targetRow, int targetCol, HashSet<string> used)
        {
            if (IsActive(targetRow, targetCol) && !used.Contains(targetRow + "," + targetCol))
                return new Cell(targetRow, targetCol);
            Cell? best = null;
            int bestDist = int.MaxValue;
            for (int r = 0; r < GridSize; r++)
            {
                for (int c = 0; c < GridSize; c++)
                {
                    if (!active[r, c] || used.Contains(r + "," + c))
                        continue;
                    int dist = Math.Abs(r - targetRow) + Math.Abs(c - targetCol);
                    if (dist < bestDist)
                    {
                        bestDist = dist;
                        best = new Cell(r, c);
                    }
                }
            }
            return best;
        }

        private Tile CreateTile(int row, int col, char letter, SpecialType special)
        {
            return new Tile
            {
                id = nextTileId++,
                row = row,
                col = col,
                letter = special == SpecialType.Joker ? '★' : letter,
                colorIndex = Mathf.Abs(letter.GetHashCode()) % 6,
                special = special
            };
        }

        private char RandomLetter(List<string> incomplete)
        {
            if (letterPool == null || letterPool.Length == 0)
                return (char)('A' + random.Next(26));
            string chosen = letterPool[random.Next(letterPool.Length)];
            if (string.IsNullOrEmpty(chosen))
                chosen = "A";
            char c = chosen[0];
            if (incomplete != null && incomplete.Count > 0 && random.NextDouble() < 0.38)
            {
                var word = incomplete[random.Next(incomplete.Count)];
                if (!string.IsNullOrEmpty(word))
                {
                    c = word[random.Next(word.Length)];
                }
            }
            return c;
        }

        private bool Plant(string word, HashSet<Cell> reserved, int firstNewId)
        {
            var route = new List<Cell>();
            var best = new List<Cell>();
            int bestCost = int.MaxValue, budget = 1600;
            var dirs = AllowsDiagonal ? Dirs8 : Dirs4;
            int n = dirs.GetLength(0);
            void Search(int r, int c, int cost)
            {
                var cell = new Cell(r, c);
                if (budget <= 0 || !CanIncludeInPath(r, c) || route.Contains(cell))
                    return;
                var tile = grid[r, c];
                if (tile.letter != word[route.Count] && tile.special != SpecialType.Joker)
                {
                    if (reserved.Contains(cell))
                        return;
                    cost += tile.id >= firstNewId ? 1 : 5;
                }
                if (cost >= bestCost)
                    return;
                budget--;
                route.Add(cell);
                if (route.Count == word.Length)
                {
                    bestCost = cost;
                    best.Clear();
                    best.AddRange(route);
                }
                else
                {
                    int start = random.Next(n);
                    for (int i = 0; i < n; i++)
                    {
                        int d = (i + start) % n;
                        Search(r + dirs[d, 0], c + dirs[d, 1], cost);
                    }
                }
                route.RemoveAt(route.Count - 1);
            }
            int offset = random.Next(49);
            for (int i = 0; i < 49; i++)
            {
                int p = (offset + i) % 49;
                Search(p / GridSize, p % GridSize, 0);
            }
            for (int i = 0; i < best.Count; i++)
            {
                var t = grid[best[i].row, best[i].col];
                if (t.special != SpecialType.Joker)
                    t.letter = word[i];
            }
            reserved.UnionWith(best);
            return best.Count != 0;
        }

        public void EnsureTargetWords(List<string> incomplete, int firstNewId = 1, List<Cell> keep = null)
        {
            var reserved = new HashSet<Cell>();
            if (keep != null)
                reserved.UnionWith(keep);
            var missing = new List<string>();
            foreach (string word in incomplete)
            {
                var found = FindWordPath(word);
                if (found != null)
                    reserved.UnionWith(found);
                else
                    missing.Add(word);
            }
            foreach (string word in missing)
            {
                if (Plant(word, reserved, firstNewId))
                    continue;
                // A narrow mask can strand the remaining route. Repack the longer word first.
                var ordered = new List<string>(incomplete);
                ordered.Sort((a, b) => b.Length.CompareTo(a.Length));
                for (int trial = 0; trial < 10; trial++)
                {
                    reserved.Clear();
                    if (ordered.TrueForAll(w => Plant(w, reserved, 1)))
                        break;
                }
                break;
            }
            if (incomplete.Count == 0)
            {
                var levels = GameData.Levels.levels;
                int start = level.biomeIndex * 10;
                var pool = GameData.GetWords(levels[start + random.Next(10)]);
                bonusRoute = pool[random.Next(pool.Length)];
                if (FindWordPath(bonusRoute) == null && !Plant(bonusRoute, reserved, firstNewId))
                {
                    bonusRoute = targetWords[0];
                    Plant(bonusRoute, reserved, firstNewId);
                }
            }
        }

        public ResolveResult ResolveWordPath(List<Cell> path, bool allowSpecialSpawn, bool isTargetWord, float multiplier = 1f)
        {
            var result = new ResolveResult();
            if (path == null || path.Count < GameData.MinLetters)
                return result;
            var targets = new HashSet<int>();
            var adjacentChains = new HashSet<int>();
            for (int i = 0; i < path.Count; i++)
            {
                var p = path[i];
                if (!IsActive(p.row, p.col))
                    continue;
                targets.Add(p.row * GridSize + p.col);
                for (int d = 0; d < 4; d++)
                {
                    int nr = p.row + Dirs4[d, 0];
                    int nc = p.col + Dirs4[d, 1];
                    if (IsActive(nr, nc) && grid[nr, nc] != null && grid[nr, nc].chain)
                        adjacentChains.Add(nr * GridSize + nc);
                }
            }

            int spawnRow = -1, spawnCol = -1;
            SpecialType spawnType = SpecialType.None;
            if (allowSpecialSpawn && path.Count >= 4 && AllowsLineBreaker)
            {
                var last = path[path.Count - 1];
                var prev = path[path.Count - 2];
                var lastTile = grid[last.row, last.col];
                if (lastTile != null && lastTile.special == SpecialType.None && lastTile.shield == 0)
                {
                    spawnRow = last.row;
                    spawnCol = last.col;
                    if (path.Count >= 5 && AllowsBomb)
                    {
                        spawnType = SpecialType.Bomb;
                    }
                    else
                    {
                        int dc = Math.Abs(last.col - prev.col);
                        int dr = Math.Abs(last.row - prev.row);
                        spawnType = dc >= dr ? SpecialType.LineH : SpecialType.LineV;
                    }
                }
            }

            var processed = new HashSet<int>();
            bool expanded = true;
            while (expanded)
            {
                expanded = false;
                var snapshot = new List<int>(targets);
                for (int i = 0; i < snapshot.Count; i++)
                {
                    int key = snapshot[i];
                    if (processed.Contains(key))
                        continue;
                    int r = key / GridSize;
                    int c = key % GridSize;
                    var t = grid[r, c];
                    if (t == null || t.special == SpecialType.None || t.special == SpecialType.Joker)
                        continue;
                    processed.Add(key);
                    expanded = true;
                    if (t.special == SpecialType.LineH)
                    {
                        for (int col = 0; col < GridSize; col++)
                        if (IsActive(r, col))
                            targets.Add(r * GridSize + col);
                    }
                    else if (t.special == SpecialType.LineV)
                    {
                        for (int row = 0; row < GridSize; row++)
                        if (IsActive(row, c))
                            targets.Add(row * GridSize + c);
                    }
                    else if (t.special == SpecialType.Bomb)
                    {
                        for (int dr = -1; dr <= 1; dr++)
                            for (int dc = -1; dc <= 1; dc++)
                                if (IsActive(r + dr, c + dc))
                                    targets.Add((r + dr) * GridSize + (c + dc));
                    }
                }
            }

            foreach (int key in targets)
            {
                int r = key / GridSize;
                int c = key % GridSize;
                if (!IsActive(r, c))
                    continue;
                var t = grid[r, c];
                if (t == null)
                    continue;
                if (r == spawnRow && c == spawnCol)
                {
                    t.special = spawnType;
                    t.letter = spawnType == SpecialType.Joker ? '★' : t.letter;
                    t.ice = false;
                    t.chain = false;
                    t.shield = 0;
                    t.bonusPurple = false;
                    result.spawnedSpecials.Add(t);
                    result.scoreGain += 120;
                    continue;
                }
                if (t.chain)
                {
                    t.chain = false;
                    result.obstacleHits.Add(t);
                    result.scoreGain += 90;
                    continue;
                }
                if (t.ice)
                {
                    t.ice = false;
                    result.obstacleHits.Add(t);
                    result.scoreGain += 90;
                    continue;
                }
                if (t.shield > 0)
                {
                    t.shield = 0;
                    t.bonusPurple = true;
                    result.obstacleHits.Add(t);
                    result.scoreGain += 80;
                    continue;
                }
                grid[r, c] = null;
                result.cleared.Add(t);
                result.scoreGain += t.bonusPurple ? 160 : t.special != SpecialType.None ? 110 : 50;
            }

            foreach (int key in adjacentChains)
            {
                int r = key / GridSize;
                int c = key % GridSize;
                var t = grid[r, c];
                if (t != null && t.chain)
                {
                    t.chain = false;
                    result.obstacleHits.Add(t);
                    result.scoreGain += 90;
                }
            }

            result.mega = processed.Count >= 2;
            if (result.mega)
                result.scoreGain += 350;
            result.scoreGain = Mathf.RoundToInt(result.scoreGain * multiplier);
            result.scoreGain += isTargetWord ? 250 + 120 + path.Count * 40 : 80 + path.Count * 35;
            return result;
        }

        public List<Cell> fallingExample
        {
            get; private set;
        }
        public void ApplyGravityAndRefill(List<string> incomplete, bool teachDrop = false)
        {
            fallingExample = null;
            int firstNewId = nextTileId;
            for (int c = 0; c < GridSize; c++)
            {
                var activeRows = new List<int>();
                for (int r = 0; r < GridSize; r++)
                if (active[r, c])
                    activeRows.Add(r);
                if (activeRows.Count == 0)
                    continue;

                int writeIdx = activeRows.Count - 1;
                for (int i = activeRows.Count - 1; i >= 0; i--)
                {
                    int r = activeRows[i];
                    var t = grid[r, c];
                    if (t == null)
                        continue;
                    int targetRow = activeRows[writeIdx];
                    if (r != targetRow)
                    {
                        grid[targetRow, c] = t;
                        grid[r, c] = null;
                        t.row = targetRow;
                        t.col = c;
                    }
                    writeIdx--;
                }

                for (int i = writeIdx; i >= 0; i--)
                {
                    int r = activeRows[i];
                    SpecialType special = SpecialType.None;
                    double roll = random.NextDouble();
                    if (!teachDrop && AllowsLineBreaker && roll < 0.045)
                    {
                        if (AllowsJoker && roll < 0.015)
                            special = SpecialType.Joker;
                        else
                            special = random.NextDouble() < 0.5 ? SpecialType.LineH : SpecialType.LineV;
                    }
                    var fresh = CreateTile(r, c, RandomLetter(incomplete), special);
                    if (level.id >= 5 && roll >= .045 && roll < .068)
                    {
                        fresh.shield = 1;
                        fresh.bonusPurple = true;
                    }
                    grid[r, c] = fresh;
                }
            }
            if (teachDrop && level.id == 3 && incomplete.Contains(targetWords[1]) &&
                grid[2, 2].id >= firstNewId && grid[2, 3].id >= firstNewId && grid[2, 4].id >= firstNewId)
            {
                fallingExample = new List<Cell>();
                for (int i = 0; i < 3; i++)
                {
                    grid[2, 2 + i].letter = targetWords[1][i];
                    fallingExample.Add(new Cell(2, 2 + i));
                }
                grid[2, 3].special = SpecialType.LineV;
            }
            EnsureTargetWords(incomplete, firstNewId, fallingExample);
        }

        public void ShuffleUnlocked(List<string> incomplete)
        {
            var tiles = new List<Tile>();
            for (int r = 0; r < GridSize; r++)
                for (int c = 0; c < GridSize; c++)
                    if (active[r, c] && grid[r, c] != null && !grid[r, c].chain)
                        tiles.Add(grid[r, c]);

            for (int i = 0; i < tiles.Count; i++)
            {
                int j = random.Next(i, tiles.Count);
                var a = tiles[i];
                var b = tiles[j];
                if (a == b)
                    continue;
                grid[a.row, a.col] = b;
                grid[b.row, b.col] = a;
                int tr = a.row, tc = a.col;
                a.row = b.row;
                a.col = b.col;
                b.row = tr;
                b.col = tc;
            }
            EnsureTargetWords(incomplete);
        }

        // Only offer the relay if a real continuation is present on this board.
        // A joker can resolve several ways, so verify against the same lookup as the UI.
        public bool HasStart(char letter, List<string> remaining)
        {
            bool exists = false;
            foreach (var tile in grid)
                if (tile != null && !tile.chain && tile.special != SpecialType.Joker && tile.letter == letter)
                {
                    exists = true;
                    break;
                }
            if (!exists)
                return false;
            bool StartsHere(string word)
            {
                if (word.Length < 3 || word.Length > 10 || word[0] != letter)
                    return false;
                var route = FindWordPath(word);
                if (route == null)
                    return false;
                string raw = GetWordForPath(route);
                if (raw[0] != letter)
                    return false;
                foreach (string target in remaining)
                    if (MatchesTargetWord(raw, target))
                        return true;
                return GameData.BonusMatch(raw) != null;
            }
            foreach (var word in remaining)
            if (StartsHere(word))
                return true;
            int checks = 0;
            foreach (var word in GameData.StartingWith(letter))
            {
                if (++checks > 80)
                    break;
                if (StartsHere(word))
                    return true;
            }
            return false;
        }

        public List<Cell> FindHintPath(List<string> incomplete, out string hint)
        {
            foreach (var word in incomplete)
            {
                var path = FindWordPath(word);
                if (path != null)
                {
                    hint = word;
                    return path;
                }
            }
            if (bonusRoute != null)
            {
                var path = FindWordPath(bonusRoute);
                if (path != null)
                {
                    hint = bonusRoute;
                    return path;
                }
            }
            foreach (string word in targetWords)
            {
                var path = FindWordPath(word);
                if (path != null)
                {
                    hint = word;
                    return path;
                }
            }
            // A manual letter replacement or swap can break both planned routes.
            foreach (var t in grid)
            {
                if (t == null || t.chain)
                    continue;
                for (int i = 0; i < Dirs8.GetLength(0); i++)
                {
                    var p = new Cell(t.row + Dirs8[i, 0], t.col + Dirs8[i, 1]);
                    if (!CanIncludeInPath(p.row, p.col) || !AreNeighbors(t.row, t.col, p.row, p.col))
                        continue;
                    var start = new Cell(t.row, t.col);
                    for (int j = 0; j < Dirs8.GetLength(0); j++)
                    {
                        var end = new Cell(p.row + Dirs8[j, 0], p.col + Dirs8[j, 1]);
                        if (end.Equals(start) || !CanIncludeInPath(end.row, end.col) || !AreNeighbors(p.row, p.col, end.row, end.col))
                            continue;
                        var route = new List<Cell> { start, p, end };
                        hint = GameData.BonusMatch(GetWordForPath(route));
                        if (hint != null)
                            return route;
                    }
                }
            }
            hint = null;
            return null;
        }

        public bool Swap(Cell a, Cell b)
        {
            if (a.Equals(b) || !CanIncludeInPath(a.row, a.col) || !CanIncludeInPath(b.row, b.col))
                return false;
            var first = grid[a.row, a.col];
            var second = grid[b.row, b.col];
            first.row = b.row;
            first.col = b.col;
            second.row = a.row;
            second.col = a.col;
            grid[a.row, a.col] = second;
            grid[b.row, b.col] = first;
            return true;
        }

        public List<Tile> PetTiles(int count, List<string> remaining)
        {
            var changed = new List<Tile>();
            if (count <= 0 || !AllowsLineBreaker)
                return changed;
            var routes = new HashSet<Cell>();
            foreach (string word in remaining)
            {
                var route = FindWordPath(word);
                if (route != null)
                    routes.UnionWith(route);
            }
            var preferred = new List<Tile>();
            var others = new List<Tile>();
            foreach (var tile in grid)
            {
                if (tile == null || tile.IsSpecial || tile.shield > 0 || tile.chain || tile.ice || tile.bonusPurple)
                    continue;
                var cell = new Cell(tile.row, tile.col);
                if ((level.id <= 5 || level.id == 12) && tutorialPath != null && tutorialPath.Contains(cell))
                    continue;
                (routes.Contains(cell) ? preferred : others).Add(tile);
            }
            var bag = new List<SpecialType> { SpecialType.LineH, SpecialType.LineV };
            if (AllowsBomb)
                bag.Add(SpecialType.Bomb);
            if (AllowsJoker)
                bag.Add(SpecialType.Joker);
            while (changed.Count < count && preferred.Count + others.Count > 0)
            {
                var pool = preferred.Count > 0 ? preferred : others;
                int index = random.Next(pool.Count);
                var tile = pool[index];
                pool.RemoveAt(index);
                int pick = random.Next(bag.Count);
                tile.special = bag[pick];
                if (bag.Count > 1)
                    bag.RemoveAt(pick);
                if (tile.special == SpecialType.Joker)
                    tile.letter = '★';
                changed.Add(tile);
            }
            return changed;
        }

        public Tile Upgrade(bool wind) => Upgrade(wind, out _);
        public Tile Upgrade(bool wind, out bool opened)
        {
            opened = false;
            var options = new List<Tile>();
            var obstacles = new List<Tile>();
            foreach (var t in grid)
            {
                if (t == null)
                    continue;
                if (t.chain || t.shield > 0)
                    obstacles.Add(t);
                else if (!t.IsSpecial && !t.bonusPurple)
                    options.Add(t);
            }
            if (wind && obstacles.Count > 0)
            {
                var t = obstacles[random.Next(obstacles.Count)];
                opened = true;
                t.chain = false;
                t.shield = 0;
            }
            if (options.Count == 0 || !AllowsLineBreaker)
                return null;
            Tile upgraded = options[random.Next(options.Count)];
            double roll = random.NextDouble();
            upgraded.special = AllowsJoker && roll < .18 ? SpecialType.Joker :
                random.Next(2) == 0 ? SpecialType.LineV : SpecialType.LineH;
            if (upgraded.special == SpecialType.Joker)
                upgraded.letter = '★';
            return upgraded;
        }
    }
}
