# Managing a Finite Context Window

Every model has a context window: the maximum number of tokens it
can consider at once, counting the system prompt, conversation
history, retrieved documents, tool results, and its own reply. Long
conversations and agent loops eventually fill it. Context management
is the set of techniques for deciding what stays, what is compressed,
and what is dropped, so the model keeps the information that matters.

## How It Works

- **Token budgeting**: reserve space first — system prompt, tools,
  and room for the reply — then give history and retrieval whatever
  remains. Budget explicitly; do not just append until it breaks.
- **Truncation**: drop the oldest messages when over budget. Simple
  and predictable, but the model forgets early facts (names,
  decisions) without warning.
- **Sliding window**: keep the most recent N messages verbatim and
  drop the rest — truncation with a fixed-size window, common in
  chatbots.
- **Summarization**: periodically compress older turns into a short
  summary ("user is planning a trip to Lahore in March, budget
  Rs 50k, prefers trains") and keep recent turns verbatim. Preserves
  gist at a fraction of the tokens, at the cost of detail and one
  extra model call.
- **Retrieval over history**: store everything externally and pull
  back only the pieces relevant to the current message, like RAG
  over your own conversation.
- **Pinning**: never drop certain items — system instructions, the
  current task, key facts — regardless of age.

## Worked Example

A model has an 8,192-token window. The system prompt takes 600
tokens and we reserve 1,024 tokens for the reply:

```text
history budget = 8,192 − 600 − 1,024 = 6,568 tokens
```

If an average message (user + assistant) is 180 tokens, the budget
holds `6,568 / 180 ≈ 36` messages (`36 × 180 = 6,480` tokens).
Summarization stretches this: compressing 20 old messages
(`20 × 180 = 3,600` tokens) into a 400-token summary saves
`3,600 − 400 = 3,200` tokens — room for about `3,200 / 180 ≈ 17`
more verbatim messages, while keeping the gist of the old ones.

## Code Sketch

```csharp
List<Message> FitToBudget(List<Message> history, int budgetTokens)
{
    var pinned  = history.Where(m => m.Pinned).ToList();       // never drop
    var recent  = new List<Message>();
    int used = pinned.Sum(m => m.Tokens);

    // Walk newest-first, keep verbatim while budget allows.
    foreach (var msg in history.Where(m => !m.Pinned).Reverse())
    {
        if (used + msg.Tokens > budgetTokens) break;           // older = summarized
        recent.Add(msg);
        used += msg.Tokens;
    }
    recent.Reverse();
    return pinned.Concat(recent).ToList();
}
```

## Key Takeaways

- Budget tokens explicitly: system + tools + reply reserve first,
  history gets what is left.
- Truncation/sliding window is simple but silently forgets;
  summarization keeps the gist for far fewer tokens.
- Pin critical facts and instructions so they are never dropped.
- Retrieval over stored history scales beyond any fixed window.
