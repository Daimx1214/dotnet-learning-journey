# Intersection over Union (IoU)

Intersection over Union measures how much two regions overlap relative to their combined area. In object detection it is the standard way to compare a predicted bounding box with a ground-truth box: IoU is the area of overlap divided by the area of the union. The score ranges from 0 (no overlap at all) to 1 (the boxes are identical), and a detection is usually counted as correct when its IoU with a ground-truth box meets or exceeds a threshold such as 0.5.

## How It Works

- Each box is described by its corners: (x1, y1) top-left and (x2, y2) bottom-right.
- The intersection rectangle starts at (max of the x1s, max of the y1s) and ends at (min of the x2s, min of the y2s).
- If the intersection width or height is negative, the boxes do not overlap and the intersection area is 0.
- Union area = area of box A + area of box B - intersection area (the overlap would otherwise be counted twice).
- IoU = intersection area / union area.
- IoU is scale-invariant: doubling both boxes leaves the score unchanged, which makes it a fair metric for small and large objects alike.
- IoU is used in evaluation (matching predictions to ground truth), in non-maximum suppression (removing duplicates), and in anchor matching during training.

## Worked Example

Box A = (0, 0, 10, 10) and box B = (5, 5, 15, 15):

- Area of A = 10 x 10 = 100. Area of B = 10 x 10 = 100.
- Intersection corners: (max(0,5), max(0,5)) = (5, 5) to (min(10,15), min(10,15)) = (10, 10).
- Intersection width = 10 - 5 = 5, height = 10 - 5 = 5, so intersection area = 25.
- Union area = 100 + 100 - 25 = 175.
- IoU = 25 / 175 = 0.142857..., about 0.143.
- At the common 0.5 threshold this prediction would NOT count as a correct detection, even though the boxes visibly overlap.

## Code Sketch

```csharp
static double IoU(double[] a, double[] b) // each: x1, y1, x2, y2
{
    double x1 = Math.Max(a[0], b[0]);
    double y1 = Math.Max(a[1], b[1]);
    double x2 = Math.Min(a[2], b[2]);
    double y2 = Math.Min(a[3], b[3]);

    double inter = Math.Max(0, x2 - x1) * Math.Max(0, y2 - y1);
    double areaA = (a[2] - a[0]) * (a[3] - a[1]);
    double areaB = (b[2] - b[0]) * (b[3] - b[1]);
    return inter / (areaA + areaB - inter);
}

Console.WriteLine(IoU(new[]{0.0,0,10,10}, new[]{5.0,5,15,15})); // 0.142857...
```

- A stricter variant, generalized IoU (GIoU), also penalizes the empty space in the smallest enclosing box, giving a useful gradient even when boxes do not overlap.
- In COCO-style evaluation, average precision is averaged over IoU thresholds from 0.5 to 0.95 in steps of 0.05, rewarding tighter boxes.
- For segmentation masks the same ratio is computed over pixel sets instead of rectangles.

- When boxes are stored as center-plus-size instead of corners, convert to corners before applying the formula.

## Key Takeaways

- IoU = overlap area divided by union area, always between 0 and 1.
- Clamp intersection width and height at zero to handle non-overlapping boxes.
- A threshold (often 0.5) turns the continuous score into a correct/incorrect decision.
- The same formula powers evaluation, duplicate removal, and training-time matching.
