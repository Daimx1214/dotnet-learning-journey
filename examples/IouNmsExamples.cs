// Intersection over Union (IoU) and Non-Maximum Suppression (NMS):
// the two building blocks that turn raw detector output into final boxes.
// IoU measures how much two boxes overlap; NMS keeps the highest-scoring
// box in each overlapping cluster and discards the rest.

using System;
using System.Collections.Generic;
using System.Linq;

record Box(double X1, double Y1, double X2, double Y2, double Score, string Name)
{
    public double Area => Math.Max(0, X2 - X1) * Math.Max(0, Y2 - Y1);
}

class Program
{
    static double Iou(Box a, Box b)
    {
        double ix1 = Math.Max(a.X1, b.X1), iy1 = Math.Max(a.Y1, b.Y1);
        double ix2 = Math.Min(a.X2, b.X2), iy2 = Math.Min(a.Y2, b.Y2);
        double inter = Math.Max(0, ix2 - ix1) * Math.Max(0, iy2 - iy1);
        double union = a.Area + b.Area - inter;
        return union == 0 ? 0 : inter / union;
    }

    static List<Box> Nms(List<Box> boxes, double iouThreshold)
    {
        var kept = new List<Box>();
        // Highest score first: a kept box suppresses lower-scoring overlaps.
        foreach (var box in boxes.OrderByDescending(b => b.Score))
        {
            bool suppressed = kept.Any(k => Iou(k, box) > iouThreshold);
            Console.WriteLine(suppressed
                ? $"  {box.Name} (score {box.Score:F2}) suppressed"
                : $"  {box.Name} (score {box.Score:F2}) kept");
            if (!suppressed) kept.Add(box);
        }
        return kept;
    }

    static void Main()
    {
        var a = new Box(0, 0, 10, 10, 0.95, "A");
        var b = new Box(1, 1, 11, 11, 0.90, "B");   // heavily overlaps A
        var c = new Box(20, 20, 30, 30, 0.85, "C");
        var d = new Box(22, 22, 28, 28, 0.80, "D"); // nested inside C
        var e = new Box(50, 0, 60, 10, 0.70, "E");  // disjoint from all

        Console.WriteLine($"IoU(A,B) = {Iou(a, b):F4}  (81 / 119)");
        Console.WriteLine($"IoU(C,D) = {Iou(c, d):F4}  (nested box: 36 / 100)");
        Console.WriteLine($"IoU(A,E) = {Iou(a, e):F4}  (disjoint)");
        Console.WriteLine($"IoU(A,A) = {Iou(a, a):F4}  (identical)");

        Console.WriteLine("NMS with IoU threshold 0.50:");
        var kept = Nms(new List<Box> { a, b, c, d, e }, 0.50);
        Console.WriteLine($"Kept {kept.Count} of 5 boxes: " +
                          string.Join(", ", kept.Select(k => k.Name)));
        // B is suppressed by A (IoU 0.68 > 0.50). D survives despite being
        // inside C, because IoU(C,D) = 0.36 stays under the threshold --
        // NMS judges overlap relative to the union, not containment.
    }
}
