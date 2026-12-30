using System;
using System.Collections.Generic;

namespace Brawlkin.Sim
{
    // Her sınıf gücü bu kancalardan ihtiyacı olanı ezer.
    public abstract class ClassPower
    {
        public virtual void OnBattleStart(BattleState state, Unit self, List<SimEvent> events) { }
        public virtual void OnTick(BattleState state, Unit self, List<SimEvent> events) { }
        public virtual int AdjustDamage(BattleState state, Unit self, Unit target,
                                        float distance, int raw) { return raw; }
        public virtual void OnHit(BattleState state, Unit self, Unit target,
                                  List<SimEvent> events) { }
    }

    public static class ClassPowers
    {
        private static readonly ClassPower MageP = new MagePower();
        private static readonly ClassPower TankP = new TankPower();
        private static readonly ClassPower HunterP = new HunterPower();
        private static readonly ClassPower AssassinP = new AssassinPower();
        private static readonly ClassPower SupportP = new SupportPower();
        private static readonly ClassPower WarriorP = new WarriorPower();

        public static ClassPower For(ClassType c)
        {
            switch (c)
            {
                case ClassType.Mage: return MageP;
                case ClassType.Tank: return TankP;
                case ClassType.Hunter: return HunterP;
                case ClassType.Assassin: return AssassinP;
                case ClassType.Support: return SupportP;
                default: return WarriorP;
            }
        }
    }

    // Büyü Akışı: her 4. saldırı, hedefin çevresine ATK'nın %180'i kadar alan hasarı
    public sealed class MagePower : ClassPower
    {
        private const float SplashMultiplier = 1.8f;
        private const float SplashRadiusSqr = 1.5f * 1.5f; // 3x3 alan (çaprazlar dahil)

        public override void OnHit(BattleState state, Unit self, Unit target, List<SimEvent> events)
        {
            self.AttackCount++;
            if (self.AttackCount % 4 != 0) return;

            int raw = (int)Math.Round(self.Atk * SplashMultiplier);
            var units = state.Units;
            for (int i = 0; i < units.Count; i++)
            {
                Unit e = units[i];
                if (!e.IsAlive || e.Team == self.Team) continue;
                if (Vec2.DistanceSqr(target.Pos, e.Pos) > SplashRadiusSqr) continue;
                Combat.Damage(state, self, e, raw, SimEventType.Splash, false, events);
            }
        }
    }

    // Savunma Duvarı: savaş başında maks. HP'nin %15'i kadar kalkan.
    // (Düşmanların menzildeki en yakın Tank'ı önceliklendirmesi TargetSelector'da.)
    public sealed class TankPower : ClassPower
    {
        public override void OnBattleStart(BattleState state, Unit self, List<SimEvent> events)
        {
            self.Shield = self.MaxHp * 15 / 100;
            events.Add(new SimEvent
            {
                Type = SimEventType.Shield, Tick = state.Tick,
                SourceId = self.Id, TargetId = self.Id, Value = self.Shield
            });
        }
    }

    // Keskin Göz: menzil +1, hedef uzaktaysa kare başına %5 fazla hasar (en fazla %25)
    public sealed class HunterPower : ClassPower
    {
        public override void OnBattleStart(BattleState state, Unit self, List<SimEvent> events)
        {
            self.Range += 1f;
        }

        public override int AdjustDamage(BattleState state, Unit self, Unit target,
                                         float distance, int raw)
        {
            float bonus = Math.Min(0.25f, 0.05f * distance);
            return (int)Math.Round(raw * (1f + bonus));
        }
    }

    // Gölge Adımı: savaş başında en uzaktaki düşmanın arkasına atlar, ilk saldırısı kritik
    public sealed class AssassinPower : ClassPower
    {
        public override void OnBattleStart(BattleState state, Unit self, List<SimEvent> events)
        {
            Unit far = null;
            float best = -1f;
            var units = state.Units;
            for (int i = 0; i < units.Count; i++)
            {
                Unit e = units[i];
                if (!e.IsAlive || e.Team == self.Team) continue;
                float d = Vec2.DistanceSqr(self.Pos, e.Pos);
                if (d > best) { best = d; far = e; }   // eşitlikte küçük Id kalır
            }
            if (far == null) return;

            // Hedefin, kendi tarafımızın tersindeki (arka) yanına in
            Vec2 dir = self.Pos - far.Pos;
            float len = (float)Math.Sqrt(dir.SqrMagnitude);
            if (len < 0.001f)
                dir = new Vec2(self.Team == TeamSide.Player ? -1f : 1f, 0f);
            else
                dir = dir * (1f / len);

            self.Pos = far.Pos - dir * self.Range;
            self.GuaranteedCrit = true;

            events.Add(new SimEvent
            {
                Type = SimEventType.Teleport, Tick = state.Tick,
                SourceId = self.Id, TargetId = self.Id
            });
        }
    }

    // Koruyucu Aura: her 3 saniyede en düşük canlı müttefiki maks. HP'sinin %8'i kadar iyileştirir
    public sealed class SupportPower : ClassPower
    {
        private static readonly int IntervalTicks = SimConfig.SecondsToTicks(3f);

        public override void OnBattleStart(BattleState state, Unit self, List<SimEvent> events)
        {
            self.NextActionTick = IntervalTicks;
        }

        public override void OnTick(BattleState state, Unit self, List<SimEvent> events)
        {
            if (state.Tick < self.NextActionTick) return;
            self.NextActionTick += IntervalTicks;

            Unit lowest = null;
            var units = state.Units;
            for (int i = 0; i < units.Count; i++)
            {
                Unit a = units[i];
                if (!a.IsAlive || a.Team != self.Team || a.Hp >= a.MaxHp) continue;
                if (lowest == null || a.Hp < lowest.Hp) lowest = a;
            }
            if (lowest == null) return;

            int amount = Math.Max(1, (int)Math.Round(lowest.MaxHp * 0.08f));
            Combat.Heal(state, self, lowest, amount, events);
        }
    }

    // Savaş Öfkesi: kaybedilen her %10 can için ATK %4 artar (en fazla %40)
    public sealed class WarriorPower : ClassPower
    {
        public override int AdjustDamage(BattleState state, Unit self, Unit target,
                                         float distance, int raw)
        {
            int lostPct = (self.MaxHp - self.Hp) * 100 / self.MaxHp;
            int bonusPct = Math.Min(40, (lostPct / 10) * 4);
            return (int)Math.Round(raw * (100 + bonusPct) / 100f);
        }
    }
}