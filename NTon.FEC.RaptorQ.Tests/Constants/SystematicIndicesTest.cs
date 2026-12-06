using NTon.FEC.RaptorQ.Constants;

namespace NTon.FEC.RaptorQ.Tests.Constants;

public class SystematicIndicesTest
{
    [Fact]
    public void Get()
    {
        SystematicIndice indice = SystematicIndice.Get(1);
        Assert.Equal(10, indice.KPrime);
        Assert.Equal(254, indice.J);
        Assert.Equal(7, indice.S);
        Assert.Equal(10, indice.H);
        Assert.Equal(17, indice.W);
        Assert.Equal(27, indice.L);
        Assert.Equal(10, indice.P);
        Assert.Equal(11, indice.P1);
        Assert.Equal(10, indice.B);

        indice = SystematicIndice.Get(12);
        Assert.Equal(12, indice.KPrime);
        Assert.Equal(630, indice.J);
        Assert.Equal(7, indice.S);
        Assert.Equal(10, indice.H);
        Assert.Equal(19, indice.W);
        Assert.Equal(29, indice.L);
        Assert.Equal(10, indice.P);
        Assert.Equal(11, indice.P1);
        Assert.Equal(12, indice.B);

        indice = SystematicIndice.Get(17);
        Assert.Equal(18, indice.KPrime);
        Assert.Equal(682, indice.J);
        Assert.Equal(11, indice.S);
        Assert.Equal(10, indice.H);
        Assert.Equal(29, indice.W);
        Assert.Equal(39, indice.L);
        Assert.Equal(10, indice.P);
        Assert.Equal(11, indice.P1);
        Assert.Equal(18, indice.B);

        indice = SystematicIndice.Get(SystematicIndice.KPrimeMax);
        Assert.Equal(56403, indice.KPrime);
        Assert.Equal(471, indice.J);
        Assert.Equal(907, indice.S);
        Assert.Equal(16, indice.H);
        Assert.Equal(56951, indice.W);
        Assert.Equal(57326, indice.L);
        Assert.Equal(375, indice.P);
        Assert.Equal(379, indice.P1);
        Assert.Equal(56044, indice.B);
    }

    [Fact]
    public void PrimeNumber()
    {
        foreach (SystematicIndice indice in SystematicIndice.Values)
        {
            int prime = indice.P;

            // compatibility for P1 = P + 1
            prime++;

            while (!IsPrime(prime))
                prime++;

            Assert.Equal(prime, indice.P1);
            Assert.True(IsPrime(indice.S));
            Assert.True(IsPrime(indice.W));
        }
    }

    [Fact]
    public void MinMaxValues()
    {
        (int, int) kPrime = (int.MaxValue, int.MinValue);
        (int, int) j = (int.MaxValue, int.MinValue);
        (int, int) s = (int.MaxValue, int.MinValue);
        (int, int) h = (int.MaxValue, int.MinValue);
        (int, int) w = (int.MaxValue, int.MinValue);
        (int, int) l = (int.MaxValue, int.MinValue);
        (int, int) p = (int.MaxValue, int.MinValue);
        (int, int) p1 = (int.MaxValue, int.MinValue);
        (int, int) b = (int.MaxValue, int.MinValue);

        static void Compare(int value, ref (int, int) range)
        {
            if (value < range.Item1)
                range.Item1 = value;

            if (value > range.Item2)
                range.Item2 = value;
        }

        foreach (SystematicIndice indice in SystematicIndice.Values)
        {
            Compare(indice.KPrime, ref kPrime);
            Compare(indice.J, ref j);
            Compare(indice.S, ref s);
            Compare(indice.H, ref h);
            Compare(indice.W, ref w);
            Compare(indice.L, ref l);
            Compare(indice.P, ref p);
            Compare(indice.P1, ref p1);
            Compare(indice.B, ref b);
        }

        Assert.Equal((10, 56403), kPrime);
        Assert.Equal((1, 1000), j);
        Assert.Equal((7, 907), s);
        Assert.Equal((10, 16), h);
        Assert.Equal((17, 56951), w);
        Assert.Equal((27, 57326), l);
        Assert.Equal((10, 375), p);
        Assert.Equal((11, 379), p1);
        Assert.Equal((10, 56044), b);
    }
    private static bool IsPrime(int number)
    {
        if (number <= 1 || number % 2 == 0)
            return false;

        if (number == 2)
            return true;

        uint boundary = (uint)System.Math.Floor(System.Math.Sqrt(number));

        for (int i = 3; i <= boundary; i += 2)
        {
            if (number % i == 0)
                return false;
        }

        return true;
    }
}
