using NTon.FEC.RaptorQ.Constants;

namespace NTon.FEC.RaptorQ;

/// <summary>
/// Represents a RaptorQ transmission data parameters.
/// </summary>
public class Parameters
{
    /// <summary>
    /// The limit of 942,574,504,275 on the transfer length is a consequence of the limitation
    /// on the symbol size to 2^^16-1.
    /// </summary>
    /// <seealso href="https://www.rfc-editor.org/errata/eid5548"/>
    public const ulong MaxTransferLength = 942_574_504_275;

    /// <summary>
    /// The limit of the symbol size.
    /// </summary>
    /// <seealso href="https://www.rfc-editor.org/rfc/rfc6330#section-3.3.2"/>
    public const int MaxSymbolSize = 65_535;

    /// <summary>
    /// The limit of the Encoding Symbol ID (ESI).
    /// </summary>
    /// <seealso href="https://www.rfc-editor.org/rfc/rfc6330#section-3.2"/>
    public const int MaxEsi = 16777215; // 2^^24

    /// <summary>
    /// The symbol size in octets.
    /// <para>Parameter T.</para>
    /// </summary>
    public int SymbolSize { get; }

    /// <summary>
    /// The transfer length of the object, in octets.
    /// <para>Parameter F.</para>
    /// </summary>
    public int TransferLength { get; }

    /// <summary>
    /// The total number of symbols that make up the object's source data.
    /// <para>Parameter Kt.</para>
    /// </summary>
    public int NumberOfSymbols { get; }

    /// <summary>
    /// The number of symbols required to decode the object's source data.
    /// </summary>
    public int RequiredNumberOfSymbols { get; }

    /// <inheritdoc cref="SystematicIndice"/>
    public SystematicIndice Indice { get; }

    /// <summary>
    /// Initializes a new instance of the <see cref="Parameters"/> class.
    /// </summary>
    /// <param name="symbolSize">The symbol size in octets. Parameter T.</param>
    /// <param name="transferLength">The transfer length of the object. Parameter F.</param>
    internal Parameters(int symbolSize, int transferLength)
    {
        SymbolSize = symbolSize;
        TransferLength = transferLength;
        NumberOfSymbols = GetNumberOfSymbols(symbolSize, transferLength);
        Indice = SystematicIndice.Get(NumberOfSymbols);
        RequiredNumberOfSymbols = NumberOfSymbols >= SystematicIndice.KPrimeMin
            ? int.Max(NumberOfSymbols + 1, Indice.KPrime)
            : NumberOfSymbols;
    }

    /// <summary>
    /// Returns the total number of symbols that make up the object's source data.
    /// </summary>
    /// <param name="symbolSize">The symbol size in octets. Parameter T.</param>
    /// <param name="transferLength">The transfer length of the object. Parameter F.</param>
    /// <returns>The total number of symbols.</returns>
    public static int GetNumberOfSymbols(int symbolSize, int transferLength)
        => (transferLength + symbolSize - 1) / symbolSize;
}
