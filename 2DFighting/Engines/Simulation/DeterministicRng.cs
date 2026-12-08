using System;
using System.Numerics;
using System.Threading;

/// <summary>
/// Cross-platform deterministic PCG32 (XSH-RR) pseudorandom number generator.
/// Produces identical sequences across Windows, Linux, macOS, x64, and ARM64.
/// </summary>
public sealed class DeterministicRng
{
    public const uint DefaultSeed = 0x6D2B79F5u;
    private const ulong Multiplier = 6364136223846793005UL;
    private const ulong Increment = 0xDA3E39CB94B95BDBUL;

    private static long _nonDetCounter = 0;

    public ulong State { get; private set; }

    public DeterministicRng(uint seed)
    {
        Seed(seed);
    }

    public DeterministicRng(ulong seed)
    {
        Seed(seed);
    }

    public static DeterministicRng CreateNonDeterministic()
    {
        long seq = Interlocked.Increment(ref _nonDetCounter);
        ulong mix = unchecked((ulong)DateTime.UtcNow.Ticks ^ ((ulong)seq * 0x9E3779B97F4A7C15UL));
        return new DeterministicRng(mix == 0UL ? DefaultSeed : mix);
    }

    public void Seed(uint seed) => Seed((ulong)(seed == 0u ? DefaultSeed : seed));

    public void Seed(ulong seed)
    {
        ulong initSeq = seed == 0UL ? DefaultSeed : seed;
        State = 0UL;
        NextUInt();
        State = unchecked(State + initSeq);
        NextUInt();
    }

    public void RestoreState(ulong state) => State = state;

    public uint NextUInt()
    {
        ulong oldState = State;
        State = unchecked(oldState * Multiplier + Increment);
        uint xorShifted = (uint)(((oldState >> 18) ^ oldState) >> 27);
        int rot = (int)(oldState >> 59);
        return BitOperations.RotateRight(xorShifted, rot);
    }

    public ulong NextULong() => ((ulong)NextUInt() << 32) | NextUInt();

    public int Next(int maxExclusive) => NextInt(maxExclusive);

    public int NextInt(int maxExclusive)
    {
        if (maxExclusive <= 1) return 0;
        uint bound = (uint)maxExclusive;
        uint threshold = unchecked((uint)(-(int)bound)) % bound;
        while (true)
        {
            uint r = NextUInt();
            if (r >= threshold)
                return (int)(r % bound);
        }
    }

    public int Next(int minInclusive, int maxExclusive)
    {
        if (maxExclusive <= minInclusive) return minInclusive;
        uint bound = (uint)((long)maxExclusive - minInclusive);
        uint threshold = unchecked((uint)(-(int)bound)) % bound;
        while (true)
        {
            uint r = NextUInt();
            if (r >= threshold)
                return (int)(minInclusive + (long)(r % bound));
        }
    }

    public int NextRange(int minInclusive, int maxInclusive)
    {
        if (maxInclusive <= minInclusive) return minInclusive;
        ulong span = (ulong)((long)maxInclusive - minInclusive + 1L);
        if (span >= uint.MaxValue)
            return Next(minInclusive, maxInclusive);

        uint bound = (uint)span;
        uint threshold = unchecked((uint)(-(int)bound)) % bound;
        while (true)
        {
            uint r = NextUInt();
            if (r >= threshold)
                return (int)(minInclusive + (long)(r % bound));
        }
    }

    public float NextFloat() => (NextUInt() >> 8) * (1f / 16777216f);

    public double NextDouble() => (NextULong() >> 11) * (1.0 / 9007199254740992.0);
}
