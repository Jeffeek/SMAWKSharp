namespace SMAWKSharp.Tests;

public class SmawkTests
{
    [Fact]
    public void EmptyRows_ReturnsEmpty() => Assert.Empty(Smawk.RowMinima(0, 0, static (_, _) => 0));

    [Fact]
    public void ZeroColsWithRows_Throws() =>
        Assert.Throws<ArgumentOutOfRangeException>(static () => Smawk.RowMinima(3, 0, static (_, _) => 0));

    [Fact]
    public void SingleColumn_AllZero() =>
        Assert.Equal([0, 0, 0], Smawk.RowMinima(3, 1, static (i, _) => i));

    [Fact]
    public void DiagonalDistance_FindsDiagonal() =>
        Assert.Equal([0, 1, 2, 3], Smawk.RowMinima(4, 4, static (i, j) => (i - j) * (i - j)));

    // (a_i - b_j)^2 with sorted a and b is Monge, hence totally monotone. Compare values (ties may pick different columns).
    [Fact]
    public void RandomMonge_MatchesBruteForce()
    {
        var rng = new Random(12345);
        for (var iter = 0; iter < 2000; iter++)
        {
            var rows = rng.Next(1, 40);
            var cols = rng.Next(1, 40);
            var a = Sorted(rng, rows);
            var b = Sorted(rng, cols);

            var result = Smawk.RowMinima(rows, cols, F);

            for (var i = 0; i < rows; i++)
            {
                var min = long.MaxValue;
                var first = -1;
                for (var j = 0; j < cols; j++)
                {
                    if (F(i, j) >= min)
                    {
                        continue;
                    }

                    min = F(i, j);
                    first = j;
                }

                Assert.Equal(min, F(i, result[i]));
                Assert.Equal(first, result[i]);
            }

            continue;

            long F(int i, int j) => (a[i] - b[j]) * (a[i] - b[j]);
        }
    }

    private static long[] Sorted(Random rng, int n)
    {
        var x = new long[n];
        for (var i = 0; i < n; i++)
        {
            x[i] = rng.Next(0, 1000);
        }

        Array.Sort(x);
        return x;
    }
}
