// Int8 quantization of model weights: map float32 values onto 256 levels
// with a scale (and zero-point), shrinking memory 4x at small accuracy cost.
using System;
using System.Linq;

class QuantizationExamples
{
    // Symmetric: zero maps to zero, range is [-127, 127].
    static (sbyte[] Q, double Scale) QuantizeSymmetric(double[] w)
    {
        double maxAbs = w.Max(x => Math.Abs(x));
        double scale = maxAbs / 127.0;
        var q = w.Select(x => (sbyte)Math.Round(x / scale)).ToArray();
        return (q, scale);
    }

    // Asymmetric: full [0, 255] range with a zero-point offset.
    static (byte[] Q, double Scale, int ZeroPoint) QuantizeAsymmetric(double[] w)
    {
        double min = w.Min(), max = w.Max();
        double scale = (max - min) / 255.0;
        int zp = (int)Math.Round(-min / scale);
        var q = w.Select(x => (byte)Math.Clamp(Math.Round(x / scale) + zp, 0, 255)).ToArray();
        return (q, scale, zp);
    }

    static double MaxError(double[] w, double[] restored)
        => w.Zip(restored, (a, b) => Math.Abs(a - b)).Max();

    static void Main()
    {
        double[] weights = { -1.20, -0.35, 0.00, 0.42, 0.87, 1.20 };

        var (qs, scaleS) = QuantizeSymmetric(weights);
        double[] restoredS = qs.Select(q => q * scaleS).ToArray();
        Console.WriteLine($"symmetric scale = {scaleS:F6}");
        Console.WriteLine($"symmetric codes = [{string.Join(", ", qs)}]");
        Console.WriteLine($"symmetric max error = {MaxError(weights, restoredS):F6}");

        var (qa, scaleA, zp) = QuantizeAsymmetric(weights);
        double[] restoredA = qa.Select(q => (q - zp) * scaleA).ToArray();
        Console.WriteLine($"asymmetric scale = {scaleA:F6}, zero-point = {zp}");
        Console.WriteLine($"asymmetric codes = [{string.Join(", ", qa)}]");
        Console.WriteLine($"asymmetric max error = {MaxError(weights, restoredA):F6}");

        // A 7B-parameter model: float32 vs int8 storage.
        double fp32Gb = 7e9 * 4 / 1e9, int8Gb = 7e9 * 1 / 1e9;
        Console.WriteLine($"7B params: fp32 = {fp32Gb:F1} GB, int8 = {int8Gb:F1} GB");
    }
}
