using System;
#if UNITY_WEBGL && !UNITY_EDITOR
using System.Runtime.InteropServices;
#else
using System.Security.Cryptography;
#endif

/// <summary>
/// Cryptographically seeded random source for reel outcomes and gamble choices.
/// Weighted selection uses rejection sampling so common symbols are not biased
/// by integer modulo artifacts.
/// </summary>
public sealed class SlotRandom
{
#if UNITY_WEBGL && !UNITY_EDITOR
    [DllImport("__Internal")]
    private static extern uint SlotRandomWord();
#else
    private static readonly RandomNumberGenerator NumberGenerator = RandomNumberGenerator.Create();
#endif

    public SlotSymbol PickWeightedSymbol()
    {
        var symbols = SlotSymbolCatalog.All;
        long totalWeight = 0;

        foreach (var symbol in symbols)
        {
            totalWeight += symbol.Weight;
        }

        long roll = NextInt64(totalWeight);
        foreach (var symbol in symbols)
        {
            roll -= symbol.Weight;
            if (roll < 0)
            {
                return symbol;
            }
        }

        return symbols[symbols.Count - 1];
    }

    public bool Chance(float probability)
    {
        return NextFloat() < probability;
    }

    private static ulong NextUInt64()
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        return ((ulong)SlotRandomWord() << 32) | SlotRandomWord();
#else
        var bytes = new byte[8];
        NumberGenerator.GetBytes(bytes);
        return BitConverter.ToUInt64(bytes, 0);
#endif
    }

    private static long NextInt64(long exclusiveMax)
    {
        if (exclusiveMax <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(exclusiveMax));
        }

        // Rejection sampling removes modulo bias for non-power-of-two ranges.
        ulong range = (ulong)exclusiveMax;
        ulong limit = ulong.MaxValue - (ulong.MaxValue % range);
        ulong value;

        do
        {
            value = NextUInt64();
        }
        while (value >= limit);

        return (long)(value % range);
    }

    private static float NextFloat()
    {
        // Use the high 24 bits for a stable [0, 1) float without denormal edge cases.
        return (NextUInt64() >> 40) * (1f / 16777216f);
    }
}
