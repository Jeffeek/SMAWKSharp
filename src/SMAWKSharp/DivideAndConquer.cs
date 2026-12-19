namespace SMAWKSharp;

/// <summary>
/// Divide-and-conquer row minima: O((rows + cols) log rows) evaluations and no scratch memory. Valid when the leftmost-minimum
/// column is non-decreasing with the row (true for totally monotone matrices), a weaker condition than the total monotonicity
/// SMAWK requires. Simple and allocation-free, but it does more work than SMAWK on large inputs.
/// </summary>
public static class DivideAndConquer
{
    /// <summary>Writes, for every row, the column of its leftmost minimum into <paramref name="result"/>.</summary>
    /// <param name="rows">Number of rows, at least 0.</param>
    /// <param name="cols">Number of columns, at least 0 (at least 1 when <paramref name="rows"/> is positive).</param>
    /// <param name="matrix">The implicit matrix.</param>
    /// <param name="result">Receives one column index per row; length must be at least <paramref name="rows"/>.</param>
    /// <param name="comparer">Value ordering; defaults to <see cref="Comparer{T}.Default"/>.</param>
    /// <exception cref="ArgumentOutOfRangeException">A dimension is negative, or <paramref name="rows"/> is positive and <paramref name="cols"/> is zero.</exception>
    /// <exception cref="ArgumentException"><paramref name="result"/> is shorter than <paramref name="rows"/>.</exception>
    // ReSharper disable BadListLineBreaks
    public static void RowMinima<T, TMatrix>(int rows, int cols, TMatrix matrix, Span<int> result, IComparer<T>? comparer = null)
        // ReSharper restore BadListLineBreaks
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
        Solve(
            matrix,
            comparer ?? Comparer<T>.Default,
            0,
            rows - 1,
            0,
            cols - 1,
            result
        );
    }

    /// <summary>Convenience overload over a delegate; allocates the result array.</summary>
    /// <param name="rows">Number of rows, at least 0.</param>
    /// <param name="cols">Number of columns, at least 0 (at least 1 when <paramref name="rows"/> is positive).</param>
    /// <param name="value">Returns the entry at (row, col).</param>
    /// <param name="comparer">Value ordering; defaults to <see cref="Comparer{T}.Default"/>.</param>
    /// <returns>One column index per row: the column of the leftmost minimum.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="value"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentOutOfRangeException">A dimension is negative, or <paramref name="rows"/> is positive and <paramref name="cols"/> is zero.</exception>
    // ReSharper disable BadListLineBreaks
    public static int[] RowMinima<T>(int rows, int cols, Func<int, int, T> value, IComparer<T>? comparer = null)
        // ReSharper restore BadListLineBreaks
    {
        ArgumentNullException.ThrowIfNull(value);
        ArgumentOutOfRangeException.ThrowIfNegative(rows);
        var result = new int[rows];
        RowMinima(rows, cols, new DelegateMatrix<T>(value), result, comparer);
        return result;
    }

    private static void Solve<T, TMatrix>(
        TMatrix matrix,
        IComparer<T> comparer,
        int firstRow,
        int lastRow,
        int firstColumn,
        int lastColumn,
        Span<int> result
    )
        where TMatrix : struct, ISmawkMatrix<T>
    {
        while (true)
        {
            if (firstRow > lastRow)
            {
                return;
            }

            var midRow = (firstRow + lastRow) >>> 1;
            var best = firstColumn;
            var bestValue = matrix.GetValue(midRow, firstColumn);
            for (var column = firstColumn + 1; column <= lastColumn; column++)
            {
                var candidateValue = matrix.GetValue(midRow, column);
                if (comparer.Compare(candidateValue, bestValue) >= 0)
                {
                    continue;
                }

                bestValue = candidateValue;
                best = column;
            }

            result[midRow] = best;
            Solve(matrix,
                comparer,
                firstRow,
                midRow - 1,
                firstColumn,
                best,
                result
            );
            firstRow = midRow + 1;
            firstColumn = best;
        }
    }
}
