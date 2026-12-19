namespace SMAWKSharp.Tests;

public class ScratchOverloadTests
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

    [Fact]
    public void CallerScratch_MatchesBruteForce()
    {
        var rng = new Random(2024);
        for (var iter = 0; iter < 500; iter++)
        {
            var rows = rng.Next(1, 40);
            var cols = rng.Next(1, 40);
            var a = Sorted(rng, rows);
            var b = Sorted(rng, cols);

            var expected = new int[rows];
            for (var i = 0; i < rows; i++)
            {
                for (var j = 1; j < cols; j++)
                {
                    if (F(i, j) < F(i, expected[i]))
                    {
                        expected[i] = j;
                    }
                }
            }

            var result = new int[rows];
            var scratch = new int[Smawk.ScratchLength(rows, cols)];
            Smawk.RowMinima<long, DelegateMatrix<long>>(rows, cols, new DelegateMatrix<long>(F), result, scratch);
            Assert.Equal(expected, result);
            continue;

            long F(int i, int j) => (a[i] - b[j]) * (a[i] - b[j]);
        }
    }

    [Fact]
    public void ShortScratch_Throws()
    {
        var result = new int[4];
        var scratch = new int[Smawk.ScratchLength(4, 4) - 1];
        Assert.Throws<ArgumentException>(() =>
            Smawk.RowMinima<long, DelegateMatrix<long>>(4, 4, new DelegateMatrix<long>(static (i, j) => i + j), result, scratch));
    }
}
