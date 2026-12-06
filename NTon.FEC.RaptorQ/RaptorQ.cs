namespace NTon.FEC.RaptorQ;

/// <summary>
/// Represents a RaptorQ (RFC 6330) factory that creates encoders and decoders.
/// The factory has a fixed symbol size.
/// </summary>
public class RaptorQ
{
    /// <inheritdoc cref="Parameters.SymbolSize"/>
    public int SymbolSize { get; init; }

    /// <summary>
    /// Initializes a new instance of the <see cref="RaptorQ"/> class.
    /// </summary>
    /// <param name="symbolSize"><inheritdoc cref="Parameters.SymbolSize" path="/summary"/></param>
    /// <exception cref="ArgumentOutOfRangeException"/>
    public RaptorQ(int symbolSize)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(symbolSize);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(symbolSize, Parameters.MaxSymbolSize);

        SymbolSize = symbolSize;
    }

    /// <summary>
    /// Creates RaptorQ transmission data parameters for the given transfer length.
    /// </summary>
    /// <param name="transferLength">The transfer length.</param>
    /// <returns>The RaptorQ transmission data parameters.</returns>
    /// <exception cref="ArgumentOutOfRangeException"/>
    public Parameters GetParameters(int transferLength)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(transferLength);

        return new Parameters(SymbolSize, transferLength);
    }

    /// <summary>
    /// Creates a RaptorQ encoder for the sending source data.
    /// </summary>
    /// <returns>The RaptorQ encoder.</returns>
    /// <inheritdoc cref="GetParameters(int)"/>
    /// <inheritdoc cref="Encoder(Parameters, ReadOnlyMemory{byte}, bool)"/>
    public Encoder CreateEncoder(ReadOnlyMemory<byte> data, bool copy = false)
        => new(GetParameters(data.Length), data, copy);

    /// <summary>
    /// Creates a RaptorQ decoder for the receiving encoded data.
    /// </summary>
    /// <returns>The RaptorQ decoder.</returns>
    /// <inheritdoc cref="GetParameters(int)"/>
    public Decoder CreateDecoder(int transferLength) => new(GetParameters(transferLength));
}
