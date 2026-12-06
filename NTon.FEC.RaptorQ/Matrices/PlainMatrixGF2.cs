using System.Runtime.CompilerServices;

namespace NTon.FEC.RaptorQ.Matrices;

public readonly ref struct PlainMatrixGF2
{
    private const int ElSize = 8;
    private readonly Span<byte> _data;
    public int Rows { get; }
    public int Cols { get; }
    public int RowSize { get; }

    public PlainMatrixGF2(int rows, int cols)
    {
        if (rows <= 0 || cols <= 0)
            throw new ArgumentException("Invalid matrix dimensions.");  

        Rows = rows;
        Cols = cols;
        RowSize = cols / ElSize;
        if (cols % ElSize > 0) RowSize++;
        _data = new byte[Rows * RowSize];
    }

    public PlainMatrixGF2(byte[] data, int rows, int cols)
    {
        if (rows <= 0 || cols <= 0)
            throw new ArgumentException("Invalid matrix dimensions.");  

        Rows = rows;
        Cols = cols;
        RowSize = cols / ElSize;
        if (cols % ElSize > 0) RowSize++;
        _data = data;
    }

    public byte[] GetMatrixData() => _data.ToArray();

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal (int row, byte col) GetElementPosition(int row, int col) =>
        (row * RowSize + col/ElSize, (byte)(col % ElSize));

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal byte GetElement(int row, int col)
    {
        var (elIdx, colIdx) = GetElementPosition(row, col);

        return (byte)((_data[elIdx] & (1 << colIdx)) >> colIdx);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public byte Get(int row, int col)
    {
        if (row >= Rows)
            throw new ArgumentOutOfRangeException(nameof(row), row, "Row index out of range."); 
        if (col >= Cols)
            throw new ArgumentOutOfRangeException(nameof(col), col, "Col index out of range."); 

        return GetElement(row, col);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Set(int row, int col)
    {
        if (row >= Rows)
            throw new ArgumentOutOfRangeException(nameof(row), row, "Row index out of range."); 
        if (col >= Cols)
            throw new ArgumentOutOfRangeException(nameof(col), col, "Col index out of range."); 

        var (elIdx, colIdx) = GetElementPosition(row, col);
        _data[elIdx] |= (byte)(1 << colIdx);   
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void UnSet(int row, int col)
    {
        if (row >= Rows)
            throw new ArgumentOutOfRangeException(nameof(row), row, "Row index out of range."); 
        if (col >= Cols)
            throw new ArgumentOutOfRangeException(nameof(col), col, "Col index out of range."); 

        var (elIdx, colIdx) = GetElementPosition(row, col);
        _data[elIdx] &= (byte)~(1 << colIdx);   
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Span<byte> GetRow(int row)
    {
        var (firstElIdx, _) = GetElementPosition(row, 0);
        var lastElIdx = firstElIdx + (Cols - 1) / ElSize + 1;
        return _data[firstElIdx..lastElIdx];   
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void RowAdd(int row, ReadOnlySpan<byte> what)
    {
        if (what.Length > Cols)
            throw new ArgumentException("Row too long.");   

        var (firstElIdx, _) = GetElementPosition(row, 0);
        var length = what.Length;

        for (var i = 0; i < length; i++)
            _data[firstElIdx + i] ^= what[i];
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public PlainMatrixGF2 Mul(MatrixGF256 source)
    {
        var result = new PlainMatrixGF2(source.Rows, Cols);
        var sourceRows = source.Rows;
        var sourceCols = source.Cols;

        for (var row = 0; row < sourceRows; row++)
        {
            for (var col = 0; col < sourceCols; col++)
            {
                if (source.GetValue(row, col) == 0) continue;
                result.RowAdd(row, GetRow(col));   
            }
        }

        return result;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public MatrixGF256 ToGF256()
    {
        var matrix = new MatrixGF256(Rows, Cols);
        var result = new Span<byte>(new byte[Cols]);
        var rows = Rows;
        var cols = Cols;

        for (var row = 0; row < rows; row++)
        {
            for (var col = 0; col < cols; col++)
            {
                result[col] = GetElement(row, col);
            }
            matrix.RowSet(row, result);
        }

        return matrix;
    }

    public override string ToString()
    {
        var rows = new string[Rows];

        for (var row = 0; row < Rows; row++)
        {
            var cols = new string[Cols];
            for (var col = 0; col < Cols; col++)
            {
                cols[col] = GetElement(row, col).ToString("X2");
            }
            rows[row] = string.Join(" ", cols);
        }

        return string.Join("\n", rows);
    }
}