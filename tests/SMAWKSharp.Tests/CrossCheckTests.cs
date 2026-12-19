namespace SMAWKSharp.Tests;

// ReSharper disable once ClassCanBeSealed.Global
public class CrossCheckTests
{
    private static int[] BruteForce(int rows, int cols, Func<int, int, long> getValue)
    {
        var result = new int[rows];
        for (var i = 0; i < rows; i++)
        {
            for (var j = 1; j < cols; j++)
            {
                if (getValue(i, j) < getValue(i, result[i]))
                {
                    result[i] = j;
                }
            }
        }

        return result;
    }

    [Fact]
    public void RandomMonge_AllThreeAgree_AndValidatorsAccept()
    {
        var rng = new Random(777);
        for (var iter = 0; iter < 1000; iter++)
        {
            var rows = rng.Next(1, 25);
            var cols = rng.Next(1, 25);
            var a = TestHelpers.Sorted(rng, rows, 50);
            var b = TestHelpers.Sorted(rng, cols, 50);

            var expected = BruteForce(rows, cols, Cost);
            Assert.True(Monge.IsMonge(rows, cols, (Func<int, int, long>)Cost));
            Assert.True(Monge.IsTotallyMonotone<long, DelegateMatrix<long>>(rows, cols, new DelegateMatrix<long>(Cost)));
            Assert.Equal(expected, Smawk.RowMinima(rows, cols, Cost));
            Assert.Equal(expected, DivideAndConquer.RowMinima(rows, cols, Cost));
            continue;

            long Cost(int i, int j) => (a[i] - b[j]) * (a[i] - b[j]);
        }
    }
}
