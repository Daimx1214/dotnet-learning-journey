# Early Stopping

Early stopping is the simplest defense against overfitting: watch the
validation loss while training, and stop when it stops improving,
keeping the weights from the best epoch rather than the last one. As a
model trains, training loss keeps falling, but validation loss typically
falls, bottoms out, then rises as the model starts memorizing noise.
Early stopping catches the bottom of that curve without needing to guess
the right number of epochs in advance.

## How It Works

Split off a validation set the model never trains on. After each epoch,
evaluate validation loss. Track the best (lowest) value seen and the
weights that produced it. Two knobs control stopping: patience, how many
consecutive non-improving epochs to tolerate before stopping, and
min_delta, the smallest improvement that counts as real rather than
noise. When patience runs out, training halts and the best-epoch weights
are restored — restoring matters, because the final weights are the
overfitted ones. It works as a form of regularization: stopping early
limits how far weights can drift toward memorizing the training set,
similar in effect to weight decay. It requires a validation set large
enough that its loss is a reliable signal.

## Worked Example

Validation loss per epoch: 0.90, 0.75, 0.65, 0.58, 0.54, 0.52, 0.515,
0.518, 0.521, 0.525, with patience 3.

- Epochs 1–7 improve steadily; epoch 7 reaches the best, 0.515.
- Epoch 8: 0.518 — worse, wait count 1.
- Epoch 9: 0.521 — worse, wait count 2.
- Epoch 10: 0.525 — worse, wait count 3 = patience, so stop.

Training halts at epoch 10 and the epoch-7 weights (validation 0.515) are
restored, discarding three epochs of overfitting. Meanwhile training
loss kept dropping: suppose it was 0.41 at epoch 7 and 0.33 at epoch 10.
The generalization gap (validation − training) grew from
0.515 − 0.41 = 0.105 to 0.525 − 0.33 = 0.195 — the model was fitting the
training data better and everything else worse. Without early stopping,
running to epoch 10 would have shipped the worse model.

```csharp
// Early stopping tracker: call after each epoch with validation loss.
// Returns true when training should stop; BestEpoch holds the epoch
// whose weights should be restored.
class EarlyStopping
{
    private readonly int _patience;
    private readonly double _minDelta;
    private int _wait;
    public double BestLoss { get; private set; } = double.PositiveInfinity;
    public int BestEpoch { get; private set; }

    public EarlyStopping(int patience = 3, double minDelta = 0.0)
        => (_patience, _minDelta) = (patience, minDelta);

    public bool ShouldStop(int epoch, double valLoss)
    {
        if (valLoss < BestLoss - _minDelta)
        {
            BestLoss = valLoss;
            BestEpoch = epoch;
            _wait = 0;
            return false;
        }
        return ++_wait >= _patience;
    }
}
```

## Complexity and Pitfalls

The cost is one validation pass per epoch plus storing a copy of the best
weights. Pitfalls: patience too small stops during a temporary plateau
that learning-rate schedules often break through (loss curves can dip
again after a rate drop); patience too large wastes compute and risks
restoring stale weights if checkpointing is buggy. A tiny or leaky
validation set gives a noisy or optimistic signal — never tune on the
test set, and never let validation data into training. Also monitor the
right metric: if accuracy matters but loss is watched, the "best" epoch
by loss may not be best by accuracy. Finally, early stopping interacts
with learning-rate schedules; a cosine schedule planned for 100 epochs
behaves badly if stopped at 20, so plan them together.

## Key Takeaways

- Stop when validation loss stops improving; restore best-epoch weights,
  not final weights.
- Example: best epoch 7 (0.515), patience 3 stops at epoch 10 after
  0.518, 0.521, 0.525.
- The generalization gap widening (0.105 → 0.195) is the overfitting
  signal early stopping acts on.
- Tune patience and min_delta; guard against plateaus and noisy
  validation sets.
