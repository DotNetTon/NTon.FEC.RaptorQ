using System.Security.Cryptography;
using BenchmarkDotNet.Attributes;

namespace NTon.FEC.RaptorQ.Benchmark;

// | Method               | Mean      | Error    | StdDev   | Gen0   | Allocated |
// |--------------------- |----------:|---------:|---------:|-------:|----------:|
// | SourceSymbolGenerate |  16.08 ns | 0.213 ns | 0.199 ns |      - |         - |
// | RepairSymbolGenerate | 360.43 ns | 1.459 ns | 1.139 ns | 0.6728 |    2112 B |
[MemoryDiagnoser]
public class EncodeBenchmark
{
    private static readonly RaptorQ Factory = new(1024);
    private static readonly byte[] Data = RandomNumberGenerator.GetBytes(Factory.SymbolSize);
    private static readonly Encoder Encoder;
    static EncodeBenchmark()
    {
        Encoder = Factory.CreateEncoder(Data);
    }

    [Benchmark]
    public void SourceSymbolGenerate()
    {
        Encoder.GenerateSymbol(0);
    }

    [Benchmark]
    public void RepairSymbolGenerate()
    {
        Encoder.GenerateSymbol(1);
    }
}