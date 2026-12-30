using System;
using System.Collections.Generic;

namespace Brawlkin.Sim
{
    public static class Combat
    {
        public static int Damage(BattleState state, Unit attacker, Unit target, int raw,
                                 SimEventType type, bool crit, List<SimEvent> events)
        {
            if (!target.IsAlive) return 0;

            int dealt = target.TakeDamage(raw);
            events.Add(new SimEvent
            {
                Type = type, Tick = state.Tick,
                SourceId = attacker.Id, TargetId = target.Id, Value = dealt, IsCrit = crit
            });
            if (!target.IsAlive)
            {
                events.Add(new SimEvent
                {
                    Type = SimEventType.Death, Tick = state.Tick,
                    SourceId = attacker.Id, TargetId = target.Id
                });
            }
            return dealt;
        }

        public static int Heal(BattleState state, Unit source, Unit target, int amount,
                               List<SimEvent> events)
        {
            if (!target.IsAlive) return 0;
            int healed = Math.Min(amount, target.MaxHp - target.Hp);
            if (healed <= 0) return 0;

            target.Hp += healed;
            events.Add(new SimEvent
            {
                Type = SimEventType.Heal, Tick = state.Tick,
                SourceId = source.Id, TargetId = target.Id, Value = healed
            });
            return healed;
        }
    }
}