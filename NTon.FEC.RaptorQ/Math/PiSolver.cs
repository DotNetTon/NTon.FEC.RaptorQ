using System.Runtime.InteropServices;
using NTon.FEC.RaptorQ.Constants;
using NTon.FEC.RaptorQ.Matrices;

namespace NTon.FEC.RaptorQ.Math;

public readonly ref struct PiSolver
{
    public MatrixGF256 A { get; }
    public MatrixGF256 D { get; }

    private readonly int _kPrime;
    private readonly int _s;
    private readonly int _h;
    private readonly int _l;
    private readonly int _p;
    public PiSolver(Parameters pm, MatrixGF256 a, MatrixGF256 d) : this(pm)
    {
        A = a;
        D = d;
    }
    private PiSolver(Parameters pm)
    {
        SystematicIndice indice = pm.Indice;

        _kPrime = indice.KPrime;
        _s = indice.S;
        _h = indice.H;
        _l = indice.L;
        _p = indice.P;
    }
    public byte[,] Execute()
    {
        var bufferSize = int.Max(A.Rows, A.Cols);
        var rowsColsBuffer = bufferSize <= 1024 ? stackalloc int[bufferSize] : new int[bufferSize];
        var decoder = new InactivateDecoder(A, _p, rowsColsBuffer).Execute();
        var uSize = decoder.USize;
        var rowPermutation = decoder.RowPermutation;
        var colPermutation = decoder.ColPermutation;
        var rPermutation = InversePermutation(rowPermutation);
        var cPermutation = InversePermutation(colPermutation);
        var aUpper = A.ApplyRCPermutation(rPermutation, cPermutation);
        var e = aUpper.GetBlock(0, uSize, uSize, _l - uSize).Clone();
        var cData = new byte[aUpper.Cols, D.Cols];
        var c = new MatrixGF256(cData);

        D.ApplyPermutation(CollectionsMarshal.AsSpan(rowPermutation));
        c.SetFromBlock(D, 0, 0, uSize, D.Cols, 0, 0);

        // Make U Identity matrix and calculate E and D_upper.
        for (var i = 0; i < uSize; i++)
        {
            foreach (var row in aUpper.GetCols(rowsColsBuffer, i))
            {
                if (row == i) continue;
                if (row >= uSize) break;

                e.RowAdd(row, e.GetRow(i));
                D.RowAdd(row, D.GetRow(i));
            }
        }

        var gLeft = aUpper.GetBlock(uSize, 0, aUpper.Rows - uSize, uSize);
        var gRight = aUpper.GetBlock(uSize, uSize, aUpper.Rows - uSize, aUpper.Cols - uSize);

        // small D Upper
        for (int row = 0, sourceRows = gLeft.Rows; row < sourceRows; row++)
        {
            for (int col = 0, sourceCols = gLeft.Cols; col < sourceCols; col++)
            {
                if (gLeft.GetValue(row, col) == 0)
                    continue;

                D.RowAdd(uSize + row, D.GetRow(col));
                gRight.RowAdd(row, e.GetRow(col));
            }
        }

        // calculate small A lower
        var smallALower = new MatrixGF256(_h, aUpper.Cols - uSize);
        for (var i = 1; i <= _h; i++)
            smallALower.Set(smallALower.Rows - i, smallALower.Cols - i, 1);

        // calculate HDPC right and set it into small A lower
        var t = new MatrixGF256(_kPrime + _s, _kPrime + _s - uSize);
        for (int i = 0, tCols = t.Cols; i < tCols; i++)
            t.Set(colPermutation[i + uSize], i, 1);

        var hdpcRight = HdpcMultiply(t);
        smallALower.SetFrom(hdpcRight);

        // ALower += hdpc(E)
        smallALower.Add(HdpcMul(e, colPermutation));

        // small D Lower
        D.GetBlock(D.Rows - _h, 0, _h, D.Cols) // D Lower
            .Add(HdpcMul(
                D.GetBlock(0, 0, uSize, D.Cols), // D Upper
                colPermutation
            ));

        // combine small A
        var smallA = new MatrixGF256(gRight.Rows + smallALower.Rows, gRight.Cols);
        smallA.SetFrom(gRight);
        smallA.SetFrom(smallALower, gRight.Rows);

        var smallD = D.GetBlock(uSize, 0, D.Rows - uSize, D.Cols);
        GaussianElimination.Small(smallA, smallD);

        c.SetFromBlock(smallD, 0, 0, c.Rows - uSize, c.Cols, uSize, 0);

        for (var i = 0; i < uSize; i++)
        {
            foreach (var col in aUpper.GetRows(rowsColsBuffer, i))
            {
                if (col == i) continue;

                c.RowAdd(i, c.GetRow(col));
            }
        }

        c.ApplyPermutation(cPermutation);

        return cData;
    }
    private MatrixGF256 HdpcMultiply(MatrixGF256 source)
    {
        var exp = Octet.Exp;
        var alpha = exp[1];
        var srcRowsCnt = source.Rows;
        var srcColsCnt = source.Cols;

        for (var i = 1; i < srcRowsCnt; i++)
            source.RowAddMul(i, source.GetRow(i - 1), alpha);

        var u = new MatrixGF256(_h, srcColsCnt);
        for (var i = 0; i < _h; i++)
            u.RowAddMul(i, source.GetRow(srcRowsCnt - 1), exp[i % 255]);

        for (var col = 0; col + 1 < srcRowsCnt; col++)
        {
            var nextCol = (uint)col + 1U;
            var a = Rand.Generate(nextCol, 6, (uint)_h);
            var b = (a + Rand.Generate(nextCol, 7, (uint)_h - 1) + 1) % _h;
            u.RowAdd(a, source.GetRow(col));
            u.RowAdd(b, source.GetRow(col));
        }

        return u;
    }
    private MatrixGF256 HdpcMul(MatrixGF256 m, List<int> colPermutation)
    {
        var t = new MatrixGF256(_kPrime + _s, m.Cols);
        var mRowsCnt = m.Rows;
        for (var i = 0; i < mRowsCnt; i++)
        {
            t.RowSet(colPermutation[i], m.GetRow(i));
        }
        return HdpcMultiply(t);
    }
    private static Span<int> InversePermutation(List<int> mut)
    {
        Span<int> result = new int[mut.Count];
        var mutCnt = mut.Count;

        for (var i = 0; i < mutCnt; i++)
            result[mut[i]] = i;

        return result;
    }
}