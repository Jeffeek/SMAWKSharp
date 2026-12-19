# Benchmarks

Measured with BenchmarkDotNet v0.15.8 (DefaultJob) on Windows 11 (10.0.26100.6584/24H2), AMD Ryzen 9 9950X 4.30GHz (32 logical, 16 physical cores), .NET SDK 11.0.100, .NET 10.0.15 (10.0.1526.53008, X64 RyuJIT x86-64-v4).

Source: `benchmarks/SMAWKSharp.Benchmarks`. Run all benchmarks with:

```
dotnet run -c Release -f net10.0 --project benchmarks/SMAWKSharp.Benchmarks -- --filter '*'
```

Reports are written to `benchmarks/SMAWKSharp.Benchmarks/BenchmarkDotNet.Artifacts/results`. Numbers are from one machine; treat them as relative, not absolute. `Ratio` is relative to the `BruteForce` baseline at the same N, and `-` in `Allocated` means 0 B.

## Row minima

An N x N totally monotone matrix given implicitly by `(a[i] - b[j])^2` for sorted random arrays `a` and `b` (seed 42, values in [0, 1,000,000)). Each method writes the leftmost minimum column of every row:

- `BruteForce`: scans every row, O(N^2). Baseline.
- `DivideAndConquerStruct`: divide-and-conquer row minima, O(N log N), no scratch memory.
- `SmawkStructPooled`: SMAWK through the struct-matrix API, renting the scratch buffer from `ArrayPool`.
- `SmawkStructCallerScratch`: SMAWK with a caller-owned scratch buffer.
- `SmawkDelegate`: SMAWK through the `Func<int, int, T>` overload.

| Method                 | N     | Mean            | Ratio | Allocated |
|------------------------|-------|----------------:|------:|----------:|
| BruteForce             | 100   |      4,360.9 ns |  1.00 |         - |
| DivideAndConquerStruct | 100   |        622.6 ns |  0.14 |         - |
| SmawkStructPooled      | 100   |        625.5 ns |  0.14 |         - |
| SmawkStructCallerScratch | 100 |        603.7 ns |  0.14 |         - |
| SmawkDelegate          | 100   |      1,102.2 ns |  0.25 |     488 B |
| BruteForce             | 1000  |    372,665.8 ns |  1.00 |         - |
| DivideAndConquerStruct | 1000  |      7,816.5 ns |  0.02 |         - |
| SmawkStructPooled      | 1000  |      6,464.6 ns |  0.02 |         - |
| SmawkStructCallerScratch | 1000 |      6,130.9 ns |  0.02 |         - |
| SmawkDelegate          | 1000  |     11,532.0 ns |  0.03 |   4,088 B |
| BruteForce             | 10000 | 29,715,676.2 ns |  1.00 |         - |
| DivideAndConquerStruct | 10000 |    120,537.7 ns | 0.004 |         - |
| SmawkStructPooled      | 10000 |     70,247.8 ns | 0.002 |         - |
| SmawkStructCallerScratch | 10000 |     66,305.0 ns | 0.002 |         - |
| SmawkDelegate          | 10000 |    128,908.2 ns | 0.004 |  40,088 B |

### What the numbers show

- **Scaling.** For a 10x increase in N, SMAWK grows by about 10.3x (100 to 1,000) and 10.9x (1,000 to 10,000), close to linear. Divide-and-conquer grows faster (12.6x and 15.4x, consistent with N log N). Brute force grows by about 80 to 85x per 10x, close to quadratic.
- **Speedup against brute force.** At N = 10,000, `SmawkStructPooled` is 423x faster (70.2 µs vs 29.7 ms), `SmawkStructCallerScratch` 448x, and `DivideAndConquerStruct` 247x. At N = 1,000 the gap is already 58x for `SmawkStructPooled`.
- **SMAWK vs divide-and-conquer.** They tie at N = 100 (622.6 vs 625.5 ns). SMAWK is 1.21x faster at N = 1,000 and 1.72x faster at N = 10,000, and the gap widens with size.
- **Scratch buffer.** Passing a caller-owned scratch buffer saves 3.5% at N = 100, 5.2% at N = 1,000 and 5.6% at N = 10,000. Both struct overloads allocate 0 B in steady state; the pooled overload rents its buffer from `ArrayPool` and returns it after each call.
- **Delegate API.** It costs 1.76x to 1.84x the struct API and allocates the result array (488 B at N = 100, 4,088 B at N = 1,000, 40,088 B at N = 10,000). Use the struct matrix on hot paths.

## Optimal 1D k-means

Layered dynamic programming for 1D k-means with K = 8 on N sorted random points in [0, 1000) (seed 7). Each layer is one SMAWK row-minima call on a Monge cost matrix (infeasible cells are +Infinity). The setup step runs both methods and throws if their costs differ.

| Method      | N    | Mean         | Ratio | Allocated |
|-------------|------|-------------:|------:|----------:|
| BruteForce  | 1000 |  3,025.45 µs |  1.00 |         - |
| SmawkLayers | 1000 |     84.33 µs |  0.03 |         - |
| BruteForce  | 5000 | 70,515.70 µs |  1.00 |         - |
| SmawkLayers | 5000 |    909.10 µs |  0.01 |         - |

### What the numbers show

- **Speedup.** Brute force is O(K n^2) and SMAWK is O(K n): SMAWK is 35.9x faster at N = 1,000 (84.3 µs vs 3.03 ms) and 77.6x faster at N = 5,000 (909 µs vs 70.5 ms).
- **Scaling.** Going from N = 1,000 to N = 5,000 (5x), brute force grows 23.3x (quadratic) and SMAWK grows 10.8x (close to linear; slightly above 5x because of cache effects).
- **Allocations.** Both methods allocate 0 B in steady state.
