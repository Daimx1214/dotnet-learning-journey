# Non-Maximum Suppression (NMS)

An object detector usually fires many overlapping boxes around the same object, each with its own confidence score. Non-maximum suppression is the post-processing step that keeps only the best box per object and discards the duplicates. It works greedily: take the highest-scoring box, remove every remaining box that overlaps it too much, and repeat until no boxes are left.

## How It Works

- Sort all candidate boxes by confidence score, highest first.
- Pick the top box and move it to the kept list.
- Compute the IoU of every remaining box against the picked box.
- Discard any box whose IoU with the picked box is above the threshold (commonly 0.5), since it is almost certainly the same object.
- Repeat with the next highest-scoring surviving box until the candidate list is empty.
- The threshold trades duplicates against misses: too high leaves double detections, too low can delete a genuinely different nearby object.
- Class-wise NMS runs the procedure separately per class so a person box never suppresses a bicycle box.
- Softer variants (soft-NMS) decay scores instead of deleting boxes outright.

## Worked Example

Five boxes, threshold 0.5:

- A = (0,0,10,10), score 0.95
- B = (1,1,11,11), score 0.90
- C = (20,20,30,30), score 0.85
- D = (21,19,31,29), score 0.70
- E = (50,50,60,60), score 0.60

Step by step:

- Pick A (0.95). IoU(A, B): intersection is (1,1)-(10,10) = 9x9 = 81; union = 100 + 100 - 81 = 119; IoU = 81/119 = 0.6807, above 0.5, so B is discarded. A overlaps nothing else.
- Pick C (0.85). IoU(C, D): intersection is (21,20)-(30,29) = 9x9 = 81; union = 119; IoU = 0.6807, above 0.5, so D is discarded.
- Pick E (0.60). Nothing remains.
- Survivors: A, C, and E — three objects, duplicates B and D removed.

## Code Sketch

```csharp
// boxes: (x1, y1, x2, y2, score). Returns indices that survive.
static List<int> Nms(List<double[]> boxes, double threshold)
{
    var order = Enumerable.Range(0, boxes.Count)
        .OrderByDescending(i => boxes[i][4]).ToList();
    var kept = new List<int>();

    while (order.Count > 0)
    {
        int best = order[0];
        kept.Add(best);
        order.RemoveAll(i => i == best ||
            IoU(boxes[best], boxes[i]) > threshold);
    }
    return kept;
}
```

- NMS is usually run after a confidence filter (e.g. keep scores above 0.25) so the pairwise IoU work stays small.
- The naive algorithm is O(n^2) in the number of candidate boxes, which is fine after filtering but costly on raw detector output.
- In crowded scenes, aggressive suppression can delete real neighboring objects, which motivated soft-NMS and learned NMS variants.

## Key Takeaways

- NMS is greedy: highest score first, suppress heavy overlaps, repeat.
- The IoU threshold (often 0.5) decides what counts as a duplicate.
- Run it per class so different categories never suppress each other.
- It is pure post-processing; the detector itself is unchanged.
