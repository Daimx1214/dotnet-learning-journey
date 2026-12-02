// Treap (randomized BST) — complete runnable console program.
//
// A treap is a binary search tree by key and a heap by priority at the
// same time. Insert uses split/merge: split the tree at the new key,
// then merge left + new node + right. Priorities are FIXED here (not
// Random) so the output is fully deterministic and hand-verifiable.
//
// Worked example — insert in this order (key, priority):
//   (50,10) (30,20) (70,5) (20,30) (40,15) (60,25) (80,8)
// The treap is uniquely determined by keys + priorities, so the final
// tree must be:
//       70 (p=5)
//      /       \
//   50 (p=10)  80 (p=8)
//   /    \
// 40(p15) 60(p25)
// /
// 30 (p=20)
// /
// 20 (p=30)
//
// Expected output (verified by hand and by an independent Python
// simulation of the same insert sequence):
//   Inorder:  20, 30, 40, 50, 60, 70, 80
//   Heap property holds: True   (min-heap on priority: parent < children)
//   Height: 5 nodes (70 -> 50 -> 40 -> 30 -> 20)
//   Search 40: True, Search 99: False
//   Split at 50: left = 20, 30, 40; right = 50, 60, 70, 80
//   After merging the halves back: inorder is 20..80 again.

using System;
using System.Collections.Generic;

// ---------------------------------------------------------------------------
// Demo
// ---------------------------------------------------------------------------

TreapNode? root = null;
(int Key, int Priority)[] pairs =
{
    (50, 10), (30, 20), (70, 5), (20, 30), (40, 15), (60, 25), (80, 8),
};

foreach (var (key, priority) in pairs)
    root = Insert(root, key, priority);

Console.WriteLine("Treap after inserting (50,10) (30,20) (70,5) (20,30) (40,15) (60,25) (80,8):");
PrintTree(root);
Console.WriteLine();

var inorder = new List<int>();
InOrder(root, inorder);
Console.WriteLine($"Inorder (sorted keys): {string.Join(", ", inorder)}");
Console.WriteLine($"Heap property holds: {HeapPropertyHolds(root)}");
Console.WriteLine($"Height (nodes): {Height(root)}");
Console.WriteLine($"Search 40: {Search(root, 40)}");
Console.WriteLine($"Search 99: {Search(root, 99)}");
Console.WriteLine();

// Split at 50: left keys < 50, right keys >= 50.
var (left, right) = Split(root, 50);
var leftKeys = new List<int>();
var rightKeys = new List<int>();
InOrder(left, leftKeys);
InOrder(right, rightKeys);
Console.WriteLine($"Split at 50 — left (< 50): {string.Join(", ", leftKeys)}");
Console.WriteLine($"Split at 50 — right (>= 50): {string.Join(", ", rightKeys)}");

// Merge the halves back and confirm the tree is whole again.
root = Merge(left, right);
inorder.Clear();
InOrder(root, inorder);
Console.WriteLine($"After merging halves back: {string.Join(", ", inorder)}");
Console.WriteLine($"Heap property holds after merge: {HeapPropertyHolds(root)}");

// ---------------------------------------------------------------------------
// Treap implementation (min-heap on Priority: smaller number = higher priority)
// ---------------------------------------------------------------------------



// Split root into (left, right) where left keys < key and right keys >= key.
static (TreapNode? Left, TreapNode? Right) Split(TreapNode? root, int key)
{
    if (root is null) return (null, null);

    if (key <= root.Key)
    {
        // root belongs to the right half; split its left subtree.
        var (left, right) = Split(root.Left, key);
        root.Left = right;
        return (left, root);
    }
    else
    {
        // root belongs to the left half; split its right subtree.
        var (left, right) = Split(root.Right, key);
        root.Right = left;
        return (root, right);
    }
}

// Merge two treaps where every key in left < every key in right.
// The root is whichever top node has the smaller priority (min-heap).
static TreapNode? Merge(TreapNode? left, TreapNode? right)
{
    if (left is null) return right;
    if (right is null) return left;

    if (left.Priority < right.Priority)
    {
        left.Right = Merge(left.Right, right);
        return left;
    }
    else
    {
        right.Left = Merge(left, right.Left);
        return right;
    }
}

// Insert a (key, priority) pair: split at key, then merge left + node + right.
static TreapNode? Insert(TreapNode? root, int key, int priority)
{
    var (left, right) = Split(root, key);
    return Merge(Merge(left, new TreapNode(key, priority)), right);
}

static bool Search(TreapNode? root, int key)
{
    while (root is not null)
    {
        if (key == root.Key) return true;
        root = key < root.Key ? root.Left : root.Right;
    }
    return false;
}

static void InOrder(TreapNode? root, List<int> result)
{
    if (root is null) return;
    InOrder(root.Left, result);
    result.Add(root.Key);
    InOrder(root.Right, result);
}

static int Height(TreapNode? root) =>
    root is null ? 0 : 1 + Math.Max(Height(root.Left), Height(root.Right));

// Min-heap check on Priority: every parent's priority < its children's.
static bool HeapPropertyHolds(TreapNode? root)
{
    if (root is null) return true;
    if (root.Left is not null && root.Left.Priority < root.Priority) return false;
    if (root.Right is not null && root.Right.Priority < root.Priority) return false;
    return HeapPropertyHolds(root.Left) && HeapPropertyHolds(root.Right);
}

static void PrintTree(TreapNode? root, string indent = "", bool isRight = true)
{
    if (root is null) return;
    PrintTree(root.Right, indent + (isRight ? "        " : "│       "), true);
    Console.WriteLine($"{indent}{(isRight ? "└── " : "┌── ")}{root.Key} (p={root.Priority})");
    PrintTree(root.Left, indent + (isRight ? "│       " : "        "), false);
}

sealed class TreapNode
{
    public int Key { get; }
    public int Priority { get; }
    public TreapNode? Left { get; set; }
    public TreapNode? Right { get; set; }

    public TreapNode(int key, int priority) => (Key, Priority) = (key, priority);
}
