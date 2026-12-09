namespace Brawlkin.Sim
{
    public static class TargetSelector
    {
        // GDD: en yakın düşman. Menzildeki en yakın Tank varsa o önceliklidir.
        // Eşit mesafede Id'si küçük olan seçilir (döngü Id sırasıyla, katı < ile).
        public static Unit Pick(BattleState state, Unit self)
        {
            Unit nearest = null;
            float nearestDist = float.MaxValue;
            Unit tank = null;
            float tankDist = float.MaxValue;
            float rangeSqr = self.Range * self.Range;

            var units = state.Units;
            for (int i = 0; i < units.Count; i++)
            {
                Unit e = units[i];
                if (!e.IsAlive || e.Team == self.Team) continue;

                float d = Vec2.DistanceSqr(self.Pos, e.Pos);
                if (d < nearestDist) { nearest = e; nearestDist = d; }
                if (e.Class == ClassType.Tank && d <= rangeSqr && d < tankDist)
                {
                    tank = e; tankDist = d;
                }
            }
            return tank != null ? tank : nearest;
        }
    }
}