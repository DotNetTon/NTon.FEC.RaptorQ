using NTon.FEC.RaptorQ.Math;
using NTon.FEC.RaptorQ.Matrices;

namespace NTon.FEC.RaptorQ;

/// <summary>
/// Represents a RaptorQ encoder.
/// </summary>
public class Encoder
{
    /// <summary>
    /// The RaptorQ transmission data parameters.
    /// </summary>
    public Parameters Parameters { get; }

    private readonly ReadOnlyMemory<byte> _data;
    private readonly byte[,] _intermediateSymbols;

    /// <summary>
    /// Initializes a new instance of the <see cref="Encoder"/> class.
    /// </summary>
    /// <param name="pm">The RaptorQ transmission data parameters.</param>
    /// <param name="data">The source data for transmission.</param>
    /// <param name="copy">If the value is <see cref="bool">true</see>, the source data will be copied to the encoder; otherwise, the encoder will use the source data object.</param>
    public Encoder(Parameters pm, ReadOnlyMemory<byte> data, bool copy = false)
    {
        Parameters = pm;
        _data = copy ? data.ToArray() : data;

        var d = MatrixD.Create(pm, _data);
        var a = MatrixA.Create(pm);

        _intermediateSymbols = new PiSolver(pm, a, d).Execute();
    }

    /// <inheritdoc cref="GenerateSymbol(int, Span{byte})"/>
    /// <returns>The symbol data.</returns>
    public ReadOnlyMemory<byte> GenerateSymbol(int id)
    {
        ArgumentOutOfRangeException.ThrowIfGreaterThan(id, Parameters.MaxEsi);

        var symbolSize = Parameters.SymbolSize;

        if (id < Parameters.NumberOfSymbols)
        {
            var slice = GetDataSlice(id);

            if (slice.Length == symbolSize)
                return slice;

            var symbol = new byte[symbolSize];
            slice.CopyTo(symbol);

            return symbol;
        }
        else
        {
            var symbol = new byte[symbolSize];
            GenerateRepairSymbol(id, symbol);

            return symbol;
        }
    }

    /// <inheritdoc cref="IntermediateSymbols.GenerateSymbol(int, Span{byte})"/>
    /// <exception cref="ArgumentOutOfRangeException"/>
    public void GenerateSymbol(int id, Span<byte> destination)
    {
        ArgumentOutOfRangeException.ThrowIfGreaterThan(id, Parameters.MaxEsi);
        ArgumentOutOfRangeException.ThrowIfLessThan(destination.Length, Parameters.SymbolSize, nameof(destination));

        if (id < Parameters.NumberOfSymbols)
            GetDataSlice(id).Span.CopyTo(destination);
        else
            GenerateRepairSymbol(id, destination);
    }

    /// <summary>
    /// Generates a repair symbol data with specified ID.
    /// </summary>
    /// <param name="id">The repair symbol ID.</param>
    /// <param name="destination">The buffer to receive the repair symbol data.</param>
    private void GenerateRepairSymbol(int id, Span<byte> destination)
    {
        var indice = Parameters.Indice;
        var isi = id + indice.KPrime - Parameters.NumberOfSymbols;
        var @is = new IntermediateSymbols(indice, _intermediateSymbols);

        @is.GenerateSymbol(isi, destination);
    }

    /// <summary>
    /// Gets slice of the <see cref="_data"/> for specified symbol.
    /// </summary>
    /// <remarks>
    /// If the data length of the last symbol is less than <see cref="Parameters.SymbolSize"/>,
    /// a slice of its length is returned;
    /// otherwise, a slice of <see cref="Parameters.SymbolSize"/> length is returned.
    /// </remarks>
    /// <param name="id">The source symbol ID.</param>
    /// <returns>The data slice.</returns>
    private ReadOnlyMemory<byte> GetDataSlice(int id)
    {
        var symbolSize = Parameters.SymbolSize;
        var offset = symbolSize * id;

        if (offset + symbolSize > _data.Length)
            return _data[offset..];

        return _data.Slice(offset, symbolSize);
    }
}
