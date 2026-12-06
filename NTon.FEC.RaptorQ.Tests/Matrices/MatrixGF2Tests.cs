using NTon.FEC.RaptorQ.Matrices;

namespace NTon.FEC.RaptorQ.Tests.Matrices;

public class PlainMatrixGF2Tests
{
    [Theory]
    [InlineData(1, 1, 1, new byte[] { 0 })]
    [InlineData(3, 5, 1, new byte[] { 0, 0, 0 })]
    [InlineData(3, 10, 2, new byte[] { 0, 0, 0, 0, 0, 0 })]
    public void Constructor_ValidParameters_CreatesCorrectMatrix(int rows, int cols, int expectedRowSize, byte[] expectedData)
    {
        // Act
        var matrix = new PlainMatrixGF2(rows, cols);

        // Assert
        Assert.Equal(rows, matrix.Rows);
        Assert.Equal(cols, matrix.Cols);
        Assert.Equal(expectedRowSize, matrix.RowSize);
        Assert.Equal(expectedData, matrix.GetMatrixData());
    }

    [Theory]
    [InlineData(0, 1)] // zero rows
    [InlineData(1, 0)] // zero columns
    public void Constructor_InvalidParameters_ThrowsArgumentException(int rows, int cols)
    {
        // Act & Assert
        Assert.Throws<ArgumentException>(() => _ = new PlainMatrixGF2(rows, cols));
    }

    public static object[][] GetTestData =>
    [
        [
            new MatrixData { Rows = 2, Cols = 5, Data = [19, 0] }, // 000[10011] - bits: 0,0,0,1,0,0,1,1
            0, 2, 0 // row 0, col 2 should be 0
        ],
        [
            new MatrixData { Rows = 2, Cols = 5, Data = [19, 0] }, // 000[10011] - bits: 0,0,0,1,0,0,1,1
            0, 4, 1 // row 0, col 4 should be 1
        ]
    ];

    [Theory]
    [MemberData(nameof(GetTestData))]
    public void Get_ValidPosition_ReturnsCorrectValue(MatrixData matrixData, int row, int col, byte expected)
    {
        PlainMatrixGF2 matrix = matrixData.GetMatrix();
        var result = matrix.Get(row, col);

        Assert.Equal(expected, result);
    }

    [Theory]
    [InlineData(0, 1, new byte[] { 2, 0, 0 })] // 00000010 - set bit at position 1
    [InlineData(2, 2, new byte[] { 0, 0, 4 })] // 00000100 - set bit at position 2
    public void Set_ValidPosition_SetsCorrectBit(int row, int col, byte[] expectedData)
    {
        // Arrange
        var matrix = new PlainMatrixGF2([0, 0, 0], 3, 3);
        // Act
        matrix.Set(row, col);

        // Assert
        Assert.Equal(expectedData, matrix.GetMatrixData());
    }

    [Fact]
    public void Set_BitAlreadySet_DoesNotChangeData()
    {
        // Arrange
        var matrix = new PlainMatrixGF2([0, 2, 0], 3, 3);
        // Act
        matrix.Set(1, 1); // Set same bit again
        // Assert
        Assert.Equal(new byte[] { 0, 2, 0 }, matrix.GetMatrixData());
    }

    [Theory]
    [InlineData(0, 1, new byte[] { 0, 0, 0 })] // unset bit at position 1
    [InlineData(1, 2, new byte[] { 0, 0, 0 })] // unset bit at position 2
    public void Unset_ValidPosition_UnsetsCorrectBit(int row, int col, byte[] expectedData)
    {
        // Arrange
        PlainMatrixGF2 matrix = row == 0
            ? new PlainMatrixGF2([2, 0, 0], 3, 3)
            : new PlainMatrixGF2([0, 4, 0], 3, 3);
        // Act
        matrix.UnSet(row, col);

        // Assert
        Assert.Equal(expectedData, matrix.GetMatrixData());
    }

    [Fact]
    public void Unset_BitAlreadyUnset_DoesNotChangeData()
    {
        // Arrange
        var matrix = new PlainMatrixGF2([0, 0, 0], 3, 3);
        // Act
        matrix.UnSet(1, 1); // Unset already unset bit
        // Assert
        Assert.Equal(new byte[] { 0, 0, 0 }, matrix.GetMatrixData());
    }

    public static object[][] GetRowTestData =>
    [
        [
            new MatrixData { Rows = 3, Cols = 2, Data = [0, 8, 0] },
            1,
            new byte[] { 8 }
        ],
        [
            new MatrixData { Rows = 2, Cols = 10, Data = [0, 0, 17, 3] },
            1,
            new byte[] { 17, 3 }
        ],
        [
            new MatrixData { Rows = 3, Cols = 8, Data = [0, 0, 0] },
            2,
            new byte[] { 0 }
        ]
    ];

    [Theory]
    [MemberData(nameof(GetRowTestData))]
    public void GetRow_ValidRow_ReturnsCorrectData(MatrixData matrixData, int row, byte[] expected)
    {
        PlainMatrixGF2 matrix = matrixData.GetMatrix();
        var result = matrix.GetRow(row);

        Assert.Equal(expected, result);
    }

