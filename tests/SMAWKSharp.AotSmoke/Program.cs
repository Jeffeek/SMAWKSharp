using SMAWKSharp;

// Squared distance between sorted sequences is Monge; expected minima are the nearest column.
int[] a = [1, 4, 6, 10, 15];
int[] b = [0, 5, 11, 16];
int[] expected = [0, 1, 1, 2, 3];

var smawk = Smawk.RowMinima(a.Length, b.Length, F);
var dc = DivideAndConquer.RowMinima(a.Length, b.Length, F);

if (!smawk.SequenceEqual(expected) || !dc.SequenceEqual(expected) || !Monge.IsMonge(a.Length, b.Length, F))
{
    Console.Error.WriteLine($"FAIL smawk=[{string.Join(',', smawk)}] dc=[{string.Join(',', dc)}]");
    return 1;
}

Console.WriteLine("OK");
return 0;

long F(int i, int j) => (long)(a[i] - b[j]) * (a[i] - b[j]);
