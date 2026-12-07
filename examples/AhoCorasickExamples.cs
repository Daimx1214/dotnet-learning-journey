// Aho-Corasick: find many patterns in one pass over the text.
// Patterns: "he", "she", "his", "hers". Text: "ushers".
// Expected matches (0-based start index):
//   "she"  at 1   (u[she]rs)
//   "he"   at 2   (us[he]rs)
//   "hers" at 2   (us[hers])
//   "his"  does not occur in "ushers".

using System;
using System.Collections.Generic;

var patterns = new[] { "he", "she", "his", "hers" };
var ac = new AhoCorasick(patterns);

string text = "ushers";
Console.WriteLine($"Text: \"{text}\"");
Console.WriteLine($"Patterns: {string.Join(", ", patterns)}");
Console.WriteLine();

foreach ((string pattern, int index) in ac.Search(text))
    Console.WriteLine($"Found \"{pattern}\" at index {index}");

// Hand-trace of the scan over "ushers" (u=0, s=1, h=2, e=3, r=4, s=5):
//   i=0 'u': root has no 'u' edge -> stay at root.
//   i=1 's': root -> 's' node (prefix of "she").
//   i=2 'h': 's' node -> 'h' node (prefix "sh").
//   i=3 'e': 'h' node -> 'e' node: "she" ends here (index 1).
//            Failure link of "she" node points at the "he" node,
//            so "he" is also reported (index 2).
//   i=4 'r': 'e' node -> 'r' node (prefix "her", from "hers").
//   i=5 's': 'r' node -> 's' node: "hers" ends here (index 2).
//   "his" never matches: the text has no 'i' after an 'h'.

// Expected output:
// Text: "ushers"
// Patterns: he, she, his, hers
//
// Found "she" at index 1
// Found "he" at index 2
// Found "hers" at index 2

// A trie node with failure links (the automaton state).
class Node
{
    public Dictionary<char, Node> Next = new();
    public Node? Fail;              // longest proper suffix that is also a trie node
    public List<string> Output = new(); // patterns ending at this node
}

class AhoCorasick
{
    private readonly Node _root = new();

    public AhoCorasick(IEnumerable<string> patterns)
    {
        // 1. Build the trie.
        foreach (string p in patterns)
        {
            Node node = _root;
            foreach (char c in p)
            {
                if (!node.Next.TryGetValue(c, out Node? child))
                {
                    child = new Node();
                    node.Next[c] = child;
                }
                node = child;
            }
            node.Output.Add(p);
        }

        // 2. Build failure links with a BFS over the trie.
        var queue = new Queue<Node>();
        _root.Fail = _root;
        foreach (Node child in _root.Next.Values)
        {
            child.Fail = _root;
            queue.Enqueue(child);
        }

        while (queue.Count > 0)
        {
            Node node = queue.Dequeue();
            foreach ((char c, Node child) in node.Next)
            {
                // Follow failure links until a node has an edge labelled c.
                Node fail = node.Fail!;
                while (fail != _root && !fail.Next.ContainsKey(c))
                    fail = fail.Fail!;
                child.Fail = fail.Next.TryGetValue(c, out Node? f) ? f : _root;

                // Output links: inherit patterns ending at the failure node.
                child.Output.AddRange(child.Fail.Output);
                queue.Enqueue(child);
            }
        }
    }

    // Yields (pattern, startIndex) for every occurrence.
    public IEnumerable<(string Pattern, int Index)> Search(string text)
    {
        Node node = _root;
        for (int i = 0; i < text.Length; i++)
        {
            char c = text[i];
            while (node != _root && !node.Next.ContainsKey(c))
                node = node.Fail!;
            node = node.Next.TryGetValue(c, out Node? next) ? next : _root;

            foreach (string p in node.Output)
                yield return (p, i - p.Length + 1);
        }
    }
}
