using BenchmarkDotNet.Attributes;

namespace SMAWKSharp.Benchmarks;

// Layer j: next[i] = min over p < i of prevLayer[p] + cost(p, i), where cost(p, i) is the within-cluster sum of squares of
// sorted points [p, i). That matrix is Monge (infeasible cells are +Infinity), so each layer is one SMAWK row-minima call.
// ReSharper disable once MemberCanBeInternal
public readonly struct KMeansLayer(IReadOnlyList<double> prevLayer, IReadOnlyList<double> prefixSum, IReadOnlyList<double> prefixSumSq) : ISmawkMatrix<double>
{
    public double GetValue(int row, int col)
    {
        if (col >= row)
        {
            return double.PositiveInfinity;
        }

        var count = row - col;
        var clusterSum = prefixSum[row] - prefixSum[col];
        return prevLayer[col] + (prefixSumSq[row] - prefixSumSq[col]) - clusterSum * clusterSum / count;
    }
}

[MemoryDiagnoser]
// ReSharper disable once ClassCanBeSealed.Global
public class KMeansBenchmarks
{
    private double[] _prefixSum = [];
    private double[] _prefixSumSq = [];
    private double[] _baseLayer = [];
    private double[] _prevLayer = [];
    private double[] _nextLayer = [];
    private int[] _argMin = [];
    private int[]? _scratch;

    [Params(1_000, 5_000)]
    public int N { get; set; }

    [Params(8)]
    public int K { get; set; }

    [GlobalSetup]
    public void Setup()
    {
        var rng = new Random(7);
        var points = new double[N];
        for (var i = 0; i < N; i++)
        {
            points[i] = rng.NextDouble() * 1000;
        }

        Array.Sort(points);
        _prefixSum = new double[N + 1];
        _prefixSumSq = new double[N + 1];
        for (var i = 0; i < N; i++)
        {
            _prefixSum[i + 1] = _prefixSum[i] + points[i];
            _prefixSumSq[i + 1] = _prefixSumSq[i] + points[i] * points[i];
        }

        // One cluster: cost(0, i) for i in [1, N].
        _baseLayer = new double[N + 1];
        for (var i = 1; i <= N; i++)
        {
            _baseLayer[i] = Cost(0, i);
        }

        _baseLayer[0] = double.PositiveInfinity;
        _prevLayer = new double[N + 1];
        _nextLayer = new double[N + 1];
        _argMin = new int[N + 1];

        var expected = BruteForce();
        var actual = SmawkLayers();
        if (Math.Abs(expected - actual) > 1e-6 * Math.Max(1, Math.Abs(expected)))
        {
            throw new InvalidOperationException($"Mismatch: brute force {expected}, SMAWK {actual}");
        }
    }

    private double Cost(int p, int i)
    {
        var clusterSum = _prefixSum[i] - _prefixSum[p];
        return _prefixSumSq[i] - _prefixSumSq[p] - clusterSum * clusterSum / (i - p);
    }

    [Benchmark(Baseline = true)]
    public double BruteForce()
    {
        Array.Copy(_baseLayer, _prevLayer, N + 1);
        for (var layer = 2; layer <= K; layer++)
        {
            _nextLayer[0] = double.PositiveInfinity;
            for (var i = 1; i <= N; i++)
            {
                var best = double.PositiveInfinity;
                for (var p = 0; p < i; p++)
                {
                    var v = _prevLayer[p] + Cost(p, i);
                    if (v < best)
                    {
                        best = v;
                    }
                }

                _nextLayer[i] = best;
            }

            (_prevLayer, _nextLayer) = (_nextLayer, _prevLayer);
        }

        return _prevLayer[N];
    }

    [Benchmark]
    public double SmawkLayers()
    {
        Array.Copy(_baseLayer, _prevLayer, N + 1);
        _scratch ??= new int[Smawk.ScratchLength(N + 1, N + 1)];
        for (var layer = 2; layer <= K; layer++)
        {
            Smawk.RowMinima<double, KMeansLayer>(N + 1, N + 1, new KMeansLayer(_prevLayer, _prefixSum, _prefixSumSq), _argMin, _scratch);
            var layerMatrix = new KMeansLayer(_prevLayer, _prefixSum, _prefixSumSq);
            for (var i = 0; i <= N; i++)
            {
                _nextLayer[i] = layerMatrix.GetValue(i, _argMin[i]);
            }

            (_prevLayer, _nextLayer) = (_nextLayer, _prevLayer);
        }

        return _prevLayer[N];
    }
}
