namespace NTon.FEC.RaptorQ.Tests;

public class EncoderTest
{
    private const int BaseSymbolsNum = 5;
    private const int SymbolSize = byte.MaxValue / BaseSymbolsNum;

    private static readonly RaptorQ Factory = new(SymbolSize);
    private static readonly byte[] OriginData = new byte[byte.MaxValue];
    static EncoderTest()
    {
        for (byte i = 0; i < byte.MaxValue; i++)
            OriginData[i] = i;
    }

    [Fact]
    public void SmallSourceSymbol()
    {
        int id = 0;
        byte[] data = new byte[SymbolSize / 2];
        int zeroSpace = SymbolSize - data.Length;
        data.AsSpan().Fill(0xFF);

        Span<byte> buffer = stackalloc byte[SymbolSize];
        Encoder encoder = Factory.CreateEncoder(data);
        ReadOnlySpan<byte> symbol = encoder.GenerateSymbol(id).Span;
        encoder.GenerateSymbol(id, buffer);

        Assert.Equal(1, encoder.Parameters.NumberOfSymbols);
        Assert.Equal(SymbolSize, symbol.Length);

        Assert.True(data.AsSpan().SequenceEqual(symbol[..data.Length]));
        Assert.True(symbol[data.Length..].SequenceEqual(new byte[zeroSpace]));

        Assert.True(data.AsSpan().SequenceEqual(buffer[..data.Length]));
        Assert.True(buffer[data.Length..].SequenceEqual(new byte[zeroSpace]));
    }

    [Fact]
    public void SourceSymbols()
    {
        Span<byte> buffer = stackalloc byte[SymbolSize];
        Encoder encoder = Factory.CreateEncoder(OriginData);
        int counter = 0;

        Assert.Equal(BaseSymbolsNum, encoder.Parameters.NumberOfSymbols);

        for (var id = 0; id < BaseSymbolsNum; id++)
        {
            ReadOnlySpan<byte> symbol = encoder.GenerateSymbol(id).Span;
            encoder.GenerateSymbol(id, buffer);

            Assert.Equal(SymbolSize, symbol.Length);

            for (byte i = 0; i < symbol.Length; i++)
            {
                Assert.Equal(counter, buffer[i]);
                Assert.Equal(counter++, symbol[i]);
            }
        }
    }

    [Fact]
    public void RepairSymbols()
    {
        Span<byte> buffer = stackalloc byte[SymbolSize];
        Encoder encoder = Factory.CreateEncoder(OriginData);

        Assert.Equal(BaseSymbolsNum, encoder.Parameters.NumberOfSymbols);

        for (var id = BaseSymbolsNum; id < BaseSymbolsNum + 10; id++)
        {
            ReadOnlySpan<byte> symbol = encoder.GenerateSymbol(id + BaseSymbolsNum).Span;
            encoder.GenerateSymbol(id + BaseSymbolsNum, buffer);

            Assert.Equal(SymbolSize, symbol.Length);
            Assert.Equal(symbol, buffer);
        }
    }

    [Fact]
    public void MaxEsi()
    {
        int id = Parameters.MaxEsi + 1;
        Encoder encoder = Factory.CreateEncoder(OriginData);

        Assert.Throws<ArgumentOutOfRangeException>(() => encoder.GenerateSymbol(id));
        Assert.Throws<ArgumentOutOfRangeException>(() => {
            Span<byte> buffer = stackalloc byte[SymbolSize];
            encoder.GenerateSymbol(id, buffer);
        });
    }

    [Fact]
    public void CopyData()
    {
        byte[] data = [..OriginData];
        byte changedByte = 0xD3;

        Encoder originDataEncoder = Factory.CreateEncoder(data, false);
        Encoder copiedDataEncoder = Factory.CreateEncoder(data, true);
        data[0] = changedByte;

        ReadOnlySpan<byte> originDataSymbol = originDataEncoder.GenerateSymbol(0).Span;
        ReadOnlySpan<byte> copiedDataSymbol = copiedDataEncoder.GenerateSymbol(0).Span;

        Assert.True(copiedDataSymbol.SequenceEqual(OriginData.AsSpan(0, SymbolSize)));
        Assert.True(originDataSymbol.SequenceEqual(data.AsSpan(0, SymbolSize)));
        Assert.Equal(changedByte, originDataSymbol[0]);
        Assert.Equal(OriginData[0], copiedDataSymbol[0]);
    }

    [Fact]
    public void GenerateSymbolInBuffer()
    {
        Encoder encoder = Factory.CreateEncoder(OriginData);

        Assert.Throws<ArgumentOutOfRangeException>(
            () => encoder.GenerateSymbol(0, new byte[SymbolSize - 1])
        );
    }
}
