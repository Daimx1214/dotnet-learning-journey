# In-Context Learning

In-context learning is a language model's ability to pick up a task from
examples placed in the prompt, with no weight updates at all. Show it a few
input/output pairs and a new input, and it continues the pattern. The
"learning" happens inside a single forward pass over the context, which is why
the same frozen model can classify, translate, or reformat on demand.

## How It Works

The examples demonstrate the mapping: format, label set, and style. Attention
lets the model compare the new input against the examples and copy the pattern
of the most similar ones — one useful mental model is a soft nearest-neighbour
vote, where examples similar to the query influence the answer more. Zero-shot
(no examples, just instructions), one-shot, and few-shot are points on one
spectrum. More examples usually help up to a point, then returns flatten while
token cost keeps rising, so example selection — relevant, diverse, correctly
labelled — matters more than raw count.

## Worked Example

Imagine three labelled examples with similarities to the query of 0.9 and 0.7
(both "positive") and 0.2 ("negative"). Weight each example by a softmax over
similarity with temperature 0.5, i.e. weights proportional to exp(similarity /
0.5). The normalized weights come out about [0.5217, 0.3497, 0.1286], so the
positive class holds 0.5217 + 0.3497 = 0.8714 of the vote — a confident
positive, driven mostly by the closest example. This is only an analogy for
attention, but it captures why one very similar example can outweigh several
distant ones.

Context budget check: with a 4,096-token window, a 120-token instruction, a
40-token query, and 500 tokens reserved for the answer, 3,436 tokens remain.
At 85 tokens per example, up to 40 examples fit — but 8 examples (680 tokens)
usually capture most of the benefit at a fifth of the cost.

```csharp
// Soft nearest-neighbour vote over in-context examples.
static double[] ExampleWeights(double[] similarities, double temperature)
{
    double[] exps = similarities.Select(s => Math.Exp(s / temperature)).ToArray();
    double sum = exps.Sum();
    return exps.Select(e => e / sum).ToArray();
}

// ExampleWeights([0.9, 0.7, 0.2], 0.5) -> [0.5217, 0.3497, 0.1286]
// Positive vote share = 0.5217 + 0.3497 = 0.8714
```

## Complexity and Pitfalls

Cost grows with every example token on every call, and nothing is retained
between calls — the examples must be resent each time. Pitfalls: example order
and label balance bias predictions (a majority label in the prompt attracts
answers); mislabelled examples teach the wrong task confidently; examples that
are too similar to each other waste budget; and performance can swing with
formatting details, so few-shot prompts need evaluation on held-out inputs, not
vibes. For stable, high-volume tasks, fine-tuning eventually beats paying the
example tax forever.

## Key Takeaways

- The task is specified by examples in the prompt; weights never change.
- Similar examples influence the answer most — in the toy vote, weights
  [0.5217, 0.3497, 0.1286] gave the positive class 0.8714 of the share.
- Returns flatten after a handful of good examples while token cost does not.
- Balance labels, diversify examples, and evaluate the prompt like a model.
