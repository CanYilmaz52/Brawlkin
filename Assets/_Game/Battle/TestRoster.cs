using Brawlkin.Sim;

namespace Brawlkin.Game
{
    // Test icin sabit dizilim. Adlar ve statlar artık CharacterDatabaseden gelir,
    // burada sadece hangi karakter nereye konacak o var (karakter numarasi, x, y)
    public static class TestRoster
    {
        // BattleViewer basta kendi veritabanini buraya verir
        public static CharacterDatabase Database;

        private struct Slot
        {
            public int Id;
            public float X;
            public float Y;
            public Slot(int id, float x, float y) { Id = id; X = x; Y = y;}
        }

        // Oyuncu solda (x negatif), rakip sagda
        private static readonly Slot[] PlayerSlots = 
        {
            new Slot(3, -1, 0), new Slot(4, -1, 2), new Slot(1, -3, 1),
            new Slot(5, -4, 0), new Slot(7, -3, 2)
        };

        private static readonly Slot[] EnemySlots =
        {
            new Slot(8, 1, 0), new Slot(3, 1, 2), new Slot(2, 3, 1),
            new Slot(6, 4, 0), new Slot(7, 3, 2)
        };

        public static BattleState CreateDefaultBattle(uint seed)
        {
            if (Database == null)
                throw new System. InvalidOperationException("TestRoster.Database bos. BattleViewer'a CharacterDatabase assetini ata.");
                
            var s = new BattleState(seed);
            Fill(s, TeamSide.Player, PlayerSlots);
            Fill(s, TeamSide.Enemy, EnemySlots);
            return s;
        }

        public static string Name(int id)
        {
            return Database != null ? Database.NameOf(id) : "?";
        }

        private static void Fill(BattleState s, TeamSide team, Slot[] slots)
        {
            for (int i = 0; i < slots.Length; i++)
            {
                CharacterDefinition def = Database.Get(slots[i]. Id);
                if (def == null) continue;
                s.AddUnit(team, def.id, def.ToStats(), 1, new Vec2(slots[i].X, slots[i].Y));
            }
        }
    }
}