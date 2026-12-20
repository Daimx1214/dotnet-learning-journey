# Reed-Solomon Erasure Coding

Erasure coding is how large storage systems survive disk and node failures
without paying the 3x storage cost of keeping three full copies of
everything. Reed-Solomon is the classic scheme: it splits data into pieces,
computes extra parity pieces, and guarantees the original can be rebuilt
from any sufficiently large subset of the pieces.

## k Data Shards + m Parity Shards

An object is divided into `k` data shards of equal size. The encoder then
computes `m` additional parity shards, each the same size as a data shard,
giving `k + m` shards in total, stored on different disks or nodes. The key
property:

> Any `k` of the `k + m` shards are enough to reconstruct the original data.

That means the system tolerates the loss of any `m` shards — disks, nodes,
even whole racks if placement is careful — and still serves the object.

| Scheme | Shards | Storage overhead | Failures tolerated |
| --- | --- | --- | --- |
| 3x replication | 3 copies | 3.0x | 2 copies |
| Reed-Solomon 6+3 | 6 data + 3 parity | 1.5x | any 3 shards |
| Reed-Solomon 10+4 | 10 data + 4 parity | 1.4x | any 4 shards |
| Reed-Solomon 16+4 | 16 data + 4 parity | 1.25x | any 4 shards |

A 10+4 layout stores 14 shards for 10 shards' worth of data: overhead is
14/10 = 1.4x, compared with 3x for triple replication, while tolerating
four simultaneous losses instead of two. The trade-off is computation:
encoding and reconstruction cost CPU, and rebuilding a lost shard requires
reading `k` shards rather than copying one replica.

## The Polynomial Intuition

Reed-Solomon works over a finite field, usually GF(256), where each byte is
a field element and arithmetic is defined so every non-zero element has an
inverse. The intuition comes from polynomial interpolation:

- A polynomial of degree less than `k` is uniquely determined by any `k`
  points on it.
- Treat the `k` data shards (byte position by byte position) as the
  coefficients of such a polynomial.
- Evaluate the polynomial at `k + m` distinct x-values. Those evaluations
  are the `k + m` shards.
- Lose any `m` shards and you still hold `k` points, which interpolate back
  to the original polynomial — and therefore the original data.

In practice, implementations precompute a generator matrix over GF(256) and
encode with matrix multiplication; decoding inverts the submatrix formed by
whichever shards survived. Libraries use SIMD instructions to make this fast
enough for production storage systems.

## Where It Is Used

- **Object storage:** systems such as Ceph, MinIO, Azure Storage (which uses
  Local Reconstruction Codes, a Reed-Solomon relative), and Backblaze Vaults
  use erasure coding for cold and warm data at massive scale.
- **RAID 6** is a special case with `m = 2` parity blocks per stripe.
- **QR codes and CDs/DVDs** use Reed-Solomon to survive scratches and
  partially obscured codes.
- **Deep-space communication** used it (with convolutional codes) to recover
  data from extremely noisy channels.

## Practical Considerations

- **Placement matters:** shards of one object must land in different failure
  domains, or one rack failure can take more than `m` shards at once.
- **Small objects:** erasure coding suits large objects. For tiny values,
  replication is simpler and reconstruction reads are cheaper.
- **Rebuild bandwidth:** reconstructing one lost shard reads `k` shards, so
  wide stripes (large `k`) make rebuilds heavier on the network even though
  they reduce overhead.
- **Erasure vs error:** the scheme assumes you know which shards are missing
  or corrupt (checksums tell you). Unknown-location errors are harder;
  Reed-Solomon can correct them too, but at half the rate.

## Key Takeaways

- Reed-Solomon splits data into `k` data shards plus `m` parity shards; any
  `k` of the `k + m` shards reconstruct the original.
- 10+4 coding costs 1.4x storage and tolerates 4 losses, versus 3x storage
  and 2 losses for triple replication.
- The math is polynomial evaluation/interpolation over GF(256): `k` points
  determine a degree-`k-1` polynomial.
- It powers object storage, RAID 6, QR codes, and optical media, at the cost
  of CPU and heavier rebuild reads.
