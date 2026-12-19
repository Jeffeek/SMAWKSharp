namespace SMAWKSharp.Tests;

// ReSharper disable once ClassCanBeSealed.Global
public class MongeTests
{
    [Fact]
    public void NonMonge_IsRejected()
    {
        // Anti-diagonal preference breaks the Monge inequality.
        Assert.False(Monge.IsMonge(2, 2, (Func<int, int, long>)(static (i, j) => i == j ? 1 : 0)));
        Assert.False(Monge.IsTotallyMonotone<long, DelegateMatrix<long>>(2, 2, new DelegateMatrix<long>(static (i, j) => i == 0 ? j == 0 ? 5 : 1 : j == 0 ? 1 : 5)));
    }
}
