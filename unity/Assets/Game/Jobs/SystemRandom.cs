using System.Collections.Generic;
using Forklift.Core;

namespace Forklift.Game
{
    public sealed class SystemRandom : IGameRandom
    {
        readonly System.Random _rng;

        public SystemRandom()
        {
            _rng = new System.Random();
        }

        public SystemRandom(int seed)
        {
            _rng = new System.Random(seed);
        }

        public int Below(int n)
        {
            if (n <= 1)
                return 0;
            return _rng.Next(n);
        }

        public int Range(int minInclusive, int maxInclusive)
        {
            if (maxInclusive <= minInclusive)
                return minInclusive;
            return _rng.Next(minInclusive, maxInclusive + 1);
        }

        public double Value()
        {
            return _rng.NextDouble();
        }

        public void Shuffle<T>(IList<T> list)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = Below(i + 1);
                T tmp = list[i];
                list[i] = list[j];
                list[j] = tmp;
            }
        }
    }
}
