namespace Brawlkin.Sim
{
    // Seed'li xorshift32. UnityEngine.Random yerine bunu kullanacağız.
    public sealed class Rng
    {
        private uint _state;

        public Rng(uint seed)
        {
            _state = seed == 0 ? 0x9E3779B9u : seed;
        }

        public uint NextUInt()
        {
            uint x = _state;
            x ^= x << 13;
            x ^= x >> 17;
            x ^= x << 5;
            _state = x;
            return x;
        }

        // 0 ile maxExclusive-1 arası tamsayı
        public int Range(int maxExclusive)
        {
            return (int)(NextUInt() % (uint)maxExclusive);
        }

        // [0, 1) arası float
        public float NextFloat()
        {
            return (NextUInt() >> 8) * (1f / 16777216f);
        }

        public bool Chance(float probability)
        {
            return NextFloat() < probability;
        }
    }
}