using System.Runtime.CompilerServices;
using System.Runtime.Intrinsics;
using System.Runtime.Intrinsics.X86;

namespace NTon.FEC.RaptorQ.Math;

internal class OctetSimdAvx2 : IOctetSimd
{
    private const byte ReductionPoly = 0x1D; // x⁸ + x⁴ + x³ + x² + 1
    private static readonly Vector256<byte> MulMask = Vector256.Create((byte)0x0F);
    private static readonly Vector256<byte>[] MulTablesLow = new Vector256<byte>[256];
    private static readonly Vector256<byte>[] MulTablesHigh = new Vector256<byte>[256];
    private static readonly OctetSimdNull Fallback = new();
    static OctetSimdAvx2() => InitializeTables();
    private static unsafe void InitializeTables()
    {
        for (int scalar = 0; scalar <= byte.MaxValue; scalar++)
        {
            var lowTable16 = new byte[16];
            var highTable16 = new byte[16];

            for (byte i = 0; i < 16; i++)
            {
                lowTable16[i] = Gf256Mul(i, (byte)scalar);
                highTable16[i] = Gf256Mul((byte)(i << 4), (byte)scalar);
            }

            fixed (byte* lowPtr = lowTable16)
            fixed (byte* highPtr = highTable16)
            {
                MulTablesLow[scalar] = Avx2.BroadcastVector128ToVector256(lowPtr);
                MulTablesHigh[scalar] = Avx2.BroadcastVector128ToVector256(highPtr);
            }
        }
    }
    public unsafe void VectorAdd(Span<byte> vector1, Span<byte> vector2)
    {
        var length = vector1.Length;

        if (length < 32)
        {
            Fallback.VectorAdd(vector1, vector2);
            return;
        }

        fixed (byte* vec1Ptr = vector1, vec2Ptr = vector2)
        {
            var i = 0;

            for (; i + 32 <= length; i += 32)
            {
                var v1 = Avx.LoadVector256(vec1Ptr + i);
                var v2 = Avx.LoadVector256(vec2Ptr + i);
                var result = Avx2.Xor(v1, v2);
                Avx.Store(vec1Ptr + i, result);
            }

            if (Sse2.IsSupported && i + 16 <= length)
            {
                var v1 = Sse2.LoadVector128(vec1Ptr + i);
                var v2 = Sse2.LoadVector128(vec2Ptr + i);
                var result = Sse2.Xor(v1, v2);
                Sse2.Store(vec1Ptr + i, result);
                i += 16;
            }

            // process tail
            for (; i < length; i++)
            {
                vec1Ptr[i] ^= vec2Ptr[i];
            }
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public unsafe void VectorMultiply(Span<byte> vector, byte multiplier)
    {
        var length = vector.Length;

        if (length < 32)
        {
            Fallback.VectorMultiply(vector, multiplier);
            return;
        }

        fixed (byte* vecPtr = vector)
        {
            var lowTable = MulTablesLow[multiplier];
            var highTable = MulTablesHigh[multiplier];
            int i = 0;

            for (; i + 32 <= length; i += 32)
            {
                var vec = Avx.LoadVector256(vecPtr + i);
                var lowNibbles = Avx2.And(vec, MulMask);
                var shifted16 = Avx2.ShiftRightLogical(vec.AsUInt16(), 4).AsByte();
                var highNibbles = Avx2.And(shifted16, MulMask);
                var lowResult = Avx2.Shuffle(lowTable, lowNibbles);
                var highResult = Avx2.Shuffle(highTable, highNibbles);

                Avx.Store(vecPtr + i, Avx2.Xor(lowResult, highResult));
            }

            if (i < length)
            {
                var mfTable = PreCalc.MulFast[multiplier];

                for (; i < length; i++)
                    vecPtr[i] = mfTable[vecPtr[i]];
            }
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public unsafe void VectorMultiplyAdd(Span<byte> vector1, Span<byte> vector2, byte multiplier)
    {
        var length = vector1.Length;

        if (multiplier == 0)
            return;

        if (multiplier == 1)
        {
            VectorAdd(vector1, vector2);
            return;
        }

        if (length < 32)
        {
            Fallback.VectorMultiplyAdd(vector1, vector2, multiplier);
            return;
        }

        fixed (byte* destPtr = vector1)  // vector1 - destination
        fixed (byte* srcPtr = vector2)   // vector2 - source
        {
            var lowTable = MulTablesLow[multiplier];
            var highTable = MulTablesHigh[multiplier];
            int i = 0;

            for (; i + 32 <= length; i += 32)
            {
                var srcVec = Avx.LoadVector256(srcPtr + i);
                var lowNibbles = Avx2.And(srcVec, MulMask);
                var shifted16 = Avx2.ShiftRightLogical(srcVec.AsUInt16(), 4).AsByte();
                var highNibbles = Avx2.And(shifted16, MulMask);
                var lowResult = Avx2.Shuffle(lowTable, lowNibbles);
                var highResult = Avx2.Shuffle(highTable, highNibbles);
                var product = Avx2.Xor(lowResult, highResult);
                var destVec = Avx.LoadVector256(destPtr + i);

                Avx.Store(destPtr + i, Avx2.Xor(destVec, product));
            }

            if (i < length)
            {
                var mfTable = PreCalc.MulFast[multiplier];

                for (; i < length; i++)
                    destPtr[i] ^= mfTable[srcPtr[i]];
            }
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static byte Gf256Mul(byte a, byte b)
    {
        byte p = 0;

        for (var i = 0; i < 8; i++)
        {
            if ((b & 1) != 0)
                p ^= a;

            var hiBit = (a & 0x80) != 0;

            a <<= 1;

            if (hiBit)
                a ^= ReductionPoly;

            b >>= 1;
        }

        return p;
    }
}