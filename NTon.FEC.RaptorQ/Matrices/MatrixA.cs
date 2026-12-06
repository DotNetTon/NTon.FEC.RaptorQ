using NTon.FEC.RaptorQ.Constants;
using NTon.FEC.RaptorQ.Math;

namespace NTon.FEC.RaptorQ.Matrices;

internal static class MatrixA
{
    public static MatrixGF256 Create(Parameters parameters)
    {
        var indice = parameters.Indice;
        var kPrime = indice.KPrime;
        var matrix = new MatrixGF256(indice.S + kPrime, indice.L);

        FillLdcp(matrix, ref indice);

        for (var i = 0; i < kPrime; i++)
            new IntermediateTuple(indice, i).Encode(matrix, i);

        return matrix;
    }
    public static MatrixGF256 Create(Parameters parameters, int k)
    {
        var indice = parameters.Indice;
        var matrix = new MatrixGF256(indice.S + k, indice.L);

        FillLdcp(matrix, ref indice);

        return matrix;
    }
    private static void FillLdcp(MatrixGF256 A, ref SystematicIndice indice)
    {
        var B = indice.B;
        var S = indice.S;
        var P = indice.P;
        var W = indice.W;

        for (var i = 0; i < B; i++)
        {
            var a = 1 + System.Math.DivRem(i, S, out var b);

            A.Set(b, i, 1);

            b = (b + a) % S;
            A.Set(b, i, 1);

            b = (b + a) % S;
            A.Set(b, i, 1);
        }

        // Ident
        for (var i = 0; i < S; i++)
            A.Set(i, i + B, 1);

        // LDPC 2
        for (var i = 0; i < S; i++)
        {
            var row = A.GetRow(i);
            var mod = i % P;
            var modNext = mod + 1;
            var col1 = mod + W;
            var col2 = (modNext == P ? 0 : modNext) + W;

            row[col1] = 1;
            row[col2] = 1;
        }
    }
}