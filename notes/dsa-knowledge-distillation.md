# Knowledge Distillation

Knowledge distillation trains a small "student" model to imitate a large
"teacher" model instead of learning only from hard labels. The teacher's output
probabilities carry extra information — which wrong answers it considered
plausible, and by how much — and that soft signal is often easier to learn from
than a single correct class. It is a standard way to compress a model for
cheaper, faster inference.

## How It Works

Both models produce logits. Dividing the logits by a temperature T before the
softmax "softens" the distribution: T = 1 is the ordinary softmax, and larger T
flattens it so the small probabilities become visible. The student is trained
with a loss that mixes two terms: cross-entropy against the true label, plus a
KL-divergence term matching the student's softened distribution to the
teacher's. Because softening shrinks gradients by roughly 1/T^2, the KL term is
multiplied by T^2 to keep its scale comparable. Typical temperatures are 2 to 4.
Variants distill intermediate features or attention maps, but matching output
distributions is the classic recipe (Hinton et al., 2015).

## Worked Example

Take teacher logits [4, 2, 0] for three classes and soften them:

- At T = 1: probabilities are about [0.8668, 0.1173, 0.0159] — nearly a hard
  label, so class 3 is almost invisible.
- At T = 2: [0.6652, 0.2447, 0.0900] — now the student can see that class 2 is
  much more plausible than class 3.
- At T = 4: [0.5065, 0.3072, 0.1863] — very flat; the ranking survives but the
  confidence gap is mostly washed out.

Suppose the student currently has logits [3, 2, 0], giving [0.5465, 0.3315,
0.1220] at T = 2. The KL divergence from teacher to student is about 0.0291
nats, and scaled by T^2 = 4 the distillation term contributes about 0.1166 to
the loss before weighting. As the student matches the teacher, this term falls
toward zero.

```csharp
// Softmax with temperature: higher T flattens the distribution.
static double[] Softmax(double[] logits, double temperature)
{
    double[] exps = logits.Select(z => Math.Exp(z / temperature)).ToArray();
    double sum = exps.Sum();
    return exps.Select(e => e / sum).ToArray();
}

// Softmax([4, 2, 0], 1) -> [0.8668, 0.1173, 0.0159]
// Softmax([4, 2, 0], 2) -> [0.6652, 0.2447, 0.0900]
// Softmax([4, 2, 0], 4) -> [0.5065, 0.3072, 0.1863]
```

## Complexity and Pitfalls

Training cost is the teacher's inference over the training set plus student
training; inference afterwards is just the small student. Pitfalls: too high a
temperature erases the signal, too low makes it a hard label again; forgetting
the T^2 factor makes the soft term negligible; and a student that is far too
small cannot fit the teacher's function no matter how good the signal is.
Distillation also transfers the teacher's mistakes and biases, so it compresses
a model, it does not fix one.

## Key Takeaways

- The student learns from softened teacher probabilities, not only hard labels.
- Temperature controls how much of the teacher's "dark knowledge" is visible:
  logits [4, 2, 0] go from [0.8668, 0.1173, 0.0159] at T = 1 to a much flatter
  [0.5065, 0.3072, 0.1863] at T = 4.
- The loss mixes label cross-entropy with a T^2-scaled KL term.
- It is a compression technique: cheaper inference, same teacher behaviour,
  including its errors.
