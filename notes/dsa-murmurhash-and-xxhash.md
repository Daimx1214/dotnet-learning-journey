# MurmurHash and xxHash

MurmurHash (Austin Appleby, 2008) and xxHash (Yann Collet, 2012) are
non-cryptographic hash functions built for one thing: hashing data for
hash tables, checksums, and fingerprinting as fast as possible while still
spreading values evenly. Where SHA-256 spends its budget resisting
attackers, these spend theirs on speed — xxHash processes multiple
gigabytes per second per core, several times faster than MD5 or SHA-1.

## Design Goals

- **Speed:** process input in wide chunks (32/64-bit words, or SIMD lanes
  in xxHash's XXH3), with few operations per byte and no table lookups.
- **Avalanche:** flipping one input bit should flip about half the output
  bits, so similar keys land in unrelated buckets. Both designs finish
  with a multiply-xor-shift "finalizer" that avalanches the state.
- **Distribution:** output bits should be uniformly distributed, passing
  statistical tests (SMHasher) so hash tables do not cluster.
- **Determinism:** same input and seed always give the same hash, across
  runs and machines — essential for persisted fingerprints.

They deliberately give up preimage and collision *resistance against an
adversary*: finding collisions is feasible with effort, so they must never
be used for passwords, signatures, or integrity against tampering. Use a
password KDF (bcrypt/Argon2) or SHA-256/HMAC there.

## How They Work, Briefly

Both iterate over the input mixing blocks into an accumulator with
multiplication by large odd constants and bit rotations, then fold in the
remaining tail bytes and the length, and run the finalizer. MurmurHash3's
64-bit variant (x64_128) produces a 128-bit hash; the common 32-bit
variant produces 32 bits. xxHash offers XXH32, XXH64, and the newer
XXH3/XXH128, which add SIMD paths for large inputs and special short-input
handling, since hashing tiny keys is the common case in hash tables.

## The Seed Parameter

Both accept a seed that initialises the accumulator:

```csharp
// System.IO.Hashing (NuGet) provides XxHash64 in .NET:
using System.IO.Hashing;
using System.Text;

byte[] data = Encoding.UTF8.GetBytes("hello");
ulong hash = XxHash64.HashToUInt64(data, seed: 0);
Console.WriteLine(hash.ToString("X16"));
```

Changing the seed produces an unrelated hash of the same data. Uses:

- **Hash-flooding defence:** a per-process random seed stops attackers from
  precomputing keys that all collide in your hash table. (.NET does
  something similar for string hashing within a process.)
- **Independent hash functions:** bloom filters and count-min sketches
  need several independent hashes; different seeds (or double hashing from
  one wide hash) provide them cheaply.
- **Namespacing:** different subsystems can seed differently so their
  fingerprints never accidentally align.

## Where They Are Used

- Hash tables and hash maps in databases and runtimes (Cassandra and
  Elasticsearch use Murmur variants; many systems use xxHash).
- Bloom filters, where k fast independent hashes are needed per key.
- Content fingerprinting and deduplication pre-checks, build caches, and
  file-sync chunk identification — anywhere a fast "probably equal" test
  is enough and a cryptographic hash is overkill.
- Checksums where CRC32 is too slow or its structure is unwanted.

## Key Takeaways

- MurmurHash and xxHash optimise for speed, avalanche, and even
  distribution — not for resisting attackers.
- Never use them for passwords or tamper-proof integrity; that is what
  Argon2/bcrypt and SHA-256/HMAC are for.
- The seed parameter gives independent hash functions from one algorithm,
  useful for bloom filters and hash-flooding defence.
- XXH3 adds SIMD and short-input fast paths; in .NET, `System.IO.Hashing`
  provides XxHash32/64/128.
- Typical homes: hash tables, bloom filters, caches, and fingerprinting.
