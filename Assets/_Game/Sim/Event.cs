namespace Brawlkin.Sim
{
    public enum SimEventType
    {
        TargetChanged,  // SourceId yeni hedef seçti (TargetId)
        Attack,         // SourceId, TargetId'ye vurdu (Value = hasar, kalkan dahil)
        Death,          // TargetId öldü (SourceId = öldüren, -1 ise Çöküş)
        Collapse,       // TargetId Çöküş hasarı aldı (Value = hasar)
        BattleEnd,      // Value = (int)BattleOutcome
        Splash,         // SourceId'nin alan hasarı TargetId'ye isabet etti (Value = hasar)
        Heal,           // SourceId, TargetId'yi iyileştirdi (Value = iyileşen can)
        Shield,         // TargetId kalkan aldı (Value = kalkan miktarı)
        Teleport        // TargetId yeni konuma atladı (konum unit.Pos'tan okunur)
    }

    public enum BattleOutcome { None, PlayerWin, EnemyWin, Draw }

    public struct SimEvent
    {
        public SimEventType Type;
        public int Tick;
        public int SourceId;
        public int TargetId;
        public int Value;
        public bool IsCrit;
    }
}