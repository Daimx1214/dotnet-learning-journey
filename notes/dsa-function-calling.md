# Function Calling (Tool Calling) in LLMs

Function calling lets a language model ask the host application to run a
real function — look up the weather, query a database, send an email —
instead of only producing text. The model never executes code itself.
It emits a structured request naming a function and its arguments, the
host validates and runs it, and the result is fed back into the
conversation so the model can continue with real data.

## How It Works

- The host advertises tools to the model as schemas: a name, a
  description, and a JSON Schema for the parameters (types, required
  fields, enums, ranges).
- Given a user request, the model either answers in text or emits one
  or more tool calls: `{ "name": "get_weather", "arguments": { ... } }`.
- The host must validate every call before running it: does the tool
  exist, do the arguments match the schema, is the caller allowed to
  do this? Model output is untrusted input.
- The host executes the function and appends the result as a tool
  message. The model then reads it and either calls another tool or
  writes the final answer.
- Parallel calls: when calls are independent (weather for three
  cities), the model can emit them together and the host runs them
  concurrently, then returns all results in one turn.
- Errors are returned as tool results too, so the model can correct
  its arguments and retry instead of the whole request failing.

## Worked Example

Suppose an app logs 200 tool calls in a day. Validation rejects 14 for
schema violations (missing required field, wrong type) and 6 for
naming a tool that does not exist. Valid calls executed:

```text
200 - 14 - 6 = 180 valid calls
180 / 200 = 0.90, i.e. a 90% first-try valid rate
```

Parallelism: three independent calls each take 400 ms. Run
sequentially they cost `3 × 400 = 1200 ms`. Run in parallel with
50 ms of scheduling overhead they cost `400 + 50 = 450 ms`, a speedup
of `1200 / 450 ≈ 2.67×`. The saving only applies when the calls do
not depend on each other's results.

## Code Sketch

```csharp
// The model proposes; the host disposes.
record ToolCall(string Name, Dictionary<string, object> Args);

async Task<string> ExecuteAsync(ToolCall call)
{
    if (!Tools.TryGetValue(call.Name, out var tool))
        return $"error: unknown tool '{call.Name}'";   // fed back to model

    var errors = tool.Schema.Validate(call.Args);       // never trust the model
    if (errors.Count > 0)
        return $"error: invalid arguments: {string.Join(", ", errors)}";

    var result = await tool.RunAsync(call.Args);        // real execution
    return result.ToJson();                             // becomes a tool message
}
```

## Key Takeaways

- The model decides *what* to call; only the host decides *whether*
  to run it, after schema and permission validation.
- Tool results (including errors) go back into the conversation, so
  the model can chain calls and self-correct.
- Independent calls should be emitted and executed in parallel;
  dependent calls must wait for earlier results.
- A clear tool description and tight schema raise the valid-call
  rate more than any prompt trick.
