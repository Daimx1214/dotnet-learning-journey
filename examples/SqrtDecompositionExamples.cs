// Sqrt Decomposition: range-sum queries and point updates in O(sqrt(n)).
//
// Split the array into blocks of size ~sqrt(n). Each block stores its own sum,
// so a range sum reads at most two partial blocks element-by-element plus the
// precomputed sums of the whole blocks in between. A point update touches one
// element and one block sum. Both operations cost O(sqrt(n)) instead of O(n).
//
// Hand-traced example used below:
//   array      = [3, 1, 4, 1, 5, 9, 2, 6, 5, 3, 5]   (n = 11)
//   block size = ceil(sqrt(11)) = 4
//   blocks     = [3,1,4,1] = 9 | [5,9,2,6] = 22 | [5,3,5] = 13
//
//   Sum(2..8)  = indices 2,3 (4+1 = 5) + whole block 1 (22) + index 8 (5) = 32
//   Direct check: 4+1+5+9+2+6+5 = 32. Correct.
//
//   After Update(5, 0): index 5 was 9, now 0, so block 1 sum = 22 - 9 = 13.
//   Sum(2..8)  = 5 + 13 + 5 = 23
//   Direct check: 4+1+5+0+2+6+5 = 23. Correct.
//
// Expected output:
//   Block sums: 9, 22, 13
//   Sum(2..8) = 32
//   After setting index 5 to 0:
//   Block sums: 9, 13, 13
//   Sum(2..8) = 23
//   Sum(0..10) = 35
//   Min over whole array = 1

int[] data = { 3, 1, 4, 1, 5, 9, 2, 6, 5, 3, 5 };
int n = data.Length;
int blockSize = (int)Math.Ceiling(Math.Sqrt(n)); // ceil(sqrt(11)) = 4
int blockCount = (n + blockSize - 1) / blockSize; // ceil(11 / 4) = 3
long[] blockSums = new long[blockCount];

for (int i = 0; i < n; i++)
    blockSums[i / blockSize] += data[i];

Console.WriteLine($"Block sums: {string.Join(", ", blockSums)}");

int RangeSum(int left, int right)
{
    long sum = 0;
    int startBlock = left / blockSize;
    int endBlock = right / blockSize;

    if (startBlock == endBlock)
    {
        for (int i = left; i <= right; i++) sum += data[i];
        return (int)sum;
    }

    // Partial first block, element by element.
    int endOfStartBlock = (startBlock + 1) * blockSize - 1;
    for (int i = left; i <= endOfStartBlock; i++) sum += data[i];

    // Whole blocks in between, via precomputed sums.
    for (int b = startBlock + 1; b <= endBlock - 1; b++) sum += blockSums[b];

    // Partial last block, element by element.
    for (int i = endBlock * blockSize; i <= right; i++) sum += data[i];

    return (int)sum;
}

void PointUpdate(int index, int newValue)
{
    blockSums[index / blockSize] += newValue - data[index];
    data[index] = newValue;
}

Console.WriteLine($"Sum(2..8) = {RangeSum(2, 8)}");

PointUpdate(5, 0); // index 5: 9 -> 0; block 1 sum drops from 22 to 13
Console.WriteLine("After setting index 5 to 0:");
Console.WriteLine($"Block sums: {string.Join(", ", blockSums)}");
Console.WriteLine($"Sum(2..8) = {RangeSum(2, 8)}");
Console.WriteLine($"Sum(0..10) = {RangeSum(0, 10)}"); // 3+1+4+1+5+0+2+6+5+3+5 = 35

// A range minimum over the whole array (plain scan; sqrt decomposition
// can answer range-min too with per-block minima, but the sum demo above
// is the core idea).
int min = data[0];
foreach (int value in data) min = Math.Min(min, value);
Console.WriteLine($"Min over whole array = {min}"); // 1
