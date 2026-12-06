using CommunityToolkit.HighPerformance;

namespace NTon.FEC.RaptorQ;

public static class MatrixExtension
{
    public static string PrettyPrint(this Span2D<byte> data)
    {
        var rows = new string[data.Height];

        for (var row = 0; row < rows.Length; row++)
        {
            var cols = new string[data.Width];

            for (var col = 0; col < cols.Length; col++)
                cols[col] = data[row, col].ToString("X2");

            rows[row] = string.Join(" ", cols);
        }

        return string.Join("\n", rows);
    }
}