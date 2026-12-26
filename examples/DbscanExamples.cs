// DBSCAN clustering: density-connected clusters with eps neighbourhoods.
// A point is a core point when at least minPts points (including itself)
// lie within eps. Clusters grow from core points; points reached by no
// cluster are labelled noise (-1).
using System;
using System.Collections.Generic;

class DbscanExamples
{
    static double Dist((double X, double Y) a, (double X, double Y) b)
    {
        double dx = a.X - b.X, dy = a.Y - b.Y;
        return Math.Sqrt(dx * dx + dy * dy);
    }

    static List<int> Neighbours(List<(double X, double Y)> pts, int i, double eps)
    {
        var result = new List<int>();
        for (int j = 0; j < pts.Count; j++)
            if (Dist(pts[i], pts[j]) <= eps) result.Add(j);
        return result;
    }

    static int[] Dbscan(List<(double X, double Y)> pts, double eps, int minPts)
    {
        int n = pts.Count;
        var labels = new int[n];
        Array.Fill(labels, -2); // -2 = unvisited, -1 = noise
        int cluster = 0;

        for (int i = 0; i < n; i++)
        {
            if (labels[i] != -2) continue;
            var neighbours = Neighbours(pts, i, eps);
            if (neighbours.Count < minPts) { labels[i] = -1; continue; }

            labels[i] = cluster;
            var queue = new Queue<int>(neighbours);
            var queued = new HashSet<int>(neighbours);
            while (queue.Count > 0)
            {
                int j = queue.Dequeue();
                if (labels[j] == -1) labels[j] = cluster; // border point
                if (labels[j] != -2) continue;
                labels[j] = cluster;
                var jNeighbours = Neighbours(pts, j, eps);
                if (jNeighbours.Count >= minPts)
                    foreach (int k in jNeighbours)
                        if (queued.Add(k)) queue.Enqueue(k);
            }
            cluster++;
        }
        return labels;
    }

    static void Main()
    {
        var points = new List<(double X, double Y)>
        {
            (1.0, 1.0), (1.2, 1.1), (0.9, 1.3), (1.1, 0.8),   // cluster A
            (5.0, 5.0), (5.2, 5.1), (4.9, 5.3), (5.1, 4.8),   // cluster B
            (3.0, 3.0),                                        // noise
        };

        int[] labels = Dbscan(points, eps: 0.5, minPts: 3);
        for (int i = 0; i < points.Count; i++)
            Console.WriteLine($"({points[i].X:F1}, {points[i].Y:F1}) -> " +
                              (labels[i] == -1 ? "noise" : $"cluster {labels[i]}"));

        int clusters = new HashSet<int>(labels).Count - 1; // exclude noise label
        Console.WriteLine($"clusters found: {clusters}");
    }
}
