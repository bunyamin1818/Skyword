using System;
using static Skyword.Core.GameData;

namespace Skyword.Core
{
    public sealed partial class SaveManager
    {
        public static bool HasIslandPower(int id) => id == 5 || id == 3;
        public static int Recharge(int id) => id == 5 ? 1800 : id == 3 ? 3600 : 0;
        public static int Cut(int tier) => 10 * (tier + 1);
        public static string JobEffect(int id, int tier, bool preview = false)
        {
            string Value(int rank) => Say("%" + Cut(rank), Cut(rank) + "%");
            string n = Value(tier);
            if (preview && tier < 2)
                n += " → " + Value(tier + 1);
            return id == 5 ? Say("İnşaatları " + n + " kısalt", "Cut build times by " + n) :
                Say("Kuluçkayı " + n + " kısalt", "Cut incubation by " + n);
        }
        static long Shorten(long end, long now, int percent)
            => end <= now ? end : now + (end - now) * (100 - percent) / 100;
        static int TimerSlot(int id) => id == 5 ? 0 : id;
        public int RechargeLeft(int id) => !HasPet(id) ? 0 : (int)Math.Max(0, Math.Min(Recharge(id), Data.islandCooldown[TimerSlot(id)] - BuildNow));
        public bool CanWork(int id)
        {
            if (!HasPet(id) || !HasIslandPower(id) || RechargeLeft(id) > 0)
                return false;
            if (id == 3)
                return EggOpen(Data.incubating) && EggLeft(Data.incubating) > 0;
            for (int i = 0; i < 7; i++)
            if (SecondsLeft(i) > 0)
                return true;
            return false;
        }
        public bool Work(int id)
        {
            if (!CanWork(id))
                return false;
            long now = BuildNow;
            int amount = Cut(StageOf(id));
            if (id == 5)
            {
                for (int i = 0; i < 7; i++)
                if (Building(i))
                    Data.buildEnd[i] = Shorten(Data.buildEnd[i], now, amount);
                FinishDue();
            }
            else
                Data.eggEnd = Shorten(Data.eggEnd, now, amount);
            Data.islandCooldown[TimerSlot(id)] = now + Recharge(id);
            Save();
            Flush();
            return true;
        }
    }
}
