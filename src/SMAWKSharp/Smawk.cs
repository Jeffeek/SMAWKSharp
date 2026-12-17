namespace SMAWKSharp;

/// <summary>SMAWK row-minima search (Aggarwal, Klawe, Moran, Shor, Wilber 1987).</summary>
public static class Smawk
{
    /// <summary>
    /// Returns, for every row, the column of its leftmost minimum. The matrix is given implicitly by <paramref name="value"/>
    /// and must be totally monotone (for example Monge); the result is undefined otherwise. Uses O(rows + cols) evaluations.
    /// </summary>
    /// <param name="rows">Number of rows, at least 0.</param>
    /// <param name="cols">Number of columns, at least 1 when <paramref name="rows"/> is positive.</param>
    /// <param name="value">Returns the entry at (row, column).</param>
    public static int[] RowMinima<T>(int rows, int cols, Func<int, int, T> value)
        where T : IComparable<T>
    {
        ArgumentOutOfRangeException.ThrowIfNegative(rows);
        ArgumentOutOfRangeException.ThrowIfNegative(cols);
        ArgumentNullException.ThrowIfNull(value);
        if (rows == 0)
        {
            return [];
        }

        ArgumentOutOfRangeException.ThrowIfZero(cols);

        var allCols = new int[cols];
        for (var j = 0; j < cols; j++)
        {
            allCols[j] = j;
        }

        var result = new int[rows];
        Solve(value, 0, 1, rows, allCols, result);
        return result;
    }

    // Rows are rowStart + k * rowStep for k in [0, rowCount), so no row arrays are allocated.
    private static void Solve<T>(Func<int, int, T> f, int rowStart, int rowStep, int rowCount, ReadOnlySpan<int> cols, int[] result)
        where T : IComparable<T>
    {
        if (rowCount == 0)
        {
            return;
        }

        // REDUCE: drop columns that cannot hold a row minimum, leaving at most rowCount columns.
        var kept = new int[Math.Min(cols.Length, rowCount)];
        var n = 0;
        foreach (var c in cols)
        {
            while (n > 0)
            {
                var r = rowStart + (n - 1) * rowStep;
                if (f(r, kept[n - 1]).CompareTo(f(r, c)) <= 0)
                {
                    break;
                }

                n--;
            }

            if (n < rowCount)
            {
                kept[n++] = c;
            }
        }

        // Recurse on the odd rows (every second row).
        Solve(f, rowStart + rowStep, checked(rowStep * 2), rowCount / 2, kept.AsSpan(0, n), result);

        // INTERPOLATE: each even row only scans between the minima of its odd neighbours.
        var j = 0;
        for (var k = 0; k < rowCount; k += 2)
        {
            var row = rowStart + k * rowStep;
            var limit = k + 1 < rowCount ? result[rowStart + (k + 1) * rowStep] : kept[n - 1];
            var best = j;
            var bestValue = f(row, kept[j]);
            while (kept[j] != limit)
            {
                j++;
                var v = f(row, kept[j]);
                if (v.CompareTo(bestValue) < 0)
                {
                    bestValue = v;
                    best = j;
                }
            }

            result[row] = kept[best];
        }
    }
}
