using SMAWKSharp;

// Assign each sorted point to its nearest sorted centre. Squared distance between sorted sequences is Monge,
// so SMAWK finds every assignment in O(points + centres) distance evaluations.
double[] points = [0.5, 1.2, 3.8, 4.1, 7.7, 9.0];
double[] centres = [1.0, 4.0, 8.0];

var assignments = Smawk.RowMinima(points.Length, centres.Length, (i, j) => (points[i] - centres[j]) * (points[i] - centres[j]));

for (var i = 0; i < points.Length; i++)
{
    Console.WriteLine($"point {points[i]} -> centre {centres[assignments[i]]}");
}

// Validate the Monge property before trusting a custom cost function.
var isMonge = Monge.IsMonge(points.Length, centres.Length, (i, j) => (points[i] - centres[j]) * (points[i] - centres[j]));
Console.WriteLine($"Monge: {isMonge}");
