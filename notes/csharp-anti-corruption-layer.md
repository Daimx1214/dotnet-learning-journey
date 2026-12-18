# Anti-Corruption Layer (ACL)

When your system integrates with a legacy system or a third-party API, their
model is shaped by their history, not your domain. If their types leak into
your code, your model slowly deforms to match theirs — that is the
"corruption" the anti-corruption layer prevents. The ACL is a translation
boundary: external types enter, your domain types come out, and nothing
outside the layer knows the external model exists.

## The Three Roles

An ACL is usually built from three cooperating pieces:

- **Facade** — a simplified interface over the external system's messy API,
  exposing only the operations you actually need, in your terms.
- **Adapter** — implements your interface by calling the external system,
  converting protocols, auth, paging, and error shapes.
- **Translator** — converts data between the external model and your domain
  model: field renames, code tables, unit conversions, splitting/merging.

In small integrations one class plays all three roles; the important thing is
that the translation happens in exactly one place.

## Worked Example: Legacy Customer DTO

A legacy CRM returns customers with a single name field, a status code, and
dates as strings. Your domain wants a structured `Customer` with a status
enum and real dates.

```csharp
// Their model — only the ACL may reference this
public class LegacyCustomerDto
{
    public string CustId { get; set; } = "";
    public string FullName { get; set; } = "";
    public int StatusCode { get; set; }        // 1=active, 2=suspended, 9=closed
    public string Created { get; set; } = "";  // "20240315"
}

// Your model
public enum CustomerStatus { Active, Suspended, Closed }
public record Customer(string Id, string Name, CustomerStatus Status, DateOnly CreatedOn);

public static class LegacyCustomerTranslator
{
    public static Customer ToDomain(LegacyCustomerDto dto) => new(
        Id: dto.CustId,
        Name: dto.FullName.Trim(),
        Status: dto.StatusCode switch
        {
            1 => CustomerStatus.Active,
            2 => CustomerStatus.Suspended,
            9 => CustomerStatus.Closed,
            _ => throw new InvalidOperationException(
                     $"Unknown legacy status code {dto.StatusCode}")
        },
        CreatedOn: DateOnly.ParseExact(dto.Created, "yyyyMMdd"));
}
```

Note the translator fails loudly on an unknown status code instead of
guessing — silently mapping unknown values to a default is how corrupt data
enters a clean model.

## Where the ACL Sits

```
Your domain  ->  ICustomerDirectory (your interface)
                      ^
                 LegacyCustomerAdapter (ACL: facade + adapter + translator)
                      ^
                 Legacy CRM API (their model)
```

Your code depends only on `ICustomerDirectory`. If the legacy system is
replaced, you write a new adapter and the domain never notices. The ACL is
also the right place to absorb their quirks: retries, rate limits, their
error codes mapped to your exceptions, and caching if their API is slow.

## When You Need One

Any integration where the other model differs from yours in vocabulary or
structure — which is nearly all of them. Skip it only for trivial pass-through
data you never interpret. The cost is a bit of mapping code; the payoff is a
domain model that stays yours.

## Key Takeaways

- The ACL translates external models into your domain model at one boundary.
- Facade simplifies their API, adapter calls it, translator converts the data.
- External types must never leak past the layer into domain code.
- Fail loudly on unmappable values rather than silently defaulting them.
