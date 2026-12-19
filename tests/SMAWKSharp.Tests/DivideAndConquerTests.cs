namespace SMAWKSharp.Tests;

// ReSharper disable once ClassCanBeSealed.Global
public class DivideAndConquerTests
{
    [Fact]
    public void ShortResultSpan_Throws() =>
        Assert.Throws<ArgumentException>(static () => DivideAndConquer.RowMinima<long, DelegateMatrix<long>>(3, 3, new DelegateMatrix<long>(static (i, j) => i + j), new int[2]));

    [Fact]
    public void ZeroRows_ReturnsEmpty()
    {
        Assert.Empty(DivideAndConquer.RowMinima(0, 5, (Func<int, int, long>)(static (i, j) => i + j)));

        // Zero rows must return before the column check, so zero columns is also accepted.
        Assert.Empty(DivideAndConquer.RowMinima(0, 0, (Func<int, int, long>)(static (i, j) => i + j)));
    }
}
