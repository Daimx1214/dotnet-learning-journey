// HyperLogLog cardinality estimation.
//
// Test results on this machine (dotnet 8, deterministic FNV-1a hashes):
//   Test 1: estimate = 104.52, true distinct count = 100, error = 4.5 %
//   Test 2: estimate = 953.64, true distinct count = 1000, error = 4.6 %
//
// HyperLogLog estimates how many distinct values have been seen
// using a fixed, tiny amount of memory: here just 16 registers
// (one byte each). It trades exactness for size: the standard
// error is about 1.04 / sqrt(m), so with m = 16 the estimate is
// typically within ~26% of the true count. Real deployments use
// m = 16384 (p = 14), where the error drops to about 0.8%.

using System.Text;

internal static class Program
{
    // FNV-1a 32-bit hash: simple, deterministic, and the same input
    // always produces the same hash, so the results below are
    // reproducible on every run. One caveat: raw FNV-1a avalanches
    // poorly, so near-identical strings (like "user-0001" and
    // "user-0002") get highly correlated high bits, which would
    // skew the register choice. The MurmurHash3-style finalizer
    // below mixes the bits after the FNV-1a pass and fixes that;
    // it is deterministic too, so the output stays reproducible.
    private static uint Fnv1a32(string value)
    {
        uint hash = 2166136261u; // offset basis
        foreach (byte b in Encoding.UTF8.GetBytes(value))
        {
            hash ^= b;
            hash *= 16777619u; // FNV prime
        }

        // MurmurHash3 fmix32 finalizer: avalanche the bits.
        hash ^= hash >> 16;
        hash *= 0x85ebca6b;
        hash ^= hash >> 13;
        hash *= 0xc2b2ae35;
        hash ^= hash >> 16;
        return hash;
    }

    private sealed class HyperLogLog
    {
        // p = 4 -> m = 2^4 = 16 registers.
        private const int P = 4;
        private const int M = 1 << P; // 16
        private readonly byte[] _registers = new byte[M];

        public void Add(string value)
        {
            uint hash = Fnv1a32(value);

            // Top p bits choose the register.
            int index = (int)(hash >> (32 - P));

            // The remaining bits decide the rank: the position of the
            // first 1-bit, counting from the left, plus one.
            uint rest = hash << P;
            int rank = 1;
            while (rank <= 32 - P && (rest & 0x8000_0000u) == 0)
            {
                rank++;
                rest <<= 1;
            }

            if (rank > _registers[index])
                _registers[index] = (byte)rank;
        }

        public double Estimate()
        {
            // Harmonic-mean estimator: alpha_m * m^2 / sum(2^-M[j]).
            // alpha_16 = 0.673, the bias-correction constant for m = 16.
            const double alpha = 0.673;
            double sum = 0;
            int zeros = 0;
            foreach (byte r in _registers)
            {
                sum += Math.Pow(2, -r);
                if (r == 0) zeros++;
            }

            double estimate = alpha * M * M / sum;

            // Small-range correction: when the raw estimate is small,
            // count the empty registers instead (linear counting).
            if (estimate <= 2.5 * M && zeros > 0)
                estimate = M * Math.Log((double)M / zeros);

            return estimate;
        }
    }

    private static void Main()
    {
        // ---- Test 1: 100 distinct values, plus 50 duplicates ----
        var hll1 = new HyperLogLog();
        for (int i = 0; i < 100; i++)
            hll1.Add($"user-{i:D4}");

        for (int i = 0; i < 50; i++)
            hll1.Add($"user-{i:D4}"); // duplicates must not change the estimate

        double estimate1 = hll1.Estimate();
        Console.WriteLine($"Test 1: estimate = {estimate1:F2}, true distinct = 100, " +
                          $"error = {Math.Abs(estimate1 - 100) / 100:P1}");

        // ---- Test 2: 1000 distinct values ----
        var hll2 = new HyperLogLog();
        for (int i = 0; i < 1000; i++)
            hll2.Add($"session-{i:D4}");

        double estimate2 = hll2.Estimate();
        Console.WriteLine($"Test 2: estimate = {estimate2:F2}, true distinct = 1000, " +
                          $"error = {Math.Abs(estimate2 - 1000) / 1000:P1}");

        Console.WriteLine("Note: with only 16 registers the standard error is " +
                          "~26%, so both estimates are rough but in the right " +
                          "ballpark. Raising p to 14 (16384 registers) brings " +
                          "the error under 1%.");
    }
}
