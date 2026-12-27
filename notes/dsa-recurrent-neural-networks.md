# Recurrent Neural Networks

A recurrent neural network (RNN) processes a sequence one step at a
time, carrying a hidden state vector forward as its memory of what it
has seen. The same weights are reused at every time step, so the model
handles sequences of any length — text, audio, time series — with a
fixed parameter count. RNNs were the workhorse of sequence modeling
before LSTMs improved their memory and Transformers replaced recurrence
with attention.

## How It Works

At each step t, the hidden state updates as
h_t = tanh(W_x·x_t + W_h·h_{t−1} + b), where x_t is the current input,
h_{t−1} the previous hidden state, and W_x, W_h, b shared across all
steps. Outputs can be read from h_t at every step (tagging), only at the
end (classification), or fed into a decoder (translation). "Unrolling"
means drawing the recurrence out over time: a 3-step RNN becomes a
3-layer feed-forward network with tied weights, which is how training
works — backpropagation through time (BPTT) sends gradients backward
through the unrolled steps. Parameter count for input size d and hidden
size h is h·(d + h + 1): for d = 10, h = 20 that is 20·31 = 620,
independent of sequence length.

## Worked Example

A scalar RNN with W_x = 0.5, W_h = 0.8, b = 0, starting from h_0 = 0,
reading inputs x = [1, 0.5, −0.5]:

- Step 1: z = 0.5·1 + 0.8·0 = 0.5000, h_1 = tanh(0.5) ≈ 0.4621.
- Step 2: z = 0.5·0.5 + 0.8·0.4621 ≈ 0.6197, h_2 = tanh(z) ≈ 0.5509.
- Step 3: z = 0.5·(−0.5) + 0.8·0.5509 ≈ 0.1907, h_3 ≈ 0.1885.

The final state 0.1885 summarizes the whole sequence, with recent inputs
influencing it most. That recency bias is the RNN's weakness: gradients
flowing back through time get multiplied by W_h (and tanh derivatives
below 1) at every step. With an effective factor of 0.8 per step, after
20 steps the gradient is scaled by 0.8^20 ≈ 0.0115 — nearly vanished,
so the model cannot learn long-range dependencies. With a factor of 1.2
it explodes instead: 1.2^20 ≈ 38.34.

```csharp
// One RNN layer unrolled over a sequence of scalar inputs.
// h_t = tanh(wx * x_t + wh * h_{t-1} + b), weights shared across steps.
static double[] RunRnn(double[] inputs, double wx, double wh, double b)
{
    var states = new double[inputs.Length];
    double h = 0.0; // initial hidden state h_0
    for (int t = 0; t < inputs.Length; t++)
    {
        h = Math.Tanh(wx * inputs[t] + wh * h + b);
        states[t] = h;
    }
    return states;
}
```

## Complexity and Pitfalls

Each step costs O(h·(d + h)) and steps are inherently sequential — a
sequence of length T cannot be parallelized across time, unlike
attention, which is a major reason Transformers won on hardware. The
classic pitfalls are vanishing gradients (long-range dependencies never
learned) and exploding gradients (training blows up); gradient clipping
tames the second, but the first needs architectural fixes — LSTM/GRU
gating, or attention. Truncated BPTT, backpropagating only a limited
window of steps, is a practical compromise for very long sequences.

## Key Takeaways

- h_t = tanh(W_x·x_t + W_h·h_{t−1} + b), same weights every step;
  parameters h·(d + h + 1), e.g. 620 for d = 10, h = 20.
- Example: inputs [1, 0.5, −0.5] give states ≈ 0.4621, 0.5509, 0.1885.
- Gradients multiply per step: 0.8^20 ≈ 0.0115 (vanish) or
  1.2^20 ≈ 38.34 (explode) — the core RNN training problem.
- Sequential processing prevents time-parallel training.
