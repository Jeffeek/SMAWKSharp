using BenchmarkDotNet.Attributes;

namespace SMAWKSharp.Benchmarks;

// ReSharper disable once MemberCanBeInternal
public readonly struct SquaredMatrix(IReadOnlyList<long> rowValues, IReadOnlyList<long> colValues) : ISmawkMatrix<long>
{
    public long GetValue(int row, int col) => (rowValues[row] - colValues[col]) * (rowValues[row] - colValues[col]);
}

[MemoryDiagnoser]
// ReSharper disable once ClassCanBeSealed.Global
public class RowMinimaBenchmarks
{
    private long[] _rowValues = [];
    private long[] _colValues = [];
    private int[] _result = [];
    private int[]? _scratch;

    [Params(100, 1_000, 10_000)]
    // ReSharper disable once UnusedAutoPropertyAccessor.Global
    public int N { get; set; }

    [GlobalSetup]
    public void Setup()
    {
        var rng = new Random(42);
        _rowValues = new long[N];
        _colValues = new long[N];
        for (var i = 0; i < N; i++)
        {
            _rowValues[i] = rng.Next(0, 1_000_000);
            _colValues[i] = rng.Next(0, 1_000_000);
        }

        Array.Sort(_rowValues);
        Array.Sort(_colValues);
        _result = new int[N];
    }

    [Benchmark(Baseline = true)]
    public int[] BruteForce()
    {
        var m = new SquaredMatrix(_rowValues, _colValues);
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
        DivideAndConquer.RowMinima<long, SquaredMatrix>(N, N, new SquaredMatrix(_rowValues, _colValues), _result);
        return _result;
    }

    [Benchmark]
    public int[] SmawkStructPooled()
    {
        Smawk.RowMinima<long, SquaredMatrix>(N, N, new SquaredMatrix(_rowValues, _colValues), _result);
        return _result;
    }

    [Benchmark]
    public int[] SmawkStructCallerScratch()
    {
        _scratch ??= new int[Smawk.ScratchLength(N, N)];
        Smawk.RowMinima<long, SquaredMatrix>(N, N, new SquaredMatrix(_rowValues, _colValues), _result, _scratch);
        return _result;
    }

    [Benchmark]
    public int[] SmawkDelegate() => Smawk.RowMinima(N, N, (i, j) => (_rowValues[i] - _colValues[j]) * (_rowValues[i] - _colValues[j]));
}
