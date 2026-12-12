using System;
using System.Collections.Generic;

// QuadTreeExamples: a point quadtree over a square region.
// Each node holds up to Capacity points; when it overflows it splits
// into four quadrants (NW, NE, SW, SE) and redistributes its points.
// Range queries only visit quadrants that intersect the search box,
// which is what makes the structure useful for spatial lookups.
public class QuadTreeExamples
{
    private readonly struct Point
    {
        public double X { get; }
        public double Y { get; }
        public string Name { get; }

        public Point(double x, double y, string name)
        {
            X = x;
            Y = y;
            Name = name;
        }
    }

    private readonly struct Box
    {
        public double X { get; }      // left edge
        public double Y { get; }      // bottom edge
        public double Size { get; }   // width and height (square)

        public Box(double x, double y, double size)
        {
            X = x;
            Y = y;
            Size = size;
        }

        public bool Contains(Point p) =>
            p.X >= X && p.X < X + Size && p.Y >= Y && p.Y < Y + Size;

        public bool Intersects(Box other) =>
            other.X < X + Size && other.X + other.Size > X &&
            other.Y < Y + Size && other.Y + other.Size > Y;
    }

    private sealed class Node
    {
        private const int Capacity = 4;
        private readonly Box _box;
        private readonly List<Point> _points = new();
        private Node[]? _children; // NW, NE, SW, SE once split

        public Node(Box box) => _box = box;

        public bool Insert(Point p)
        {
            if (!_box.Contains(p)) return false;

            if (_children is null)
            {
                if (_points.Count < Capacity)
                {
                    _points.Add(p);
                    return true;
                }
                Split();
            }

            foreach (Node child in _children!)
            {
                if (child.Insert(p)) return true;
            }
            return false; // unreachable for a point inside this box
        }

        private void Split()
        {
            double half = _box.Size / 2.0;
            _children = new[]
            {
                new Node(new Box(_box.X, _box.Y + half, half)),        // NW
                new Node(new Box(_box.X + half, _box.Y + half, half)), // NE
                new Node(new Box(_box.X, _box.Y, half)),               // SW
                new Node(new Box(_box.X + half, _box.Y, half)),        // SE
            };
            foreach (Point p in _points)
            {
                foreach (Node child in _children)
                {
                    if (child.Insert(p)) break;
                }
            }
            _points.Clear();
        }

        public void Query(Box range, List<Point> found)
        {
            if (!_box.Intersects(range)) return;

            if (_children is null)
            {
                foreach (Point p in _points)
                {
                    if (range.Contains(p)) found.Add(p);
                }
                return;
            }

            foreach (Node child in _children)
            {
                child.Query(range, found);
            }
        }

        public int CountNodes()
        {
            if (_children is null) return 1;
            int total = 1;
            foreach (Node child in _children) total += child.CountNodes();
            return total;
        }
    }

    public static void Main()
    {
        // World is the 100x100 square from (0,0) to (100,100).
        var tree = new Node(new Box(0, 0, 100));

        var cities = new[]
        {
            new Point(10, 10, "A"),
            new Point(20, 80, "B"),
            new Point(80, 20, "C"),
            new Point(90, 90, "D"),
            new Point(15, 15, "E"),
            new Point(85, 85, "F"),
            new Point(12, 12, "G"),
            new Point(60, 60, "H"),
        };

        foreach (Point city in cities)
        {
            Console.WriteLine($"Insert {city.Name} ({city.X},{city.Y}): {tree.Insert(city)}");
        }

        // A point outside the world is rejected.
        Console.WriteLine($"Insert Z (150,150): {tree.Insert(new Point(150, 150, "Z"))}");

        Console.WriteLine($"Total nodes: {tree.CountNodes()}");

        // South-west quadrant box [0,50) x [0,50): A, E, G.
        var found = new List<Point>();
        tree.Query(new Box(0, 0, 50), found);
        found.Sort((a, b) => string.Compare(a.Name, b.Name, StringComparison.Ordinal));
        Console.WriteLine($"SW quadrant [0,50)x[0,50): {found.Count} points");
        foreach (Point p in found) Console.WriteLine($"  {p.Name} ({p.X},{p.Y})");

        // North-east box [50,100) x [50,100): D, F, H.
        found.Clear();
        tree.Query(new Box(50, 50, 50), found);
        found.Sort((a, b) => string.Compare(a.Name, b.Name, StringComparison.Ordinal));
        Console.WriteLine($"NE quadrant [50,100)x[50,100): {found.Count} points");
        foreach (Point p in found) Console.WriteLine($"  {p.Name} ({p.X},{p.Y})");

        // Small box around (10,10): [5,20) x [5,20) holds A, E, G.
        found.Clear();
        tree.Query(new Box(5, 5, 15), found);
        Console.WriteLine($"Small box [5,20)x[5,20): {found.Count} points");

        // Empty region: nothing sits in [30,45) x [30,45).
        found.Clear();
        tree.Query(new Box(30, 30, 15), found);
        Console.WriteLine($"Empty box [30,45)x[30,45): {found.Count} points");
    }
}
