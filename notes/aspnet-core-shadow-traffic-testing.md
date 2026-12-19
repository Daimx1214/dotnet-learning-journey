# Shadow Traffic Testing in ASP.NET Core

Shadow traffic (also called mirrored traffic or dark launching) copies real production requests to a new version of a service and throws the new version's responses away. Users keep getting answers from the stable version, while the shadow version is exercised with real request shapes, real data volumes, and real timing. It answers the question a canary cannot safely answer yet: "does the new code survive production-shaped load without errors?"

## How Mirroring Works

A proxy, ingress controller, or service mesh duplicates each selected request: the original goes to the stable service and its response is returned to the caller; the copy goes to the shadow service and its response is logged or compared, then discarded. The caller never waits for the shadow, so shadow latency and shadow failures do not affect users directly. They can still affect them indirectly if the shadow competes for shared resources such as the same database, cache, or downstream APIs.

```
Client ──► Proxy ──► Stable v1 ──► response to client
                └──► Shadow v2 ──► response logged, then discarded
```

## The Side-Effect Problem

This is the part that makes or breaks shadow testing. A copied request is a real request: if the shadow executes it fully, it may write to the database a second time, send a second email, charge a card twice, publish duplicate queue messages, or decrement inventory again. Before mirroring anything, classify endpoints:

| Endpoint type | Safe to mirror as-is? | Mitigation |
| --- | --- | --- |
| Read-only GET | Usually yes | Still watch downstream load |
| Writes to own database | No | Point shadow at an isolated database or read replica |
| Sends email/SMS/push | No | Disable notification senders in shadow config |
| Payments / external calls | No | Stub or sandbox the payment gateway |
| Publishes events | No | Use a separate topic or a no-op publisher |

Common techniques are a dedicated shadow database (often a restored snapshot or a replica), feature flags that disable outbound side effects, and idempotency keys so a duplicated write is recognised and ignored. The safest shadow is one that physically cannot reach production side-effect systems, not one that merely promises not to use them.

## Sampling and Load Cost

Mirroring is not free: every mirrored request costs CPU, memory, network, and downstream capacity roughly equal to serving it for real. Mirroring 100% of traffic to a same-sized shadow doubles that part of the bill and can overload shared dependencies. Sampling controls this: mirror, say, 1–10% of requests, chosen randomly or by consistent hashing on a user or tenant ID so the same user's requests stay together when session-like behaviour matters. Ramp the sample up gradually while watching both the shadow's saturation and the production dependencies it touches.

## Comparing Outputs

Because responses are discarded, their value comes from comparison. Log the shadow response (status code, key fields, latency) alongside the stable response for the same request, then diff them offline. Expect legitimate differences: timestamps, generated IDs, ordering of unordered collections, and data that changed between the two executions. Normalise those fields before diffing, or the comparison drowns in noise. What you are hunting for is systematic divergence: new 500s, missing fields, different totals, much slower queries.

A small ASP.NET Core touch helps here: tag shadow instances so their telemetry is separable, and make side-effect switches explicit configuration rather than code branches scattered around.

```csharp
// Shadow instances run with side effects switched off by configuration.
var shadowMode = builder.Configuration.GetValue<bool>("ShadowMode");
if (shadowMode)
{
    builder.Services.AddSingleton<IEmailSender, NoOpEmailSender>();
    builder.Services.AddSingleton<IPaymentGateway, SandboxPaymentGateway>();
}
```

## When Shadow Testing Fits

Shadow testing shines before a risky rewrite, a framework upgrade, or a data-layer change, where you want production realism with zero user exposure. It does not validate user-visible behaviour (nobody sees the responses), it cannot test flows that depend on the response feeding the next request, and it is weak for write-heavy paths unless isolation is solved. It complements a canary: shadow first to find crashes and divergence, then canary to validate real user impact on a small slice.

## Privacy and Data Handling

Mirrored traffic is production traffic, with real personal data in headers and bodies. The shadow environment therefore inherits production's obligations: encrypt traffic to it, restrict who can read its logs, and avoid logging full request bodies just because responses are being compared. If the shadow runs in a lower-trust environment (a shared staging cluster, for example), scrub or tokenise sensitive fields before mirroring, accepting that scrubbed traffic is slightly less realistic. Decide this before the first mirror, not after an audit asks where production data has been copied.

## Key Takeaways

- Shadow traffic mirrors real requests to a new version and discards its responses, so users are unaffected directly.
- Side effects are the main danger: isolate databases, disable emails and payments, and prefer physical isolation over promises.
- Sampling keeps the extra load and cost bounded; ramp up while watching shared dependencies.
- Compare shadow vs stable responses after normalising timestamps and IDs, and look for systematic divergence.
- Use shadow testing before a canary, not instead of one.
