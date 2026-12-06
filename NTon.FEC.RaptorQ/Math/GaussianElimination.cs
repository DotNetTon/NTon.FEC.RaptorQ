using NTon.FEC.RaptorQ.Matrices;

namespace NTon.FEC.RaptorQ.Math;

public static class GaussianElimination
{
    public static MatrixGF256 Small(MatrixGF256 a, MatrixGF256 d)
    {
        var rowsCount = a.Rows;
        var colsCount = a.Cols;
        var rowPerm = rowsCount <= 1024 ? stackalloc int[rowsCount] : new int[rowsCount];

        for (var i = 0; i < rowsCount; i++)
            rowPerm[i] = i;

        for (var row = 0; row < colsCount; row++)
        {
            var nonZeroRow = row;

            while (nonZeroRow < rowsCount)
            {
                var permNonZeroRow = rowPerm[nonZeroRow];
                var permRowA = a.GetRow(permNonZeroRow);
                var value = permRowA[row];

                if (value != 0)
                {
                    if (nonZeroRow != row)
                    {
                        // swap rows
                        rowPerm[nonZeroRow] = rowPerm[row];
                        rowPerm[row] = permNonZeroRow;
                    }

                    var permRowD = d.GetRow(permNonZeroRow);

                    if (value != 1)
                    {
                        var mul = Octet.Inverse(value);

                        Octet.VectorMultiply(permRowA, mul); // A.RowMul(permNonZeroRow, mul);
                        Octet.VectorMultiply(permRowD, mul); // D.RowMul(permNonZeroRow, mul);
                    }

                    for (var zeroRow = 0; zeroRow < rowsCount; zeroRow++)
                    {
                        if (zeroRow == row)
                            continue;

                        var permZeroRow = rowPerm[zeroRow];
                        var x = a.GetValue(permZeroRow, row);

                        if (x == 0)
                            continue;

                        a.RowAddMul(permZeroRow, permRowA, x);
                        d.RowAddMul(permZeroRow, permRowD, x);
                    }

                    break;
                }

                nonZeroRow++;
            }

            if (nonZeroRow == rowsCount)
                throw new GaussianEliminationException("Gaussian elimination not solvable.");
        }

        d.ApplyPermutation(rowPerm);

        return d;
    }
    public static MatrixGF256 Full(MatrixGF256 a, MatrixGF256 d)
    {
        int m = a.Rows; // number of equations
        int n = a.Cols; // number of variables
        int k = d.Cols; // symbol size
        List<int> pivotColumns = [];

        // Direct stroke
        for (int row = 0; row < m; row++)
        {
            // Search for a non-zero element in the current row
            int pivotCol = -1;

            for (int col = 0; col < n; col++)
            {
                if (a.GetValue(row, col) != 0)
                {
                    pivotCol = col;

                    break;
                }
            }

            if (pivotCol == -1)
            {
                // Checking compatibility
                for (int j = 0; j < k; j++)
                {
                    if (d.GetValue(row, j) != 0)
                        throw new Exception("System inconsistent");
                }

                continue;
            }

            pivotColumns.Add(pivotCol);

            // Line normalization
            byte pivot = a.GetValue(row, pivotCol);

            if (pivot != 1)
            {
                byte invPivot = Octet.Inverse(pivot);

                a.RowMul(row, invPivot);
                d.RowMul(row, invPivot);
            }

            // Zeroing a column in other rows
            for (int i = 0; i < m; i++)
            {
                if (i == row)
                    continue;

                byte factor = a.GetValue(i, pivotCol);

                if (factor != 0)
                {
                    a.RowAddMul(i, a.GetRow(row), factor);
                    d.RowAddMul(i, d.GetRow(row), factor);
                }
            }
        }

        // Checking if there are enough equations
        if (pivotColumns.Count < n)
            throw new GaussianEliminationException("Gaussian elimination not solvable.");

        // Backward substitution for found variables
        MatrixGF256 x = new(n, k);

        for (int i = 0; i < pivotColumns.Count; i++)
        {
            int col = pivotColumns[i];

            for (int j = 0; j < k; j++)
                x.Set(col, j, d.GetValue(i, j));
        }

        return x;
    }
}
