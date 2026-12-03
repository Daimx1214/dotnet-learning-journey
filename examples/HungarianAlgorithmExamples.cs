// HungarianAlgorithmExamples.cs
// Hungarian algorithm (O(n^3), Kuhn-Munkres) for the assignment problem:
// assign each row to a distinct column so the total cost is minimal.
//
// Cost matrix (rows = workers, columns = jobs):
//   { 4, 1, 3 }
//   { 2, 0, 5 }
//   { 3, 2, 2 }
//
// Hand-verified optimum: enumerate all 6 permutations (rows -> columns)
//   0,1,2 = 4 + 0 + 2 = 6
//   0,2,1 = 4 + 5 + 2 = 11
//   1,0,2 = 1 + 2 + 2 = 5   <-- minimum
//   1,2,0 = 1 + 5 + 3 = 9
//   2,0,1 = 3 + 2 + 2 = 7
//   2,1,0 = 3 + 0 + 3 = 6
// Minimum total cost is 5: row0 -> col1 (1), row1 -> col0 (2), row2 -> col2 (2).

using System;

int[,] cost =
{
    { 4, 1, 3 },
    { 2, 0, 5 },
    { 3, 2, 2 },
};

int n = cost.GetLength(0);

// 1-indexed potentials: u = row potentials, v = column potentials,
// p[j] = row assigned to column j, way[j] = previous column on the path.
double[] u = new double[n + 1];
double[] v = new double[n + 1];
int[] p = new int[n + 1];
int[] way = new int[n + 1];

for (int i = 1; i <= n; i++)
{
    p[0] = i;
    int j0 = 0;
    double[] minv = new double[n + 1];
    bool[] used = new bool[n + 1];
    Array.Fill(minv, double.PositiveInfinity);

    do
    {
        used[j0] = true;
        int i0 = p[j0];
        double delta = double.PositiveInfinity;
        int j1 = 0;

        for (int j = 1; j <= n; j++)
        {
            if (used[j])
            {
                continue;
            }

            double cur = cost[i0 - 1, j - 1] - u[i0] - v[j];
            if (cur < minv[j])
            {
                minv[j] = cur;
                way[j] = j0;
            }

            if (minv[j] < delta)
            {
                delta = minv[j];
                j1 = j;
            }
        }

        for (int j = 0; j <= n; j++)
        {
            if (used[j])
            {
                u[p[j]] += delta;
                v[j] -= delta;
            }
            else
            {
                minv[j] -= delta;
            }
        }

        j0 = j1;
    }
    while (p[j0] != 0);

    // Augment the matching along the found path.
    do
    {
        int j1 = way[j0];
        p[j0] = p[j1];
        j0 = j1;
    }
    while (j0 != 0);
}

// p[j] = row assigned to column j; invert to row -> column.
int[] assignment = new int[n];
for (int j = 1; j <= n; j++)
{
    assignment[p[j] - 1] = j - 1;
}

int total = 0;
for (int i = 0; i < n; i++)
{
    int c = cost[i, assignment[i]];
    total += c;
    Console.WriteLine($"Row {i} -> Column {assignment[i]} (cost {c})");
}

Console.WriteLine($"Total cost: {total}");
