# SMAWKSharp

SMAWK algorithm for .NET: finds the leftmost minimum of every row of a totally monotone matrix in O(rows + cols) evaluations.

```csharp
int[] cols = Smawk.RowMinima(rows: 4, cols: 5, (i, j) => (i - j) * (i - j));
```
