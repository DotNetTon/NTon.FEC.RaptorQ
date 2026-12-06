using CommunityToolkit.HighPerformance;
using NTon.FEC.RaptorQ.Constants;
using NTon.FEC.RaptorQ.Matrices;

namespace NTon.FEC.RaptorQ.Math;

/// <summary>
/// <para>A tuple generator function.</para>
/// <para>Tuple[K`, X]</para>
/// </summary>
/// <seealso href="https://www.rfc-editor.org/rfc/rfc6330#section-5.3.5.4"/>
public readonly ref struct IntermediateTuple
{
    /// <summary>
    /// A positive integer denoting an encoding symbol LT degree.
    /// Value between 1 and 30.
    /// </summary>
    public readonly int D;

    /// <summary>
    /// A positive integer between 1 and <see cref="SystematicIndice.W"/> - 1 inclusive.
    /// </summary>
    public readonly int A;

    /// <summary>
    /// A non-negative integer between 0 and <see cref="SystematicIndice.W"/> - 1 inclusive
    /// </summary>
    public readonly int B;

    /// <summary>
    /// A positive integer that has value either 2 or 3 denoting an encoding symbol PI degree.
    /// </summary>
    public readonly int D1;

    /// <summary>
    /// A positive integer between 1 and <see cref="SystematicIndice.P1"/> - 1 inclusive.
    /// </summary>
    public readonly int A1;

    /// <summary>
    /// A non-negative integer between 0 and <see cref="SystematicIndice.P1"/> - 1 inclusive.
    /// </summary>
    public readonly int B1;

    /// <inheritdoc cref="SystematicIndice.S"/>
    private readonly int _s;

    /// <inheritdoc cref="SystematicIndice.W"/>
    private readonly int _w;

    /// <inheritdoc cref="SystematicIndice.P"/>
    private readonly int _p;

    /// <inheritdoc cref="SystematicIndice.P1"/>
    private readonly int _p1;

    /// <summary>
    /// Initializes a new instance of the <see cref="IntermediateTuple"/>.
    /// </summary>
    /// <param name="indice"><inheritdoc cref="SystematicIndice" path="/summary"/></param>
    /// <param name="isi">The internal symbol ID (ISI).</param>
    public IntermediateTuple(SystematicIndice indice, int isi)
    {
        var j = indice.J;
        _s = indice.S;
        _w = indice.W;
        _p = indice.P;
        _p1 = indice.P1;

        var localId = (uint)isi;
        var a = 53591 + j * 997; // max value: 1050591
        if (a % 2 == 0)
            a++;

        var b = 10267 * (j + 1); // max value: 10277267
        var y = (uint)(b + localId * a); // max value: (10277267 + 65535 * 1050591 = 68860758452) % 4294967296
        var v = Rand.Generate(y, 0, Degree.MaxV); // max value: (141281716, 0, 1048576)

        D = indice.GetDegree(v);
        A = 1 + Rand.Generate(y, 1, (uint)_w - 1); // max value: (141281716, 1, 56950)
        B = Rand.Generate(y, 2, (uint)_w); // max value: (141281716, 2, 56951)
        D1 = D < 4
            ? 2 + Rand.Generate(localId, 3, 2) // max value: (?, 3, 2)
            : 2;
        A1 = 1 + Rand.Generate(localId, 4, (uint)_p1 - 1); // max value: (?, 4, 378)
        B1 = Rand.Generate(localId, 5, (uint)_p1); // max value: (?, 5, 379)
    }

    /// <param name="matrix">The matrix A.</param>
    /// <param name="rowIndex">The index of the matrix's row.</param>
    /// <seealso href="https://www.rfc-editor.org/rfc/rfc6330#section-5.3.5.3"/>
    public void Encode(MatrixGF256 matrix, int rowIndex)
    {
        var b = B;
        var b1 = B1;
        var matrixRow = matrix.GetRow(rowIndex + _s);
        matrixRow[b] = 1;

        for (var j = 1; j < D; j++)
        {
            b = (b + A) % _w;
            matrixRow[b] = 1;
        }

        while (b1 >= _p)
            b1 = (b1 + A1) % _p1;

        matrixRow[_w + b1] = 1;

        for (var j = 1; j < D1; j++)
        {
            b1 = (b1 + A1) % _p1;

            while (b1 >= _p)
                b1 = (b1 + A1) % _p1;

            matrixRow[_w + b1] = 1;
        }
    }
    public void Encode(Span<byte> symbolBuffer, Span2D<byte> intermediateSymbols)
    {
        symbolBuffer.Clear();

        var b = B;
        var b1 = B1;
        Octet.VectorAdd(symbolBuffer, intermediateSymbols.GetRowSpan(b));

        for (var j = 1; j < D; j++)
        {
            b = (b + A) % _w;
            Octet.VectorAdd(symbolBuffer, intermediateSymbols.GetRowSpan(b));
        }

        while (b1 >= _p)
            b1 = (b1 + A1) % _p1;

        Octet.VectorAdd(symbolBuffer, intermediateSymbols.GetRowSpan(_w + b1));

        for (var j = 1; j < D1; j++)
        {
            b1 = (b1 + A1) % _p1;

            while (b1 >= _p)
                b1 = (b1 + A1) % _p1;

            Octet.VectorAdd(symbolBuffer, intermediateSymbols.GetRowSpan(_w + b1));
        }
    }
}
