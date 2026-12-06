using NTon.FEC.RaptorQ.Math;

namespace NTon.FEC.RaptorQ.Tests;

public class OctetTests
{
    private static readonly OctetSimdNull SimdNull = new();
    private static readonly OctetSimdAvx2 SimdAvx2 = new();

    [Fact]
    public void VectorAdd()
    {
        var rng = new Random(1);

        int[] sizes = [1, 2, 3, 4, 5, 6, 7, 8, 9, 14, 15, 16, 17, 31, 32, 33, 63, 64, 65, 127, 128, 129, 255, 256, 257, 768, 4096];

        foreach (var n in sizes)
        {
            for (var iter = 0; iter < 3; iter++)
            {
                var x = new byte[n];
                var y = new byte[n];
                for (var i = 0; i < n; i++)
                {
                    x[i] = (byte)rng.Next(256);
                    y[i] = (byte)rng.Next(256);
                }

                var want = new byte[n];
                Array.Copy(x, want, n);
                for (var i = 0; i < n; i++)
                {
                    want[i] ^= y[i];
                }
                var yKeep = new byte[n];
                Array.Copy(y, yKeep, n);

                Octet.VectorAdd(x, y);

                Assert.Equal(want, x);
                Assert.Equal(yKeep, y);
            }
        }

        for (var iter = 0; iter < 8; iter++)
        {
            var n = 8192 + rng.Next(4096);
            var x = new byte[n];
            var y = new byte[n];
            for (var i = 0; i < n; i++)
            {
                x[i] = (byte)rng.Next(256);
                y[i] = (byte)rng.Next(256);
            }
            var want = new byte[n];
            Array.Copy(x, want, n);
            for (var i = 0; i < n; i++)
            {
                want[i] ^= y[i];
            }
            Octet.VectorAdd(x, y);
            Assert.Equal(want, x);
        }
    }

    [Fact]
    public void VectorAddSimdEquals()
    {
        var rnd = new Random(42);
        for (var rep = 0; rep < 10; rep++)
        {
            var x = new byte[310];
            var y = new byte[310];
            for (var i = 0; i < x.Length; i++)
            {
                x[i] = (byte)rnd.Next(256);
                y[i] = (byte)rnd.Next(256);
            }

            var a = (byte[])x.Clone();
            var b = (byte[])x.Clone();

            SimdNull.VectorAdd(a, y);
            SimdAvx2.VectorAdd(b, y);
            Assert.Equal(a, b);
        }
    }

    [Fact]
    public void VectorMultiplySimdEquals()
    {
        var rnd = new Random(42);
        for (var rep = 0; rep < 10; rep++)
        {
            var x = new byte[310];
            for (var i = 0; i < x.Length; i++)
            {
                x[i] = (byte)rnd.Next(256);
            }

            var a = (byte[])x.Clone();
            var b = (byte[])x.Clone();

            SimdNull.VectorMultiply(a, 255);
            SimdAvx2.VectorMultiply(b, 255);
            Assert.Equal(a, b);
        }
    }

    [Fact]
    public void VectorMultiplyAddSimdEquals()
    {
        var rnd = new Random(42);
        for (var rep = 0; rep < 10; rep++)
        {
            var x = new byte[310];
            var y = new byte[310];
            for (var i = 0; i < x.Length; i++)
            {
                x[i] = (byte)rnd.Next(256);
                y[i] = (byte)rnd.Next(256);
            }

            var a = (byte[])x.Clone();
            var b = (byte[])x.Clone();

            SimdNull.VectorMultiplyAdd(a, y, 255);
            SimdAvx2.VectorMultiplyAdd(b, y, 255);
            Assert.Equal(a, b);
        }
    }

    [Fact]
    public void TestVectorMultiplyBasicSizes()
    {
        var rng = new Random(1);
        int[] sizes = [1, 2, 3, 4, 5, 6, 7, 8, 9, 14, 15, 16, 17, 31, 32, 33, 63, 64, 65, 127, 128, 129, 255, 256, 257, 768, 4096];
        byte[] mults = [0x00, 0x01, 0x02, 0x03, 0x1b, 0x53, 0x80, 0x8d, 0xff];

        foreach (var n in sizes)
        {
            for (var iter = 0; iter < 3; iter++)
            {
                var x = new byte[n];
                for (var i = 0; i < n; i++)
                {
                    x[i] = (byte)rng.Next(256);
                }

                foreach (var u in mults)
                {
                    var want = new byte[n];
                    Array.Copy(x, want, n);
                    TestVectorMultiplyGeneric(want, u);

                    var input = new byte[n];
                    Array.Copy(x, input, n);
                    Octet.VectorMultiply(input, u);

                    Assert.Equal(want, input);
                }
            }
        }
    }

    [Fact]
    public void TestOctVecMultiplyInvertibility()
    {
        var rng = new Random(2);

        int[] sizes = [1, 13, 16, 31, 64, 127, 256, 768];
        foreach (var n in sizes)
        {
            var x = new byte[n];
            for (var i = 0; i < n; i++)
            {
                x[i] = (byte)rng.Next(256);
            }
            for (var iter = 0; iter < 8; iter++)
            {
                var u = (byte)(rng.Next(255) + 1); // u != 0
                var inv = Octet.Inverse(u);

                var result = new byte[n];
                Array.Copy(x, result, n);
                Octet.VectorMultiply(result, u);
                Octet.VectorMultiply(result, inv);

                Assert.Equal(x, result);
            }
        }
    }

