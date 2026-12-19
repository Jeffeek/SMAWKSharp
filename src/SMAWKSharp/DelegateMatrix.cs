namespace SMAWKSharp;

internal readonly struct DelegateMatrix<T>(Func<int, int, T> value) : ISmawkMatrix<T>
{
    public T GetValue(int row, int col) => value(row, col);
}
