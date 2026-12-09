namespace Brawlkin.Sim
{
    public enum SimEventType
    {
        TargetChanged,  // SourceId yeni hedef seçti (TargetId)
        Attack,         // SourceId, TargetId'ye vurdu (Value = gerçek hasar)
        Death,          // TargetId öldü (SourceId = öldüren, -1 ise Çöküş)
        Collapse,       // TargetId Çöküş hasarı aldı (Value = hasar)
        BattleEnd       // Value = (int)BattleOutcome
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