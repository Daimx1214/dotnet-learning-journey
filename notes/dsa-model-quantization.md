# Model Quantization

Quantization stores a model's weights (and sometimes activations) in fewer bits
than the fp16 or bf16 used in training — typically int8 or int4. Because
inference speed on modern GPUs is often limited by memory bandwidth, halving
the bytes per weight roughly halves both the memory footprint and the time to
stream weights, letting a model fit on a smaller GPU and generate faster. The
trade-off is rounding error: each weight snaps to the nearest representable
level, and done carelessly this visibly degrades output quality.

## How It Works

The simplest scheme is symmetric quantization: pick a scale s = max|w| / 127 for
int8, store each weight as the integer round(w / s), and reconstruct
approximately as q * s at inference time. In practice, scales are computed per
group of weights (e.g. 128 weights share one scale) so a single outlier does
not crush the resolution of everything else. Post-training quantization (PTQ)
methods differ in how cleverly they choose scales: GPTQ uses second-order
information to compensate rounding errors layer by layer, AWQ protects the small
fraction of salient weights by scaling their channels up before quantizing, and
GGUF/llama.cpp formats popularized int4 group quantization for CPU inference.
Weight-only quantization (int4 weights, fp16 activations) is the common sweet
spot for LLM serving.

## Worked Example

A 7-billion-parameter model at different precisions:

- fp16 (2 bytes/weight): 14 GB — needs a 16 GB+ GPU once cache and overhead are
  added.
- int8 (1 byte/weight): 7 GB.
- int4 (0.5 bytes/weight): 3.5 GB — fits comfortably on a laptop GPU or even
  runs from RAM on CPU.

Now quantize three weights [-1.2, 0.35, 2.4] to int8 with one shared scale:
s = 2.4 / 127 = 0.0189. The stored integers are round(w / s) = [-64, 19, 127],
which dequantize to [-1.209, 0.359, 2.400]. The largest error is about 0.009 —
roughly half a scale step, as expected — while storage dropped from 6 bytes
(fp16) to 3 bytes plus the shared scale.

```csharp
// Symmetric int8 quantization of a weight group.
static (sbyte[] Q, double Scale) QuantizeInt8(double[] w)
{
    double max = w.Max(x => Math.Abs(x));
    double scale = max / 127.0;
    sbyte[] q = w.Select(x => (sbyte)Math.Round(x / scale)).ToArray();
    return (q, scale);
}

// QuantizeInt8([-1.2, 0.35, 2.4]) -> Q = [-64, 19, 127], Scale = 0.0189
// Dequantized: [-1.209, 0.359, 2.400]  (max error ~0.009)
```

## Complexity and Pitfalls

Memory scales linearly with bits per weight, and decode speed often follows
because fewer bytes cross the memory bus. Pitfalls: one global scale for a whole
tensor lets outliers destroy precision (use per-group scales); quantizing below
int4 or without calibration data causes sharp quality cliffs, especially on
reasoning tasks; and forgetting that KV cache and activations still take memory
on top of the shrunken weights.

## Key Takeaways

- Quantization trades a little numerical precision for large memory and
  bandwidth savings: 7B params go 14 GB (fp16) -> 7 GB (int8) -> 3.5 GB (int4).
- Symmetric scheme: scale = max|w| / 127, store round(w / s), rebuild q * s.
- Per-group scales plus methods like GPTQ/AWQ keep int4 quality close to fp16.
- Weight-only int4 is the usual sweet spot for LLM inference.
