using System.Numerics;
using System.Runtime.CompilerServices;
using System.Runtime.Intrinsics;
using System.Runtime.Intrinsics.X86;
using CommunityToolkit.HighPerformance;
using NTon.FEC.RaptorQ.Math;

namespace NTon.FEC.RaptorQ.Matrices;

public readonly ref struct MatrixGF256
{
    public int Rows { get; }
    public int Cols { get; }

    private readonly Span2D<byte> _matrix;
    public MatrixGF256(int rows, int cols)
    {
        if (rows <= 0 || cols <= 0)
            throw new ArgumentException("Invalid matrix dimensions.");

        Rows = rows;
        Cols = cols;
        _matrix = new byte[rows, cols];
    }
    public MatrixGF256(Span2D<byte> data)
    {
        Rows = data.Height;
        Cols = data.Width;

        if (Rows <= 0 || Cols <= 0)
            throw new ArgumentException("Invalid matrix dimensions.");

        _matrix = data;
    }

    public byte[,] GetMatrixData() => _matrix.ToArray();

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void RowMul(int row, byte multiplier) => Octet.VectorMultiply(GetRow(row), multiplier);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void RowAddMul(int row, Span<byte> vector, byte multiplier)
    {
        switch (multiplier)
        {
            case 0:
                return;
            case 1:
                RowAdd(row, vector);
                return;
            default:
                Octet.VectorMultiplyAdd(GetRow(row), vector, multiplier);
                break;
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void RowAdd(int row, Span<byte> vector) => Octet.VectorAdd(GetRow(row), vector);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Set(int row, int col, byte value) => _matrix[row, col] = value;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void RowSet(int row, ReadOnlySpan<byte> vector)
    {
        if (vector.Length > Cols)
            vector[..Cols].CopyTo(GetRow(row));
        else
            vector.CopyTo(GetRow(row));
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Span<byte> GetRow(int row) => _matrix.GetRowSpan(row);

    public void SetFrom(MatrixGF256 source, int rowOffset = 0, int colOffset = 0)
    {
        var sourceRows = source.Rows;
        var cols = colOffset + source.Cols;

        for (var row = 0; row < sourceRows; row++)
        {
            var rowSlice = GetRow(rowOffset + row)[colOffset..cols];
            var src = source.GetRow(row);
            src.CopyTo(rowSlice);
        }
    }

    public void SetFromBlock(MatrixGF256 blockFrom, int blockRowOffset, int blockColOffset, int blockRowSize,
        int blockColSize, int setRowOffset, int setColOffset)
    {
        for (var row = blockRowOffset; row < blockRowOffset + blockRowSize; row++)
        {
            var sourceSlice = blockFrom.GetRow(row).Slice(blockColOffset, blockColSize);
            var targetSlice = GetRow(setRowOffset + row - blockRowOffset)[setColOffset..];
            sourceSlice.CopyTo(targetSlice);
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public byte GetValue(int row, int col) => _matrix[row, col];

    public MatrixGF256 GetBlock(int rowOffset, int colOffset, int rowSize, int colSize)
    {
        return new(_matrix.Slice(rowOffset, colOffset, rowSize, colSize));
    }

    public MatrixGF256 ApplyPermutation(Span<int> permutation)
    {
        Span<byte> buffer = new byte[Cols];

        for (var destRow = 0; destRow < permutation.Length; destRow++)
        {
            var sourceRow = permutation[destRow];

            while (sourceRow < destRow)
                sourceRow = permutation[sourceRow];

            if (sourceRow == destRow)
                continue;

            SwapRows(sourceRow, destRow, buffer);
        }

        return this;
    }

    public MatrixGF256 Add(MatrixGF256 source)
    {
        var sourceRows = source.Rows;

        for (var i = 0; i < sourceRows; i++)
            RowAdd(i, source.GetRow(i));

        return this;
    }

    public PlainMatrixGF2 ToGF2(int rowFrom, int colFrom, int rowSize, int colSize)
    {
        var result = new PlainMatrixGF2(rowSize, colSize);
        var rows = Rows;
        var cols = Cols;

        for (var row = 0; row < rows; row++)
        {
            for (var col = 0; col < cols; col++)
            {
                if (GetValue(row, col) == 0) continue;
                if (row >= rowFrom && row < rowFrom + rowSize && col >= colFrom && col < colFrom + colSize)
                {
                    result.Set(row - rowFrom, col - colFrom);
                }
            }
        }

        return result;
    }

    public Span<int> GetCols(Span<int> buffer, int col)
    {
        return Avx2.IsSupported ? GetColsVectorized(buffer, col) : GetColsScalar(buffer, col);
    }

    [MethodImpl(MethodImplOptions.AggressiveOptimization)]
    private Span<int> GetColsVectorized(Span<int> buffer, int col)
    {
        var column = _matrix.GetColumn(col).ToArray().AsSpan();
        var length = column.Length;

        var vectorSize = Vector256<byte>.Count; // 32
        var ones = Vector256.Create((byte)1);
        var i = 0;
        var index = 0;

        unsafe
        {
            fixed (byte* columnPtr = column)
            {
                // обрабатываем по 32 значений за раз
                for (; i <= length - vectorSize; i += vectorSize)
                {
                    // загрузка 32 байт
                    var v = Avx.LoadVector256(columnPtr + i);

                    // сравнение с 1
                    var cmp = Avx2.CompareEqual(v, ones);

                    // получаем маску (32 бита)
                    var mask = (uint)Avx2.MoveMask(cmp);

                    if (mask == 0) continue;
                    // извлекаем индексы ненулевых элементов
                    while (mask != 0)
                    {
                        var bit = BitOperations.TrailingZeroCount(mask);
                        buffer[index++] = i + bit;
                        mask &= mask - 1; // снимаем младший установленный бит
                    }
                }
            }
        }

        // остаток меньше 32 байт
        for (; i < length; i++)
        {
            if (column[i] == 1)
                buffer[index++] = i;
        }

        return buffer[..index];
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private Span<int> GetColsScalar(Span<int> buffer, int col)
    {
        var column = _matrix.GetColumn(col);
        var rows = Rows;
        var index = 0;

        for (var i = 0; i < rows; i++)
            if (column[i] == 1) buffer[index++] = i;

        return buffer[..index];
    }

    public Span<int> GetRows(Span<int> buffer, int col)
    {
        return Avx2.IsSupported ? GetRowsVectorized(buffer, col) : GetRowsScalar(buffer, col);
    }

    [MethodImpl(MethodImplOptions.AggressiveOptimization)]
    private Span<int> GetRowsVectorized(Span<int> buffer, int row)
    {
        var rowSpan = GetRow(row);
        var length = rowSpan.Length;

        var vectorSize = Vector256<byte>.Count; // 32
        var ones = Vector256.Create((byte)1);
        var i = 0;
        var index = 0;

        unsafe
        {
            fixed (byte* rowPtr = rowSpan)
            {
                // обрабатываем по 32 значений за раз
                for (; i <= length - vectorSize; i += vectorSize)
                {
                    // загрузка 32 байт
                    var v = Avx.LoadVector256(rowPtr + i);

                    // сравнение row[i..i+32] == 1
                    var cmp = Avx2.CompareEqual(v, ones);

                    // получаем маску (32 бита)
                    var mask = (uint)Avx2.MoveMask(cmp);

                    if (mask == 0) continue;
                    // извлекаем индексы ненулевых элементов
                    while (mask != 0)
                    {
                        var bit = BitOperations.TrailingZeroCount(mask);
                        buffer[index++] = i + bit;
                        mask &= mask - 1; // снимаем младший установленный бит
                    }
                }
            }
        }

        // остаток меньше 32 байт
        for (; i < length; i++)
        {
            if (rowSpan[i] == 1)
                buffer[index++] = i;
        }

        return buffer[..index];
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Span<int> GetRowsScalar(Span<int> buffer, int row)
    {
        var data = GetRow(row);
        var index = 0;
        var length = data.Length;

        for (var col = 0; col < length; col++)
            if (data[col] == 1) buffer[index++] = col;

        return buffer[..index];
    }

    public MatrixGF256 ApplyRCPermutation(Span<int> rPerm, Span<int> cPerm)
    {
        var result = new MatrixGF256(Rows, Cols);

        for (int row = 0, rowsCount = Rows; row < rowsCount; row++)
        {
            for (int col = 0, colsCount = Cols; col < colsCount; col++)
            {
                var value = GetValue(row, col);
                if (value == 0) continue;
                result.Set(rPerm[row], cPerm[col], value);
            }
        }

        return result;
    }

    public Span<byte> SwapRows(int sourceRow, int destRow, Span<byte> buffer)
    {
        var sourceRowSpan = _matrix.GetRowSpan(sourceRow);

        if (sourceRow != destRow)
        {
            var destRowSpan = _matrix.GetRowSpan(destRow);

            sourceRowSpan.CopyTo(buffer);
            destRowSpan.CopyTo(sourceRowSpan);
            buffer.CopyTo(destRowSpan);
        }

        return sourceRowSpan;
    }
    public MatrixGF256 Clone() => new(_matrix.ToArray());
    public override string ToString() => _matrix.PrettyPrint();
}