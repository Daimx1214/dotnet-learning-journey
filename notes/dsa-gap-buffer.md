# Gap Buffers: Fast Editing at the Cursor

A gap buffer is the data structure behind many text editors, including Emacs. A plain array makes
inserting a character in the middle of a document O(n), because every character after the
insertion point must shift. A gap buffer avoids that cost where it matters most: at the cursor. It
keeps one spare region — the gap — exactly where the user is typing, so inserts and deletes at the
cursor are O(1) amortised, and only moving the cursor far is costly.

## How it works

The buffer is a single array split into three parts:

```text
[ text before cursor ][      gap      ][ text after cursor ]
 ^                    ^               ^                    ^
 0                 gapStart         gapEnd              capacity
```

The logical document is the first part followed by the third; the gap is unused capacity. Two
indices, `gapStart` and `gapEnd`, mark its boundaries, and the cursor sits at `gapStart`.

- **Insert:** write the character at `gapStart` and increment it. The gap
  shrinks by one; no other character moves.
- **Backspace:** decrement `gapStart`. The character is now inside the gap,
  so it is logically gone.
- **Delete forwards:** increment `gapEnd`, swallowing the next character.
- **Move the cursor:** copy characters across the gap — moving `d`
  positions costs O(d).
- **Gap exhausted:** when `gapStart == gapEnd`, allocate a larger array
  (typically double), copy the before-text to the front and the after-text
  to the back, and continue with a fresh, bigger gap.

## Worked example

Take a buffer of capacity 16 holding `HELLO WORLD` (11 characters), with the cursor after `HELLO `
(6 characters). The gap is 16 − 11 = 5 slots:

```text
H E L L O ' ' _ _ _ _ _ W O R L D
            ^           ^
         gapStart=6    gapEnd=11
```

Type `BIG ` (4 characters). Each lands at `gapStart`:

```text
H E L L O ' ' B I G ' ' _ W O R L D
                      ^ ^
                   gapStart=10, gapEnd=11   (1 slot left)
```

The document now reads `HELLO BIG WORLD` (15 characters) with one gap slot left. One more
character fills the gap; the next keystroke triggers a resize to capacity 32, copying `HELLO BIG `
(10 characters) to the front and `WORLD` (5) to the back, leaving a gap of 32 − 15 = 17 slots.
Backspacing three times from there just moves `gapStart` from 10 to 7 — no copying at all. Moving
the cursor to the very start, by contrast, copies all 10 characters before the gap across it:
O(10) for that jump.

## C# implementation sketch

```csharp
public class GapBuffer
{
    private char[] _buf = new char[16];
    private int _gapStart;          // cursor position
    private int _gapEnd = 16;       // first char after the gap
    public int Length => _buf.Length - (_gapEnd - _gapStart);
    public void Insert(char c)
    {
        if (_gapStart == _gapEnd) Grow();
        _buf[_gapStart++] = c;
    }
    public void Backspace()
    {
        if (_gapStart > 0) _gapStart--;
    }
    public void MoveCursor(int position)
    {
        while (_gapStart > position)          // move left
            _buf[--_gapEnd] = _buf[--_gapStart];
        while (_gapStart < position)          // move right
            _buf[_gapStart++] = _buf[_gapEnd++];
    }
    private void Grow()
    {
        var next = new char[_buf.Length * 2];
        Array.Copy(_buf, 0, next, 0, _gapStart);
        int tail = _buf.Length - _gapEnd;
        Array.Copy(_buf, _gapEnd, next, next.Length - tail, tail);
        _gapEnd = next.Length - tail;
        _buf = next;
    }
}
```

## Complexity, use cases, and pitfalls

- Insert/delete at the cursor: O(1) amortised (doubling makes resizes rare).
- Cursor movement: O(distance). Random access to character `i` is O(1):
  index directly if `i < gapStart`, otherwise add the gap size.
- Memory: O(capacity), with some slack in the gap.

Gap buffers suit single-cursor editing: text editors, terminal line editors, and REPL input lines.
They struggle when edits happen at many distant locations at once (collaborative editing, multiple
cursors) — there a rope or piece table, which splits the document into a tree of chunks, wins.
Another pitfall: the gap contents are stale garbage, so anything reading the raw array without
skipping `[gapStart, gapEnd)` resurrects deleted text.

## Key Takeaways

- A gap buffer keeps spare capacity at the cursor so typing is O(1).
- Insert fills the gap from the left; backspace just widens it.
- Cursor jumps cost O(distance) because characters cross the gap.
- Doubling on resize keeps inserts amortised O(1).
- For multi-cursor or huge documents, prefer a rope or piece table.
