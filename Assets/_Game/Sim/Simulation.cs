using System;
using System.Collections.Generic;

namespace Brawlkin.Sim
{
    public sealed class Simulation
    {
        // Denge taslağı değerleri, sonra SimConfig'e ya da veriye taşınabilir
        private const int CollapsePercentPerStep = 2;   // her saniye, MaxHP'nin %2 x adım
        private const float CritMultiplier = 1.5f;
        private const float RangeEpsilon = 0.0001f;

        private struct Hit
        {
            public int AttackerId;
            public int TargetId;
            public int Raw;
            public bool Crit;
        }

        public readonly BattleState State;
        public BattleOutcome Outcome { get; private set; }
        public bool IsFinished { get { return Outcome != BattleOutcome.None; } }

        private bool _started;
        private readonly List<Hit> _hits = new List<Hit>(16);

        public Simulation(BattleState state)
        {
            State = state;
        }

        // Bir tick ilerletir, olaylar 'events' listesine eklenir (liste dışarıdan verilir,
        // böylece her tick'te yeni liste ayrılmaz).
        public void Step(List<SimEvent> events)
        {
            if (IsFinished) return;

            int tick = State.Tick;
            var units = State.Units;

            // 0) Savaş başı güçleri (Tank kalkanı, Assassin atlaması vb.), Id sırasıyla
            if (!_started)
            {
                _started = true;
                for (int i = 0; i < units.Count; i++)
                {
                    Unit u = units[i];
                    if (u.IsAlive) u.Power.OnBattleStart(State, u, events);
                }
            }

            _hits.Clear();

            // 1) Karar ve hareket (Id sırasıyla)
            for (int i = 0; i < units.Count; i++)
            {
                Unit u = units[i];
                if (!u.IsAlive) continue;

                u.Power.OnTick(State, u, events);

                if (u.AttackCooldown > 0) u.AttackCooldown--;

                Unit target = TargetSelector.Pick(State, u);
                if (target == null) continue;

                if (target.Id != u.TargetId)
                {
                    u.TargetId = target.Id;
                    events.Add(new SimEvent
                    {
                        Type = SimEventType.TargetChanged,
                        Tick = tick, SourceId = u.Id, TargetId = target.Id
                    });
                }

                float distSqr = Vec2.DistanceSqr(u.Pos, target.Pos);
                float rangeSqr = u.Range * u.Range;
                float dist = (float)Math.Sqrt(distSqr);

                if (distSqr <= rangeSqr + RangeEpsilon)
                {
                    if (u.AttackCooldown <= 0)
                    {
                        u.AttackCooldown = u.AttackInterval;

                        int raw = u.Power.AdjustDamage(State, u, target, dist, u.Atk);
                        bool crit = false;
                        if (u.GuaranteedCrit)
                        {
                            crit = true;
                            u.GuaranteedCrit = false;
                        }
                        else if (u.CritChance > 0f && State.Rng.Chance(u.CritChance))
                        {
                            crit = true;
                        }
                        if (crit) raw = (int)Math.Round(raw * CritMultiplier);

                        _hits.Add(new Hit
                        {
                            AttackerId = u.Id, TargetId = target.Id, Raw = raw, Crit = crit
                        });
                    }
                }
                else
                {
                    float step = Math.Min(u.MoveSpeed * SimConfig.TickDuration, dist - u.Range);
                    Vec2 dir = (target.Pos - u.Pos) * (1f / dist);
                    u.Pos = u.Pos + dir * step;
                }
            }

            // 2) Hasarları tick sonunda uygula (aynı tick'te vuranlar birbirini öldürebilir)
            for (int i = 0; i < _hits.Count; i++)
            {
                Hit h = _hits[i];
                Unit attacker = units[h.AttackerId];
                Unit t = units[h.TargetId];
                if (!t.IsAlive) continue;

                Combat.Damage(State, attacker, t, h.Raw, SimEventType.Attack, h.Crit, events);
                attacker.Power.OnHit(State, attacker, t, events);
            }

            // 3) Çöküş: 30. saniyeden sonra her saniye artan hasar (kalkanı atlar)
            if (tick >= SimConfig.CollapseStartTick &&
                (tick - SimConfig.CollapseStartTick) % SimConfig.TicksPerSecond == 0)
            {
                int stepNo = (tick - SimConfig.CollapseStartTick) / SimConfig.TicksPerSecond + 1;
                for (int i = 0; i < units.Count; i++)
                {
                    Unit u = units[i];
                    if (!u.IsAlive) continue;

                    int dmg = Math.Max(1, u.MaxHp * CollapsePercentPerStep * stepNo / 100);
                    dmg = Math.Min(dmg, u.Hp);
                    u.Hp -= dmg;

                    events.Add(new SimEvent
                    {
                        Type = SimEventType.Collapse, Tick = tick, TargetId = u.Id, Value = dmg
                    });
                    if (!u.IsAlive)
                    {
                        events.Add(new SimEvent
                        {
                            Type = SimEventType.Death, Tick = tick, SourceId = -1, TargetId = u.Id
                        });
                    }
                }
            }

            State.Tick++;
            EvaluateOutcome(events);
        }

        private void EvaluateOutcome(List<SimEvent> events)
        {
            int player = State.AliveCount(TeamSide.Player);
            int enemy = State.AliveCount(TeamSide.Enemy);
            BattleOutcome o = BattleOutcome.None;

            if (player == 0 && enemy == 0) o = BattleOutcome.Draw;
            else if (enemy == 0) o = BattleOutcome.PlayerWin;
            else if (player == 0) o = BattleOutcome.EnemyWin;
            else if (State.Tick >= SimConfig.MaxBattleTicks) o = CompareRemainingHp();

            if (o != BattleOutcome.None)
            {
                Outcome = o;
                events.Add(new SimEvent
                {
                    Type = SimEventType.BattleEnd, Tick = State.Tick, Value = (int)o
                });
            }
        }

        // GDD: süre dolunca toplam kalan can yüzdesi yüksek olan kazanır, eşitlikte beraberlik.
        // Yüzdeleri bölmeden, çapraz çarparak karşılaştırıyoruz (yuvarlama sorunu olmasın).
        private BattleOutcome CompareRemainingHp()
        {
            long hpP = 0, maxP = 0, hpE = 0, maxE = 0;
            var units = State.Units;
            for (int i = 0; i < units.Count; i++)
            {
                Unit u = units[i];
                if (u.Team == TeamSide.Player) { hpP += u.Hp; maxP += u.MaxHp; }
                else { hpE += u.Hp; maxE += u.MaxHp; }
            }
            long left = hpP * maxE;
            long right = hpE * maxP;
            if (left > right) return BattleOutcome.PlayerWin;
            if (left < right) return BattleOutcome.EnemyWin;
            return BattleOutcome.Draw;
        }
    }
}