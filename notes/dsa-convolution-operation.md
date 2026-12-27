# 2D Convolution for CNNs

Convolution is the operation that gives convolutional neural networks
their name and their power on images. Instead of connecting every output
neuron to every input pixel, a small filter (kernel) slides across the
image, computing a dot product with each local patch. The same filter
weights are reused at every position, so the network learns features
like edges and textures that can be detected anywhere in the image —
translation equivariance with far fewer parameters than a dense layer.

## How It Works

For a single-channel input and a k×k kernel, each output cell is the sum
over the patch under the kernel of input × kernel element. (Strictly,
deep learning "convolution" is cross-correlation — the kernel is not
flipped as in signal processing — but the name stuck.) Three knobs shape
the output: stride, how many pixels the kernel jumps each step; padding,
extra border pixels (usually zeros) added around the input; and the
number of filters, each producing its own output channel. For input size
n, kernel f, padding p, stride s, the output size per dimension is
floor((n + 2p − f) / s) + 1. With multiple input channels, each filter
has depth equal to the channel count and sums over all of them. A layer
with F filters of size f×f over C input channels has F·(f·f·C + 1)
parameters including biases.

## Worked Example

Input 4×4, kernel [[1, 0], [0, −1]] (a diagonal edge detector), stride 1,
no padding, so the output is 3×3:

Input rows: [1,2,0,1], [0,1,3,2], [2,0,1,0], [1,3,2,1].

- Top-left patch [[1,2],[0,1]]: 1·1 + 2·0 + 0·0 + 1·(−1) = 0.
- Top-middle patch [[2,0],[1,3]]: 2·1 + 0·0 + 1·0 + 3·(−1) = −1.
- Center patch [[1,3],[0,1]]: 1·1 + 3·0 + 0·0 + 1·(−1) = 0.
- Middle-right patch [[3,2],[1,0]]: 3·1 + 2·0 + 1·0 + 0·(−1) = 3.

Full output: [[0, −1, −2], [0, 0, 3], [−1, −2, 0]]. Large-magnitude
values mark places where the diagonal pattern changes sharply.

Output-size checks: a 32×32 image with a 3×3 kernel, padding 1, stride 1
stays 32×32 ("same" padding); stride 2 halves it to 16×16. A 224×224
image with a 7×7 kernel, padding 3, stride 2 gives 112×112 — the first
layer shape of ResNet. Parameter count: 64 filters of 3×3 over a
3-channel image need 64·(3·3·3 + 1) = 1792 parameters, versus millions
for a dense layer on the same image.

```csharp
// Valid 2D cross-correlation ("convolution"), stride 1, no padding.
static double[,] Convolve2D(double[,] input, double[,] kernel)
{
    int n = input.GetLength(0), m = input.GetLength(1);
    int f = kernel.GetLength(0), g = kernel.GetLength(1);
    var output = new double[n - f + 1, m - g + 1];
    for (int i = 0; i < output.GetLength(0); i++)
        for (int j = 0; j < output.GetLength(1); j++)
        {
            double sum = 0;
            for (int di = 0; di < f; di++)
                for (int dj = 0; dj < g; dj++)
                    sum += input[i + di, j + dj] * kernel[di, dj];
            output[i, j] = sum;
        }
    return output;
}
```

## Complexity and Pitfalls

A convolution costs O(H_out · W_out · f² · C_in · F) multiply-adds — for
large feature maps this dominates CNN compute, which is why stride and
pooling shrink spatial size early. Pitfalls: forgetting that padding and
stride change output size (use the formula, don't guess); expecting
rotation or scale invariance, which convolution does not provide — only
translation equivariance, and even that breaks at padded borders; and
using huge kernels where stacked 3×3 layers give the same receptive
field with fewer parameters and more nonlinearities.

## Key Takeaways

- A shared small kernel slides over the input; each output is a local
  dot product, giving translation equivariance and few parameters.
- Output size = floor((n + 2p − f) / s) + 1 per dimension.
- The example kernel [[1,0],[0,−1]] turns the 4×4 input into
  [[0,−1,−2],[0,0,3],[−1,−2,0]].
- 64 filters of 3×3×3 need only 1792 parameters including biases.
