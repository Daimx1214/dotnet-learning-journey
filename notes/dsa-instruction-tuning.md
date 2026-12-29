# Instruction Tuning (SFT)

A pretrained language model is a next-token predictor: give it a question and
it might continue with more questions, because that is what raw text looks
like. Instruction tuning — also called supervised fine-tuning (SFT) — fixes this
by training the model on curated examples of instructions paired with good
responses, formatted in a consistent chat template with role markers (system,
user, assistant). After SFT the model reliably answers in the assistant role,
follows the requested format, and stops at the right place. It is the first
stage of turning a base model into a chatbot, before preference tuning methods
like RLHF or DPO refine quality further.

## How It Works

Each training example is a full conversation rendered as one token sequence, but
the loss is masked: tokens belonging to the system and user turns contribute
nothing, and cross-entropy is computed only on the assistant's response tokens
(including the end-of-turn token, so the model learns when to stop). This
teaches "given this instruction, produce this response" without also teaching
the model to generate user prompts. Datasets range from tens of thousands of
human-written examples to millions of synthetic ones distilled from a stronger
model. Quality and diversity matter far more than raw size — a few thousand
excellent examples can outperform a huge noisy set, a finding sometimes called
the LIMA effect. Training is usually a few epochs at a modest learning rate so
the base model's knowledge is steered, not overwritten.

## Worked Example

Suppose one example has a 4-token prompt (masked) and a 3-token response whose
per-token losses during training are 2.3, 1.1, and 0.4 nats:

- Masked loss = (2.3 + 1.1 + 0.4) / 3 = 1.267 nats, a perplexity of
  e^1.267 = 3.55 on the response tokens.
- If prompt tokens were wrongly included with losses of 5.0 each, the mean
  would be (4 x 5.0 + 3.8) / 7 = 3.4 — dominated by prompt prediction the model
  should not be optimizing, diluting the actual teaching signal.
- The mask is what focuses 100% of the gradient on response behavior.

As training proceeds, response loss falls as the model learns both the format
and the style of helpful answers.

```csharp
// SFT loss: mean cross-entropy over assistant tokens only.
static double MaskedLoss(double[] tokenLosses, bool[] isAssistant)
{
    double sum = 0; int count = 0;
    for (int i = 0; i < tokenLosses.Length; i++)
        if (isAssistant[i]) { sum += tokenLosses[i]; count++; }
    return sum / count;
}

// Prompt losses 5.0 x4 (masked), response 2.3, 1.1, 0.4
// MaskedLoss(...) -> 1.267  (perplexity e^1.267 = 3.55)
```

## Complexity and Pitfalls

SFT cost is just standard fine-tuning on the example set — far cheaper than
pretraining, and LoRA is often enough. Pitfalls: training on the prompt tokens
(unmasked loss) wastes capacity and can teach prompt-style generation; too many
epochs overfit to dataset quirks and cause catastrophic forgetting of base
knowledge; inconsistent chat templates between training and inference silently
destroy behavior; and SFT alone cannot teach nuanced preferences between two
plausible answers — that is what RLHF/DPO add afterward.

## Key Takeaways

- Instruction tuning (SFT) trains on instruction/response pairs in a fixed chat
  template.
- Loss is masked to assistant tokens only: 1.267 vs a diluted 3.4 in the
  example.
- Data quality beats quantity; a few epochs at modest learning rate suffice.
- SFT creates the assistant behavior; preference tuning refines it.
