using System.Security.Cryptography;
using BenchmarkDotNet.Attributes;

namespace NTon.FEC.RaptorQ.Benchmark;

[MemoryDiagnoser]
public class SymbolCollectionAddBenchmark
{
    const int SymbolsCount = 5000;
    const int DuplicatesCount = SymbolsCount / 4;
    const int Capacity = SymbolsCount + DuplicatesCount;

    private static readonly KeyValuePair<int, ReadOnlyMemory<byte>>[] Symbols
        = new KeyValuePair<int, ReadOnlyMemory<byte>>[Capacity];
    static SymbolCollectionAddBenchmark()
    {
        HashSet<int> symbols = new(SymbolsCount);
        int index = 0;

        while (symbols.Count < SymbolsCount)
        {
            int value = RandomNumberGenerator.GetInt32(0, SymbolsCount * 2);

            if (symbols.Add(value))
                Symbols[index++] = new(value, ReadOnlyMemory<byte>.Empty);
        }

        for (int i = 0; i < DuplicatesCount; i++)
            Symbols[index++] = Symbols[i];

        RandomNumberGenerator.Shuffle(Symbols.AsSpan());
    }

    [Benchmark]
    public void Dictionary()
    {
        Dictionary<int, ReadOnlyMemory<byte>> dict = new(Capacity);

        foreach (var symbol in Symbols)
            dict.TryAdd(symbol.Key, symbol.Value);
    }

    [Benchmark]
    public void SortedList()
    {
        SortedList<int, ReadOnlyMemory<byte>> dict = new(Capacity);

        foreach (var symbol in Symbols)
            dict.TryAdd(symbol.Key, symbol.Value);
    }
}