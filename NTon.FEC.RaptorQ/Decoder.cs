using NTon.FEC.RaptorQ.Math;
using NTon.FEC.RaptorQ.Matrices;

namespace NTon.FEC.RaptorQ;

/// <summary>
/// Represents a RaptorQ decoder.
/// </summary>
/// <remarks>
/// Initializes a new instance of the <see cref="Decoder"/> class.
/// </remarks>
/// <param name="pm">The RaptorQ transfer parameters.</param>
public class Decoder(Parameters pm)
{
    /// <summary>
    /// The RaptorQ transmission data parameters.
    /// </summary>
    public Parameters Parameters { get; } = pm;

    /// <summary>
    /// The number of source symbols added to this decoder.
    /// </summary>
    public int SourceSymbolsCount { get; private set; }

    /// <summary>
    /// The number of repair symbols added to this decoder.
    /// </summary>
    public int RepairSymbolsCount { get; private set; }

    /// <summary>
    /// Returns <see cref="bool">true</see> if the number of added symbols is enough to decode data.
    /// </summary>
    public bool CanDecode =>
        SourceSymbolsCount == Parameters.NumberOfSymbols ||
        _symbols.Count >= Parameters.RequiredNumberOfSymbols;

    private readonly Dictionary<int, ReadOnlyMemory<byte>> _symbols = new(pm.RequiredNumberOfSymbols);

    /// <summary>
    /// Decodes data from the added symbols.
    /// </summary>
    /// <returns>The decoded data.</returns>
    /// <exception cref="RaptorQException"/>
    public byte[] Decode()
    {
        ThrowIfCannotDecode();

        var destination = new byte[Parameters.TransferLength];
        InternalDecode(destination);

        return destination;
    }

    /// <param name="destination">The buffer to receive data.</param>
    /// <returns>The number of written bytes.</returns>
    /// <exception cref="ArgumentException"/>
    /// <inheritdoc cref="Decode()"/>
    public int Decode(Span<byte> destination)
    {
        var transferLength = Parameters.TransferLength;

        if (destination.Length < transferLength)
        {
            throw new ArgumentException(
                $"Should have size '{transferLength}' bytes. Actual is '{destination.Length}'.",
                nameof(destination)
            );
        }

        ThrowIfCannotDecode();
        InternalDecode(destination);

        return transferLength;
    }

    private void InternalDecode(Span<byte> destination)
    {
        if (SourceSymbolsCount >= Parameters.NumberOfSymbols)
        {
            // If all source symbols are present in the decoder, we do not use the solver.
            FillFromSourceSymbols(destination);
        }
        else
        {
            // If we don't have all the source symbols, we'll try to recover them using the solver.
            FillFromIntermediateSymbols(destination);
        }
    }

    /// <summary>
    /// Adds a symbol to the decoder.
    /// </summary>
    /// <param name="id">The ID of the symbol.</param>
    /// <param name="data">The data of the symbol</param>
    /// <param name="copy">If true, <paramref name="data"/> will be copied and added to the decoder; otherwise, origin data will be added.</param>
    /// <returns><see cref="bool">true</see>, if the number of added symbols is enough to decode data; otherwise, <see cref="bool">false</see>.</returns>
    /// <exception cref="ArgumentOutOfRangeException"/>
    public bool AddSymbol(int id, ReadOnlyMemory<byte> data, bool copy = true)
    {
        ArgumentOutOfRangeException.ThrowIfGreaterThan(id, Parameters.MaxEsi);
        ArgumentOutOfRangeException.ThrowIfNotEqual(data.Length, Parameters.SymbolSize, nameof(data));

        var symData = copy ? data.ToArray() : data;

        if (_symbols.TryAdd(id, symData))
        {
            if (id < Parameters.NumberOfSymbols)
                SourceSymbolsCount++;
            else
                RepairSymbolsCount++;
        }

        return CanDecode;
    }
    private void FillFromSourceSymbols(Span<byte> destination)
    {
        var symbolSize = Parameters.SymbolSize;
        var numberOfSymbols = Parameters.NumberOfSymbols;

        foreach (var symbol in _symbols)
        {
            var id = symbol.Key;

            if (id >= numberOfSymbols)
                continue;

            var symbolData = symbol.Value.Span;
            var offset = symbolSize * id;
            var destinationSlice = destination[offset..];

            if (destinationSlice.Length < symbolData.Length)
                symbolData[..destinationSlice.Length].CopyTo(destinationSlice);
            else
                symbolData.CopyTo(destinationSlice);
        }
    }
    private void FillFromIntermediateSymbols(Span<byte> destination)
    {
        var indice = Parameters.Indice;
        var numberOfSymbols = Parameters.NumberOfSymbols;
        var k = int.Max(indice.KPrime, _symbols.Count);
        var d = MatrixD.Create(Parameters, k);
        var a = MatrixA.Create(Parameters, k);
        var kPrime = indice.KPrime;
        var padding = kPrime - numberOfSymbols;
        var symbolsOffset = indice.S;
        var item = 0;

        foreach (var symbol in _symbols)
        {
            var id = symbol.Key;

            // add offset for repair symbols
            if (id >= numberOfSymbols)
                id += padding;

            new IntermediateTuple(indice, id).Encode(a, item++);
            d.RowSet(symbolsOffset++, symbol.Value.Span);
        }

        // add padding empty symbols
        for (var i = _symbols.Count; i < kPrime; i++)
            new IntermediateTuple(indice, i).Encode(a, item++);

        var intermediateSymbols = new PiSolver(Parameters, a, d).Execute();
        var @is = new IntermediateSymbols(indice, intermediateSymbols);
        var symbolSize = Parameters.SymbolSize;
        var destinationLength = destination.Length;

        // store symbols to destination
        for (var i = 0; i < numberOfSymbols; i++)
        {
            var offset = i * symbolSize;
            var length = int.Min(destinationLength - offset, symbolSize);
            var destinationSlice = destination.Slice(offset, length);

            if (_symbols.TryGetValue(i, out var symbol))
            {
                // If the source symbol is present in the symbol collection, store it to the destination.
                var symbolData = symbol.Span;

                if (length < symbolData.Length)
                    symbolData[..length].CopyTo(destinationSlice);
                else
                    symbolData.CopyTo(destinationSlice);
            }
            else
            {
                // If the source symbol is not present in the symbol collection,
                // generate it from intermediate symbols.
                @is.GenerateSymbol(i, destinationSlice);
            }
        }
    }
    private void ThrowIfCannotDecode()
    {
        if (!CanDecode)
            throw new RaptorQException("Not enough symbols to decode data.");
    }
}