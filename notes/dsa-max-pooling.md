# Max and Average Pooling

Pooling shrinks a feature map by summarizing each small window of values
with a single number — the maximum, or the average. In a CNN it sits
between convolution layers, cutting spatial resolution so later layers
see a wider context per neuron, compute gets cheaper, and small shifts
of a feature in the input stop mattering. Pooling has no learnable
parameters; it is a fixed downsampling rule.

## How It Works

The common configuration is a 2×2 window with stride 2: the feature map
is tiled into non-overlapping 2×2 blocks and each block becomes one
output value, halving both height and width (quartering the number of
values). Max pooling keeps the strongest activation in the block, which
suits feature detection — "was this edge present anywhere here?" Average
pooling keeps the mean, preserving overall intensity. Global average
pooling is the extreme case: one average over the whole map per channel,
used before the classifier in ResNet-style networks instead of huge
dense layers. During backpropagation, max pooling routes the entire
gradient to the position that held the maximum and zero elsewhere;
average pooling splits the gradient evenly over the window.

## Worked Example

Input 4×4, rows [1,3,2,4], [5,6,1,2], [0,2,7,3], [4,1,5,8], pooled with
2×2 windows at stride 2:

- Top-left block [[1,3],[5,6]]: max 6, average (1+3+5+6)/4 = 3.75.
- Top-right block [[2,4],[1,2]]: max 4, average 9/4 = 2.25.
- Bottom-left block [[0,2],[4,1]]: max 4, average 7/4 = 1.75.
- Bottom-right block [[7,3],[5,8]]: max 8, average 23/4 = 5.75.

Max-pooled output: [[6, 4], [4, 8]]. Average-pooled output:
[[3.75, 2.25], [1.75, 5.75]]. The map shrinks from 16 values to 4. Note
how max pooling preserves the peak activations 6 and 8 at full strength,
while averaging dilutes them. If the gradient arriving at the top-left
max output is 1.0, backprop sends 1.0 to the position of the 6 and 0 to
the other three cells; for average pooling each of the four cells would
receive 0.25.

```csharp
// 2x2 max pooling with stride 2 on an even-sized feature map.
static double[,] MaxPool2x2(double[,] input)
{
    int h = input.GetLength(0) / 2, w = input.GetLength(1) / 2;
    var output = new double[h, w];
    for (int i = 0; i < h; i++)
        for (int j = 0; j < w; j++)
        {
            double a = input[2 * i, 2 * j],     b = input[2 * i, 2 * j + 1];
            double c = input[2 * i + 1, 2 * j], d = input[2 * i + 1, 2 * j + 1];
            output[i, j] = Math.Max(Math.Max(a, b), Math.Max(c, d));
        }
    return output;
}
```

## Complexity and Pitfalls

Pooling is O(H·W) per channel — trivial next to convolution — and it
reduces downstream cost by shrinking the maps. The pitfall is information
loss: max pooling discards where in the window the feature was and
everything except the peak, which hurts tasks needing precise location,
such as segmentation; those architectures use skip connections or avoid
pooling. Pooling also gives only limited shift invariance — a feature
crossing a window boundary still changes the output. Modern networks
often replace pooling with strided convolutions, letting the network
learn its own downsampling, but max pooling remains a simple, effective
default in classic CNNs.

## Key Takeaways

- Pooling downsamples with no parameters; 2×2 stride-2 quarters the
  number of values.
- Max keeps the strongest activation ([[6,4],[4,8]] in the example);
  average keeps the mean ([[3.75,2.25],[1.75,5.75]]).
- Backprop through max pooling sends all gradient to the argmax cell;
  average pooling splits it evenly (0.25 each for a 2×2 window).
- The cost is lost spatial detail — a problem for localization tasks.
