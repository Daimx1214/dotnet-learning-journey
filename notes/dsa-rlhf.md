# RLHF (Reinforcement Learning from Human Feedback)

Instruction tuning teaches a model to answer, but "which of these two good
answers is better?" is hard to express as a fixed target text. RLHF captures
that judgment directly: humans compare pairs of model responses and pick the
better one, a reward model learns to predict those preferences, and the
language model is then optimized by reinforcement learning (classically PPO) to
produce responses the reward model scores highly. This pipeline — SFT, reward
model, RL — is what turned GPT-3 into InstructGPT and ChatGPT, aligning raw
capability with helpfulness, honesty, and harmlessness as judged by people.

## How It Works

First, for each prompt, sample several responses from the SFT model and have
annotators rank them. The reward model, usually the same architecture with a
scalar head, is trained with the Bradley-Terry loss: it should assign a higher
score to the chosen response than the rejected one, with probability
sigmoid(r_chosen - r_rejected). Then PPO fine-tunes the policy to maximize
reward minus a KL penalty, beta * KL(policy || SFT model), which keeps the
policy from drifting into degenerate text that games the reward model
(reward hacking). The KL term anchors the model to fluent, SFT-like behavior
while the reward term pushes quality up. Newer methods like DPO skip the
explicit reward model and PPO, optimizing the preference loss directly on the
policy, but the preference data and the underlying Bradley-Terry model are the
same.

## Worked Example

A reward model scores a chosen response r_chosen = 2.0 and a rejected one
r_rejected = 0.5:

- Bradley-Terry probability that the chosen response is preferred:
  sigmoid(2.0 - 0.5) = sigmoid(1.5) = 0.818.
- The training loss for this pair is -ln(0.818) = 0.201. A coin-flip reward
  model (equal scores) would have loss ln 2 = 0.693, so 0.201 shows the model
  has learned a clear preference here.
- During PPO, suppose a response earns reward 3.0 but drifts from the SFT model
  by KL = 4 nats with beta = 0.1: the shaped reward is 3.0 - 0.1 x 4 = 2.6,
  so drifting too far directly eats the reward.

```csharp
// Bradley-Terry preference probability and loss.
static double Sigmoid(double x) => 1.0 / (1.0 + Math.Exp(-x));

static double PreferenceLoss(double rChosen, double rRejected)
    => -Math.Log(Sigmoid(rChosen - rRejected));

// PreferenceLoss(2.0, 0.5) -> 0.201   (P = sigmoid(1.5) = 0.818)
// PreferenceLoss(1.0, 1.0) -> 0.693   (no preference learned)
// Shaped reward: 3.0 - 0.1 * 4 = 2.6 after the KL penalty.
```

## Complexity and Pitfalls

RLHF is operationally heavy: it needs human preference data, a reward model,
and a PPO loop holding policy, reference, reward, and value models in memory at
once. Pitfalls: reward hacking, where the policy exploits reward-model blind
spots and produces verbose or sycophantic text; over-optimization, where more
PPO steps raise reward while real quality falls; annotator disagreement baked
into the reward; and KL coefficient mis-tuning — too small invites collapse,
too large prevents improvement.

## Key Takeaways

- RLHF = human preference pairs -> reward model -> PPO with a KL anchor to the
  SFT model.
- The reward model is trained with the Bradley-Terry loss
  -ln sigmoid(r_chosen - r_rejected); 2.0 vs 0.5 gives loss 0.201.
- The KL penalty (beta x KL) is the guardrail against reward hacking.
- DPO optimizes the same preference objective without a separate reward model.
