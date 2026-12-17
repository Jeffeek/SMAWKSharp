namespace SMAWKSharp;

internal readonly struct DelegateMatrix<T>(Func<int, int, T> f) : ISmawkMatrix<T>
{
    public T GetValue(int row, int col) => f(row, col);
}
