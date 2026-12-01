# B+ Trees

A **B+ tree** is a balanced, multi-way search tree designed for disk. Unlike a B-tree, which stores values in every node, a B+ tree stores **all values in the leaves only** — internal nodes hold keys purely as a routing index. The leaves are **linked together** in sorted order, so a range scan walks the leaf chain instead of re-traversing the tree. That combination is why virtually every relational database (SQL Server, PostgreSQL, MySQL/InnoDB) uses B+ trees for its indexes.

## Structure

- **Order m**: each node holds at most `m - 1` keys and at most `m` children.
- **Internal nodes**: keys only, used to route searches down. A key in an internal node is a separator, not data.
- **Leaf nodes**: hold the actual keys and their values (or row pointers), plus a pointer to the next leaf.
- **Balance**: all leaves sit at the same depth, so every search costs the same number of disk reads.

```text
             [10 | 20]            <- internal node: routing keys only
            /     |     \
      [5,6,7] [10,12,17] [20,30]  <- leaves: keys + values, linked left to right
```

## Insertion with Splits

Insertion always goes to the correct leaf. If the leaf overflows (more than `m - 1` keys), it **splits** into two leaves and the smallest key of the new right leaf is **promoted** to the parent as a separator. If the parent then overflows, it splits too, and the split can propagate up to the root — the tree grows in height only when the root splits.

## Worked Example: Order 4 (Max 3 Keys per Node)

Insert: 10, 20, 5, 6, 12, 30, 7, 17.

**Insert 10, 20, 5** — one leaf, still within the limit:

```text
Leaf: [5, 10, 20]
```

**Insert 6** — the leaf now holds [5, 6, 10, 20], which is 4 keys > 3. Split it in half and promote the first key of the right half (10) to a new root:

```text
        [10]
       /    \
  [5, 6]   [10, 20]
```

**Insert 12** — routes to the right leaf:

```text
        [10]
       /    \
  [5, 6]   [10, 12, 20]
```

**Insert 30** — the right leaf overflows: [10, 12, 20, 30] splits into [10, 12] and [20, 30], promoting 20:

```text
           [10 | 20]
          /    |     \
     [5, 6] [10, 12] [20, 30]
```

**Insert 7** — routes to the left leaf:

```text
           [10 | 20]
          /    |     \
   [5, 6, 7] [10, 12] [20, 30]
```

**Insert 17** — routes to the middle leaf:

```text
           [10 | 20]
          /    |     \
   [5, 6, 7] [10, 12, 17] [20, 30]
```

Final structure: root `[10 | 20]`, leaves `[5, 6, 7] -> [10, 12, 17] -> [20, 30]` linked left to right. Note the promoted keys (10, 20) still appear in the leaves — in a B+ tree, internal keys are **copies**, not the data itself.

## Searching and Range Scans

```csharp
// Conceptual search: walk down using internal keys, then scan the leaf.
public static bool Contains(Node root, int key)
{
    Node node = root;
    while (!node.IsLeaf)
    {
        // Find the child whose range contains the key.
        int i = 0;
        while (i < node.Keys.Count && key >= node.Keys[i]) i++;
        node = node.Children[i];
    }
    return node.Keys.Contains(key);
}

// Range scan: find the first leaf, then follow the leaf links.
// No tree traversal is needed after the first leaf is found.
public static IEnumerable<int> Range(Node root, int from, int to)
{
    Node leaf = FindLeaf(root, from);
    while (leaf is not null)
    {
        foreach (int key in leaf.Keys)
        {
            if (key > to) yield break;
            if (key >= from) yield return key;
        }
        leaf = leaf.Next;
    }
}
```

A point lookup costs O(log n) node visits. A range scan costs O(log n) to find the first leaf, then O(k) to walk the linked leaves for k results — in a B-tree the same scan would jump between internal nodes and leaves.

## Why Databases Use Them

- **Fanout**: with 8 KB pages and small keys, one internal node can hold hundreds of keys, so a tree of millions of rows is only 3–4 levels deep — a lookup is 3–4 disk reads.
- **Sequential access**: linked leaves make `ORDER BY` and range queries (`WHERE Age BETWEEN 20 AND 30`) fast, because the data is already sorted on disk.
- **Stable height**: splits keep the tree balanced, so worst-case lookup time never degrades the way an unbalanced BST can.
- **Copy-up, not move-up**: because internal keys are copies, a leaf split never moves data out of the leaves — the index structure and the data stay cleanly separated.

## Key Takeaways

- In a B+ tree all values live in the leaves; internal nodes hold only routing keys, and leaves are linked in sorted order.
- Order m means at most m - 1 keys per node; overflow triggers a split and the smallest key of the right half is promoted as a separator.
- Inserting 10, 20, 5, 6 splits the leaf into [5, 6] and [10, 20] with 10 promoted; further inserts end at root [10 | 20] with leaves [5, 6, 7], [10, 12, 17], [20, 30].
- A point lookup is O(log n); a range scan finds the first leaf in O(log n) then walks the leaf links in O(k).
- High fanout keeps the tree shallow (3–4 levels for millions of rows), so lookups cost only a few disk reads.
- Linked leaves make sorted scans and range queries fast, which is why B+ trees back most database indexes.
