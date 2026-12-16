using UnityEngine;
using UnityEngine.UI;
using Skyword.UI;
using static Skyword.UI.UiKit;
using static Skyword.Core.GameData;
using static Skyword.Core.SaveManager;

namespace Skyword.Core
{
    public partial class SkywordApp
    {
        public static Color EggColor(int id) => id == 0 ? Hex("#82FFDB") : RankColor(id - 1);
        static Color RankColor(int r) => Hex(r switch { 0 => "#BAE5D7", 1 => "#78DFFF", 2 => "#EBABFF", 3 => "#FFD667", 4 => "#FF91B7", _ => "#FFF1B3" });
        static Color RarityColor(int i) => RankColor(Rarity[i]);
        static void ShowPrize(Transform root, int i, float x, float y, float w, float h)
        {
            float d = Mathf.Min(w, h);
            var frame = TopLeft(root, "Prize" + i, x, y, w, h);
            if (Kind(i) == 2)
                Vista(frame, Prizes[i], 0, 0, w, h);
            else if (Kind(i) == 0)
                AvatarCircle(frame, Prizes[i], (w - d) / 2, 0, d);
            else
                CenteredImage(frame, "Ship", Airship(Prizes[i]), Color.white, 0, 0, w, h);
        }
        void PrizePage(int id)
        {
            int kind = Kind(id), index = kind == 0 ? 5 : 3;
            for (int i = 0; i < id; i++)
            if (Kind(i) == kind)
                index++;
            Profile(kind, index / (kind == 0 ? 12 : 9));
        }
        public void Inspect(int i, bool celebrate = false)
        {
            var p = ModalRoot(celebrate ? Say("Yeni ödül!", "New reward!") : PrizeName(i), 565).Item2;
            Vista(p, Kind(i) == 2 ? Prizes[i] : "observatory", 20, 66, 380, 249);
            if (Kind(i) != 2)
                ShowPrize(p, i, 69, 77, 282, 225);
            else
                CenteredImage(p, "Display", Airship(Save.Data.ship), Color.white, 0, 87, 175, 175);
            Print(p, PrizeName(i), 16, 321, 388, 40, 24, Gold);
            Print(p, KindName(i) + "   •   " + Tier(i), 18, 363, 384, 32, 17, RarityColor(i));
            bool owned = Save.Owned(i);
            Print(p, owned ? Say("Artık senin!", "You own this item!") : !IsEvent(i) ? Say("Yalnızca market sandıklarından çıkar.", "Only found in market chests.") : !Save.RaceUnlocked ? TutorialNotice : Say("Saat Yarışı’nda bu ödül sunulurken 12 kez kazan.", "Win 12 races while this reward is featured."), 20, 400, 380, 57, 16, Cream);
            if (!owned && IsEvent(i) && !Save.RaceUnlocked)
            {
                ActionButton(p, Say("Profile dön", "Back to profile"), 80, 478, 260, "green", () => PrizePage(i));
                return;
            }
            ActionButton(p, Say("Profil", "Profile"), 17, 478, 183, "nav", () => PrizePage(i));
            ActionButton(p, owned ? Say("Kullan", "Equip") : !IsEvent(i) ? Say("Sandığa git", "View chest") : Say("Yarışa git", "View race"), 211, 478, 191, "green", () =>
            {
                if (owned)
                {
                    Save.Wear(i);
                    Audio.Cue("swap");
                    PrizePage(i);
                }
                else if (!IsEvent(i))
                    OpenMarket();
                else
                    RaceInfo();
            });
            if (celebrate)
            {
                Audio.Cue("chest");
                StartCoroutine(UiMotion.Confetti(p));
            }
        }
    }
}
