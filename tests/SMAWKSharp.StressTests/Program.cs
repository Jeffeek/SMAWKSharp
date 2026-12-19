using SMAWKSharp;

// Usage: dotnet run -c Release -f net10.0 [iterations] [seed]
var iterations = args.Length > 0 ? int.Parse(args[0], System.Globalization.CultureInfo.InvariantCulture) : 200;
var seed = args.Length > 1 ? int.Parse(args[1], System.Globalization.CultureInfo.InvariantCulture) : 12345;
var rng = new Random(seed);

for (var iter = 0; iter < iterations; iter++)
{
    var rows = rng.Next(1, 1500);
    var cols = rng.Next(1, 1500);
    var a = Sorted(rng, rows);
    var b = Sorted(rng, cols);
    var evals = 0L;

    var smawk = Smawk.RowMinima(rows, cols, F);
    var smawkEvals = evals;
    var dc = DivideAndConquer.RowMinima(rows, cols, F);

    for (var i = 0; i < rows; i++)
    {
        var best = 0;
        for (var j = 1; j < cols; j++)
        {
            if (F(i, j) < F(i, best))
            {
                best = j;
            }
        }

        if (smawk[i] != best || dc[i] != best)
        {
            Console.Error.WriteLine($"FAIL seed={seed} iter={iter} {rows}x{cols} row={i} expected={best} smawk={smawk[i]} dc={dc[i]}");
            return 1;
        }
    }

    if (iter % 50 == 0)
    {
        Console.WriteLine($"iter {iter}: {rows}x{cols} ok, smawk evals/(rows+cols) = {(double)smawkEvals / (rows + cols):F2}");
    }

    continue;

    long F(int i, int j)
    {
        // ReSharper disable once AccessToModifiedClosure
        evals++;
        return (a[i] - b[j]) * (a[i] - b[j]);
    }
}

Console.WriteLine("OK");
return 0;

static long[] Sorted(Random rng, int n)
{
    var x = new long[n];
    for (var i = 0; i < n; i++)
    {
        x[i] = rng.Next(0, 100_000);
    }

    Array.Sort(x);
    return x;
}
