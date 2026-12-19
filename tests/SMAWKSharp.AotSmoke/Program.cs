using SMAWKSharp;

// Squared distance between sorted sequences is Monge; expected minima are the nearest column.
int[] a = [1, 4, 6, 10, 15];
int[] b = [0, 5, 11, 16];
int[] expected = [0, 1, 1, 2, 3];

var smawkResult = Smawk.RowMinima(a.Length, b.Length, Cost);
var divideAndConquer = DivideAndConquer.RowMinima(a.Length, b.Length, Cost);

if (!smawkResult.SequenceEqual(expected) || !divideAndConquer.SequenceEqual(expected) || !Monge.IsMonge(a.Length, b.Length, Cost))
{
    Console.Error.WriteLine($"FAIL smawk=[{string.Join(',', smawkResult)}] divideAndConquer=[{string.Join(',', divideAndConquer)}]");
    return 1;
}

Console.WriteLine("OK");
return 0;

long Cost(int i, int j) => (long)(a[i] - b[j]) * (a[i] - b[j]);
