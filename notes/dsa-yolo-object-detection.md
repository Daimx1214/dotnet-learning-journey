# YOLO Object Detection

YOLO ("You Only Look Once") reframes object detection as a single regression problem: one neural network pass over the image predicts all bounding boxes and class probabilities at once. The image is divided into an S x S grid, and the grid cell that contains an object's center is responsible for detecting that object. This single-stage design is what makes YOLO fast enough for real-time use, in contrast to two-stage detectors that first propose regions and then classify each one.

## How It Works

- The input image is split into an S x S grid of cells.
- Each cell predicts B bounding boxes. Each box has 5 values: center x, center y, width, height, and a confidence score.
- Confidence is defined as Pr(object) x IoU between the predicted box and the ground truth, so it is high only when an object is present AND the box fits it well.
- Each cell also predicts C class probabilities, Pr(class | object), shared across the B boxes in that cell in the original design.
- The full prediction is therefore an S x S x (B x 5 + C) tensor.
- Box centers are predicted relative to the cell, while width and height are predicted relative to the whole image.
- At inference, low-confidence boxes are filtered out and non-maximum suppression removes duplicates.
- Known weaknesses of the original design: each cell predicts only one class set, so nearby objects of different classes in the same cell are hard, and small objects in groups can be missed.

## Worked Example

Original YOLO configuration on a 20-class dataset: S = 13, B = 2, C = 20.

- Values per box: 5 (x, y, w, h, confidence).
- Depth per cell: B x 5 + C = 2 x 5 + 20 = 30.
- Prediction tensor shape: 13 x 13 x 30.
- Total predicted values: 13 x 13 x 30 = 5,070.
- Total candidate boxes before filtering: 13 x 13 x 2 = 338.
- Confidence example: if Pr(object) = 0.9 and the box IoU with ground truth is 0.8, confidence = 0.9 x 0.8 = 0.72.
- Class-specific score for a class with probability 0.7 would be 0.72 x 0.7 = 0.504.

## Code Sketch

```csharp
// Shape of the YOLO prediction tensor.
static (int H, int W, int Depth) PredictionShape(int s, int b, int c)
{
    int depth = b * 5 + c; // 5 values per box + class probabilities
    return (s, s, depth);
}

var shape = PredictionShape(13, 2, 20);
Console.WriteLine(shape); // (13, 13, 30)
Console.WriteLine(13 * 13 * shape.Depth); // 5070 values
```

- Later YOLO versions predict at multiple scales (like an FPN) and use anchor boxes, fixing much of the small-object weakness.
- The loss combines box coordinate error, confidence error, and classification error, with extra weight on coordinates.
- Because the whole image is seen at once, YOLO makes fewer background false positives than region-proposal methods.

- Input resolution is a direct speed-accuracy knob: larger inputs help small objects but cost more compute.

- In practice this component is combined with the rest of the detection/segmentation stack rather than used in isolation, and its hyperparameters are tuned on a validation split.

## Key Takeaways

- YOLO detects in one forward pass: grid cells regress boxes and classes together.
- The cell containing an object's center owns that object.
- Confidence = Pr(object) x IoU, combining presence and box quality.
- Prediction tensor is S x S x (B x 5 + C); NMS cleans up duplicates afterwards.
