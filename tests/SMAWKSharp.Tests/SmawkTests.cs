namespace SMAWKSharp.Tests;

public class SmawkTests
{
    [Fact]
    public void EmptyRows_ReturnsEmpty() => Assert.Empty(Smawk.RowMinima(0, 0, static (_, _) => 0));

    [Fact]
    public void ZeroColsWithRows_Throws() =>
        Assert.Throws<ArgumentOutOfRangeException>(static () => Smawk.RowMinima(3, 0, static (_, _) => 0));

    [Fact]
    public void SingleColumn_AllRowsPickColumnZero() =>
        Assert.Equal([0, 0, 0], Smawk.RowMinima(3, 1, static (i, _) => i));

    [Fact]
    public void DiagonalDistance_FindsDiagonal() =>
        Assert.Equal([0, 1, 2, 3], Smawk.RowMinima(4, 4, static (i, j) => (i - j) * (i - j)));

    // (a_i - b_j)^2 with sorted a and b is Monge, hence totally monotone. Also checks the leftmost tie rule.
    [Fact]
    public void RandomMonge_MatchesBruteForce()
    {
        var rng = new Random(12345);
        for (var iter = 0; iter < 2000; iter++)
        {
            var rows = rng.Next(1, 40);
            var cols = rng.Next(1, 40);
            var a = TestHelpers.Sorted(rng, rows, 1000);
            var b = TestHelpers.Sorted(rng, cols, 1000);

            var result = Smawk.RowMinima(rows, cols, Cost);

            for (var i = 0; i < rows; i++)
            {
                var minValue = long.MaxValue;
                var leftmostColumn = -1;
                for (var j = 0; j < cols; j++)
                {
                    if (Cost(i, j) >= minValue)
                    {
                        continue;
                    }

                    minValue = Cost(i, j);
                    leftmostColumn = j;
                }

                Assert.Equal(minValue, Cost(i, result[i]));
                Assert.Equal(leftmostColumn, result[i]);
            }

            continue;

            long Cost(int i, int j) => (a[i] - b[j]) * (a[i] - b[j]);
        }
    }

    [Fact]
    public void PooledOverload_WritesIntoCallerBuffer()
    {
        Span<int> buffer = stackalloc int[4];
        Smawk.RowMinima<long, DelegateMatrix<long>>(4, 4, new DelegateMatrix<long>(static (i, j) => (i - j) * (i - j)), buffer);
        Assert.True(buffer.SequenceEqual([0, 1, 2, 3]));
    }

    [Fact]
    public void ShortResultSpan_Throws() =>
        Assert.Throws<ArgumentException>(static () => Smawk.RowMinima<long, DelegateMatrix<long>>(3, 3, new DelegateMatrix<long>(static (i, j) => i + j), new int[2]));
}
