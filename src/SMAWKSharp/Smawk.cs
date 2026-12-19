namespace SMAWKSharp;

/// <summary>Implicit matrix entries for the row-minima algorithms. Implement as a <c>struct</c> so the JIT can inline <see cref="GetValue"/>.</summary>
public interface ISmawkMatrix<out T>
{
    /// <summary>Returns the entry at (<paramref name="row"/>, <paramref name="col"/>).</summary>
    T GetValue(int row, int col);
}

/// <summary>SMAWK row-minima search (Aggarwal, Klawe, Moran, Shor, Wilber 1987).</summary>
public static class Smawk
{
    /// <summary>Convenience overload over a delegate; allocates the result array.</summary>
    /// <param name="rows">Number of rows, at least 0.</param>
    /// <param name="cols">Number of columns, at least 0 (at least 1 when <paramref name="rows"/> is positive).</param>
    /// <param name="value">Returns the entry at (row, col); called O(rows + cols) times.</param>
    /// <param name="comparer">Value ordering; defaults to <see cref="Comparer{T}.Default"/>.</param>
    /// <returns>One column index per row: the column of the leftmost minimum.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="value"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentOutOfRangeException">A dimension is negative, or <paramref name="rows"/> is positive and <paramref name="cols"/> is zero.</exception>
    /// <exception cref="OverflowException"><c>cols + 2 * rows</c> exceeds <see cref="int.MaxValue"/>.</exception>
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
    /// monotone (for example Monge); the result is undefined otherwise. Uses O(rows + cols) evaluations and rents its scratch
    /// buffer from <c>ArrayPool&lt;int&gt;.Shared</c>, so steady-state calls do not allocate.
    /// </summary>
    /// <param name="rows">Number of rows, at least 0.</param>
    /// <param name="cols">Number of columns, at least 0 (at least 1 when <paramref name="rows"/> is positive).</param>
    /// <param name="matrix">The implicit matrix.</param>
    /// <param name="result">Receives one column index per row; length must be at least <paramref name="rows"/>.</param>
    /// <param name="comparer">Value ordering; defaults to <see cref="Comparer{T}.Default"/>.</param>
    /// <exception cref="ArgumentOutOfRangeException">A dimension is negative, or <paramref name="rows"/> is positive and <paramref name="cols"/> is zero.</exception>
    /// <exception cref="ArgumentException"><paramref name="result"/> is shorter than <paramref name="rows"/>.</exception>
    /// <exception cref="OverflowException"><c>cols + 2 * rows</c> exceeds <see cref="int.MaxValue"/>.</exception>
    // ReSharper disable BadListLineBreaks
    public static void RowMinima<T, TMatrix>(int rows, int cols, TMatrix matrix, Span<int> result, IComparer<T>? comparer = null)
        // ReSharper restore BadListLineBreaks
        where TMatrix : struct, ISmawkMatrix<T>
    {
        var needed = ScratchLength(rows, cols);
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

    /// <summary>Scratch length required by the caller-scratch overload: <c>cols + 2 * rows</c> ints.</summary>
    /// <param name="rows">Number of rows, at least 0.</param>
    /// <param name="cols">Number of columns, at least 0.</param>
    /// <returns>The number of ints required in <c>scratch</c>.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="rows"/> or <paramref name="cols"/> is negative.</exception>
    /// <exception cref="OverflowException"><c>cols + 2 * rows</c> exceeds <see cref="int.MaxValue"/>.</exception>
    public static int ScratchLength(int rows, int cols)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(rows);
        ArgumentOutOfRangeException.ThrowIfNegative(cols);
        return checked(cols + 2 * rows);
    }

    /// <summary>
    /// Same as the pooled overload, but uses caller-provided <paramref name="scratch"/> (at least <see cref="ScratchLength"/> ints), so it never allocates.
    /// </summary>
    /// <param name="rows">Number of rows, at least 0.</param>
    /// <param name="cols">Number of columns, at least 0 (at least 1 when <paramref name="rows"/> is positive).</param>
    /// <param name="matrix">The implicit matrix.</param>
    /// <param name="result">Receives one column index per row; length must be at least <paramref name="rows"/>.</param>
    /// <param name="scratch">Working memory; length must be at least <see cref="ScratchLength"/> ints.</param>
    /// <param name="comparer">Value ordering; defaults to <see cref="Comparer{T}.Default"/>.</param>
    /// <exception cref="ArgumentOutOfRangeException">A dimension is negative, or <paramref name="rows"/> is positive and <paramref name="cols"/> is zero.</exception>
    /// <exception cref="ArgumentException"><paramref name="result"/> is shorter than <paramref name="rows"/>, or <paramref name="scratch"/> is shorter than <see cref="ScratchLength"/>.</exception>
    /// <exception cref="OverflowException"><c>cols + 2 * rows</c> exceeds <see cref="int.MaxValue"/>.</exception>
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

        // At each recursion level the kept list holds at most min(cols, rowCount) columns and rowCount halves, so the
        // lists sum to less than 2 * rows; with the initial cols list, cols + 2 * rows ints suffice.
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
        TMatrix matrix,
        IComparer<T> comparer,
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
        var keptCount = 0;
        foreach (var column in cols)
        {
            while (keptCount > 0)
            {
                var previousRow = rowStart + (keptCount - 1) * rowStep;
                if (comparer.Compare(matrix.GetValue(previousRow, kept[keptCount - 1]), matrix.GetValue(previousRow, column)) <= 0)
                {
                    break;
                }

                keptCount--;
            }

            if (keptCount < rowCount)
            {
                kept[keptCount++] = column;
            }
        }

        // Recurse on every second row: rowStart + rowStep, rowStart + 3 * rowStep, ...
        Solve(
            matrix,
            comparer,
            rowStart + rowStep,
            checked(rowStep * 2),
            rowCount / 2,
            kept[..keptCount],
            scratch[kept.Length..],
            result
        );

        // INTERPOLATE: solve the remaining rows (k = 0, 2, 4, ...); each scans between the minima of its solved neighbours.
        var scanIndex = 0;
        for (var k = 0; k < rowCount; k += 2)
        {
            var row = rowStart + k * rowStep;
            var lastColumn = k + 1 < rowCount ? result[rowStart + (k + 1) * rowStep] : kept[keptCount - 1];
            var bestIndex = scanIndex;
            var bestValue = matrix.GetValue(row, kept[scanIndex]);
            while (kept[scanIndex] != lastColumn)
            {
                scanIndex++;
                var candidateValue = matrix.GetValue(row, kept[scanIndex]);
                if (comparer.Compare(candidateValue, bestValue) >= 0)
                {
                    continue;
                }

                bestValue = candidateValue;
                bestIndex = scanIndex;
            }

            result[row] = kept[bestIndex];
        }
    }
}
