namespace SMAWKSharp.Tests;

public class ScratchOverloadTests
{
    [Fact]
    public void CallerScratch_MatchesBruteForce()
    {
        var rng = new Random(2024);
        for (var iter = 0; iter < 500; iter++)
        {
            var rows = rng.Next(1, 40);
            var cols = rng.Next(1, 40);
            var a = TestHelpers.Sorted(rng, rows, 50);
            var b = TestHelpers.Sorted(rng, cols, 50);

            var expected = new int[rows];
            for (var i = 0; i < rows; i++)
            {
                for (var j = 1; j < cols; j++)
                {
                    if (Cost(i, j) < Cost(i, expected[i]))
                    {
                        expected[i] = j;
                    }
                }
            }

            var result = new int[rows];
            var scratch = new int[Smawk.ScratchLength(rows, cols)];
            Smawk.RowMinima<long, DelegateMatrix<long>>(rows, cols, new DelegateMatrix<long>(Cost), result, scratch);
            Assert.Equal(expected, result);
            continue;

            long Cost(int i, int j) => (a[i] - b[j]) * (a[i] - b[j]);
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

    [Fact]
    public void ScratchLength_NegativeInput_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(static () => Smawk.ScratchLength(-1, 0));
        Assert.Throws<ArgumentOutOfRangeException>(static () => Smawk.ScratchLength(0, -1));
    }

    [Fact]
    public void ScratchLength_Overflow_Throws() =>
        Assert.Throws<OverflowException>(static () => Smawk.ScratchLength(int.MaxValue, 1));
}
