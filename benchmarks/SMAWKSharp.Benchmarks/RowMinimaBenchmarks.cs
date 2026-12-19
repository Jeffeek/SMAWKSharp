using BenchmarkDotNet.Attributes;

namespace SMAWKSharp.Benchmarks;

// ReSharper disable once MemberCanBeInternal
public readonly struct SquaredMatrix(IReadOnlyList<long> a, IReadOnlyList<long> b) : ISmawkMatrix<long>
{
    public long GetValue(int row, int col) => (a[row] - b[col]) * (a[row] - b[col]);
}

[MemoryDiagnoser]
// ReSharper disable once ClassCanBeSealed.Global
public class RowMinimaBenchmarks
{
    private long[] _a = [];
    private long[] _b = [];
    private int[] _result = [];
    private int[]? _scratch;

    [Params(100, 1_000, 10_000)]
    // ReSharper disable once UnusedAutoPropertyAccessor.Global
    public int N { get; set; }

    [GlobalSetup]
    public void Setup()
    {
        var rng = new Random(42);
        _a = new long[N];
        _b = new long[N];
        for (var i = 0; i < N; i++)
        {
            _a[i] = rng.Next(0, 1_000_000);
            _b[i] = rng.Next(0, 1_000_000);
        }

        Array.Sort(_a);
        Array.Sort(_b);
        _result = new int[N];
    }

    [Benchmark(Baseline = true)]
    public int[] BruteForce()
    {
        var m = new SquaredMatrix(_a, _b);
        for (var i = 0; i < N; i++)
        {
            var best = 0;
            var bestValue = m.GetValue(i, 0);
            for (var j = 1; j < N; j++)
            {
                var v = m.GetValue(i, j);
                if (v >= bestValue)
                {
                    continue;
                }

                bestValue = v;
                best = j;
            }

            _result[i] = best;
        }

        return _result;
    }

    [Benchmark]
    public int[] DivideAndConquerStruct()
    {
        DivideAndConquer.RowMinima<long, SquaredMatrix>(N, N, new SquaredMatrix(_a, _b), _result);
        return _result;
    }

    [Benchmark]
    public int[] SmawkStruct()
    {
        Smawk.RowMinima<long, SquaredMatrix>(N, N, new SquaredMatrix(_a, _b), _result);
        return _result;
    }

    [Benchmark]
    public int[] SmawkStructScratch()
    {
        _scratch ??= new int[Smawk.ScratchLength(N, N)];
        Smawk.RowMinima<long, SquaredMatrix>(N, N, new SquaredMatrix(_a, _b), _result, _scratch);
        return _result;
    }

    [Benchmark]
    public int[] SmawkDelegate() => Smawk.RowMinima(N, N, (i, j) => (_a[i] - _b[j]) * (_a[i] - _b[j]));
}
