using System.Runtime.CompilerServices;

namespace NTon.FEC.RaptorQ.Math;

internal class OctetSimdNull : IOctetSimd
{
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void VectorAdd(Span<byte> vector1, Span<byte> vector2)
    {
        for (int i = 0, length = vector1.Length; i < length; i++)
        {
            vector1[i] ^= vector2[i];
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void VectorMultiply(Span<byte> vector, byte multiplier)
    {
        var mfTable = PreCalc.MulFast[multiplier];
        for (int i = 0, length = vector.Length; i < length; i++)
        {
            vector[i] = mfTable[vector[i]];
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void VectorMultiplyAdd(Span<byte> vector1, Span<byte> vector2, byte multiplier)
    {
        switch (multiplier)
        {
            case 0:
                return;
            case 1:
                VectorAdd(vector1, vector2);
                return;
        }

        var mfTable = PreCalc.MulFast[multiplier];
        for (int i = 0, length = vector1.Length; i < length; i++)
        {
            vector1[i] ^= mfTable[vector2[i]];
        }
    }
}
