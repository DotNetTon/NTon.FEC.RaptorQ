using System.Security.Cryptography;
using BenchmarkDotNet.Attributes;

namespace NTon.FEC.RaptorQ.Benchmark;
// | Method    | Mean     | Error   | StdDev  | Gen0    | Allocated |
// |---------- |---------:|--------:|--------:|--------:|----------:|
// | SmallData | 294.3 us | 2.67 us | 2.37 us | 68.8477 | 211.76 KB |
// | BigData   | 287.1 us | 0.99 us | 2.36 us | 68.8477 | 211.76 KB |

[MemoryDiagnoser]
public class CreateEncoderBenchmark
{
    private static readonly RaptorQ Factory = new(1024);
    private static readonly byte[] DataSmall = RandomNumberGenerator.GetBytes(Factory.SymbolSize);
    private static readonly byte[] DataBig = RandomNumberGenerator.GetBytes(Factory.SymbolSize ^ 2);

    [Benchmark]
    public void SmallData()
    {
        Factory.CreateEncoder(DataSmall);
    }

    [Benchmark]
    public void BigData()
    {
        Factory.CreateEncoder(DataBig);
    }
}