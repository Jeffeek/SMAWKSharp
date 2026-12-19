using System.Numerics;

namespace SMAWKSharp;

/// <summary>
/// Validators for the matrix properties SMAWK relies on. <see cref="IsMonge{T, TMatrix}"/> checks adjacent 2x2 minors in
/// O(rows * cols); <see cref="IsTotallyMonotone{T, TMatrix}"/> checks all 2x2 submatrices in O(rows^2 * cols^2).
/// </summary>
public static class Monge
{
    /// <summary>
    /// Returns true when every adjacent 2x2 minor satisfies f(i,j) + f(i+1,j+1) &lt;= f(i,j+1) + f(i+1,j), which implies the
    /// Monge property for the whole matrix. Returns true when rows &lt; 2 or cols &lt; 2. Sums are not overflow-checked; use a
    /// wide enough <typeparamref name="T"/>.
    /// </summary>
    /// <param name="rows">Number of rows, at least 0.</param>
    /// <param name="cols">Number of columns, at least 0.</param>
    /// <param name="matrix">The implicit matrix to check.</param>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="rows"/> or <paramref name="cols"/> is negative.</exception>
    // ReSharper disable once MemberCanBePrivate.Global
    public static bool IsMonge<T, TMatrix>(int rows, int cols, TMatrix matrix)
        where T : INumber<T>
        where TMatrix : struct, ISmawkMatrix<T>
    {
        ArgumentOutOfRangeException.ThrowIfNegative(rows);
        ArgumentOutOfRangeException.ThrowIfNegative(cols);
        for (var i = 0; i + 1 < rows; i++)
        {
            for (var j = 0; j + 1 < cols; j++)
            {
                if (matrix.GetValue(i, j) + matrix.GetValue(i + 1, j + 1) > matrix.GetValue(i, j + 1) + matrix.GetValue(i + 1, j))
                {
                    return false;
                }
            }
        }

        return true;
    }

    /// <summary>Delegate overload of <see cref="IsMonge{T, TMatrix}"/>.</summary>
    /// <param name="rows">Number of rows, at least 0.</param>
    /// <param name="cols">Number of columns, at least 0.</param>
    /// <param name="value">Returns the entry at (row, col).</param>
    /// <exception cref="ArgumentNullException"><paramref name="value"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="rows"/> or <paramref name="cols"/> is negative.</exception>
    public static bool IsMonge<T>(int rows, int cols, Func<int, int, T> value)
        where T : INumber<T>
    {
        ArgumentNullException.ThrowIfNull(value);
        return IsMonge<T, DelegateMatrix<T>>(rows, cols, new DelegateMatrix<T>(value));
    }

    /// <summary>
    /// Returns true when the matrix is totally monotone for row minima: for every 2x2 submatrix (rows a &lt; b, columns c &lt; d),
    /// f(a,c) &gt; f(a,d) implies f(b,c) &gt; f(b,d). Checks all O(rows^2 * cols^2) submatrices, so use it in tests and debugging only.
    /// </summary>
    /// <param name="rows">Number of rows, at least 0.</param>
    /// <param name="cols">Number of columns, at least 0.</param>
    /// <param name="matrix">The implicit matrix to check.</param>
    /// <param name="comparer">Value ordering; defaults to <see cref="Comparer{T}.Default"/>.</param>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="rows"/> or <paramref name="cols"/> is negative.</exception>
    // ReSharper disable BadListLineBreaks
    public static bool IsTotallyMonotone<T, TMatrix>(int rows, int cols, TMatrix matrix, IComparer<T>? comparer = null)
        // ReSharper restore BadListLineBreaks
        where TMatrix : struct, ISmawkMatrix<T>
    {
        ArgumentOutOfRangeException.ThrowIfNegative(rows);
        ArgumentOutOfRangeException.ThrowIfNegative(cols);
        var cmp = comparer ?? Comparer<T>.Default;
        for (var a = 0; a < rows; a++)
        {
            for (var b = a + 1; b < rows; b++)
            {
                for (var c = 0; c < cols; c++)
                {
                    for (var d = c + 1; d < cols; d++)
                    {
                        if (cmp.Compare(matrix.GetValue(a, c), matrix.GetValue(a, d)) > 0
                            && cmp.Compare(matrix.GetValue(b, c), matrix.GetValue(b, d)) <= 0)
                        {
                            return false;
                        }
                    }
                }
            }
        }

        return true;
    }
}
