using System.Buffers.Binary;

namespace Sexy;

/// <summary>
/// Bejeweled 2 iOS 1.5.2's 32-bit Mersenne Twister. Source addresses refer to
/// the ARMv7 slice recorded in docs/RECONSTRUCTION.md. Arithmetic and binary
/// state layout follow that executable; this does not use System.Random.
/// </summary>
public sealed class MTRand
{
    private const int N = 624;
    private const int M = 397;
    private const uint DefaultSeed = 0x1105;
    public const int SerializedSize = 0x9c4;

    private readonly uint[] mt = new uint[N]; // Native offset 0x000.
    private int mti;                         // Native offset 0x9c0.

    // ARMv7 0x0000c58c: the default constructor expands seed 0x1105.
    public MTRand() => SRand(DefaultSeed);

    public MTRand(uint seed) => SRand(seed);

    // Native std::string contains binary bytes, so use bytes rather than a
    // Unicode System.String. The load path is ARMv7 0x001416e0.
    public MTRand(ReadOnlySpan<byte> serializedState) => SRand(serializedState);

    // ARMv7 0x0014167c. MLA truncates to 32 bits on every expansion step.
    public void SRand(uint seed)
    {
        if (seed == 0)
            seed = DefaultSeed;

        mt[0] = seed;
        for (mti = 1; mti < N; mti++)
            mt[mti] = unchecked((mt[mti - 1] ^ (mt[mti - 1] >> 30)) * 0x6c078965u + (uint)mti);
    }

    // ARMv7 0x001416e0: invalid byte length reseeds to 0x1105. A valid-length
    // state is copied verbatim, including its index; no text parsing occurs.
    public void SRand(ReadOnlySpan<byte> serializedState)
    {
        if (serializedState.Length != SerializedSize)
        {
            SRand(DefaultSeed);
            return;
        }

        mti = BinaryPrimitives.ReadInt32LittleEndian(serializedState);
        for (int i = 0; i < N; i++)
            mt[i] = BinaryPrimitives.ReadUInt32LittleEndian(serializedState.Slice(4 + i * 4, 4));
    }

    // ARMv7 0x0014177c: native std::string payload is index, then 624 words.
    // The allocation/string wrapper becomes a byte[]; the payload is unchanged.
    public byte[] Serialize()
    {
        byte[] result = new byte[SerializedSize];
        BinaryPrimitives.WriteInt32LittleEndian(result, mti);
        for (int i = 0; i < N; i++)
            BinaryPrimitives.WriteUInt32LittleEndian(result.AsSpan(4 + i * 4, 4), mt[i]);
        return result;
    }

    // ARMv7 0x001418f0. Keep both in-place twist loops and the final wrap step:
    // the second loop reads values already replaced by the first loop.
    public uint NextNoAssert()
    {
        uint y;
        if (mti >= N)
        {
            int k;
            for (k = 0; k < N - M; k++)
            {
                y = (mt[k] & 0x80000000u) | (mt[k + 1] & 0x7fffffffu);
                mt[k] = mt[k + M] ^ (y >> 1) ^ ((y & 1) == 0 ? 0u : 0x9908b0dfu);
            }
            for (; k < N - 1; k++)
            {
                y = (mt[k] & 0x80000000u) | (mt[k + 1] & 0x7fffffffu);
                mt[k] = mt[k + (M - N)] ^ (y >> 1) ^ ((y & 1) == 0 ? 0u : 0x9908b0dfu);
            }
            y = (mt[N - 1] & 0x80000000u) | (mt[0] & 0x7fffffffu);
            mt[N - 1] = mt[M - 1] ^ (y >> 1) ^ ((y & 1) == 0 ? 0u : 0x9908b0dfu);
            mti = 0;
        }

        y = mt[mti++];
        y ^= y >> 11;
        y ^= (y << 7) & 0x9d2c5680u;
        y ^= (y << 15) & 0xefc60000u;
        y ^= y >> 18;
        return y & 0x7fffffffu;
    }

    public uint Next() => NextNoAssert();

    // ARMv7 0x00141a18 duplicates NextNoAssert and ends in __umodsi3.
    // For valid nonzero ranges this consumes exactly one 31-bit result.
    // There is no evidence for Peggle's added range==0 fallback in this target.
    public uint Next(uint range) => NextNoAssert() % range;
}
