# Prompt Engineering

Prompt engineering is designing the input text given to a language model so it
reliably produces the output you want, without changing the model's weights. It
covers instructions, examples, output format constraints, and context selection.
Because the model conditions on everything in its context window, small wording
changes can flip behaviour — which makes prompting powerful but also brittle.

## How It Works

A good prompt usually has four parts: a role or task statement, the relevant
context or data, explicit constraints (format, length, what to avoid), and
optionally a few input/output examples (few-shot prompting) that demonstrate the
pattern instead of describing it. Delimiters separate instructions from user
data so the model does not confuse the two. Techniques include asking for a
structured format such as JSON with named fields, decomposing a task into
steps, and giving the model a chance to reason before answering. Every token in
the prompt is processed on every call, so prompt design is also a cost and
latency decision, not only a quality one.

## Worked Example

Budget the tokens of a classification prompt. Suppose the system instruction is
120 tokens, each few-shot example is 85 tokens, the user's input is 40 tokens,
and you reserve 500 tokens for the reply, inside an 8,192-token window:

- With 5 examples, the prompt is 120 + 5 x 85 + 40 = 585 tokens.
- Adding the 500-token reply reserve uses 1,085 tokens, leaving 7,107 free.
- At an illustrative $0.50 per million input tokens, 1,000 calls cost
  585,000 / 1,000,000 x $0.50 = about $0.29 in input tokens alone.
- Trimming each example from 85 to 50 tokens cuts the prompt to 410 tokens, a
  saving of about 29.9% on every call, forever.

So examples should earn their place: keep the few that cover the tricky cases,
and cut decorative text.

```csharp
// Token budget for a few-shot prompt.
static int PromptTokens(int system, int examples, int perExample, int query)
    => system + examples * perExample + query;

// PromptTokens(120, 5, 85, 40) -> 585
// PromptTokens(120, 5, 50, 40) -> 410  (about 29.9% smaller)
```

## Complexity and Pitfalls

Cost and latency grow linearly with prompt length, and attention cost grows
faster still, so long prompts are never free. Pitfalls: instructions buried in
the middle of a long prompt get less attention than those at the start or end;
examples that share an accidental pattern (all answers "yes") teach the wrong
lesson; vague format requests produce unparsable output; and a prompt tuned on
one model version may behave differently on the next, so prompts need tests
like code. User data pasted into a prompt can also contain instructions of its
own (prompt injection), so delimit and validate it.

## Key Takeaways

- Structure prompts as task + context + constraints + examples, with delimiters
  between instructions and data.
- Examples demonstrate the pattern; a handful of well-chosen ones beats a long
  explanation.
- Count tokens: 120 + 5 x 85 + 40 = 585 tokens per call here, and trimming
  examples saved about 29.9%.
- Treat prompts as code — version them and test them when the model changes.
