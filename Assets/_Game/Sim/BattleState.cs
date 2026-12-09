using System.Collections.Generic;

namespace Brawlkin.Sim
{
    public sealed class BattleState
    {
        public int Tick;
        public readonly Rng Rng;
        // Id = listedeki indeks. Sıra hep aynı, böylece işlem sırası deterministik.
        public readonly List<Unit> Units = new List<Unit>(16);

        public BattleState(uint seed)
        {
            Rng = new Rng(seed);
        }

        public Unit AddUnit(TeamSide team, int characterId, UnitStats stats, int stars, Vec2 pos)
        {
            var u = Unit.Create(Units.Count, team, characterId, stats, stars, pos);
            Units.Add(u);
            return u;
        }

        public int AliveCount(TeamSide team)
        {
            int n = 0;
            for (int i = 0; i < Units.Count; i++)
                if (Units[i].Team == team && Units[i].IsAlive) n++;
            return n;
        }
    }
}