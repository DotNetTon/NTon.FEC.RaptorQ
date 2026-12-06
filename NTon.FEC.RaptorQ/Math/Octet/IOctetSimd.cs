namespace NTon.FEC.RaptorQ.Math;

internal interface IOctetSimd
{
    void VectorAdd(Span<byte> vector1, Span<byte> vector2);
    void VectorMultiply(Span<byte> vector, byte multiplier);
    void VectorMultiplyAdd(Span<byte> vector1, Span<byte> vector2, byte multiplier);
}
