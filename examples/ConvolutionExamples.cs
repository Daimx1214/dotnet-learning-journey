// 2D convolution and max pooling, the two core CNN operations.
// Convolution slides a small kernel over the input; each output cell is
// the dot product of the kernel with the patch under it. Max pooling then
// downsamples by keeping the largest value in each window.
using System;

class ConvolutionExamples
{
    static int[,] Convolve(int[,] input, int[,] kernel)
    {
        int h = input.GetLength(0), w = input.GetLength(1);
        int kh = kernel.GetLength(0), kw = kernel.GetLength(1);
        var output = new int[h - kh + 1, w - kw + 1];
        for (int i = 0; i < output.GetLength(0); i++)
            for (int j = 0; j < output.GetLength(1); j++)
            {
                int sum = 0;
                for (int a = 0; a < kh; a++)
                    for (int b = 0; b < kw; b++)
                        sum += input[i + a, j + b] * kernel[a, b];
                output[i, j] = sum;
            }
        return output;
    }

    static int[,] MaxPool(int[,] input, int size)
    {
        int h = input.GetLength(0) / size, w = input.GetLength(1) / size;
        var output = new int[h, w];
        for (int i = 0; i < h; i++)
            for (int j = 0; j < w; j++)
            {
                int best = int.MinValue;
                for (int a = 0; a < size; a++)
                    for (int b = 0; b < size; b++)
                        best = Math.Max(best, input[i * size + a, j * size + b]);
                output[i, j] = best;
            }
        return output;
    }

    static void Print(string label, int[,] m)
    {
        Console.WriteLine(label);
        for (int i = 0; i < m.GetLength(0); i++)
        {
            for (int j = 0; j < m.GetLength(1); j++)
                Console.Write($"{m[i, j],4}");
            Console.WriteLine();
        }
    }

    static void Main()
    {
        // A vertical edge: left half dark (0), right half bright (9).
        var image = new int[,]
        {
            { 0, 0, 9, 9 },
            { 0, 0, 9, 9 },
            { 0, 0, 9, 9 },
            { 0, 0, 9, 9 },
        };
        // Sobel-style vertical edge kernel (simplified): -1 left, +1 right.
        var kernel = new int[,]
        {
            { -1, 0, 1 },
            { -1, 0, 1 },
            { -1, 0, 1 },
        };

        var feature = Convolve(image, kernel);
        Print("Convolution output (2x2):", feature);
        // Both patches straddle the edge: each row contributes 9, so 27.

        var pooledInput = new int[,]
        {
            { 1, 3, 2, 4 },
            { 5, 6, 7, 8 },
            { 9, 1, 2, 3 },
            { 4, 5, 6, 7 },
        };
        Print("Max pool 2x2 output:", MaxPool(pooledInput, 2));
        // Windows keep 6, 8 / 9, 7.
    }
}
