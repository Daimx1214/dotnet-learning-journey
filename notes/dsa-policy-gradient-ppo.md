# Policy Gradients and PPO

Policy gradient methods optimise a policy `pi(a | s)` directly: actions that led to better-than-expected outcomes get their probability increased, and actions that led to worse outcomes get decreased. Proximal Policy Optimization (PPO) is a widely used refinement that limits how much the policy can change in a single update, which keeps training stable while still allowing the same batch of experience to be reused for several gradient steps.

## How It Works

- The policy is a neural network outputting a probability distribution over actions; behaviour is sampled from it.
- Each sampled action gets an advantage estimate `A`, roughly how much better the outcome was than the value baseline predicted for that state. Positive `A` means "do this more", negative means "do this less".
- Plain policy gradient increases `log pi(a | s)` in proportion to `A`, but a single large step can wreck a good policy, and data collected under the old policy goes stale immediately.
- PPO tracks the probability ratio `r_t = pi_new(a | s) / pi_old(a | s)` for each sampled action. A ratio of 1 means the policy has not changed for that action yet.
- The clipped surrogate objective is `L = min(r_t * A, clip(r_t, 1 - eps, 1 + eps) * A)`, typically with `eps = 0.2`, and it is maximised.
- Clipping removes the incentive to move the ratio outside `[1 - eps, 1 + eps]`: once the policy has improved enough on an action, further change in the same direction earns no extra objective.
- Taking the minimum of the clipped and unclipped terms makes the objective pessimistic, so updates that would hurt performance are still penalised even outside the clip range.
- Because the ratio is computed against the behaviour policy, PPO can run several epochs of minibatch updates on one batch of rollouts before collecting fresh data.

## Worked Example

Use `eps = 0.2`, so the ratio is clipped to `[0.8, 1.2]`.

Positive advantage: suppose `A = +2` and the updated policy has already raised this action's probability so that `r_t = 1.3`.

- Unclipped objective: `r_t * A = 1.3 * 2 = 2.6`.
- Clipped ratio: `clip(1.3, 0.8, 1.2) = 1.2`, so clipped objective: `1.2 * 2 = 2.4`.
- PPO objective: `min(2.6, 2.4) = 2.4`. The extra push beyond a ratio of 1.2 earns nothing, so the gradient incentive to increase this action's probability further vanishes.

Negative advantage: suppose `A = -2` and the ratio has fallen to `r_t = 0.7` because the policy is already avoiding this action.

- Unclipped objective: `0.7 * -2 = -1.4`.
- Clipped ratio: `clip(0.7, 0.8, 1.2) = 0.8`, so clipped objective: `0.8 * -2 = -1.6`.
- PPO objective: `min(-1.4, -1.6) = -1.6`. Again the clipped value wins, removing any further reward for pushing the ratio below 0.8.

Inside the range nothing is clipped: at `r_t = 1.1` with `A = +2`, the objective is simply `1.1 * 2 = 2.2`.

## Code Sketch

```csharp
// PPO clipped surrogate objective for one sampled action.
double PpoObjective(double ratio, double advantage, double eps = 0.2)
{
    double clipped = Math.Clamp(ratio, 1.0 - eps, 1.0 + eps);
    return Math.Min(ratio * advantage, clipped * advantage);
}

Console.WriteLine(PpoObjective(1.3, +2.0).ToString("F1")); // 2.4
Console.WriteLine(PpoObjective(0.7, -2.0).ToString("F1")); // -1.6
Console.WriteLine(PpoObjective(1.1, +2.0).ToString("F1")); // 2.2
```

In a full implementation the ratio is computed as `exp(logProbNew - logProbOld)` for numerical stability, and the objective is averaged over the batch, usually alongside a value-function loss and an entropy bonus.

## Key Takeaways

- Policy gradients raise the probability of actions with positive advantage and lower it for negative advantage.
- PPO's ratio `r_t = pi_new / pi_old` measures how far the policy has moved on each sampled action.
- Clipping the ratio to `[1 - eps, 1 + eps]` (often `eps = 0.2`) removes the incentive for overly large updates.
- The `min` with the unclipped term keeps the objective pessimistic, so harmful moves are never hidden by clipping.
