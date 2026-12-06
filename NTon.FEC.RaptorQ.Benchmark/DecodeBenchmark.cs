using System.Security.Cryptography;
using BenchmarkDotNet.Attributes;

namespace NTon.FEC.RaptorQ.Benchmark;

// | Method               | Mean       | Error     | StdDev    | Gen0       | Gen1      | Gen2      | Allocated |
// |--------------------- |-----------:|----------:|----------:|-----------:|----------:|----------:|----------:|
// | WithoutRepairSymbols |   1.402 ms | 0.0617 ms | 0.1819 ms |   203.1250 |  203.1250 |  203.1250 |      4 MB |
// | WithRepairSymbols    | 429.327 ms | 3.7528 ms | 3.5103 ms | 12000.0000 | 1000.0000 | 1000.0000 | 100.55 MB |
[MemoryDiagnoser]
public class DecodeBenchmark
{
    private static readonly RaptorQ Factory = new(1024);
    private static readonly byte[] Data4Mb = RandomNumberGenerator.GetBytes(4 << 20); // 4MB
    private static readonly Decoder DecoderSource;
    private static readonly Decoder DecoderRepair;
    static DecodeBenchmark()
    {
        Encoder encoder = Factory.CreateEncoder(Data4Mb);

        DecoderSource = Factory.CreateDecoder(Data4Mb.Length);
        DecoderRepair = Factory.CreateDecoder(Data4Mb.Length);

        // Add source symbols
        for (var i = 0; i < encoder.Parameters.NumberOfSymbols; i++)
            DecoderSource.AddSymbol(i, encoder.GenerateSymbol(i));

        // Add source symbols
        for (var i = 0; i < encoder.Parameters.NumberOfSymbols - 1; i++)
            DecoderRepair.AddSymbol(i, encoder.GenerateSymbol(i));

        // Add repair symbols
        int id = encoder.Parameters.NumberOfSymbols;

        while (!DecoderRepair.CanDecode)
            DecoderRepair.AddSymbol(id, encoder.GenerateSymbol(id++));
    }

    [Benchmark]
    public void WithoutRepairSymbols() => DecoderSource.Decode();

    [Benchmark]
    public void WithRepairSymbols() => DecoderRepair.Decode();
}