    [Fact]
    public void TestOctVectorMultiplyDistributivityOverAdd()
    {
        var rng = new Random(3);

        int[] sizes = [1, 7, 15, 16, 17, 63, 64, 65, 255, 256, 257];
        foreach (var n in sizes)
        {
            for (var iter = 0; iter < 4; iter++)
            {
                var x = new byte[n];
                var y = new byte[n];
                for (var i = 0; i < n; i++)
                {
                    x[i] = (byte)rng.Next(256);
                    y[i] = (byte)rng.Next(256);
                }
                var u = (byte)rng.Next(256);

                // left = (x ^ y) * u
                var left = new byte[n];
                Array.Copy(x, left, n);
                Octet.VectorAdd(left, y);
                Octet.VectorMultiply(left, u);

                // right = x*u ^ y*u
                var right = new byte[n];
                Array.Copy(x, right, n);
                var yy = new byte[n];
                Array.Copy(y, yy, n);
                Octet.VectorMultiply(right, u);
                Octet.VectorMultiply(yy, u);
                Octet.VectorAdd(right, yy);

                Assert.Equal(left, right);
            }
        }
    }

    [Fact]
    public void TestVectorMultiplyStress()
    {
        var rng = new Random(DateTime.Now.Millisecond);
        for (var iter = 0; iter < 8; iter++)
        {
            var n = 8192 + rng.Next(4096);
            var x = new byte[n];
            for (var i = 0; i < n; i++)
            {
                x[i] = (byte)rng.Next(256);
            }
            var u = (byte)rng.Next(256);

            var want = new byte[n];
            Array.Copy(x, want, n);
            for (var i = 0; i < n; i++)
            {
                switch (u)
                {
                    case 0:
                        want[i] = 0;
                        break;
                    case 1:
                        // no-op
                        break;
                    default:
                        want[i] = Octet.Multiply(want[i], u);
                        break;
                }
            }

            Octet.VectorMultiply(x, u);

            Assert.Equal(want, x);
        }
    }

    [Fact]
    public void TestVectorMultiplyAdd()
    {
        var rng = new Random(1);
        int[] sizes = [
            1, 2, 3, 4, 5, 6, 7, 8, 9,
            14, 15, 16, 17,
            31, 32, 33,
            63, 64, 65,
            127, 128, 129,
            255, 256, 257,
            768, 4096,
        ];
        byte[] mults = [0x00, 0x01, 0x02, 0x03, 0x1b, 0x53, 0x80, 0x8d, 0xff];

        const int iters = 3;

        foreach (var n in sizes)
        {
            for (var iter = 0; iter < iters; iter++)
            {
                var x = new byte[n];
                var y = new byte[n];
                for (var i = 0; i < n; i++)
                {
                    x[i] = (byte)rng.Next(256);
                    y[i] = (byte)rng.Next(256);
                }

                foreach (var m in mults)
                {
                    // 1) Distinct slices
                    var x1 = new byte[n];
                    Array.Copy(x, x1, n);
                    var y1 = new byte[n];
                    Array.Copy(y, y1, n);
                    var want = new byte[n];
                    Array.Copy(x1, want, n);
                    VectorMultiplyAddGeneric(want, y1, m);

                    Octet.VectorMultiplyAdd(x1, y1, m);

                    Assert.Equal(want, x1);

                    // 2) Aliasing case (x == y)
                    var z = new byte[n];
                    Array.Copy(x, z, n);
                    var zWant = new byte[n];
                    Array.Copy(z, zWant, n);
                    VectorMultiplyAddGeneric(zWant, z, m);

                    Octet.VectorMultiplyAdd(z, z, m);

                    Assert.Equal(zWant, z);
                }
            }
        }

        var r = new Random(DateTime.Now.Millisecond);
        var n2 = 257 + r.Next(64);
        var x2 = new byte[n2];
        var y2 = new byte[n2];
        for (var i = 0; i < n2; i++)
        {
            x2[i] = (byte)r.Next(256);
            y2[i] = (byte)r.Next(256);
        }
        var m2 = (byte)r.Next(256);
        var want2 = new byte[n2];
        Array.Copy(x2, want2, n2);
        VectorMultiplyAddGeneric(want2, y2, m2);
        Octet.VectorMultiplyAdd(x2, y2, m2);
        Assert.Equal(want2, x2);
    }
    private static void TestVectorMultiplyGeneric(byte[] vector, byte multiplier)
    {
        for (var i = 0; i < vector.Length; i++)
        {
            vector[i] = Octet.Multiply(vector[i], multiplier);
        }
    }
    private static void VectorMultiplyAddGeneric(byte[] x, byte[] y, byte multiplier)
    {
        for (var i = 0; i < x.Length; i++)
        {
            x[i] ^= Octet.Multiply(y[i], multiplier);
        }
    }
}