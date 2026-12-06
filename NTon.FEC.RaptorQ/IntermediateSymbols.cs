using CommunityToolkit.HighPerformance;
using NTon.FEC.RaptorQ.Constants;
using NTon.FEC.RaptorQ.Math;

namespace NTon.FEC.RaptorQ;

internal readonly ref struct IntermediateSymbols(SystematicIndice indice, byte[,] intermediateSymbols)
{
    private readonly Span2D<byte> _symbols = intermediateSymbols;

    /// <summary>
    /// Generates a symbol data with specified ID.
    /// </summary>
    /// <param name="isi">The symbol ID.</param>
    /// <param name="destination">The buffer to receive the symbol data.</param>
    public void GenerateSymbol(int isi, Span<byte> destination)
        => new IntermediateTuple(indice, isi).Encode(destination, _symbols);
}