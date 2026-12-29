# LoRA Fine-Tuning

Full fine-tuning updates every weight in a model, which for a multi-billion
parameter model means storing gradients and optimizer states several times the
model's size. LoRA (Low-Rank Adaptation, Hu et al., 2021) freezes the pretrained
weights entirely and learns only a small low-rank correction to selected weight
matrices. The observation behind it: the change a fine-tune makes to a weight
matrix is approximately low-rank, so it can be factored into two thin matrices
with far fewer parameters. Training becomes cheap enough for a single consumer
GPU, and each task's adapter is a small file you can swap in and out.

## How It Works

For a frozen weight matrix W of shape d x d, LoRA learns A (r x d) and B (d x r)
with rank r much smaller than d, and the effective weight becomes
W + (alpha / r) * B * A. A starts random and B starts at zero, so training
begins exactly at the pretrained model. Only A and B receive gradients; W never
changes. At inference you can either merge B*A into W for zero extra latency, or
keep adapters separate and hot-swap them per task or per user. LoRA is usually
applied to the attention projections (query and value at minimum), sometimes to
all linear layers. QLoRA goes further: the frozen base model is stored in 4-bit
quantized form while the LoRA adapters train in higher precision.

## Worked Example

Take one square weight matrix with d = 4,096 (typical for a 7B-class model) and
LoRA rank r = 8:

- Full fine-tuning trains all 4,096 x 4,096 = 16,777,216 parameters in this
  matrix.
- LoRA trains A and B: 2 x 4,096 x 8 = 65,536 parameters — just 0.39% of the
  matrix, a 256x reduction.
- Even at rank r = 16 it is 131,072 parameters, 0.78%.
- Applied to the query and value matrices of all 32 layers, total trainable
  parameters are 32 x 2 x 65,536 = 4,194,304 — about 4.2M, small enough that
  the adapter file is a few megabytes and optimizer memory is trivial.

```csharp
// Trainable parameters: full fine-tune vs LoRA for one d x d matrix.
static long FullParams(int d) => (long)d * d;
static long LoraParams(int d, int rank) => 2L * d * rank;

// FullParams(4096)    -> 16,777,216
// LoraParams(4096, 8) ->     65,536  (0.39%)
// 32 layers x (Q + V) ->  4,194,304 trainable parameters
```

## Complexity and Pitfalls

Trainable parameters drop from O(d^2) to O(2dr) per adapted matrix, and with
them gradient and Adam optimizer memory (which alone is 8 bytes per trainable
parameter in fp32 moments). Pitfalls: rank too low underfits tasks far from the
pretraining distribution; learning rate needs to be higher than full fine-tuning
(around 1e-4 to 2e-4 is common) because so few parameters move; and forgetting
the alpha/r scaling, which changes the effective step size when you change rank.

## Key Takeaways

- LoRA freezes W and learns a low-rank update B*A with rank r << d.
- At d = 4,096, r = 8: 65,536 trainable parameters instead of 16.7M (0.39%).
- Adapters are tiny, swappable, and mergeable with zero inference overhead.
- QLoRA combines a 4-bit frozen base with LoRA adapters for very cheap training.
