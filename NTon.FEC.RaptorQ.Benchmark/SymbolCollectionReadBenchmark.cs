using System.Security.Cryptography;
using BenchmarkDotNet.Attributes;

namespace NTon.FEC.RaptorQ.Benchmark;

[MemoryDiagnoser]
public class SymbolCollectionReadBenchmark
{
    const int SymbolsCount = 5000;

    private static readonly Dictionary<int, ReadOnlyMemory<byte>> Dict = new(SymbolsCount);
    private static readonly SortedList<int, ReadOnlyMemory<byte>> List;
    static SymbolCollectionReadBenchmark()
    {
        while (Dict.Count < SymbolsCount)
        {
            int value = RandomNumberGenerator.GetInt32(0, SymbolsCount * 2);

            Dict.TryAdd(value, ReadOnlyMemory<byte>.Empty);
        }

        List = new(Dict);
    }

    [Benchmark]
    public void Dictionary()
    {
        var id = SymbolsCount / 2;

        foreach (var symbol in Dict)
        {
            if (symbol.Key < id) { }

            _ = symbol;
        }
    }

    [Benchmark]
    public void DictionaryTryGet()
    {
        for (int i = 0; i < SymbolsCount; i++)
            Dict.TryGetValue(i, out _);
    }

    [Benchmark]
    public void SortedList()
    {
        foreach (var symbol in List)
            _ = symbol;
    }
}