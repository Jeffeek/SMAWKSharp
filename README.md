# SMAWKSharp

[![CI](https://github.com/Jeffeek/SMAWKSharp/actions/workflows/ci.yml/badge.svg)](https://github.com/Jeffeek/SMAWKSharp/actions/workflows/ci.yml)
[![Release](https://github.com/Jeffeek/SMAWKSharp/actions/workflows/release.yml/badge.svg)](https://github.com/Jeffeek/SMAWKSharp/actions/workflows/release.yml)
[![codecov](https://codecov.io/gh/Jeffeek/SMAWKSharp/branch/master/graph/badge.svg)](https://codecov.io/gh/Jeffeek/SMAWKSharp)

![SMAWKSharp overview: row minima of totally monotone matrices in O(rows + cols)](docs/assets/presentation.gif)

SMAWK row-minima search for .NET (Aggarwal, Klawe, Moran, Shor, Wilber 1987), plus a divide-and-conquer variant and Monge validators.

For an implicit `rows x cols` matrix that is totally monotone (for example Monge), SMAWK finds the leftmost minimum of every row in O(rows + cols) cell evaluations instead of O(rows * cols).

Targets net10.0 and net11.0. Native AOT compatible.

## Usage

```csharp
using SMAWKSharp;

long[] a = [1, 4, 9];
long[] b = [0, 3, 5, 10];

// Delegate overload: simplest, allocates the result array.
int[] argMin = Smawk.RowMinima(a.Length, b.Length, (i, j) => (a[i] - b[j]) * (a[i] - b[j]));
```

For hot paths implement `ISmawkMatrix<T>` as a `struct` so the JIT can inline `GetValue`:

```csharp
readonly struct Squared(long[] a, long[] b) : ISmawkMatrix<long>
{
    public long GetValue(int row, int col) => (a[row] - b[col]) * (a[row] - b[col]);
}

var result = new int[a.Length];
Smawk.RowMinima<long, Squared>(a.Length, b.Length, new Squared(a, b), result);
```

The pooled overload rents its scratch buffer from `ArrayPool`, so it does not allocate in steady state. To control the buffer yourself, pass a span of at least `Smawk.ScratchLength(rows, cols)` ints.

## API

| Type | Purpose |
|---|---|
| `Smawk.RowMinima` | O(rows + cols) evaluations; leftmost minimum per row |
| `DivideAndConquer.RowMinima` | O((rows + cols) log rows) evaluations, no scratch buffer |
| `Monge.IsMonge` | O(rows * cols) check of the Monge property (implies total monotonicity) |
| `Monge.IsTotallyMonotone` | O(rows² * cols²) direct check of total monotonicity, for tests and debugging |
| `ISmawkMatrix<T>` | Implicit matrix entry accessor |

## Requirements on the matrix

SMAWK requires a totally monotone matrix. If it is not totally monotone, the result is undefined and no exception is thrown. `DivideAndConquer` only needs the leftmost-minimum column to be non-decreasing with the row, which is weaker. Use the `Monge` validators in tests to check your cost function.

## Tests and tools

```
dotnet test -c Release --project tests/SMAWKSharp.Tests   # unit and property tests
dotnet run -c Release -f net11.0 --project tests/SMAWKSharp.StressTests
dotnet run -c Release -f net11.0 --project benchmarks/SMAWKSharp.Benchmarks
dotnet run -c Release -f net11.0 --project examples/SMAWKSharp.Examples
```

`tests/SMAWKSharp.AotSmoke` is published with native AOT in CI and must print `OK`.

## Design

See [docs/ARCHITECTURE.md](docs/ARCHITECTURE.md) for the algorithm steps, scratch layout and correctness strategy, and [docs/BENCHMARKS.md](docs/BENCHMARKS.md) for benchmark results and analysis.

## Roadmap

- Knuth optimization helper
- Concave least-weight subsequence
- Row maxima

## License

See [LICENSE](LICENSE).
