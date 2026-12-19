using FsCheck.Xunit;

namespace SMAWKSharp.Tests;

// ReSharper disable once ClassCanBeSealed.Global
public class PropertyTests
{
    // Squared distance between two sorted sequences is Monge, so every algorithm must match brute force.
    [Property]
    public bool SquaredDistance_BothAlgorithmsMatchBruteForce_AndIsMonge(sbyte[] xValues, sbyte[] yValues)
    {
        if (xValues.Length == 0 || yValues.Length == 0)
        {
            return true;
        }

        var a = xValues.Select(static x => (long)x).Order().ToArray();
        var b = yValues.Select(static y => (long)y).Order().ToArray();

        var expected = new int[a.Length];
        for (var i = 0; i < a.Length; i++)
        {
            for (var j = 1; j < b.Length; j++)
            {
                if (Cost(i, j) < Cost(i, expected[i]))
                {
                    expected[i] = j;
                }
            }
        }

        return Monge.IsMonge(a.Length, b.Length, (Func<int, int, long>)Cost) &&
               expected.SequenceEqual(Smawk.RowMinima(a.Length, b.Length, Cost)) &&
               expected.SequenceEqual(DivideAndConquer.RowMinima(a.Length, b.Length, Cost));

        long Cost(int i, int j) => (a[i] - b[j]) * (a[i] - b[j]);
    }
}
