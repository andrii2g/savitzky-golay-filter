namespace SavitzkyGolay.Core.Signals;

public sealed class DeterministicGaussianRandom
{
    private ulong state;
    private bool hasSpare;
    private double spare;

    public DeterministicGaussianRandom(ulong seed)
    {
        state = seed;
    }

    public ulong NextUInt64()
    {
        unchecked
        {
            state += 0x9E3779B97F4A7C15UL;
            var value = state;
            value = (value ^ (value >> 30)) * 0xBF58476D1CE4E5B9UL;
            value = (value ^ (value >> 27)) * 0x94D049BB133111EBUL;
            return value ^ (value >> 31);
        }
    }

    public double NextOpenUnit()
    {
        var word = NextUInt64();
        return ((word >> 11) + 0.5) / 9_007_199_254_740_992.0;
    }

    public double NextGaussian()
    {
        if (hasSpare)
        {
            hasSpare = false;
            return spare;
        }

        var first = NextOpenUnit();
        var second = NextOpenUnit();
        var radius = Math.Sqrt(-2 * Math.Log(first));
        var angle = 2 * Math.PI * second;
        spare = radius * Math.Sin(angle);
        hasSpare = true;
        return radius * Math.Cos(angle);
    }
}
