// Merkle tree basics: build a tree over leaf strings, then prove that one
// leaf belongs to the tree using only O(log n) sibling hashes.
//
// Hashing scheme:
//   leaf hash   = SHA256(UTF8(leaf))
//   parent hash = SHA256(leftChildBytes || rightChildBytes)
// If a level has an odd number of nodes, the last node is duplicated so it
// can be paired with itself (the approach Bitcoin uses). This is simple and
// deterministic, though some designs prefer promoting the odd node instead.

using System.Security.Cryptography;
using System.Text;

string[] leaves = ["alpha", "bravo", "charlie", "delta"];

// Build every level bottom-up; levels[0] is the leaf hashes, last is [root].
var levels = new List<byte[][]>
{
    leaves.Select(leaf => SHA256.HashData(Encoding.UTF8.GetBytes(leaf))).ToArray()
};
while (levels[^1].Length > 1)
{
    byte[][] current = levels[^1];
    var next = new byte[(current.Length + 1) / 2][];
    for (int i = 0; i < next.Length; i++)
    {
        byte[] left = current[2 * i];
        byte[] right = 2 * i + 1 < current.Length ? current[2 * i + 1] : left; // duplicate odd last node
        next[i] = SHA256.HashData([.. left, .. right]);
    }
    levels.Add(next);
}

byte[] root = levels[^1][0];

Console.WriteLine("Leaf hashes:");
for (int i = 0; i < leaves.Length; i++)
    Console.WriteLine($"  {leaves[i],-8} {Hex(levels[0][i])}");
Console.WriteLine($"Merkle root: {Hex(root)}");

// Inclusion proof for "charlie" (index 2): at each level, record the sibling
// hash and whether the sibling sits on the left of the running hash.
int index = Array.IndexOf(leaves, "charlie");
var proof = new List<(byte[] Sibling, bool SiblingIsLeft)>();
for (int level = 0; level < levels.Count - 1; level++)
{
    byte[][] nodes = levels[level];
    bool isRightChild = index % 2 == 1;
    int siblingIndex = isRightChild ? index - 1 : index + 1;
    // Odd last node pairs with itself, mirroring the build step.
    byte[] sibling = siblingIndex < nodes.Length ? nodes[siblingIndex] : nodes[index];
    proof.Add((sibling, isRightChild));
    index /= 2;
}

Console.WriteLine($"\nInclusion proof for \"charlie\" ({proof.Count} steps):");
foreach ((byte[] sibling, bool siblingIsLeft) in proof)
    Console.WriteLine($"  sibling {(siblingIsLeft ? "left " : "right")} {Hex(sibling)}");

// Verification: fold the leaf hash up through the proof and compare to root.
static bool Verify(string leaf, List<(byte[] Sibling, bool SiblingIsLeft)> proof, byte[] expectedRoot)
{
    byte[] hash = SHA256.HashData(Encoding.UTF8.GetBytes(leaf));
    foreach ((byte[] sibling, bool siblingIsLeft) in proof)
        hash = siblingIsLeft
            ? SHA256.HashData([.. sibling, .. hash])
            : SHA256.HashData([.. hash, .. sibling]);
    return CryptographicOperations.FixedTimeEquals(hash, expectedRoot);
}

Console.WriteLine($"\nVerify \"charlie\" against root:  {Verify("charlie", proof, root)}");
Console.WriteLine($"Verify \"charlie!\" (tampered):   {Verify("charlie!", proof, root)}");

static string Hex(byte[] bytes) => Convert.ToHexString(bytes).ToLowerInvariant();
