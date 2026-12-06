namespace NTon.FEC.RaptorQ.Matrices;

internal static class MatrixD
{
    public static unsafe MatrixGF256 Create(Parameters parameters, ReadOnlyMemory<byte> data)
    {
        var indice = parameters.Indice;
        var s = indice.S;
        var matrixData = new byte[s + indice.KPrime + indice.H, parameters.SymbolSize];
        var matrix = new MatrixGF256(matrixData);
        var offset = s * parameters.SymbolSize;

        fixed (byte* pDest = &matrixData[0, 0])
        {
            var destSpan = new Span<byte>(pDest + offset, data.Length);
            data.Span.CopyTo(destSpan);
        }

        return matrix;
    }
    public static MatrixGF256 Create(Parameters parameters, int k)
    {
        var indice = parameters.Indice;

        return new(indice.S + k + indice.H, parameters.SymbolSize);
    }
    public static MatrixGF256 Create(SortedList<int, ReadOnlyMemory<byte>> symbols, Parameters parameters)
    {
        var indice = parameters.Indice;
        var matrix = new MatrixGF256(indice.S + indice.H + symbols.Count, parameters.SymbolSize);
        var offset = indice.S;

        foreach (var symbol in symbols)
            matrix.RowSet(offset++, symbol.Value.Span);

        return matrix;
    }
}