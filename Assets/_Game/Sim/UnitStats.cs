namespace Brawlkin.Sim
{
    // GDD'deki 1 yıldızlı temel statlar
    public struct UnitStats
    {
        public ClassType Class;
        public int Cost;
        public int Hp;
        public int Atk;
        public int Arm;
        public float AttackSpeed;  // saniyede saldırı
        public float Range;        // kare
        public float MoveSpeed;    // kare/sn
        public float Crit;         // 0..1 (örn. %5 = 0.05)
    }
}