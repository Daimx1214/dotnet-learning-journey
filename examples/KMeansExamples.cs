// KMeansExamples.cs
// K-means clustering (Lloyd's algorithm): group points around k
// centroids by repeating two steps until nothing moves:
//   1. Assign each point to its nearest centroid (Euclidean distance).
//   2. Move each centroid to the mean of the points assigned to it.
// Each step can only lower the total within-cluster squared distance,
// so the loop always converges - though possibly to a local optimum,
// which is why the choice of starting centroids matters.
// Single file, no external packages. Deterministic: fixed data and
// fixed starting centroids, no randomness.

using System;
using System.Collections.Generic;

static double DistanceSquared((double X, double Y) a, (double X, double Y) b)
{
    double dx = a.X - b.X, dy = a.Y - b.Y;
    return dx * dx + dy * dy;
}

static (int[] Assignment, (double X, double Y)[] Centroids, int Iterations)
    KMeans((double X, double Y)[] points, (double X, double Y)[] centroids)
{
    int k = centroids.Length;
    var assignment = new int[points.Length];
    int iterations = 0;

    while (true)
    {
        iterations++;
        bool changed = false;

        // Step 1: assign each point to the nearest centroid.
        for (int i = 0; i < points.Length; i++)
        {
            int best = 0;
            for (int c = 1; c < k; c++)
                if (DistanceSquared(points[i], centroids[c]) <
                    DistanceSquared(points[i], centroids[best]))
                    best = c;
            if (assignment[i] != best || iterations == 1)
                changed = changed || assignment[i] != best;
            assignment[i] = best;
        }

        // Step 2: move each centroid to the mean of its points.
        var sums = new (double X, double Y)[k];
        var counts = new int[k];
        for (int i = 0; i < points.Length; i++)
        {
            sums[assignment[i]].X += points[i].X;
            sums[assignment[i]].Y += points[i].Y;
            counts[assignment[i]]++;
        }
        for (int c = 0; c < k; c++)
            if (counts[c] > 0)
                centroids[c] = (sums[c].X / counts[c], sums[c].Y / counts[c]);

        if (!changed && iterations > 1)
            break;
    }

    return (assignment, centroids, iterations);
}

static double Inertia((double X, double Y)[] points, int[] assignment,
                      (double X, double Y)[] centroids)
{
    double total = 0;
    for (int i = 0; i < points.Length; i++)
        total += DistanceSquared(points[i], centroids[assignment[i]]);
    return total;
}

// ---- Demo ---------------------------------------------------------------

var points = new (double X, double Y)[]
{
    (1.0, 1.0), (1.5, 2.0), (3.0, 4.0), (5.0, 7.0),
    (3.5, 5.0), (4.5, 5.0), (3.5, 4.5),
};
var start = new (double X, double Y)[] { (1.0, 1.0), (5.0, 7.0) };

var (assignment, centroids, iterations) = KMeans(points, start);

Console.WriteLine($"Converged in {iterations} iterations");
for (int c = 0; c < centroids.Length; c++)
{
    var members = new List<string>();
    for (int i = 0; i < points.Length; i++)
        if (assignment[i] == c)
            members.Add($"({points[i].X}, {points[i].Y})");
    Console.WriteLine(
        $"Cluster {c}: centroid ({centroids[c].X:F3}, {centroids[c].Y:F3}), " +
        $"points {string.Join(" ", members)}");
}
Console.WriteLine($"Inertia (within-cluster squared distance): " +
                  $"{Inertia(points, assignment, centroids):F4}");
