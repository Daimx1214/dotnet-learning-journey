# LSTM Gates

The Long Short-Term Memory network (LSTM) fixes the vanilla RNN's
vanishing-gradient problem with a separate cell state that runs through
time like a conveyor belt, plus three learned gates that control what is
erased, written, and read. Because the cell state update is mostly
additive, gradients can flow across hundreds of steps — which made LSTMs
the standard for translation, speech, and time series for a decade.

## How It Works

Each step takes input x_t, previous hidden state h_{t−1}, and previous
cell state c_{t−1}, and computes three sigmoid gates (values in 0..1)
and one tanh candidate:

- Forget gate f = σ(W_f·[h_{t−1}, x_t] + b_f): how much of the old cell
  state to keep.
- Input gate i = σ(W_i·[h_{t−1}, x_t] + b_i): how much of the new
  candidate to write.
- Candidate g = tanh(W_g·[h_{t−1}, x_t] + b_g): the proposed new content.
- Output gate o = σ(W_o·[h_{t−1}, x_t] + b_o): how much of the cell to
  expose as the hidden state.

Then c_t = f ⊙ c_{t−1} + i ⊙ g (element-wise), and
h_t = o ⊙ tanh(c_t). If f ≈ 1 and i ≈ 0, the cell passes through
unchanged and so does its gradient — the key to long memory. Four
weight sets means roughly 4× an RNN's parameters: input 10, hidden 20
gives 4·20·(10 + 20 + 1) = 2480 parameters.

## Worked Example

One scalar LSTM cell with x = 0.5, h_prev = 0.2, c_prev = 0.7:

- Forget: f = σ(0.4·0.5 + 0.3·0.2 + 0.1) = σ(0.36) ≈ 0.5890.
- Input: i = σ(0.6·0.5 − 0.2·0.2 + 0.0) = σ(0.26) ≈ 0.5646.
- Candidate: g = tanh(0.8·0.5 + 0.5·0.2 − 0.1) = tanh(0.40) ≈ 0.3799.
- Output: o = σ(0.3·0.5 + 0.4·0.2 + 0.2) = σ(0.43) ≈ 0.6059.

New cell state: c = f·c_prev + i·g ≈ 0.5890·0.7 + 0.5646·0.3799
≈ 0.4123 + 0.2145 ≈ 0.6269. Hidden state:
h = o·tanh(c) ≈ 0.6059·tanh(0.6269) ≈ 0.6059·0.5559 ≈ 0.3368.

So the cell kept about 59% of its old memory, wrote about 56% of the
candidate, and exposed about 61% of the squashed cell as output. Had the
forget gate been near 1 and the input gate near 0, c would have stayed
at 0.7 almost untouched — a memory preserved across the step.

```csharp
// One scalar LSTM step: gates f, i, o are sigmoid, candidate g is tanh.
static (double c, double h) LstmStep(
    double x, double hPrev, double cPrev,
    (double wx, double wh, double b) wf,
    (double wx, double wh, double b) wi,
    (double wx, double wh, double b) wg,
    (double wx, double wh, double b) wo)
{
    static double Sigmoid(double z) => 1.0 / (1.0 + Math.Exp(-z));
    double f = Sigmoid(wf.wx * x + wf.wh * hPrev + wf.b); // forget
    double i = Sigmoid(wi.wx * x + wi.wh * hPrev + wi.b); // input
    double g = Math.Tanh(wg.wx * x + wg.wh * hPrev + wg.b); // candidate
    double o = Sigmoid(wo.wx * x + wo.wh * hPrev + wo.b); // output
    double c = f * cPrev + i * g;
    double h = o * Math.Tanh(c);
    return (c, h);
}
```

## Complexity and Pitfalls

Per step the cost is O(4·h·(d + h)) — four times a vanilla RNN — and,
like all recurrent models, steps cannot be parallelized across time.
Pitfalls: initializing the forget-gate bias to 0 makes the cell forget
by default early in training; the common trick is biasing it to 1 so
memory starts open. LSTMs still struggle with very long dependencies
(thousands of steps) and are slower to train than attention models on
GPUs. The GRU is a leaner two-gate variant that often matches LSTM
quality with fewer parameters.

## Key Takeaways

- Three sigmoid gates (forget, input, output) plus a tanh candidate
  control an additive cell state: c_t = f⊙c_{t−1} + i⊙g.
- Example: f ≈ 0.5890, i ≈ 0.5646, g ≈ 0.3799, o ≈ 0.6059 give
  c ≈ 0.6269 and h ≈ 0.3368 from c_prev = 0.7.
- f ≈ 1, i ≈ 0 passes memory and gradient through unchanged — the fix
  for vanishing gradients over long sequences.
- Cost is ~4× an RNN: 2480 parameters for input 10, hidden 20.
