# Radix Trees: Tries with Compressed Edges

A trie stores strings character by character, so keys with a common prefix share the path for that
prefix. The waste is obvious: long stretches where every node has exactly one child, one node per
character, carrying no branching information. A radix tree (also called a Patricia trie or
compressed trie) fixes this by labelling each edge with a whole string instead of a single
character and merging every single-child chain into one edge. The result keeps the trie's prefix-
sharing benefits with far fewer nodes, which is why radix trees show up in IP routing tables,
autocomplete indexes, and key-value stores.

## The compression rule

In a radix tree, every internal node either branches (two or more children), marks the end of a
stored key, or is the root. Edges carry the longest string that all keys below them share. Lookup
walks down comparing the remaining key against each edge label: a full label match descends, a
mismatch partway through a label means the key is absent, and running out of key exactly at a node
means checking that node's end-of-key flag.

Inserting is where the structure earns its name. When a new key shares only part of an existing
edge label, the edge is split at the divergence point: a new branching node is created, the shared
part stays on the edge above it, and the two remainders become child edges. Deletion is the mirror
image — remove the key flag or leaf, then merge any node left with a single child back into its
parent edge.

## Worked example

Insert the keys `cat`, `car`, `card`, `care`, and `dog`. A plain trie needs one node per distinct
prefix — c, ca, car, card, care, cat, d, do, dog — nine nodes plus the root, ten in total. The
radix tree compresses the single-child chains:

```text
(root)
 |-- "ca" --+-- "t"        -> cat
 |          +-- "r" --+-- (end)   -> car
 |                    +-- "d"     -> card
 |                    +-- "e"     -> care
 +-- "dog"                        -> dog
```

That is seven nodes including the root: root, "ca", "t", "r", "d", "e", "dog". Notice the "r" node
is both a branching node and the end of the key `car`, which is why the end-of-key flag exists
separately from having children.

Searching for `card`: match "ca", then "r", then "d", land on a node flagged as a key end — found.
Searching for `can`: match "ca", then the remaining "n" matches neither child label "t" nor "r" —
absent, decided after two edge comparisons instead of walking three character nodes. A prefix
search for `car` walks to the "r" node and collects its subtree: `car`, `card`, `care`.

Inserting `cart` afterwards splits nothing above "r": it adds a "t" child beside "d" and "e".
Inserting `cow` instead would split the "ca" edge into "c" with children "a..." and "ow", because
`cow` and the existing keys share only "c".

## C# sketch

```csharp
class RadixNode
{
    public Dictionary<char, (string Label, RadixNode Child)> Children = new();
    public bool IsKeyEnd;
}

static bool Contains(RadixNode root, string key)
{
    var node = root;
    int i = 0;
    while (i < key.Length)
    {
        if (!node.Children.TryGetValue(key[i], out var edge)) return false;
        if (!key.AsSpan(i).StartsWith(edge.Label)) return false;
        i += edge.Label.Length;
        node = edge.Child;
    }
    return node.IsKeyEnd;
}
```

Children are keyed by the first character of their label, since sibling labels always start with
different characters — that is exactly what the split rule guarantees.

## Complexity and pitfalls

Lookup, insert, and delete are all O(k) in the length of the key, independent of how many keys are
stored, and the node count is O(number of keys) rather than O(total characters). The pitfalls are
in the bookkeeping: splitting an edge at the wrong offset, forgetting that a key can end in the
middle of what used to be an edge (inserting `ca` above must split "ca" and flag the new node),
and not re-merging after deletion, which slowly degrades the tree back toward a plain trie. Edge
labels are usually stored as (start, length) slices into the original key strings to avoid
copying, which saves memory but ties node lifetimes to the stored keys.

## Key Takeaways

- A radix tree is a trie with single-child chains merged into string-labelled
  edges.
- Insert splits an edge where the new key diverges; delete merges back.
- Operations cost O(key length); nodes are O(number of keys).
- End-of-key flags matter because a key can end at a branching node.
