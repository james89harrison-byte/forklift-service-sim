using System.Collections.Generic;
using Forklift.Core;

namespace Forklift.Tests
{
    /// A queue of scripted rolls. Below returns 0 when the queue is empty, or n-1 when AlwaysLast is set.
    public sealed class ScriptedRandom : IGameRandom
    {
        public bool AlwaysLast;
        public readonly Queue<int> Ints = new Queue<int>();
        public readonly Queue<double> Doubles = new Queue<double>();

        public int Below(int n)
        {
            if (n <= 1)
                return 0;
            if (AlwaysLast)
                return n - 1;
            int value = 0;
            if (Ints.Count > 0)
                value = Ints.Dequeue();
            if (value < 0 || value >= n)
                return n - 1;
            return value;
        }

        public int Range(int minInclusive, int maxInclusive)
        {
            if (Ints.Count == 0)
                return minInclusive;
            int value = Ints.Dequeue();
            if (value < minInclusive)
                return minInclusive;
            if (value > maxInclusive)
                return maxInclusive;
            return value;
        }

        public double Value()
        {
            if (Doubles.Count == 0)
                return 0.0;
            return Doubles.Dequeue();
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
