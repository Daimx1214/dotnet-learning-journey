# Search in a Rotated Sorted Array

A sorted array is rotated at some pivot — `[4, 5, 6, 7, 0, 1, 2]` is
`[0, 1, 2, 4, 5, 6, 7]` rotated at index 4. Binary search still
works in O(log n), because even after rotation, **one half of the
array is always sorted**. The trick is to figure out which half that
is, and then decide whether the target can be inside it.

## The Algorithm

At each step, look at `mid` and decide which side is sorted:

- If `nums[lo] <= nums[mid]`, the left half `[lo..mid]` is sorted.
  The target is in it exactly when `nums[lo] <= target < nums[mid]`.
- Otherwise the right half `[mid..hi]` is sorted. The target is in
  it exactly when `nums[mid] < target <= nums[hi]`.

If the target is in the sorted half, search there; otherwise search
the other half. Each step halves the range, so the time is O(log n)
with O(1) space.

```csharp
static int SearchRotated(int[] nums, int target)
{
    int lo = 0, hi = nums.Length - 1;
    while (lo <= hi)
    {
        int mid = lo + (hi - lo) / 2;
        if (nums[mid] == target) return mid;

        if (nums[lo] <= nums[mid]) // Left half is sorted.
        {
            if (nums[lo] <= target && target < nums[mid]) hi = mid - 1;
            else lo = mid + 1;
        }
        else // Right half is sorted.
        {
            if (nums[mid] < target && target <= nums[hi]) lo = mid + 1;
            else hi = mid - 1;
        }
    }
    return -1;
}
```

## Worked Example

```
nums = [4, 5, 6, 7, 0, 1, 2], target = 0

lo=0, hi=6, mid=3 -> nums[3]=7. Left half [4..7] sorted, 0 not in it.
lo=4, hi=6, mid=5 -> nums[5]=1. Left half [0..1] sorted, 0 in it.
lo=4, hi=4, mid=4 -> nums[4]=0. Found at index 4.
```

## Finding the Rotation Point

The same idea finds the minimum (the rotation point) directly: the
minimum is the only element smaller than its predecessor. Compare
`nums[mid]` with `nums[hi]` — if `nums[mid] > nums[hi]`, the minimum
is to the right; otherwise it is at `mid` or to the left. Once the
pivot is known, the array is two sorted halves and an ordinary
binary search on the right half finishes the job.

```csharp
static int FindMin(int[] nums)
{
    int lo = 0, hi = nums.Length - 1;
    while (lo < hi)
    {
        int mid = lo + (hi - lo) / 2;
        if (nums[mid] > nums[hi]) lo = mid + 1;
        else hi = mid;
    }
    return nums[lo];
}
```

## Duplicates Break the Guarantee

With duplicates, `nums[lo] == nums[mid] == nums[hi]` makes it
impossible to tell which half is sorted — `[2, 2, 2, 0, 1, 2]` and
`[2, 2, 2, 2, 2, 2]` look the same from the ends. The fix is to
shrink the range by one (`lo++`) when the ends are equal, which
degrades the worst case to O(n). The average case stays O(log n),
but the worst-case guarantee is gone — that is the real cost of
duplicates in this problem.

## When to Use It

- Searching a rotated log, a circular buffer, or any array that is
  sorted except for one rotation point.
- Finding the rotation count of an array (the index of the minimum).
- The two-step variant — find the pivot, then binary search — is
  easier to get right and only costs one extra O(log n) pass.

## Key Takeaways

- After rotation, one half of the array is always sorted — find
  which half, then check whether the target can be inside it.
- Each step halves the range, so the search is O(log n) with O(1)
  space.
- The same idea finds the rotation point (the minimum) directly,
  and from there the array is two sorted halves.
- Duplicates break the guarantee: equal ends make the sorted half
  unknowable, and the worst case degrades to O(n).
- The two-step variant — find the pivot, then binary search — is
  easier to get right and costs only one extra O(log n) pass.
