using SMAWKSharp;

// Usage: dotnet run -c Release -f net11.0 [iterations] [seed]
var iterations = args.Length > 0 ? int.Parse(args[0], System.Globalization.CultureInfo.InvariantCulture) : 200;
var seed = args.Length > 1 ? int.Parse(args[1], System.Globalization.CultureInfo.InvariantCulture) : 12345;
var rng = new Random(seed);

for (var iter = 0; iter < iterations; iter++)
{
    var rows = rng.Next(1, 1500);
    var cols = rng.Next(1, 1500);
    var a = Sorted(rng, rows);
    var b = Sorted(rng, cols);
    var evaluations = 0L;

    var smawkResult = Smawk.RowMinima(rows, cols, Cost);
    var smawkEvaluations = evaluations;
    var divideAndConquer = DivideAndConquer.RowMinima(rows, cols, Cost);

    for (var i = 0; i < rows; i++)
    {
        var best = 0;
        for (var j = 1; j < cols; j++)
        {
            if (Cost(i, j) < Cost(i, best))
            {
                best = j;
            }
        }

        if (smawkResult[i] != best || divideAndConquer[i] != best)
        {
            Console.Error.WriteLine($"FAIL seed={seed} iter={iter} {rows}x{cols} row={i} expected={best} smawk={smawkResult[i]} divideAndConquer={divideAndConquer[i]}");
            return 1;
        }
    }

    if (iter % 50 == 0)
    {
        Console.WriteLine($"iter {iter}: {rows}x{cols} ok, smawk evals/(rows+cols) = {(double)smawkEvaluations / (rows + cols):F2}");
    }

    continue;

    long Cost(int i, int j)
    {
        // ReSharper disable once AccessToModifiedClosure
        evaluations++;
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
