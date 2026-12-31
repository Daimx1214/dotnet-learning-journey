# Deep Q-Networks (DQN)

A Deep Q-Network approximates the action-value function `Q(s, a)` — the expected discounted return from taking action `a` in state `s` and behaving well afterwards — with a neural network instead of a table. This makes Q-learning usable in state spaces far too large to tabulate, such as raw pixels. The two ingredients that make training stable are experience replay and a separate target network.

## How It Works

- The agent acts epsilon-greedily: with probability `epsilon` it takes a random action, otherwise the action with the highest predicted `Q` value.
- Every transition `(s, a, r, s', done)` is stored in a replay buffer. Training samples random mini-batches from this buffer instead of learning only from the latest step.
- Replay breaks the correlation between consecutive samples (successive states look almost identical) and lets each experience be reused many times, which greatly improves sample efficiency and stability.
- The training target is the Bellman target `y = r + gamma * max_a' Q_target(s', a')`, or just `y = r` if `s'` is terminal. Here `gamma` is the discount factor, often `0.99`.
- `Q_target` is a separate target network: a periodically frozen copy of the main network. Because the target is computed with weights that do not change every step, the goalposts stop moving while the main network chases them — without this, bootstrapping off your own ever-changing predictions can diverge.
- The loss is the squared (or Huber) difference between the main network's prediction `Q(s, a)` and the target `y`, and only the taken action's output is trained on each sample.
- Every so many steps, the target network weights are copied from the main network (hard update), or nudged towards them (soft update).

Exploration is handled separately from the value estimate: epsilon typically starts near 1.0 (mostly random actions) and decays over training towards a small floor such as 0.05, so the agent explores early and exploits later.

The replay buffer is usually large (hundreds of thousands of transitions) and training starts only after it holds enough samples to draw varied mini-batches from.

## Worked Example

Suppose a transition gives reward `r = 1`, the discount is `gamma = 0.99`, and the target network values the next state's actions at, say, `[3.1, 5.2, 4.0]`, so `max_a' Q_target(s', a') = 5.2`.

- Bellman target: `y = 1 + 0.99 * 5.2 = 1 + 5.148 = 6.148`.
- Suppose the main network currently predicts `Q(s, a) = 4.5` for the action taken.
- Temporal-difference error: `y - Q(s, a) = 6.148 - 4.5 = 1.648`.
- Squared loss for this sample: `1.648^2 = 2.716` (before any averaging over the batch).
- With a simple tabular-style update at learning rate `0.1` for illustration, the value would move to `4.5 + 0.1 * 1.648 = 4.6648`; in DQN, gradient descent on the loss does the analogous job across the network weights.

If instead `s'` were terminal with `r = -1`, the target would simply be `y = -1`, with no bootstrapped term, because there is no future return after the episode ends.

## Code Sketch

```csharp
// Bellman target and TD error for one sampled transition.
double BellmanTarget(double reward, double gamma,
                     double[] nextQTarget, bool done)
{
    if (done) return reward;
    return reward + gamma * nextQTarget.Max();
}

double[] nextQ = { 3.1, 5.2, 4.0 };
double y = BellmanTarget(1.0, 0.99, nextQ, done: false); // 6.148
double tdError = y - 4.5;                                  // 1.648
double loss = tdError * tdError;                           // 2.716
Console.WriteLine($"target={y:F3} TD={tdError:F3} loss={loss:F3}");
```

The surrounding machinery — replay buffer sampling, epsilon decay, and periodic target-network copies — is bookkeeping around this core computation.

## Key Takeaways

- DQN replaces the Q-table with a neural network, enabling Q-learning in huge state spaces.
- Experience replay decorrelates samples and reuses past transitions, stabilising and speeding learning.
- A frozen target network stops the Bellman target from moving every step, preventing divergence.
- The target is `r + gamma * max Q_target(s', a')`, or just `r` at a terminal state.
