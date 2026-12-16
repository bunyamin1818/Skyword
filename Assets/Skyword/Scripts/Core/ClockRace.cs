using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using Skyword.UI;
using Skyword.Screens;
using static Skyword.Core.GameData;
using static Skyword.Core.SaveManager;
using static Skyword.UI.UiKit;

namespace Skyword.Core
{
    public partial class SkywordApp
    {
        public void EventBadge(Transform screen, float x, float y, bool compact = false)
        {
            if (!Save.RaceUnlocked)
                return;
            var badge = Button(screen, "RaceInvite", "", Shape(compact ? "well" : "medal"), Color.white, Cream, x, y, compact ? 74 : 76, compact ? 44 : 76, 14, () =>
            {
                if (Puzzle != null && Puzzle.Locked)
                    return;
                RaceInfo();
            });
            if (compact)
            {
                Craft.Icon(badge.transform, "timer", 0, 4, 30);
                Print(badge.transform, Say("Yarış", "Race"), 27, 0, 44, 21, 12, Gold);
            }
            else
            {
                var icon = Craft.Icon(badge.transform, "timer", 7, -6, 62);
                UiMotion.Float(icon.rectTransform, 2, 2.2f);
                Image(badge.transform, "TimeBand", Shape("dark"), Color.white, -1, 48, 78, 27, true);
            }
            Text timer = compact ? Print(badge.transform, "", 22, 16, 49, 21, 11, Cream) : Print(badge.transform, "", 1, 47, 74, 27, 13, Cream);
            StartCoroutine(InviteClock(badge, timer, compact));
        }
        IEnumerator InviteClock(Button badge, Text text, bool compact)
        {
            var wait = new WaitForSecondsRealtime(.5f);
            while (badge)
            {
                bool active = Save.Available && !Save.Data.racing;
                if (badge.gameObject.activeSelf != active)
                    badge.gameObject.SetActive(active);
                long left = Save.Data.raceEnd - Now;
                text.text = active ? (compact && left >= 3600 ? (left / 3600) + Say(" sa", " h") : Clock(left)) : "—";
                yield return wait;
            }
        }
        static void HeartsRow(Transform p, int lost, float y)
        {
            for (int i = 0; i < Hearts; i++)
            {
                var heart = Craft.Icon(p, "heart", 149 + i * 42, y, 38);
                if (i >= Hearts - lost)
                    heart.color = new Color(.35f, .27f, .36f, .68f);
            }
        }
        static string TutorialNotice => Say("Saat Yarışı 12. bölümü bitirince açılır.", "Complete level 12 to unlock Clock Race.");
        public void RaceInfo()
        {
            if (!Save.RaceUnlocked)
            {
                Toast(TutorialNotice);
                return;
            }
            Save.Refresh();
            if (Save.Data.racing)
                return;
            var p = ModalRoot(Say("Saat Yarışı", "Clock Race"), 714).Item2;
            var data = Save.Data;
            bool live = Save.Available;
            int prize = live ? data.racePrize : 6;
            Vista(p, "observatory", 17, 65, 386, 212);
            if (live && Kind(prize) != 2)
                ShowPrize(p, prize, 105, 64, 210, 178);
            Image(p, "Shade", null, new Color(.04f, .04f, .17f, .78f), 17, 231, 386, 46);
            Print(p, live ? Say("Ödül   •   ", "Prize   •   ") + PrizeName(prize) : Say("Saat Yarışı", "Clock Race"), 21, 232, 378, 44, 20, Gold);
            if (!live)
            {
                bool finished = Save.Owned(6) && Save.Owned(7) && Save.Owned(8);
                Print(p, finished ? Say("Tüm yarış ödüllerini kazandın!", "You won all the race prizes!") :
                    Say("Sıradaki yarışa kalan süre", "Next race in") + "\n" + Clock(data.raceNext - Now), 24, 341, 372, 128, 22, Cream);
                ActionButton(p, Say("Profil", "Profile"), 60, 609, 300, "gold", () => OpenProfile());
                return;
            }
            var clock = Print(p, "", 24, 284, 372, 36, 19, Gold);
            StartCoroutine(RaceCountdown(clock));
            HeartsRow(p, data.raceLosses, 321);
            Print(p, data.raceWins + Say(" / 12 galibiyet", " / 12 wins"), 21, 362, 378, 36, 20, Cream);
            for (int i = 0; i < Victories; i++)
            {
                bool done = i < data.raceWins;
                var step = Image(p, "Round", Shape(done ? "green" : i == data.raceWins ? "gold" : "well"), Color.white, 20 + 32 * i, 405, 29, 33, true);
                Print(step.transform, (i + 1).ToString(), 0, 0, 29, 30, 13, i == data.raceWins ? BrownDark : Cream);
            }
            Print(p, Say("Süre dolmadan hedef puanı topla. 12 galibiyetle ödülü kazan. Üçüncü kayıpta yarış biter.", "Beat the clock to reach the score. Win 12 rounds for the prize. Three losses end the race."), 24, 446, 372, 76, 16, Cream);
            var info = Image(p, "Target", Shape("well"), Color.white, 22, 529, 376, 78, true);
            Print(info.transform, Say("Tur ", "Round ") + (data.raceWins + 1) + "   •   " + Seconds(data.raceWins) + Say(" saniye", " seconds"), 6, 4, 364, 30, 16, Cream);
            Print(info.transform, Target(data.raceWins) + Say(" puan", " points"), 6, 29, 364, 40, 23, Gold);
            Button(p, "RaceStart", Say("YARIŞ", "RACE"), Shape("green"), Color.white, Color.white, 64, 627, 292, 63, 23, () =>
            {
                if (Puzzle != null && !Puzzle.Ended)
                    Confirm(Say("Yarışa geç", "Enter race"), Say("Şu an oynadığın bölüm yeniden başlayacak. Yarışa geçilsin mi?", "This level will restart next time. Enter the race?"), Say("Yarış", "Race"), LaunchRace);
                else
                    LaunchRace();
            });
        }
        IEnumerator RaceCountdown(Text clock)
        {
            while (clock && clock.gameObject.activeInHierarchy)
            {
                if (!Save.Available)
                {
                    RaceInfo();
                    yield break;
                }
                clock.text = Say("Etkinlik bitimine   ", "Event ends in   ") + Clock(Save.Data.raceEnd - Now);
                yield return new WaitForSecondsRealtime(.5f);
            }
        }
        public void LaunchRace()
        {
            if (travelling || Save.Data.racing)
                return;
            if (!Save.StartRace())
            {
                RaceInfo();
                return;
            }
            if (ModalOpen)
                CloseModal(overlay);
            Audio.Cue("flight");
            int id = Courses[Save.Data.raceWins];
            Travel("Race", () => PuzzleScreen.Build(this, CreateScreen("Race"), id, true));
        }
        public void RaceResult(bool won, int points, int target)
        {
            int prize = Save.EndRace(won);
            if (prize >= 0)
            {
                Inspect(prize, true);
                return;
            }
            if (won)
                Audio.PlayWin();
            else
                Audio.Cue("lose");
            bool next = Save.Available;
            var p = ModalRoot(won ? Say("Tur tamam!", "Round won!") : next ? Say("Süre doldu", "Time is up") : Say("Yarış bitti", "Race over"), 537).Item2;
            Vista(p, "observatory", 17, 66, 386, 161);
            CenteredImage(p, "Airship", Airship(Save.Data.ship), Color.white, 0, 120, 153, 153);
            Print(p, points + " / " + target + Say(" puan", " points"), 20, 230, 380, 40, 22, Gold);
            HeartsRow(p, Save.Data.raceLosses, 277);
            Print(p, Save.Data.raceWins + Say(" / 12 galibiyet", " / 12 wins"), 20, 319, 380, 38, 20, Cream);
            Print(p, next ? Target(Save.Data.raceWins) + Say(" puan   •   ", " points   •   ") + Seconds(Save.Data.raceWins) + Say(" saniye", " seconds") :
                Say("Yeni yarış 24 saat sonra açılır.", "A new race opens in 24 hours."), 20, 366, 380, 45, 16, Cream);
            ActionButton(p, Say("Harita", "Map"), 16, 445, 186, "nav", ShowMap);
            ActionButton(p, next ? won ? Say("Devam", "Next") : Say("Tekrar", "Retry") : Say("Profil", "Profile"), 215, 445, 187, "green", () => { if (next) LaunchRace(); else OpenProfile(); });
        }
    }
}
