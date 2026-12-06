using NTon.FEC.RaptorQ.Constants;

namespace NTon.FEC.RaptorQ.Tests;

public class RaptorQTest
{
    [Theory]
    [InlineData(-1)]
    [InlineData(0)]
    [InlineData(Parameters.MaxSymbolSize + 1)]
    public void SymbolSizeConstraints(int value)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new RaptorQ(value));
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(0)]
    public void TransferLengthConstraints(int value)
    {
        var r = new RaptorQ(Parameters.MaxSymbolSize);

        Assert.Throws<ArgumentOutOfRangeException>(() => r.GetParameters(value));
    }

    [Fact]
    public void NumberOfSymbolsConstraints()
    {
        var r = new RaptorQ(1);

        Assert.Throws<ArgumentOutOfRangeException>(() => r.GetParameters(SystematicIndice.KPrimeMax + 1));
    }

    [Fact]
    public void CreateEncoder()
    {
        var r = new RaptorQ(10);

        Assert.Throws<ArgumentOutOfRangeException>(() => r.CreateEncoder(null));
        Assert.Throws<ArgumentOutOfRangeException>(() => r.CreateEncoder(ReadOnlyMemory<byte>.Empty));
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(0)]
    public void CreateDecoder(int transferLength)
    {
        var r = new RaptorQ(10);

        Assert.Throws<ArgumentOutOfRangeException>(() => r.CreateDecoder(transferLength));
    }
}
