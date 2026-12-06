# Boyer-Moore Majority Vote

The majority element of an array — the value that appears more than
`n / 2` times — can be found in O(n) time and O(1) space with the
Boyer-Moore majority vote algorithm. No hashmap, no sorting, no
extra memory: one pass to find a candidate, one pass to verify it.

## The Insight

If a majority element exists, it survives *cancellation*: pair each
occurrence of the majority element with a different element and
remove both. The majority element appears more than half the time,
so after cancelling every minority element against one majority
occurrence, at least one majority occurrence is still standing.
The algorithm simulates this pairing with a single counter.

```csharp
static int? MajorityElement(int[] nums)
{
    // Pass 1: find a candidate by cancellation.
    int candidate = 0, count = 0;
    foreach (int x in nums)
    {
        if (count == 0) { candidate = x; count = 1; }
        else if (x == candidate) count++;
        else count--;
    }

    // Pass 2: verify — the candidate may not actually be a majority.
    int occurrences = nums.Count(x => x == candidate);
    return occurrences > nums.Length / 2 ? candidate : null;
}
```

## Worked Example

```
nums = [2, 2, 1, 1, 1, 2, 2]

x=2: count=0 -> candidate=2, count=1
x=2: candidate matches -> count=2
x=1: mismatch -> count=1
x=1: mismatch -> count=0
x=1: count=0 -> candidate=1, count=1
x=2: mismatch -> count=0
x=2: count=0 -> candidate=2, count=1

Candidate = 2. Verification: 2 appears 4 times, 4 > 7/2. Majority = 2.
```

## Why the Verification Pass Is Mandatory

Pass 1 always produces *some* candidate, even when no majority
exists. For `[1, 2, 3]` the candidate ends up as 3, which appears
once — not a majority. The algorithm guarantees only that *if* a
majority exists, it is the candidate. Never skip pass 2.

## The n/3 Generalization

The same idea finds all elements appearing more than `n / 3` times:
there can be at most two of them, so keep two candidates and two
counters. Each element votes for one candidate, cancels against
both, or replaces an empty slot.

```csharp
static List<int> MajorityElementsN3(int[] nums)
{
    int c1 = 0, c2 = 0, n1 = 0, n2 = 0;
    foreach (int x in nums)
    {
        if (n1 > 0 && x == c1) n1++;
        else if (n2 > 0 && x == c2) n2++;
        else if (n1 == 0) { c1 = x; n1 = 1; }
        else if (n2 == 0) { c2 = x; n2 = 1; }
        else { n1--; n2--; }
    }

    var result = new List<int>();
    if (nums.Count(x => x == c1) > nums.Length / 3) result.Add(c1);
    if (c2 != c1 && nums.Count(x => x == c2) > nums.Length / 3) result.Add(c2);
    return result;
}
```

The general rule: to find elements appearing more than `n / k`
times, keep `k - 1` candidates. The verification pass is still
required.

## Comparison

| Approach | Time | Space |
| --- | --- | --- |
| Boyer-Moore vote | O(n) | O(1) |
| Hashmap counting | O(n) | O(n) |
| Sort, then scan runs | O(n log n) | O(1) or O(n) |
| Random sampling | O(n) expected | O(1) |

## When to Use It

- Streaming data where storing counts is not an option (votes,
  sensor readings, log analysis).
- Interview problems that explicitly ask for O(1) space.
- Anywhere the threshold is a strict majority or `n / k` — the
  generalization covers all of them with the same two-pass shape.

## Key Takeaways

- Cancellation is the whole idea: pair each majority occurrence
  with a different element and the majority still stands at the end.
- One pass finds a candidate, a second pass verifies it — the
  verification pass is mandatory, because pass 1 always produces a
  candidate.
- The `n / 3` version keeps two candidates; in general, finding
  elements above `n / k` needs `k - 1` candidates.
- O(n) time and O(1) space — no hashmap, no sorting, no extra
  memory.
- The natural fit is streaming data, where storing counts is not
  an option.
