namespace SMAWKSharp;

/// <summary>
/// Divide-and-conquer row minima: O((rows + cols) log rows) evaluations, no scratch memory. Valid when the leftmost
/// row-minimum column is non-decreasing with the row (true for totally monotone matrices), which is weaker than what SMAWK needs
/// to be fast but is often simpler and faster for small inputs.
/// </summary>
public static class DivideAndConquer
{
    /// <summary>Writes the leftmost minimum column of every row into <paramref name="result"/>.</summary>
    public static void RowMinima<T, TMatrix>(int rows, int cols, TMatrix matrix, Span<int> result, IComparer<T>? comparer = null)
        where TMatrix : struct, ISmawkMatrix<T>
    {
        ArgumentOutOfRangeException.ThrowIfNegative(rows);
        ArgumentOutOfRangeException.ThrowIfNegative(cols);
        if (result.Length < rows)
        {
            throw new ArgumentException("Result span is shorter than the row count.", nameof(result));
        }

        if (rows == 0)
        {
            return;
        }

        ArgumentOutOfRangeException.ThrowIfZero(cols);
        Solve(matrix, comparer ?? Comparer<T>.Default, 0, rows - 1, 0, cols - 1, result);
    }

    /// <summary>Convenience overload over a delegate; allocates the result array.</summary>
    public static int[] RowMinima<T>(int rows, int cols, Func<int, int, T> value, IComparer<T>? comparer = null)
    {
        ArgumentNullException.ThrowIfNull(value);
        ArgumentOutOfRangeException.ThrowIfNegative(rows);
        var result = new int[rows];
        RowMinima(rows, cols, new DelegateMatrix<T>(value), result, comparer);
        return result;
    }

    private static void Solve<T, TMatrix>(TMatrix f, IComparer<T> cmp, int rowLo, int rowHi, int colLo, int colHi, Span<int> result)
        where TMatrix : struct, ISmawkMatrix<T>
    {
        if (rowLo > rowHi)
        {
            return;
        }

        var mid = (rowLo + rowHi) >>> 1;
        var best = colLo;
        var bestValue = f.GetValue(mid, colLo);
        for (var j = colLo + 1; j <= colHi; j++)
        {
            var v = f.GetValue(mid, j);
            if (cmp.Compare(v, bestValue) < 0)
            {
                bestValue = v;
                best = j;
            }
        }

        result[mid] = best;
        Solve(f, cmp, rowLo, mid - 1, colLo, best, result);
        Solve(f, cmp, mid + 1, rowHi, best, colHi, result);
    }
}
