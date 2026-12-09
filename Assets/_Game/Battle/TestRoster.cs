using Brawlkin.Sim;

namespace Brawlkin.Game
{
    // Test için sahte kadro. Gerçek veri ScriptableObject'lerden gelince bu dosya kalkar.
    public static class TestRoster
    {
        public const int Cinderoo = 1;
        public const int Zaptide = 2;
        public const int Barrelbert = 3;
        public const int Mossjaw = 4;
        public const int Quillshot = 5;
        public const int Velvetfang = 6;
        public const int Mellow = 7;
        public const int Kazecluck = 8;

        private static readonly string[] Names =
        {
            "?", "Cinderoo", "Zaptide", "Barrelbert", "Mossjaw",
            "Quillshot", "Velvetfang", "Mellow", "Kazecluck"
        };

        private static readonly UnitStats[] Stats =
        {
            default(UnitStats), // 0 kullanılmaz
            Make(ClassType.Mage,     3, 480,  68,  4, 0.80f, 4, 2.4f, 0.05f), // Cinderoo
            Make(ClassType.Mage,     4, 430,  74,  3, 0.90f, 4, 2.8f, 0.08f), // Zaptide
            Make(ClassType.Tank,     2, 1050, 38, 22, 0.70f, 1, 1.8f, 0.00f), // Barrelbert
            Make(ClassType.Tank,     3, 1200, 34, 28, 0.60f, 1, 1.6f, 0.00f), // Mossjaw
            Make(ClassType.Hunter,   2, 520,  56,  6, 1.10f, 5, 2.2f, 0.15f), // Quillshot
            Make(ClassType.Assassin, 4, 560,  82,  7, 1.25f, 1, 3.6f, 0.25f), // Velvetfang
            Make(ClassType.Support,  3, 700,  30, 10, 0.80f, 3, 2.0f, 0.00f), // Mellow
            Make(ClassType.Warrior,  3, 820,  64, 14, 0.95f, 1, 2.6f, 0.10f), // Kazecluck
        };

        private static UnitStats Make(ClassType c, int cost, int hp, int atk, int arm,
                                      float aspd, float range, float ms, float crit)
        {
            return new UnitStats
            {
                Class = c, Cost = cost, Hp = hp, Atk = atk, Arm = arm,
                AttackSpeed = aspd, Range = range, MoveSpeed = ms, Crit = crit
            };
        }

        public static string Name(int id) { return Names[id]; }

        public static BattleState CreateDefaultBattle(uint seed)
        {
            var s = new BattleState(seed);
            // Oyuncu solda (x negatif), ön hat x=-1. Rakip sağda, ön hat x=1.
            Add(s, TeamSide.Player, Barrelbert, -1, 0);
            Add(s, TeamSide.Player, Mossjaw,    -1, 2);
            Add(s, TeamSide.Player, Cinderoo,   -3, 1);
            Add(s, TeamSide.Player, Quillshot,  -4, 0);
            Add(s, TeamSide.Player, Mellow,     -3, 2);

            Add(s, TeamSide.Enemy, Kazecluck, 1, 0);
            Add(s, TeamSide.Enemy, Barrelbert, 1, 2);
            Add(s, TeamSide.Enemy, Zaptide,   3, 1);
            Add(s, TeamSide.Enemy, Velvetfang, 4, 0);
            Add(s, TeamSide.Enemy, Mellow,    3, 2);
            return s;
        }

        private static void Add(BattleState s, TeamSide team, int id, float x, float y)
        {
            s.AddUnit(team, id, Stats[id], 1, new Vec2(x, y));
        }
    }
}