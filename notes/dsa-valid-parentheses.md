# Valid Parentheses — the Stack Check

Given a string of brackets — `()`, `[]`, `{}` — decide whether it
is valid: every opening bracket is closed by the matching kind, in
the correct order. It is the smallest problem that shows why a stack
exists: the most recent unmatched opening bracket is always the one
that must close next.

## The Algorithm

Walk the string once. Push every opening bracket. On a closing
bracket, pop the top of the stack and check that it is the matching
opener — if the stack is empty or the kinds do not match, the string
is invalid. At the end, the string is valid only if the stack is
empty (no unclosed openers left).

```csharp
static bool IsValid(string s)
{
    var matchingOpener = new Dictionary<char, char>
    {
        [')'] = '(',
        [']'] = '[',
        ['}'] = '{',
    };

    var stack = new Stack<char>();
    foreach (char ch in s)
    {
        if (ch is '(' or '[' or '{')
        {
            stack.Push(ch);
        }
        else if (matchingOpener.TryGetValue(ch, out char opener))
        {
            if (stack.Count == 0 || stack.Pop() != opener) return false;
        }
        else
        {
            return false; // A character that is not a bracket.
        }
    }
    return stack.Count == 0;
}
```

## Worked Examples

| Input | Result | Why |
| --- | --- | --- |
| `()[]{}` | valid | Each pair closes immediately. |
| `([{}])` | valid | Nesting closes in reverse order. |
| `(]` | invalid | `]` needs `[`, the stack top is `(`. |
| `([)]` | invalid | `)` closes `(` while `[` is still open — crossed pairs. |
| `(((` | invalid | Stack is not empty at the end. |
| `)` | invalid | Closing bracket with an empty stack. |
| `` (empty) | valid | Nothing to match; vacuously valid. |

## Complexity

O(n) time — one pass, one stack operation per character — and O(n)
space in the worst case (a string of all openers). The stack depth
is the nesting depth, which is the information the problem
fundamentally needs.

## Why a Stack and Nothing Else

A counter cannot work: it can count brackets but cannot remember
*which kind* is open, so `([)]` would wrongly pass. A queue cannot
work either: it closes the *oldest* opener first, but brackets close
in last-in-first-out order. The stack is not an implementation
choice here — it is the data structure the problem describes.

## Variations

- **Minimum additions to balance:** count unmatched openers and
  unmatched closers in one pass — the sum is the minimum number of
  brackets to insert.
- **Longest valid parentheses substring:** same stack, but push
  indices instead of characters, with a `-1` sentinel as the base
  for measuring lengths.
- **Remove invalid parentheses:** two passes (left-to-right for
  extra closers, right-to-left for extra openers) with the stack
  idea applied to counts.
- **Score of parentheses:** `()` scores 1, `(A)` scores `2 × score(A)`,
  `AB` scores `score(A) + score(B)` — the stack tracks the running
  score per nesting level.
- **Check in a real parser:** the same check, generalized — an
  expression parser pushes an opening token and pops on the matching
  closer, which is why mismatched brackets are a syntax error in
  every language.

## Key Takeaways

- A stack is not an implementation choice here — brackets close in
  last-in-first-out order, which is exactly what a stack is.
- A counter cannot work: it counts brackets but cannot remember
  which kind is open, so `([)]` would wrongly pass.
- One pass, O(n) time and O(n) space; the stack depth is the
  nesting depth.
- The string is valid only if the stack is empty at the end — an
  unclosed opener is just as invalid as a mismatched closer.
- The same check, generalized to tokens, is how real parsers
  reject mismatched brackets.
