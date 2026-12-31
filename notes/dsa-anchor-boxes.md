# Anchor Boxes

Anchor boxes (also called priors or default boxes) are a set of pre-defined reference rectangles tiled across an image at every position of a feature map. Instead of predicting a box from scratch, the detector predicts small adjustments — offsets in position and log-scale changes in size — relative to each anchor, plus a class score. Because anchors come in several scales and aspect ratios, at least one of them is already close to any real object, which makes the regression problem much easier to learn.

## How It Works

- At each cell of a feature map, place k anchors with fixed scales (sizes) and aspect ratios (width-to-height shapes).
- A common setup uses 3 scales x 3 aspect ratios (1:1, 1:2, 2:1) = 9 anchors per cell.
- During training, an anchor is labeled positive if its IoU with a ground-truth box is above a threshold (often 0.5 or 0.7), negative if below a lower threshold (often 0.3), and ignored in between.
- The single best-matching anchor for each ground-truth box is also marked positive so every object has at least one anchor responsible for it.
- The network regresses offsets (dx, dy, dw, dh) that transform the anchor into the final box; dw and dh are usually predicted in log space so sizes stay positive.
- Anchors on finer feature maps (small stride) handle small objects; anchors on coarser maps handle large ones.
- Anchor-free detectors skip this machinery and predict centers and distances directly, but anchors remain common in two-stage and many single-stage models.

## Worked Example

Suppose a feature map is 38x38 with 9 anchors per cell:

- Total anchors = 38 x 38 x 9 = 12,996 candidate boxes from this one feature map alone.
- If a ground-truth box overlaps one anchor with IoU 0.72, that anchor is positive at a 0.5 threshold.
- An anchor with IoU 0.41 falls in the ignore zone between 0.3 and 0.5 and contributes no loss.
- An anchor with IoU 0.05 is a negative example.
- With only a handful of real objects per image, almost all 12,996 anchors are negatives, which is why detectors need imbalance handling such as hard negative mining or focal loss.

## Code Sketch

```csharp
// Generate anchor sizes from scales and aspect ratios.
static List<(double W, double H)> Anchors(double[] scales, double[] ratios)
{
    var result = new List<(double, double)>();
    foreach (double s in scales)
        foreach (double r in ratios)
        {
            double w = s * Math.Sqrt(r);
            double h = s / Math.Sqrt(r);
            result.Add((w, h)); // area stays s*s for every ratio
        }
    return result;
}

var anchors = Anchors(new[]{32.0, 64, 128}, new[]{0.5, 1.0, 2.0});
Console.WriteLine(anchors.Count); // 9
```

- Anchor shapes can be chosen by k-means clustering of ground-truth box sizes in the training set, as done in YOLOv2 and later versions.
- Too few or badly shaped anchors cap the best achievable IoU, putting a ceiling on detection quality before training even starts.
- Each positive anchor also carries the class label of its matched ground-truth box for the classification loss.

## Key Takeaways

- Anchors turn box prediction into small corrections of known reference shapes.
- Scales and aspect ratios tile the space of plausible object shapes at every cell.
- IoU thresholds decide which anchors are positive, negative, or ignored in training.
- Anchor counts explode quickly (tens of thousands), so class imbalance must be handled.
