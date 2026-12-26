# Q-Learning and the Bellman Update

Q-learning is the foundational model-free reinforcement learning algorithm: an agent learns the value of taking each action in each state purely from experience, without needing to know how the environment works. The learned table, Q, eventually tells the agent which action is best everywhere.

## How It Works

`Q(s, a)` estimates the total discounted future reward from taking action `a` in state `s` and behaving well afterwards. After each step `(s, a, r, s')`, the estimate is nudged toward a target built from the observed reward plus the best value of the next state (the Bellman optimality idea):

```text
Q(s,a) <- Q(s,a) + alpha * [ r + gamma * max_a' Q(s', a') - Q(s,a) ]
```

- `alpha` (learning rate, here 0.5): how much each new experience moves the estimate.
- `gamma` (discount factor, here 0.9): how much future reward is worth relative to immediate reward.
- If `s'` is terminal, there is no future, so the target is just `r`.
- The `max` over next actions is what makes Q-learning off-policy: it learns about the greedy policy even while behaving differently (for example with epsilon-greedy exploration).

## Worked Example

Setup: a 1D grid with states `0..4`. The agent starts at state 0, state 4 is the terminal goal, actions are Left and Right, the step reward is 0 except entering the goal gives +1, `alpha = 0.5`, `gamma = 0.9`, and all Q values start at 0. To keep the arithmetic traceable, episodes are deterministic: always move Right, so every episode is `0 -> 1 -> 2 -> 3 -> 4`. (No epsilon-greedy exploration is needed for this illustration.)

Episode 1, step by step. Updates happen in forward order, so when earlier states are updated, later Q values are still 0:

- `0 -> 1`, r=0: target = 0 + 0.9 * max Q(1) = 0, so Q[0,Right] stays 0.
- `1 -> 2`, r=0: target = 0 + 0.9 * max Q(2) = 0, so Q[1,Right] stays 0.
- `2 -> 3`, r=0: target = 0 + 0.9 * max Q(3) = 0, so Q[2,Right] stays 0.
- `3 -> 4`, r=+1, terminal: target = 1, so Q[3,Right] = 0 + 0.5 * (1 - 0) = **0.5**.

After episode 1: Q[Right] = [0, 0, 0, 0.5] for states 0-3. Only the state next to the goal learned anything; reward information propagates backward roughly one state per episode at first.

Continuing the same deterministic episodes (verified by simulation):

| After episode | Q[0,Right] | Q[1,Right] | Q[2,Right] | Q[3,Right] |
|---------------|------------|------------|------------|------------|
| 1 | 0 | 0 | 0 | 0.5 |
| 2 | 0 | 0 | 0.225 | 0.75 |
| 3 | 0 | 0.10125 | 0.45 | 0.875 |
| 4 | 0.045563 | 0.253125 | 0.61875 | 0.9375 |
| 5 | 0.136688 | 0.405 | 0.73125 | 0.96875 |
| 10 | 0.603703 | 0.765703 | 0.890332 | 0.999023 |

For example, in episode 2 the step `2 -> 3` has target `0 + 0.9 * Q[3,Right] = 0.9 * 0.5 = 0.45`, so Q[2,Right] becomes `0 + 0.5 * 0.45 = 0.225`. The values converge to the true optimal values Q* = [0.729, 0.81, 0.9, 1.0], which are just the discounted reward: from state 3 the +1 arrives in one step (value 1.0), from state 2 it is discounted once (0.9), from state 1 twice (0.81), and from state 0 three times (0.729).

```csharp
// Q[state, action]; action 1 = Right. alpha = 0.5, gamma = 0.9.
void Update(double[,] q, int s, int a, double r, int sNext, bool terminal)
{
    double target = terminal ? r : r + 0.9 * Math.Max(q[sNext, 0], q[sNext, 1]);
    q[s, a] += 0.5 * (target - q[s, a]);
}
```

## When to Use

- Tabular Q-learning works when the state and action spaces are small enough to store a table. For large or continuous states, function approximation (such as Deep Q-Networks) replaces the table.
- The agent still needs exploration during training (epsilon-greedy or similar); always acting greedily on a zero-initialized table may never reach the goal.
- `gamma` close to 1 makes the agent far-sighted but slows propagation; small `alpha` is stable but slow, large `alpha` is fast but noisy.
- Q-learning's `max` target can overestimate values in noisy environments, which variants like Double Q-learning address.

## Key Takeaways

- The Bellman update moves Q(s,a) toward r + gamma * max Q(s'), or just r at a terminal state.
- In the grid example, after episode 1 only Q[3,Right] = 0.5 is nonzero; reward knowledge propagates backward state by state.
- After 10 episodes Q[Right] = [0.603703, 0.765703, 0.890332, 0.999023], approaching the optimal [0.729, 0.81, 0.9, 1.0].
- Alpha controls learning speed, gamma controls how much the future counts, and exploration is still required in real training.
