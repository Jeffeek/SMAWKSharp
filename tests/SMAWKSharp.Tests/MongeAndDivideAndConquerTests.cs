namespace SMAWKSharp.Tests;

// ReSharper disable once ClassCanBeSealed.Global
public class MongeAndDivideAndConquerTests
{
    private static long[] Sorted(Random rng, int n)
    {
        var x = new long[n];
        for (var i = 0; i < n; i++)
        {
            x[i] = rng.Next(0, 50);
        }

        Array.Sort(x);
        return x;
    }

    private static int[] BruteForce(int rows, int cols, Func<int, int, long> f)
    {
        var r = new int[rows];
        for (var i = 0; i < rows; i++)
        {
            for (var j = 1; j < cols; j++)
            {
                if (f(i, j) < f(i, r[i]))
                {
                    r[i] = j;
                }
            }
        }

        return r;
    }

    [Fact]
    public void RandomMonge_AllThreeAgree_AndValidatorsAccept()
    {
        var rng = new Random(777);
        for (var iter = 0; iter < 1000; iter++)
        {
            var rows = rng.Next(1, 25);
            var cols = rng.Next(1, 25);
            var a = Sorted(rng, rows);
            var b = Sorted(rng, cols);

            var expected = BruteForce(rows, cols, F);
            Assert.True(Monge.IsMonge(rows, cols, (Func<int, int, long>)F));
            Assert.True(Monge.IsTotallyMonotone<long, DelegateMatrix<long>>(rows, cols, new DelegateMatrix<long>(F)));
            Assert.Equal(expected, Smawk.RowMinima(rows, cols, F));
            Assert.Equal(expected, DivideAndConquer.RowMinima(rows, cols, F));
            continue;

            long F(int i, int j) => (a[i] - b[j]) * (a[i] - b[j]);
        }
    }

    [Fact]
    public void NonMonge_IsRejected()
    {
        // Anti-diagonal preference breaks the Monge inequality.
        Assert.False(Monge.IsMonge(2, 2, (Func<int, int, long>)(static (i, j) => i == j ? 1 : 0)));
        Assert.False(Monge.IsTotallyMonotone<long, DelegateMatrix<long>>(2, 2, new DelegateMatrix<long>(static (i, j) => i == 0 ? j == 0 ? 5 : 1 : j == 0 ? 1 : 5)));
    }

    [Fact]
    public void SpanApi_WritesIntoCallerBuffer()
    {
        Span<int> buffer = stackalloc int[4];
        Smawk.RowMinima<long, DelegateMatrix<long>>(4, 4, new DelegateMatrix<long>(static (i, j) => (i - j) * (i - j)), buffer);
        Assert.True(buffer.SequenceEqual([0, 1, 2, 3]));
    }

    [Fact]
    public void ShortResultSpan_Throws() =>
        Assert.Throws<ArgumentException>(static () => Smawk.RowMinima<long, DelegateMatrix<long>>(3, 3, new DelegateMatrix<long>(static (i, j) => i + j), new int[2]));

    [Fact]
    public void DivideAndConquer_ShortResultSpan_Throws() =>
        Assert.Throws<ArgumentException>(static () => DivideAndConquer.RowMinima<long, DelegateMatrix<long>>(3, 3, new DelegateMatrix<long>(static (i, j) => i + j), new int[2]));

    [Fact]
    public void DivideAndConquer_ZeroRows_ReturnsEmpty()
    {
        Assert.Empty(DivideAndConquer.RowMinima(0, 5, (Func<int, int, long>)(static (i, j) => i + j)));

        // Zero rows must return before the column check, so zero columns is also accepted.
        Assert.Empty(DivideAndConquer.RowMinima(0, 0, (Func<int, int, long>)(static (i, j) => i + j)));
    }
}
