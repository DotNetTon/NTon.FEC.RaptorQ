using NTon.FEC.RaptorQ.Constants;
using NTon.FEC.RaptorQ.Matrices;

namespace NTon.FEC.RaptorQ;

internal readonly ref struct InactivateDecoder
{
    public int USize => _pCols.Count - _inactiveCols.Count - _pi;
    public List<int> RowPermutation => _pRows;
    public List<int> ColPermutation => _pCols;

    private readonly MatrixGF256 _l;

    /// <summary>
    /// Количество столбцов для обработки.
    /// </summary>
    private readonly int         _cols;

    /// <summary>
    /// Количество строк для обработки.
    /// </summary>
    private readonly int         _rows;

    /// <summary>
    /// Количество PI символов - значение <see cref="SystematicIndice.P"/>.
    /// </summary>
    private readonly int         _pi;
    private readonly Span<bool>  _wasRow;
    private readonly Span<bool>  _wasCol;

    /// <summary>
    /// Количество ненулевых элементов в каждом столбце.
    /// Индекс массива - номер столбца, значение массива - количество ненулевых элементов.
    /// </summary>
    private readonly Span<int>   _colCnt;

    /// <summary>
    /// Количество ненулевых элементов в каждой строке.
    /// Индекс массива - номер строки, значение массива - количество ненулевых элементов.
    /// </summary>
    private readonly Span<int>   _rowCnt;

    /// <summary>
    /// XOR маска, содержащая индексы столбцов в строке, которые имеют ненулевой элемент.
    /// Допустим, строка с индексом 0 имеет ненулевые элементы в столбцах 0, 5, 6, 7, 10,
    /// то XOR маска для строки с индексом 0 будет иметь значение 0 ^ 5 ^ 6 ^ 7 ^ 10 = 14.
    /// Используется для быстрого получения индекса столбца, когда в строке остается 1 ненулевой элемент.
    /// </summary>
    private readonly Span<int>   _rowXor;
    private readonly Span<int>   _rowCntOffset;
    private readonly Span<int>   _sortedRows;
    private readonly Span<int>   _rowPos;
    private readonly Span<int>   _rowsColsBuffer;
    private readonly List<int>   _pRows = [];
    private readonly List<int>   _pCols = [];
    private readonly List<int>   _inactiveCols = [];

    public InactivateDecoder(MatrixGF256 l, int pi, Span<int> rowsColsBuffer)
    {
        _l = l;
        _cols = l.Cols - pi;
        _rows = l.Rows;
        _pi = pi;
        _wasRow = new bool[_rows];
        _wasCol = new bool[_cols];
        _colCnt = new int[_cols];
        _rowCnt = new int[_rows];
        _rowXor = new int[_rows];
        _rowCntOffset = new int[_rows];
        _sortedRows = new int[_rows];
        _rowPos = new int[_rows];
        _rowsColsBuffer = rowsColsBuffer;
    }
    public InactivateDecoder Execute()
    {
        for (var row = 0; row < _rows; row++)
        {
            for (var col = 0; col < _cols; col++)
            {
                if (_l.GetValue(row, col) == 0) continue;
                if (col >= _cols) continue;
                _colCnt[col]++;
                _rowCnt[row]++;
                _rowXor[row] ^= col;
            }
        }

        Sort();
        Loop();

        for (var row = 0; row < _rows; row++)
        {
            if (!_wasRow[row]) _pRows.Add(row);
        }

        for (int i = _inactiveCols.Count - 1; i >= 0; i--)
            _pCols.Add(_inactiveCols[i]);

        for (var i = 0; i < _pi; i++)
            _pCols.Add(_cols + i);

        return this;
    }
    private void Sort()
    {
        // Use stackalloc for small arrays to avoid heap allocation
        var offset = _cols <= 1022
            ? stackalloc int[_cols + 2]
            : new int[_cols + 2];

        // Count rows by degree
        for (var i = 0; i < _rows; i++)
            offset[_rowCnt[i] + 1]++;

        // Compute cumulative offsets
        for (var i = 1; i < _cols + 1; i++)
            offset[i] += offset[i - 1];

        //new RowDegreeTracker(_rowCnt, 15);
        if (offset.Length > _rows)
            offset[.._rows].CopyTo(_rowCntOffset);
        else
            offset.CopyTo(_rowCntOffset);

        for (var i = 0; i < _rows; i++)
        {
            var count = _rowCnt[i];
            var pos = offset[count];
            offset[count]++;

            _sortedRows[pos] = i;
            _rowPos[i] = pos;
        }
    }

    private void Loop()
    {
        Span<int> inactivateBuffer = stackalloc int[1024];

        // Continue until all rows of count 1 are processed
        while (_rowCntOffset[1] != _rows)
        {
            var row = _sortedRows[_rowCntOffset[1]];
            var count = _rowCnt[row];

            _pRows.Add(row);

            if (count == 1)
            {
                var col = _rowXor[row];

                Inactivate(col);
                _pCols.Add(col);
            }
            else
            {
                // Process all columns in the row
                var rows2Process = _l.GetRows(_rowsColsBuffer, row);
                var bestCol = -1;
                var inactivateCount = 0;

                foreach (var col in rows2Process)
                {
                    if (col >= _cols || _wasCol[col])
                        continue;

                    if (bestCol == -1 || _colCnt[col] < _colCnt[bestCol])
                        bestCol = col;

                    inactivateBuffer[inactivateCount++] = col;
                }

                for (var i = 0; i < inactivateCount; i++)
                {
                    var r = inactivateBuffer[i];

                    if (r != bestCol)
                        _inactiveCols.Add(r);

                    Inactivate(r);
                }

                _pCols.Add(bestCol);
            }

            _wasRow[row] = true;
        }
    }

    private void Inactivate(int col)
    {
        _wasCol[col] = true;
        var cols2Process = _l.GetCols(_rowsColsBuffer, col);

        foreach (var row in cols2Process)
        {
            if (_wasRow[row]) continue;

            var pos = _rowPos[row];
            var count = _rowCnt[row];
            var offset = _rowCntOffset[count];

            // Swap rows in a sorted array
            (_sortedRows[pos], _sortedRows[offset]) = (_sortedRows[offset], _sortedRows[pos]);

            // Update positions
            _rowPos[_sortedRows[pos]] = pos;
            _rowPos[_sortedRows[offset]] = offset;

            _rowCntOffset[count]++;
            _rowCnt[row]--;
            _rowXor[row] ^= col;
        }
    }
}
