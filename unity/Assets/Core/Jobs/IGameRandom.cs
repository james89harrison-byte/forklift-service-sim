using System.Collections.Generic;

namespace Forklift.Core
{
    /// The slice of a random source the job board needs. Game code wraps System.Random.
    public interface IGameRandom
    {
        int Below(int n);
        int Range(int minInclusive, int maxInclusive);
        double Value();
        void Shuffle<T>(IList<T> list);
    }
}
