# ReAct Agents: Reason + Act

ReAct is an agent pattern where a language model alternates between
reasoning about a problem and acting on the world through tools.
Instead of answering in one shot, the model works in a loop —
think, act, observe the result, think again — which lets it gather
information step by step and adjust when reality disagrees with its
plan. The name comes from **Rea**soning + **Act**ing.

## How It Works

Each iteration of the loop has three parts:

- **Thought**: the model states what it knows and what it needs next
  ("I need the order status before I can answer about delivery").
- **Action**: it calls one tool with concrete arguments
  (`get_order_status(order_id: 4815)`).
- **Observation**: the host runs the tool and returns the result,
  which becomes part of the context for the next thought.

The loop ends when the model produces a final answer instead of an
action. A well-built agent also needs hard stopping rules that do not
depend on the model: a maximum iteration count, a token or time
budget, and detection of repeated identical actions (a sign the agent
is stuck in a loop).

Error recovery is built into the pattern: if a tool returns an error
or an unexpected result, the next thought can replan — fix the
arguments, try a different tool, or ask the user. The observation is
ground truth; the thought must adapt to it, not the other way round.

## Worked Example

Token cost of one iteration in a support agent: the thought is about
120 tokens, the action about 40 tokens, and the tool observation
about 300 tokens.

```text
per iteration = 120 + 40 + 300 = 460 tokens
5 iterations  = 5 × 460 = 2,300 tokens
```

With a 4,000-token budget for the agent loop, after 5 iterations
`4,000 − 2,300 = 1,700` tokens remain, enough for roughly
`1,700 / 460 ≈ 3` more iterations. This is why observations should be
trimmed (return the 5 fields that matter, not the whole database row):
observation size, not reasoning, usually dominates the cost.

## Code Sketch

```csharp
async Task<string> RunAgentAsync(string goal, int maxSteps = 8)
{
    var history = new List<string> { $"Goal: {goal}" };

    for (int step = 0; step < maxSteps; step++)
    {
        var reply = await Model.NextAsync(history);   // thought + action, or final

        if (reply.IsFinalAnswer)
            return reply.Text;

        string observation = await Tools.ExecuteAsync(reply.Action);
        history.Add($"Thought: {reply.Thought}");
        history.Add($"Action: {reply.Action}");
        history.Add($"Observation: {observation}");   // ground truth for next loop
    }

    return "Stopped: step budget exhausted.";          // hard stop, not model's choice
}
```

## Key Takeaways

- ReAct interleaves reasoning and tool use: thought → action →
  observation, repeated until a final answer.
- Observations ground the agent in real data and enable recovery
  when a step fails or surprises.
- Always cap iterations and budget outside the model; agents can
  loop forever if you let them.
- Keep observations small — they dominate token cost across steps.
