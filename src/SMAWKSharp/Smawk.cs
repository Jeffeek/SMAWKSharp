namespace SMAWKSharp;

/// <summary>Implicit matrix entries for <see cref="Smawk"/>. Implement as a <c>struct</c> so the JIT can inline <see cref="GetValue"/>.</summary>
public interface ISmawkMatrix<out T>
{
    /// <summary>Returns the entry at (<paramref name="row"/>, <paramref name="col"/>).</summary>
    T GetValue(int row, int col);
}

/// <summary>SMAWK row-minima search (Aggarwal, Klawe, Moran, Shor, Wilber 1987).</summary>
public static class Smawk
{
    /// <summary>Convenience overload over a delegate; allocates the result array.</summary>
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

    /// <summary>
    /// Writes, for every row, the column of its leftmost minimum into <paramref name="result"/>. The matrix must be totally
    /// monotone (for example Monge); the result is undefined otherwise. Uses O(rows + cols) evaluations and one scratch buffer.
    /// </summary>
    /// <param name="rows">Number of rows, at least 0.</param>
    /// <param name="cols">Number of columns, at least 1 when <paramref name="rows"/> is positive.</param>
    /// <param name="matrix">The implicit matrix.</param>
    /// <param name="result">Receives one column index per row; length must be at least <paramref name="rows"/>.</param>
    /// <param name="comparer">Value ordering; defaults to <see cref="Comparer{T}.Default"/>.</param>
    // ReSharper disable BadListLineBreaks
    public static void RowMinima<T, TMatrix>(int rows, int cols, TMatrix matrix, Span<int> result, IComparer<T>? comparer = null)
        // ReSharper restore BadListLineBreaks
        where TMatrix : struct, ISmawkMatrix<T>
    {
        ArgumentOutOfRangeException.ThrowIfNegative(rows);
        ArgumentOutOfRangeException.ThrowIfNegative(cols);
        var needed = checked(cols + 2 * rows);
        var rented = System.Buffers.ArrayPool<int>.Shared.Rent(needed);
        try
        {
            RowMinima(
                rows,
                cols,
                matrix,
                result,
                rented.AsSpan(0, needed),
                comparer
            );
        }
        finally
        {
            System.Buffers.ArrayPool<int>.Shared.Return(rented);
        }
    }

    /// <summary>Scratch length required by the allocation-free overload: <c>cols + 2 * rows</c> ints.</summary>
    public static int ScratchLength(int rows, int cols) => checked(cols + 2 * rows);

    /// <summary>Same as the span overload but uses caller-provided <paramref name="scratch"/> (at least <see cref="ScratchLength"/> ints), so it never allocates.</summary>
    // ReSharper disable BadListLineBreaks
    public static void RowMinima<T, TMatrix>(int rows, int cols, TMatrix matrix, Span<int> result, Span<int> scratch, IComparer<T>? comparer = null)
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
        if (scratch.Length < ScratchLength(rows, cols))
        {
            throw new ArgumentException("Scratch span is too short; see ScratchLength.", nameof(scratch));
        }

        // Kept-column lists shrink with the row count (at most rows, rows/2, ...), so cols + 2 * rows ints suffice.
        var allCols = scratch[..cols];
        for (var j = 0; j < cols; j++)
        {
            allCols[j] = j;
        }

        Solve(
            matrix,
            comparer ?? Comparer<T>.Default,
            0,
            1,
            rows,
            allCols,
            scratch[cols..],
            result
        );
    }

    // Rows are rowStart + k * rowStep for k in [0, rowCount), so no row arrays are allocated.
    private static void Solve<T, TMatrix>(
        TMatrix f,
        IComparer<T> cmp,
        int rowStart,
        int rowStep,
        int rowCount,
        ReadOnlySpan<int> cols,
        Span<int> scratch,
        Span<int> result
    )
        where TMatrix : struct, ISmawkMatrix<T>
    {
        if (rowCount == 0)
        {
            return;
        }

        // REDUCE: drop columns that cannot hold a row minimum, leaving at most rowCount columns.
        var kept = scratch[..Math.Min(cols.Length, rowCount)];
        var n = 0;
        foreach (var c in cols)
        {
            while (n > 0)
            {
                var r = rowStart + (n - 1) * rowStep;
                if (cmp.Compare(f.GetValue(r, kept[n - 1]), f.GetValue(r, c)) <= 0)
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
        Solve(
            f,
            cmp,
            rowStart + rowStep,
            checked(rowStep * 2),
            rowCount / 2,
            kept[..n],
            scratch[kept.Length..],
            result
        );

        // INTERPOLATE: each even row only scans between the minima of its odd neighbours.
        var j = 0;
        for (var k = 0; k < rowCount; k += 2)
        {
            var row = rowStart + k * rowStep;
            var limit = k + 1 < rowCount ? result[rowStart + (k + 1) * rowStep] : kept[n - 1];
            var best = j;
            var bestValue = f.GetValue(row, kept[j]);
            while (kept[j] != limit)
            {
                j++;
                var v = f.GetValue(row, kept[j]);
                if (cmp.Compare(v, bestValue) >= 0)
                {
                    continue;
                }

                bestValue = v;
                best = j;
            }

            result[row] = kept[best];
        }
    }
}
