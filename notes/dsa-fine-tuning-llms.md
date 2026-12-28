# Fine-Tuning LLMs: Full, LoRA, and Instruction Tuning

Pre-training teaches a model language; fine-tuning teaches it your
task. Modern practice layers three stages: supervised fine-tuning
(SFT) on instruction/response pairs, then preference tuning (RLHF or
the simpler DPO) to align tone and helpfulness. The practical
question is how many weights to update — all of them, or a small
adapter — because that decides the hardware bill.

## How It Works

Full fine-tuning updates every weight with a small learning rate
(around 1e-5 to 2e-5) for a few epochs. LoRA (Hu et al., 2021)
freezes the base model and learns a low-rank update ΔW = B·A for
selected matrices, where A and B are thin (rank r, often 8–64); at
inference the adapter merges into the weights, adding zero latency.
QLoRA additionally quantizes the frozen base to 4 bits so a 65B model
fits on one GPU. Parameter-efficient methods also reduce catastrophic
forgetting and let you keep many task adapters for one base model.

## Worked Example

LoRA on one 4096 × 4096 attention projection, rank r = 8:

- Full matrix: 4096 × 4096 = 16,777,216 trainable parameters.
- LoRA: A is 8 × 4096, B is 4096 × 8, total 2 × 4096 × 8 = 65,536.
- That is 65,536 / 16,777,216 ≈ 0.39% of the parameters — a 256x
  reduction for that matrix.

Memory tells the same story. Full fine-tuning a 7B model with Adam
in fp32 needs roughly weights 28 GB + gradients 28 GB + Adam moments
56 GB = 112 GB before activations. LoRA trains so few parameters
that optimizer state becomes negligible; the frozen base dominates.

```csharp
// Trainable parameters: full matrix vs LoRA adapter.
static (long Full, long Lora) Trainable(int d, int rank)
    => ((long)d * d, 2L * d * rank);

// Trainable(4096, 8) -> full 16,777,216; LoRA 65,536 (≈0.39%)
```

## Complexity and Pitfalls

Cost scales with dataset tokens × model size for both approaches;
LoRA saves memory and checkpoint size, not much compute. Pitfalls:
too-high learning rate or too many epochs → catastrophic forgetting
and overfitting to a narrow style; low-quality or duplicated SFT data
teaches bad habits faster than good ones; rank too small underfits
genuinely new skills (new language/domain), where full fine-tuning
still wins; and forgetting to evaluate on held-out prompts — training
loss going down is not the same as the model getting better.

## Key Takeaways

- SFT teaches the task, RLHF/DPO teaches preferences; LoRA makes
  both cheap by training a low-rank delta.
- Rank-8 LoRA on 4096²: 65,536 vs 16,777,216 parameters (≈0.39%).
- Full fine-tuning 7B with Adam ≈ 112 GB of state; LoRA sidesteps
  almost all of it.
- Data quality and evaluation matter more than the method choice.
