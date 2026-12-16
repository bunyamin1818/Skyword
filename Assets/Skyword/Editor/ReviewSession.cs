using Skyword.Core;
using UnityEngine;

namespace Skyword.Editor
{
    public static class ReviewSession
    {
        public static SaveManager Create(bool english)
        {
            var save = new SaveManager(false);
            var data = save.Data;
            data.english = english;
            data.profileName = "Nova";
            for (int level = 1; level <= 40; level++)
            {
                var stage = GameData.GetLevel(level);
                bool partial = level % 4 == 0;
                int used = partial ? stage.moves : Mathf.Min(stage.moves, 4 + level / 10);
                save.CompleteLevel(level, partial ? 2 : 3, stage.starThresholds[partial ? 1 : 2] + 100, used, stage.moves - used);
            }
            data.practiced = data.gifts = 31;
            data.stock = new[] { 1, 3, 2, 3, 2 };
            data.sites = new[] { 2, 2, 2, 2, 2, 2, 3 };
            data.islandGuide = 3;
            data.friends = 11;
            data.eggMask = 15;
            data.buddy = 1;
            data.bond[1] = 55;
            data.skyBook = 7;
            data.crystals = 125;
            data.shellPoints = 37;
            data.starBalance = 18;
            save.Incubate(2);
            return save;
        }
    }
}
