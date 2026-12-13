# Gale-Shapley and Stable Matching

The stable marriage problem pairs two equal-sized groups — call them proposers and receivers — where everyone ranks everyone on the other side. A matching is **stable** if there is no blocking pair: two people who are not matched to each other but would both prefer each other over their assigned partners. The Gale-Shapley algorithm (1962) always finds a stable matching, and it is the basis of real systems like medical residency assignment.

## The Algorithm

Proposers propose in rounds; receivers keep the best offer so far and reject the rest. Rejected proposers move to the next name on their list.

```text
while some proposer p is free and has not proposed to everyone:
    r = next receiver on p's preference list
    if r is free:
        match p with r (tentatively)
    else if r prefers p over her current partner q:
        match p with r; q becomes free
    else:
        r rejects p; p stays free
```

Receivers only ever trade up: once matched, a receiver's partner can only improve over time, and once a receiver has any offer she never becomes free again. Proposers, by contrast, work down their lists from best to worst.

## Worked Example (3x3)

Proposer preferences (best first):

```text
A: X > Y > Z
B: X > Z > Y
C: Y > X > Z
```

Receiver preferences:

```text
X: B > A > C
Y: A > C > B
Z: A > B > C
```

Trace:

1. A proposes to X. X is free, so A-X tentatively.
2. B proposes to X. X prefers B over A, so B-X; A is free again.
3. C proposes to Y. Y is free, so C-Y.
4. A (rejected by X) proposes to Y. Y prefers A over C, so A-Y; C is free.
5. C proposes to X (next on C's list). X prefers B over C, so C is rejected.
6. C proposes to Z. Z is free, so C-Z.

Final matching: A-Y, B-X, C-Z. Check stability: A prefers X over Y, but X prefers her partner B over A, so no block. C prefers Y and X over Z, but Y prefers A over C and X prefers B over C. B has his top choice. No blocking pair exists, so the matching is stable.

## Why It Terminates, and Complexity

Each proposal is one proposer moving one step down his list, and nobody ever proposes to the same receiver twice. With n proposers each having n names, there are at most n^2 proposals, so the algorithm runs in O(n^2) time. With rank arrays for receivers (`rank[r][p]` = position of p in r's list), each proposal is decided in O(1): compare the rank of the new proposer with the rank of the current partner.

Termination is guaranteed because proposals strictly increase and are bounded by n^2. A stable matching always exists for equal groups with complete, strict preference lists — Gale-Shapley is the constructive proof.

## Proposer-Optimality

The result is the best stable matching for the proposing side: every proposer gets the best partner he can obtain in any stable matching, and simultaneously every receiver gets the worst partner she can obtain in any stable matching. Who proposes therefore matters. In residency matching, programs originally proposed and applicants complained the outcome favoured hospitals; the modern NRMP algorithm is applicant-proposing. If you implement this, choose the proposing side deliberately — it is a policy decision, not a detail.

## Pitfalls

- Ties or incomplete lists (unacceptable partners) need algorithm variants; plain Gale-Shapley assumes strict, complete rankings and equal group sizes.
- Stability is not maximum total happiness: a stable matching can leave everyone with mediocre partners while an unstable one pleases more people.
- Lying about preferences can benefit receivers in some situations; the mechanism is strategy-proof only for proposers.
- Do not restart rejected proposers from the top of their list — that loops forever. Each proposer only moves downward.

## Key Takeaways

- Stable means no blocking pair would both rather defect to each other.
- Proposers propose down their lists; receivers keep the best offer so far.
- At most n^2 proposals, O(1) each with rank arrays: O(n^2) overall.
- The outcome is proposer-optimal and receiver-pessimal among stable matchings.
- Example result A-Y, B-X, C-Z shows rejected proposers simply move on.
