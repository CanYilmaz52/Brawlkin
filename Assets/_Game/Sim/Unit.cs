using System;

namespace Brawlkin.Sim
{
    public sealed class Unit
    {
        public int Id;
        public TeamSide Team;
        public int CharacterId;
        public ClassType Class;
        public int Stars;

        public int MaxHp;
        public int Hp;
        public int Shield;
        public int Atk;
        public int Arm;
        public int AttackInterval;   // tick
        public float Range;
        public float MoveSpeed;
        public float CritChance;

        public Vec2 Pos;
        public int TargetId = -1;
        public int AttackCooldown;   // saldırıya kalan tick

        // Sınıf güçleri için sayaçlar
        public ClassPower Power;
        public int AttackCount;
        public int NextActionTick;
        public bool GuaranteedCrit;

        public bool IsAlive { get { return Hp > 0; } }

        public static Unit Create(int id, TeamSide team, int characterId,
                                  UnitStats baseStats, int stars, Vec2 pos)
        {
            stars = Math.Max(1, Math.Min(3, stars));

            var u = new Unit();
            u.Id = id;
            u.Team = team;
            u.CharacterId = characterId;
            u.Class = baseStats.Class;
            u.Stars = stars;
            u.MaxHp = (int)Math.Round(baseStats.Hp * SimConfig.StarHpMultiplier[stars]);
            u.Hp = u.MaxHp;
            u.Atk = (int)Math.Round(baseStats.Atk * SimConfig.StarAtkMultiplier[stars]);
            u.Arm = baseStats.Arm;
            u.AttackInterval = SimConfig.AttackIntervalTicks(baseStats.AttackSpeed);
            u.Range = baseStats.Range;
            u.MoveSpeed = baseStats.MoveSpeed;
            u.CritChance = baseStats.Crit;
            u.Pos = pos;
            u.Power = ClassPowers.For(u.Class);
            return u;
        }

        // GDD: hasar 100 / (100 + ARM) oranıyla azalır. Önce kalkan erir, sonra can düşer.
        // Zırhtan sonraki toplam hasarı döner (kalkanın emdiği dahil).
        public int TakeDamage(int rawDamage)
        {
            int dmg = Math.Max(1, (int)Math.Round(rawDamage * 100f / (100f + Arm)));
            dmg = Math.Min(dmg, Hp + Shield);
            int absorbed = Math.Min(Shield, dmg);
            Shield -= absorbed;
            Hp -= dmg - absorbed;
            return dmg;
        }
    }
}