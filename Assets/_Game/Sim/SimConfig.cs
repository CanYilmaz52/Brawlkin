using System;

namespace Brawlkin.Sim
{
    public static class SimConfig
    {
        public const int TicksPerSecond = 30;
        public const float TickDuration = 1f / TicksPerSecond;

        public const int MaxBattleSeconds = 45;
        public const int CollapseStartSeconds = 30;
        public const int MaxBattleTicks = MaxBattleSeconds * TicksPerSecond;
        public const int CollapseStartTick = CollapseStartSeconds * TicksPerSecond;

        // Dizi indeksi = yıldız sayısı (0. eleman kullanılmaz)
        public static readonly float[] StarHpMultiplier = { 1.0f, 1.0f, 1.8f, 3.2f };
        public static readonly float[] StarAtkMultiplier = { 1.0f, 1.0f, 1.6f, 2.6f };

        public static int SecondsToTicks(float seconds)
        {
            return Math.Max(1, (int)Math.Round(seconds * TicksPerSecond));
        }

        // Saniyedeki saldırı sayısını "kaç tick'te bir saldırı"ya çevirir
        public static int AttackIntervalTicks(float attacksPerSecond)
        {
            if (attacksPerSecond <= 0f) return int.MaxValue;
            return SecondsToTicks(1f / attacksPerSecond);
        }
    }
}