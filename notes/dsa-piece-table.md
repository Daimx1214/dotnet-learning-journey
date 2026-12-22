# Piece Tables: How Text Editors Store Edits

A piece table is the data structure behind the text buffer in many editors (it was popularised by
the Bravo editor at Xerox PARC and is used, in evolved forms, by VS Code's original buffer and
others). The core idea is radical: the document text is never edited in place. Instead, the editor
keeps two immutable buffers and a list of "pieces" that say which slices of those buffers, in
which order, make up the current document.

## The two buffers and the piece list

- The **original buffer** holds the file content as loaded. It is never modified.
- The **add buffer** is append-only. Every character the user types is appended here, even if it is later deleted from the document.
- A **piece** is a descriptor `(buffer, start, length)` pointing into one of the two buffers. The document is the concatenation of all pieces, in order.

Because buffers never change, an edit only manipulates the piece list: inserting text appends to
the add buffer and splices one new piece into the list (splitting an existing piece in two if the
insert lands in its middle); deleting text shrinks or removes pieces. Undo becomes trivial — keep
the old piece list and swap it back, since no character data was ever destroyed.

## Worked example: insert, delete, undo

Load the file `The quick fox` (13 characters). The initial state is one piece:

```text
original buffer: "The quick fox"     add buffer: ""
pieces: [ (original, 0, 13) ]
```

**Insert** ` brown` (6 characters) at position 9, just after `The quick`. The text is appended to
the add buffer, and the original piece splits around the new piece:

```text
add buffer: " brown"
pieces: [ (original, 0, 9), (add, 0, 6), (original, 9, 4) ]
document: "The quick" + " brown" + " fox" = "The quick brown fox" (19 chars)
```

**Delete** the 6 characters `quick ` at positions 4–9. This trims the tail of the first piece (5
characters: `quick`) and the first character of the second piece (the leading space), leaving:

```text
pieces: [ (original, 0, 4), (add, 1, 5), (original, 9, 4) ]
document: "The " + "brown" + " fox" = "The brown fox" (13 chars)
```

Note that `quick ` still exists in the buffers — it is simply no longer referenced by any piece.
**Undo** therefore needs no character surgery: restore the previous piece list and the document is
`The quick brown fox` again, exactly. Redo swaps forward just as cheaply. This is why piece-table
editors get multi-level undo almost for free: each history entry is just a piece list (or a diff
of one).

## A minimal C# sketch

```csharp
public readonly record struct Piece(bool FromAdd, int Start, int Length);
public sealed class PieceTable {
    private readonly string _original; private readonly StringBuilder _add = new();
    private List<Piece> _pieces;
    public PieceTable(string text)
    { _original = text; _pieces = new() { new(false, 0, text.Length) }; }
    public int Length => _pieces.Sum(p => p.Length);
    public void Insert(int position, string text) {
        int addStart = _add.Length;
        _add.Append(text);
        var newPiece = new Piece(true, addStart, text.Length);
        int index = FindPiece(position, out int offsetInPiece);
        if (offsetInPiece == 0) { _pieces.Insert(index, newPiece); return; }
        Piece p = _pieces[index];
        _pieces[index] = p with { Length = offsetInPiece };
        _pieces.Insert(index + 1, newPiece);
        _pieces.Insert(index + 2, p with { Start = p.Start + offsetInPiece,
                                           Length = p.Length - offsetInPiece });
    }
    private int FindPiece(int position, out int offsetInPiece) {
        int seen = 0;
        for (int i = 0; i < _pieces.Count; i++) {
            if (position < seen + _pieces[i].Length)
            { offsetInPiece = position - seen; return i; }
            seen += _pieces[i].Length;
        }
        offsetInPiece = _pieces[^1].Length; // append at end
        return _pieces.Count - 1;
    }
    public override string ToString() {
        var sb = new StringBuilder(Length);
        foreach (Piece p in _pieces)
            sb.Append(p.FromAdd ? _add.ToString(p.Start, p.Length)
                                : _original.Substring(p.Start, p.Length));
        return sb.ToString();
    }
}
```

## Complexity, use cases, and pitfalls

With a plain list, finding the piece containing a position is O(pieces), and every edit can add up
to two pieces, so a long editing session fragments the list into thousands of tiny pieces and
random access slows down. Production editors store pieces in a balanced tree (a red-black tree
keyed by cumulative length, as in VS Code's piece tree), which makes position lookup, insert, and
delete O(log n). Adjacent pieces that happen to be contiguous in the same buffer should be merged
to slow fragmentation.


- Memory only grows: deleted text stays in the buffers until the file is saved and reloaded. For normal documents this is a fine price for free undo.
- Reading the whole document is O(document length) with many small copies, so editors cache line-start offsets to answer "what is on line 500?" quickly.
- Alternatives solve the same problem differently: ropes (a tree of string chunks) and gap buffers (one array with a movable gap at the cursor, used by Emacs). Piece tables win when undo history and large-file loading matter most.

## Key Takeaways

- A piece table never edits text in place: an immutable original buffer, an append-only add buffer, and a list of `(buffer, start, length)` pieces.
- Insert splices a new piece in (splitting one piece if needed); delete only shrinks or drops pieces — the characters remain in the buffers.
- Undo is just restoring an earlier piece list, which makes history almost free.
- Store pieces in a balanced tree keyed by length, or fragmentation makes random access O(pieces).
