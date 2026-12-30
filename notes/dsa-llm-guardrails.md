# LLM Guardrails: Layered Defence

Guardrails are the checks wrapped around a language model to keep it
safe and on-task: screening what goes in, screening what comes out,
and refusing or redacting when a boundary is crossed. No single
filter is reliable — models can be jailbroken and filters have false
positives — so production systems layer several independent checks,
each catching what the others miss.

## How It Works

- **Input filters** run before the model: block or flag prompt
  injection attempts, disallowed requests, and oversized inputs;
  detect and redact PII (emails, card numbers, IDs) so it never
  reaches the model or the logs.
- **System-level constraints**: the system prompt defines role and
  refusal behaviour, and tool permissions limit what the model can
  actually do even if it is talked into trying.
- **Output filters** run after generation: check for leaked system
  prompt text, PII the model reproduced, disallowed content, and
  format violations before anything reaches the user.
- **Refusal handling**: a refusal should be short, honest, and offer
  a safe alternative where one exists ("I can't help with that, but
  I can help with X").
- **Layering**: independent layers multiply protection. If layer one
  misses an attack, layer two gets its own chance; an attacker must
  beat every layer, while each layer only needs to catch its share.
- **Logging and review**: record flagged inputs/outputs (with PII
  redacted) so new attack patterns become new filter rules.

## Worked Example

A day of traffic: 1,000 inputs, of which 40 are attacks and 960 are
legitimate. The input filter catches 36 attacks and wrongly flags 12
legitimate inputs.

```text
recall (attacks caught)   = 36 / 40 = 0.90  (90%)
false positive rate       = 12 / 960 = 0.0125  (1.25%)
precision of flags        = 36 / (36 + 12) = 0.75  (75%)
```

Now add an output filter that catches 3 of the 4 attacks that slipped
through. Combined recall becomes `(36 + 3) / 40 = 39 / 40 = 0.975`,
i.e. 97.5% of attacks stopped, up from 90% with one layer. The cost
side matters too: at a 1.25% false positive rate, roughly 1 in 80
real users gets blocked or challenged, which is why flagging for
review is often better than hard-blocking on a single layer's word.

## Code Sketch

```csharp
async Task<string> GuardedReplyAsync(string userInput)
{
    var input = InputFilter.Check(userInput);       // injection, PII, policy
    if (input.Blocked) return Refusal(input.Reason);

    string clean = PiiRedactor.Redact(userInput);  // strip emails, IDs, cards
    string draft = await Model.CompleteAsync(clean);

    var output = OutputFilter.Check(draft);         // leaks, PII, policy
    if (output.Blocked) return Refusal(output.Reason);

    return PiiRedactor.Redact(draft);               // belt and braces
}
```

## Key Takeaways

- Guard both directions: input filters stop attacks and PII going
  in; output filters stop leaks coming out.
- Layers multiply: two imperfect filters together stop far more
  than either alone.
- Watch false positives as closely as recall — blocking real users
  is a product failure, not a safety win.
- Tool permissions are a guardrail too: limit what the model can do,
  not just what it can say.