    public static object[][] RowAddTestData =>
    [
        [
            new MatrixData { Rows = 3, Cols = 3, Data = [0, 3, 0] }, // 00000011
            1,
            new byte[] { 6 }, // 00000110
            new byte[] { 0, 5, 0 } // 00000101 (3 XOR 6 = 5)
        ],
        [
            new MatrixData { Rows = 2, Cols = 10, Data = [0, 0, 129, 2] }, // 10000001, 00000010
            1,
            new byte[] { 1, 3 }, // 00000001, 00000011
            new byte[] { 0, 0, 128, 1 } // 10000000, 00000001 (129 XOR 1 = 128, 2 XOR 3 = 1)
        ]
    ];

    [Theory]
    [MemberData(nameof(RowAddTestData))]
    public void RowAdd_ValidData_AddsCorrectly(MatrixData matrixData, int row, byte[] what, byte[] expectedData)
    {
        var matrix = matrixData.GetMatrix();
        matrix.RowAdd(row, what);

        Assert.Equal(expectedData, matrix.GetMatrixData());
    }

    [Fact]
    public void ToGF256_ConvertsCorrectly()
    {
        // Arrange
        var matrix = new PlainMatrixGF2([2, 5], 2, 3);
        var expected = new MatrixGF256(new byte[,] { { 0, 1, 0 }, { 1, 0, 1 } });
        // Act
        var result = matrix.ToGF256();

        // Assert
        Assert.Equal(expected.Rows, result.Rows);
        Assert.Equal(expected.Cols, result.Cols);
        Assert.Equal(expected.GetMatrixData(), result.GetMatrixData());
    }

    [Fact]
    public void ToString_ReturnsCorrectFormat()
    {
        // Arrange
        var matrix = new PlainMatrixGF2([2, 5], 2, 3);
        const string expected = "00 01 00\n01 00 01";
        // Act
        var result = matrix.ToString();
        // Assert
        Assert.Equal(expected, result);
    }

    [Theory]
    [InlineData(3, 0)]
    [InlineData(0, 3)]
    public void Set_OutOfRange_ThrowsException(int row, int col)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => {
            var matrix = new PlainMatrixGF2(2, 2);

            matrix.Set(row, col);
        });
    }

    [Theory]
    [InlineData(3, 0)]
    [InlineData(0, 3)]
    public void Get_OutOfRange_ThrowsException(int row, int col)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => {
            var matrix = new PlainMatrixGF2(2, 2);

            matrix.Get(row, col);
        });
    }

    [Fact]
    public void RowAdd_IncorrectWhatLength_ThrowsException()
    {
        Assert.Throws<ArgumentException>(() => {
            var matrix = new PlainMatrixGF2(2, 3);

            matrix.RowAdd(0, [1, 2, 3, 4]);
        });
    }

    [Fact]
    public void GetElementPosition_CalculatesCorrectly()
    {
        // Arrange
        var matrix = new PlainMatrixGF2(3, 10); // rowSize should be 2

        // Act & Assert for various positions
        var result1 = matrix.GetElementPosition(0, 0);
        Assert.Equal((0, (byte)0), result1);

        var result2 = matrix.GetElementPosition(0, 7);
        Assert.Equal((0, (byte)7), result2);

        var result3 = matrix.GetElementPosition(0, 8);
        Assert.Equal((1, (byte)0), result3);

        var result4 = matrix.GetElementPosition(1, 9);
        Assert.Equal((3, (byte)1), result4);
    }

    // Performance tests
    [Fact]
    public void Performance_GetRow_IsEfficient()
    {
        // Arrange
        const int dimension = 100;
        var matrix = new PlainMatrixGF2(dimension, dimension);

        // Initialize with some data
        for (var i = 0; i < dimension; i++)
        {
            matrix.Set(i, i);
        }

        // Act & Assert - should complete quickly
        var stopwatch = System.Diagnostics.Stopwatch.StartNew();

        for (var i = 0; i < dimension; i++)
        {
            var row = matrix.GetRow(i);
            Assert.NotEmpty(row.ToArray());
        }

        stopwatch.Stop();

        // Should complete in reasonable time (adjust threshold as needed)
        Assert.True(stopwatch.ElapsedMilliseconds < 100, "GetRow operations took too long");
    }

    [Fact]
    public void Performance_RowAdd_IsEfficient()
    {
        // Arrange
        const int dimension = 100;
        var matrix = new PlainMatrixGF2(dimension, dimension);

        // Initialize with some data
        for (var i = 0; i < dimension; i++)
        {
            matrix.Set(i, i);
        }

        // Act & Assert - should complete quickly
        var stopwatch = System.Diagnostics.Stopwatch.StartNew();

        for (var j = 0; j < dimension - 1; j++)
        {
            var what = matrix.GetRow(j + 1);
            matrix.RowAdd(j, what);
        }

        stopwatch.Stop();

        // Should complete in reasonable time (adjust threshold as needed)
        Assert.True(stopwatch.ElapsedMilliseconds < 100, "RowAdd operations took too long");
    }
    public readonly struct MatrixData
    {
        public int Rows { get; init; }
        public int Cols { get; init; }
        public byte[] Data { get; init; }
        public PlainMatrixGF2 GetMatrix()
        {
            return new PlainMatrixGF2(Data, Rows, Cols);
        }
    }
}
