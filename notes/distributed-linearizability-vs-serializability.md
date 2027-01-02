# Linearizability vs Serializability

These two guarantees sound alike but constrain different things. Linearizability is about single operations on a single object respecting real time: once a write completes, every later read must see it. Serializability is about multi-operation transactions: the outcome must equal some serial execution of those transactions, but that serial order need not match real time.

## How It Works

- Linearizability: each operation appears to take effect at one instant between its start and its end.
- If operation A finishes before operation B starts, A must come before B in that order.
- It is normally defined per object, such as one register, one key, or one row.
- Serializability: transactions may interleave, but the final result equals running them one at a time in some order.
- It covers everything a transaction touches, including predicates and multiple rows.
- Serializability alone allows a transaction to read stale data, as long as some serial order explains the result.
- Strict serializability combines both: serializable transactions whose order also respects real time.

## Worked Example

An account starts at 100. Transaction T1 withdraws 20, transaction T2 deposits 50.

- Run serially in either order, the final balance is `100 - 20 + 50 = 130`.
- A serializable database may interleave T1 and T2 internally, but the result must still be 130.
- Now consider a single key `x`, initially 0. A write `x = 1` completes at time 10.
- A read of `x` starts at time 11, after the write finished, and returns 0.
- Since `11 > 10`, the read began after the write completed, so returning 0 violates linearizability.
- A merely serializable system could still explain that stale read by ordering the reader's transaction before the writer's, which linearizability forbids.

So serializability protects transaction invariants; linearizability additionally protects freshness in real time.

## Code Sketch

```csharp
// Linearizable register: after Write returns, later reads see the value.
public sealed class Register
{
    private int _value;
    private readonly object _gate = new();

    public void Write(int value) { lock (_gate) _value = value; }
    public int Read() { lock (_gate) return _value; }
}

// Write(1) completes, then Read() must return 1, never the old 0.
// A serializable transaction instead guarantees an equivalent serial order.
```

- Linearizability is expensive across datacenters because it needs coordination on the read path.
- Serializable isolation in one database does not make each individual read linearizable.
- Always ask which guarantee a product actually claims; marketing often blurs the two.

## Key Takeaways

- Linearizability = real-time order for single operations on one object.
- Serializability = equivalence to some serial order for whole transactions.
- Strict serializability gives both and is what most people intuitively expect.
