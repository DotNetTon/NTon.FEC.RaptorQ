using BenchmarkDotNet.Attributes;
using NTon.FEC.RaptorQ.Matrices;

namespace NTon.FEC.RaptorQ.Benchmark;

// | Method          | Mean       | Error   | StdDev  | Gen0   | Allocated |
// |---------------- |-----------:|--------:|--------:|-------:|----------:|
// | GetRowAndRowAdd | 1,524.0 ns | 8.68 ns | 8.12 ns | 0.4215 |    1.3 KB |
// | GetRow          |   446.9 ns | 1.33 ns | 1.18 ns | 0.4230 |    1.3 KB |
[MemoryDiagnoser]
public class GF2Benchmark
{
    const int Dimension = 100;

    [Benchmark]
    public void GetRowAndRowAdd()
    {
        PlainMatrixGF2 matrix = GetMatrix();

        for (int j = 0; j < Dimension - 1; j++)
        {
            var row = matrix.GetRow(j + 1);
            matrix.RowAdd(j, row);
        }
    }

    [Benchmark]
    public void GetRow()
    {
        PlainMatrixGF2 matrix = GetMatrix();

        for (var i = 0; i < Dimension; i++)
            matrix.GetRow(i);
    }
    private static PlainMatrixGF2 GetMatrix()
    {
        PlainMatrixGF2 matrix = new(Dimension, Dimension);

        // Initialize diagonal
        for (var i = 0; i < Dimension; i++)
            matrix.Set(i, i);

        return matrix;
    }
}