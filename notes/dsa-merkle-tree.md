# Merkle Trees: Hash Trees and Inclusion Proofs

A Merkle tree (hash tree) lets a single short hash, the root, commit to
an entire list of data items. Anyone holding the root can verify that a
particular item belongs to the list, and that it has not been altered,
without downloading the whole list.

## Structure

Each data item is hashed to form a leaf. Adjacent hashes are paired,
concatenated, and hashed again to form parent nodes, level by level,
until one root hash remains:

```text
              Root = H(H_AB || H_CD)
             /                       \
     H_AB = H(H_a || H_b)     H_CD = H(H_c || H_d)
        /          \             /          \
   H_a = H(a)   H_b = H(b)  H_c = H(c)   H_d = H(d)
```

Because each parent depends on both children, changing any leaf changes
every hash on the path to the root, so the root changes. The root is
therefore a fingerprint of the exact list, in order.

## Worked example with SHA-256

Take four leaves, the strings `alpha`, `beta`, `gamma`, `delta`. Hashing
each with SHA-256 (showing the first 16 hex characters) and combining
pairs by hashing the concatenated raw hash bytes gives:

```text
H(alpha) = 8ed3f6ad685b959e...
H(beta)  = f44e64e75f3948e9...
H(gamma) = be9d587defa1f0c0...
H(delta) = 4f4a9410ffcdf895...

H_AB = H(H(alpha) || H(beta))  = 8450e9a90d144185...
H_CD = H(H(gamma) || H(delta)) = 08089e7d7153fd76...
Root = H(H_AB || H_CD)         = 206e554a749c0e66...
```

If `beta` is tampered into `BETA`, its leaf hash becomes
`639181fd63cbad6e...` instead of `f44e64e75f3948e9...`, which changes
`H_AB` and therefore the root. Comparing a recomputed root against a
trusted root detects the tampering immediately.

## Inclusion proofs in O(log n)

To prove `gamma` is in the tree, a prover supplies only the sibling
hashes along the path to the root: `H(delta)` and `H_AB`. The verifier
computes:

```text
H_CD' = H(H(gamma) || H(delta))
Root' = H(H_AB || H_CD')
```

and checks `Root' == Root`. For n leaves the proof has log2(n) hashes:
20 hashes prove inclusion in a tree of about a million leaves. The
verifier never sees the other data, which is the key property: a small
proof, checked against a trusted root, authenticates one item.

Proofs must also record whether each sibling sits on the left or right,
since `H(x || y)` differs from `H(y || x)`; that also fixes the leaf's
position in the list.

## Odd numbers of leaves

When a level has an odd count, something must be done with the last
hash. Bitcoin duplicates it and pairs it with itself. Other designs
promote it unchanged to the next level, or hash it alone. Duplication
has a known quirk: a tree can sometimes be extended to produce the same
root, which is why some protocols add leaf/node domain separation,
hashing leaves with one prefix byte and internal nodes with another, to
prevent second-preimage confusion between levels. Whatever rule is
chosen, prover and verifier must agree on it exactly.

## Where Merkle trees are used

- **Git**: trees and commits form a hash-linked structure; a commit hash
  commits to the whole snapshot. (Git's is a Merkle DAG rather than a
  balanced binary tree, but the commitment idea is the same.)
- **Certificate Transparency**: logs publish a signed tree head (root);
  browsers can verify a certificate's inclusion proof against it.
- **Blockchains**: Bitcoin and Ethereum commit to all transactions in a
  block via a Merkle root in the block header, enabling light clients
  that verify payments with small proofs.
- **File sync and storage**: systems compare roots, then descend only
  into subtrees whose hashes differ, to find changed chunks efficiently.

## Pitfalls

- The root must come from a trusted source; a proof against an
  attacker-supplied root proves nothing.
- Concatenation ambiguity: hash fixed-length digests or use domain
  separation so different splits cannot collide structurally.
- A proof shows inclusion in the committed list, not that the list
  itself is correct or complete.

## Key Takeaways

- A Merkle root commits to an ordered list; any change changes the root.
- Inclusion proofs need only O(log n) sibling hashes.
- Agree on odd-leaf handling and domain separation, and anchor trust in
  the root.
