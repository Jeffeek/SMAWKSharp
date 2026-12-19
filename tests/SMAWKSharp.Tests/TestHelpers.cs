namespace SMAWKSharp.Tests;

internal static class TestHelpers
{
    public static long[] Sorted(Random rng, int count, int maxExclusive)
    {
        var values = new long[count];
        for (var i = 0; i < count; i++)
        {
            values[i] = rng.Next(0, maxExclusive);
        }

        Array.Sort(values);
        return values;
    }
}
