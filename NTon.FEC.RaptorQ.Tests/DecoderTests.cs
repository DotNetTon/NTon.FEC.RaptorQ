using System.Security.Cryptography;

namespace NTon.FEC.RaptorQ.Tests;

public class DecoderTests
{
    [Theory]
    [InlineData(0)] // source symbol
    [InlineData(1)] // repair symbol
    [InlineData(10)] // repair symbol
    public void SmallSymbol(int id)
    {
        int symbolSize = 100;
        var data = new byte[symbolSize / 2];
        data.AsSpan().Fill(0xFF);

        var factory = new RaptorQ(symbolSize);
        var encoder = factory.CreateEncoder(data);
        var decoder = factory.CreateDecoder(data.Length);
        var symbol = encoder.GenerateSymbol(id);

        Assert.True(decoder.AddSymbol(id, symbol));

        var result = decoder.Decode();
        Assert.Equal(data, result);
    }

    [Theory]
    [InlineData(768)]
    [InlineData(Parameters.MaxSymbolSize)]
    public void SourceSymbols(int symbolSize)
    {
        var symbolsCount = 20;
        var data = RandomNumberGenerator.GetBytes(symbolSize * symbolsCount);
        var factory = new RaptorQ(symbolSize);
        var encoder = factory.CreateEncoder(data);
        var decoder = factory.CreateDecoder(data.Length);
        int[] ids = [.. Enumerable.Range(0, symbolsCount)];

        RandomNumberGenerator.Shuffle(ids.AsSpan());

        for (var id = 0; id < symbolsCount; id++)
        {
            var symbol = encoder.GenerateSymbol(id);
            var addResult = decoder.AddSymbol(id, symbol);
            Assert.Equal(id + 1 == symbolsCount, addResult);
        }

        Assert.True(decoder.CanDecode);
        var result = decoder.Decode();
        Assert.Equal(data, result);
    }

    [Theory]
    [InlineData(768)]
    [InlineData(Parameters.MaxSymbolSize)]
    public void WithRepairSymbols(int symbolSize)
    {
        var sourceSymbolsNum = 5;

        for (var sourceSymbols = 1; sourceSymbols < sourceSymbolsNum; sourceSymbols++)
        {
            var data = RandomNumberGenerator.GetBytes(symbolSize * sourceSymbolsNum);
            var factory = new RaptorQ(symbolSize);
            var encoder = factory.CreateEncoder(data);
            var decoder = factory.CreateDecoder(data.Length);
            int[] ids = new int[decoder.Parameters.RequiredNumberOfSymbols];

            for (var i = 0; i < sourceSymbols; i++)
                ids[i] = i;

            for (var i = sourceSymbols; i < ids.Length; i++)
                ids[i] = decoder.Parameters.NumberOfSymbols + i;

            RandomNumberGenerator.Shuffle(ids.AsSpan());

            for (var i = 0; i < ids.Length; i++)
                decoder.AddSymbol(ids[i], encoder.GenerateSymbol(ids[i]));

            Assert.Equal(ids.Length, decoder.SourceSymbolsCount + decoder.RepairSymbolsCount);
            Assert.Equal(sourceSymbols, decoder.SourceSymbolsCount);
            Assert.Equal(sourceSymbolsNum - sourceSymbols, decoder.RepairSymbolsCount);

            var result = decoder.Decode();
            Assert.Equal(data, result);
        }
    }

    [Fact]
    public void Case1()
    {
        var data = RandomNumberGenerator.GetBytes(16272);
        var factory = new RaptorQ(768);
        var encoder = factory.CreateEncoder(data);
        var decoder = factory.CreateDecoder(data.Length);
        int[] baseSymbols = [2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15, 16, 17, 18, 19];
        int[] repairSymbols = [30, 31, 32, 33, 34, 35, 36, 37];
        List<int> ids = [];

        ids.AddRange(baseSymbols);
        ids.AddRange(repairSymbols);

        Assert.Equal(22, encoder.Parameters.NumberOfSymbols);

        for (var i = 0; i < ids.Count; i++)
        {
            var id = ids[i];
            var symbol = encoder.GenerateSymbol(id);
            decoder.AddSymbol(id, symbol);
        }

        Assert.Equal(baseSymbols.Length, decoder.SourceSymbolsCount);
        Assert.Equal(repairSymbols.Length, decoder.RepairSymbolsCount);
        Assert.True(decoder.CanDecode);

        var result = decoder.Decode();
        Assert.Equal(data, result);
    }

    [Fact]
    public void InvalidSymbolSize()
    {
        var factory = new RaptorQ(768);
        var decoder = factory.CreateDecoder(factory.SymbolSize);

        var ex = Assert.Throws<ArgumentOutOfRangeException>(() => decoder.AddSymbol(1, new byte[1]));
        Assert.Equal("data", ex.ParamName);
    }

    [Fact]
    public void MaxEsi()
    {
        int id = Parameters.MaxEsi + 1;
        var factory = new RaptorQ(768);
        var decoder = factory.CreateDecoder(factory.SymbolSize);

        var ex = Assert.Throws<ArgumentOutOfRangeException>(() => decoder.AddSymbol(id, new byte[factory.SymbolSize]));
        Assert.Equal("id", ex.ParamName);
    }

    [Fact]
    public void EarlyDecode()
    {
        var factory = new RaptorQ(768);
        var decoder = factory.CreateDecoder(factory.SymbolSize);

        var ex = Assert.Throws<RaptorQException>(() => decoder.Decode());
        Assert.Equal("Not enough symbols to decode data.", ex.Message);
    }
}