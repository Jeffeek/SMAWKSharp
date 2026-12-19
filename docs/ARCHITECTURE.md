# Architecture

## Layout

| Path | Contents |
|---|---|
| `src/SMAWKSharp` | The library: `Smawk`, `DivideAndConquer`, `Monge`, `ISmawkMatrix<T>`, and internal `DelegateMatrix<T>` |
| `tests/SMAWKSharp.Tests` | Unit tests and an FsCheck property test, checked against a brute-force oracle |
| `tests/SMAWKSharp.StressTests` | Console app: large random Monge matrices against brute force |
| `tests/SMAWKSharp.AotSmoke` | Native AOT publish check; prints `OK` |
| `benchmarks/SMAWKSharp.Benchmarks` | BenchmarkDotNet comparisons |
| `examples/SMAWKSharp.Examples` | Runnable example: nearest-centre assignment via SMAWK |

## Matrix abstraction

Matrices are implicit: `ISmawkMatrix<T>.GetValue(row, col)`. The core algorithms are generic over `TMatrix : struct, ISmawkMatrix<T>`, so the JIT specialises each instantiation and can inline `GetValue`. The `Func<int, int, T>` overloads wrap the delegate in `DelegateMatrix<T>` and call the same code, trading speed for convenience.

## SMAWK (`Smawk.cs`)

`Solve` works on rows `rowStart + k * rowStep` and a list of candidate columns:

1. **REDUCE**: a stack-based pass drops columns that cannot be the minimum of any row, leaving at most `rowCount` columns.
2. **Recurse** on every second row with the reduced column list.
3. **INTERPOLATE**: each remaining row scans only the columns between the minima of its neighbouring solved rows.

Rows are described by start and step, so no row arrays are allocated.

### Scratch memory

One `int` buffer of `cols + 2 * rows` holds the initial column list followed by the reduced lists of each recursion level. At each level the kept list holds at most `min(cols, rowCount)` columns and `rowCount` halves, so the lists sum to less than `2 * rows`; with the initial `cols` list, this size suffices. The pooled overload rents the buffer from `ArrayPool<int>.Shared`; the caller-scratch overload never allocates. `Smawk.ScratchLength` gives the required size.

## Divide and conquer (`DivideAndConquer.cs`)

Solves the middle row by a scan, then recurses on the upper and lower halves with the column range narrowed by that result. It needs no scratch buffer. It is valid whenever the leftmost-minimum column is non-decreasing with the row, which is weaker than the total monotonicity SMAWK assumes, so it accepts every input SMAWK does. It costs O((rows + cols) log rows) evaluations.

## Monge validators (`Monge.cs`)

`IsMonge` checks every adjacent 2x2 minor in O(rows * cols). `IsTotallyMonotone` checks every 2x2 submatrix in O(rows² * cols²), so it is only practical on small matrices. Both are for tests and debugging, not production paths.

## Correctness strategy

- Unit tests and a property test compare both algorithms against brute force.
- The stress project repeats that on matrices up to 1500 x 1500; CI runs it on every CI run and weekly with a random seed (`fuzz.yml`).
- The AOT smoke test guards against trimming and AOT-unsafe constructs.
