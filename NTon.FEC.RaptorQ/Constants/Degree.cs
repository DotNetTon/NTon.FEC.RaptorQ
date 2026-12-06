namespace NTon.FEC.RaptorQ.Constants;

/// <summary>
/// <para>The Degree generator.</para>
/// <para>Deg[v]</para>
/// </summary>
/// <seealso href="https://www.rfc-editor.org/rfc/rfc6330#section-5.3.5.2"/>
public static class Degree
{
    /// <summary>
    /// The maximum number below which "v" must be.
    /// <para>2^^20</para>
    /// </summary>
    public const int MaxV = 1048576;

    /// <summary>
    /// Generates a degree value. Parameter D. 
    /// </summary>
    /// <param name="v">A non-negative integer that is less than 1048576.</param>
    /// <param name="ltSymbols"><inheritdoc cref="SystematicIndice.W" path="/summary"/></param>
    /// <returns>The degree value. Value between 1 and 30 (degree table length).</returns>
    /// <exception cref="ArgumentOutOfRangeException"/>
    public static int Generate(int v, int ltSymbols)
    {
        ArgumentOutOfRangeException.ThrowIfGreaterThan(v, MaxV);
        ArgumentOutOfRangeException.ThrowIfNegative(ltSymbols);

        for (var d = 1; d < Table.Length; d++)
        {
            if (v < Table[d])
                return int.Min(d, ltSymbols - 2);
        }

        throw new ArgumentOutOfRangeException(nameof(v), "Unreachable value.");
    }

    /// <summary>
    /// The degree distribution.
    /// </summary>
    private static readonly int[] Table = [
        0,
        5243,
        529531,
        704294,
        791675,
        844104,
        879057,
        904023,
        922747,
        937311,
        948962,
        958494,
        966438,
        973160,
        978921,
        983914,
        988283,
        992138,
        995565,
        998631,
        1001391,
        1003887,
        1006157,
        1008229,
        1010129,
        1011876,
        1013490,
        1014983,
        1016370,
        1017662,
        1048576
    ];
}
