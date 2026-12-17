using FsCheck.Xunit;

namespace SMAWKSharp.Tests;

public class PropertyTests
{
    // Squared distance between two sorted sequences is Monge, so every algorithm must match brute force.
    [Property]
    public bool SquaredDistance_MatchesBruteForce(sbyte[] xs, sbyte[] ys)
    {
        if (xs.Length == 0 || ys.Length == 0)
        {
            return true;
        }

        var a = xs.Select(x => (long)x).Order().ToArray();
        var b = ys.Select(y => (long)y).Order().ToArray();
        long F(int i, int j) => (a[i] - b[j]) * (a[i] - b[j]);

        var expected = new int[a.Length];
        for (var i = 0; i < a.Length; i++)
        {
            for (var j = 1; j < b.Length; j++)
            {
                if (F(i, j) < F(i, expected[i]))
                {
                    expected[i] = j;
                }
            }
        }

        return Monge.IsMonge(a.Length, b.Length, (Func<int, int, long>)F)
            && expected.SequenceEqual(Smawk.RowMinima(a.Length, b.Length, F))
            && expected.SequenceEqual(DivideAndConquer.RowMinima(a.Length, b.Length, F));
    }
}
