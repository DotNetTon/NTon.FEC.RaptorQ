using BenchmarkDotNet.Attributes;
using NTon.FEC.RaptorQ.Math;

namespace NTon.FEC.RaptorQ.Benchmark;

[MemoryDiagnoser]
public class GaussianEliminationBenchmark
{
    private static readonly string MatrixData = @"
00 01 00 01 00 00 00 00 01 01 01 01 01 00 01 00 01 01 01 01 00 00 00 01 00 01 00 01 00 00 00 01 01 01
00 00 00 01 00 00 01 01 00 00 00 00 00 01 00 01 00 00 01 01 01 01 00 00 01 00 01 01 01 00 01 01 01 00
00 00 01 00 00 00 00 01 01 01 01 00 01 00 01 01 01 00 01 00 00 00 01 01 01 00 01 00 01 01 01 01 00 01
01 00 00 00 01 01 00 00 00 01 01 00 00 00 00 00 01 00 01 01 01 00 01 00 00 00 01 00 01 00 01 01 00 00
01 00 01 00 01 01 00 01 00 01 01 00 01 00 00 01 00 01 01 00 00 00 01 01 01 01 00 01 01 00 00 00 00 01
01 01 00 01 00 00 00 00 01 00 01 00 01 00 00 01 01 01 00 01 01 01 00 00 00 01 01 01 00 00 00 01 01 00
01 01 00 01 01 00 00 01 01 00 01 00 00 00 01 00 01 00 01 01 00 00 01 00 01 00 00 01 00 00 01 00 00 00
01 00 00 00 00 01 00 00 00 00 01 01 00 00 01 01 01 01 01 01 00 00 00 00 01 00 01 01 01 01 00 01 01 01
00 00 00 00 00 00 00 01 01 00 00 01 01 00 00 00 00 01 00 01 01 00 01 01 01 01 01 01 01 00 00 00 01 00
00 00 01 00 01 01 01 00 01 01 00 00 00 01 01 01 01 01 00 01 00 00 01 00 00 00 01 00 01 00 00 00 00 01
01 01 01 01 01 00 01 00 00 01 01 01 01 00 00 01 00 00 01 00 01 01 01 01 00 01 01 00 00 01 00 00 01 00
00 00 01 00 00 00 01 01 01 01 01 00 00 01 01 01 01 00 00 01 01 00 00 00 01 01 01 00 00 01 00 01 01 00
00 00 00 00 00 00 01 00 01 00 01 00 01 01 00 01 01 01 00 00 01 01 01 01 00 01 01 00 01 01 01 00 00 00
01 00 00 01 01 00 00 01 00 00 01 01 01 00 01 00 01 01 00 01 01 00 00 00 01 01 01 00 01 00 01 00 01 00
00 00 00 00 00 00 00 00 00 00 00 01 00 01 00 00 01 00 01 00 01 00 00 01 01 01 00 01 00 01 01 00 00 01
00 00 00 00 00 00 00 00 00 00 00 00 01 00 01 00 01 01 00 00 00 00 00 01 00 00 00 00 00 01 00 00 00 00
00 00 01 00 00 00 00 00 00 01 00 01 01 00 01 01 00 01 01 01 01 01 01 00 00 00 01 00 01 01 00 01 01 01
00 00 00 00 00 00 00 00 00 00 00 00 01 00 00 00 00 01 01 01 00 00 01 00 01 00 00 00 00 00 00 00 01 01
01 00 01 01 00 00 00 00 01 00 01 00 01 00 00 01 01 01 00 01 01 00 00 01 01 00 01 01 01 00 01 00 00 00
00 00 00 00 01 01 01 00 01 01 01 00 00 00 01 00 01 01 01 01 01 00 01 00 00 01 01 00 00 00 01 00 00 01
00 00 00 00 00 00 00 00 00 00 00 01 01 00 01 00 01 00 00 01 01 00 01 00 01 00 00 00 00 01 01 00 00 01
00 00 01 01 00 01 00 01 00 00 01 00 00 01 00 01 00 00 00 00 00 01 01 00 01 01 01 01 00 00 00 00 00 01
01 00 01 01 00 00 00 00 00 00 00 01 01 00 01 00 01 01 00 00 00 01 00 01 01 00 01 00 01 00 00 00 00 01
01 00 00 01 01 00 01 01 00 00 01 00 00 00 00 00 01 01 00 00 01 01 01 00 00 01 01 00 00 00 00 00 01 00
CF 71 8F 40 02 07 AC BB 6E 5B EB C9 27 ED B0 8D C5 58 9F 91 B0 2E EE 3B F2 DE F0 41 0F 71 F3 08 75 8E
5F 8A EF A2 A2 76 22 8D D8 BC 35 41 91 D6 4E 7A AE EF EF 80 2B 21 F2 91 E9 80 5D 60 28 DD 63 46 EE 20
05 6C 5E 29 C1 38 25 42 07 60 C8 A6 4B 94 0F 85 E4 D5 23 43 9B 3E D5 54 B7 D6 64 1E A1 A1 9A CF 84 79
2F 7A 37 4B 7A BD E0 39 DE D6 25 79 4B FE 96 24 9B 8D BC E4 F9 B9 62 8A 78 0F D8 72 CE 01 7A F0 4D C6
E9 2D 09 15 CB 61 98 D0 7F F0 4E 6F 8F 31 B0 F3 CC 39 87 66 1D 40 7F 1E A0 37 22 A1 3A 05 8B 14 D5 EC
F3 E7 1C DB 14 45 E7 A6 58 2F AB 19 FD 65 0F D2 0E D3 C5 31 11 E9 EF 36 21 4D BB 93 09 AA 6C BB 4D BF
BF 95 42 BB CB A1 E5 41 9D 2A 0E A0 D8 63 B4 D2 DF 82 05 9D D7 7F 23 AB 10 CE BF F2 A6 F9 85 0D 28 54
96 F1 49 22 DB 02 A2 68 13 4D 8E 78 48 F0 6D DD B0 32 8D 73 3A B0 68 1E 3D 22 C6 23 CA 6D 2B 52 90 D9
A5 90 02 79 FE 8E 57 E2 53 76 8D D5 37 B9 5D 05 90 74 41 14 9C 5C 46 12 25 59 9F 6B 89 8A 92 D5 72 2D
D3 05 C6 57 62 A6 60 12 2A 8E FD 58 C9 9E E6 BA 34 4E B7 E8 EA E1 8C D7 96 F0 1B AE 78 C1 84 CE 2A AD
";
    private static readonly byte[,] M1;
    private static readonly byte[,] M2;
    static GaussianEliminationBenchmark()
    {
        M1 = ConvertHexToByteMatrixLinq(MatrixData);
        M2 = ConvertHexToByteMatrixLinq(MatrixData);
        Octet.Alpha(1); // call static constructor
    }

    [Benchmark]
    public void Small()
    {
        GaussianElimination.Small(new(M1), new(M2));
    }
    private static byte[,] ConvertHexToByteMatrixLinq(string hexData)
    {
        var lines = hexData.Split(['\n', '\r'], StringSplitOptions.RemoveEmptyEntries)
            .Select(line => line.Trim())
            .Where(line => !string.IsNullOrEmpty(line))
            .ToArray();

        var byteArrays = lines.Select(line =>
            line.Split([' '], StringSplitOptions.RemoveEmptyEntries)
                .Select(hex => Convert.ToByte(hex, 16))
                .ToArray())
            .ToArray();

        var rows = byteArrays.Length;
        var cols = byteArrays[0].Length;
        var matrix = new byte[rows, cols];

        for (var i = 0; i < rows; i++)
        {
            for (var j = 0; j < cols; j++)
                matrix[i, j] = byteArrays[i][j];
        }

        return matrix;
    }
}
