using BenchmarkDotNet.Attributes;

namespace SMAWKSharp.Benchmarks;

// Layer j: next[i] = min over p < i of prev[p] + cost(p, i), where cost(p, i) is the within-cluster sum of squares of
// sorted points [p, i). That matrix is Monge (infeasible cells are +Infinity), so each layer is one SMAWK row-minima call.
// ReSharper disable once MemberCanBeInternal
public readonly struct KMeansLayer(IReadOnlyList<double> prev, IReadOnlyList<double> sum, IReadOnlyList<double> sumSq) : ISmawkMatrix<double>
{
    public double GetValue(int row, int col)
    {
        if (col >= row)
        {
            return double.PositiveInfinity;
        }

        var n = row - col;
        var s = sum[row] - sum[col];
        return prev[col] + (sumSq[row] - sumSq[col]) - s * s / n;
    }
}

[MemoryDiagnoser]
// ReSharper disable once ClassCanBeSealed.Global
public class KMeansBenchmarks
{
    private double[] _sum = [];
    private double[] _sumSq = [];
    private double[] _first = [];
    private double[] _prev = [];
    private double[] _next = [];
    private int[] _arg = [];
    private int[]? _scratch;

    [Params(1_000, 5_000)]
    public int N { get; set; }

    [Params(8)]
    public int K { get; set; }

    [GlobalSetup]
    public void Setup()
    {
        var rng = new Random(7);
        var x = new double[N];
        for (var i = 0; i < N; i++)
        {
            x[i] = rng.NextDouble() * 1000;
        }

        Array.Sort(x);
        _sum = new double[N + 1];
        _sumSq = new double[N + 1];
        for (var i = 0; i < N; i++)
        {
            _sum[i + 1] = _sum[i] + x[i];
            _sumSq[i + 1] = _sumSq[i] + x[i] * x[i];
        }

        _first = new double[N + 1];
        for (var i = 1; i <= N; i++)
        {
            _first[i] = Cost(0, i);
        }

        _first[0] = double.PositiveInfinity;
        _prev = new double[N + 1];
        _next = new double[N + 1];
        _arg = new int[N + 1];

        var expected = BruteForce();
        var actual = Smawk();
        if (Math.Abs(expected - actual) > 1e-6 * Math.Max(1, Math.Abs(expected)))
        {
            throw new InvalidOperationException($"Mismatch: brute force {expected}, SMAWK {actual}");
        }
    }

    private double Cost(int p, int i)
    {
        var s = _sum[i] - _sum[p];
        return _sumSq[i] - _sumSq[p] - s * s / (i - p);
    }

    [Benchmark(Baseline = true)]
    public double BruteForce()
    {
        Array.Copy(_first, _prev, N + 1);
        for (var layer = 2; layer <= K; layer++)
        {
            _next[0] = double.PositiveInfinity;
            for (var i = 1; i <= N; i++)
            {
                var best = double.PositiveInfinity;
                for (var p = 0; p < i; p++)
                {
                    var v = _prev[p] + Cost(p, i);
                    if (v < best)
                    {
                        best = v;
                    }
                }

                _next[i] = best;
            }

            (_prev, _next) = (_next, _prev);
        }

        return _prev[N];
    }

    [Benchmark]
    public double Smawk()
    {
        Array.Copy(_first, _prev, N + 1);
        _scratch ??= new int[SMAWKSharp.Smawk.ScratchLength(N + 1, N + 1)];
        for (var layer = 2; layer <= K; layer++)
        {
            SMAWKSharp.Smawk.RowMinima<double, KMeansLayer>(N + 1, N + 1, new KMeansLayer(_prev, _sum, _sumSq), _arg, _scratch);
            var m = new KMeansLayer(_prev, _sum, _sumSq);
            for (var i = 0; i <= N; i++)
            {
                _next[i] = m.GetValue(i, _arg[i]);
            }

            (_prev, _next) = (_next, _prev);
        }

        return _prev[N];
    }
}
