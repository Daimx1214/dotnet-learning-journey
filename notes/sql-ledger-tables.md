# Ledger Tables in SQL

A ledger (append-only) table records every change as a new row and
never updates or deletes history. Balances are derived by summing
entries, which gives a complete audit trail — the model used by
accounting systems, wallets, and inventory movements.

## Schema

```sql
CREATE TABLE account_entries (
    entry_id    BIGINT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    account_id  BIGINT NOT NULL,
    amount      NUMERIC(19,4) NOT NULL,   -- signed: + credit, - debit
    entry_type  TEXT NOT NULL,            -- 'deposit','withdrawal',...
    reference   TEXT NOT NULL,            -- external idempotency key
    created_at  TIMESTAMPTZ NOT NULL DEFAULT now(),
    UNIQUE (reference)
);
```

The `UNIQUE (reference)` constraint makes posting idempotent: a
retried request with the same reference cannot double-apply.

## Posting an entry

```sql
INSERT INTO account_entries (account_id, amount, entry_type, reference)
VALUES (7, 250.00, 'deposit', 'pay-2026-0001')
ON CONFLICT (reference) DO NOTHING;
```

Corrections are new compensating entries, never edits:

```sql
INSERT INTO account_entries (account_id, amount, entry_type, reference)
VALUES (7, -250.00, 'reversal', 'pay-2026-0001-rev');
```

## Deriving the balance

```sql
SELECT COALESCE(SUM(amount), 0) AS balance
FROM account_entries
WHERE account_id = 7;
```

For point-in-time balances, add `AND created_at < $1`. Because rows
are immutable, historical balances never change retroactively.

## Worked example

Entries for account 7:

| entry_id | amount | type |
|----------|--------|------|
| 1 | +1000.00 | deposit |
| 2 | -250.00 | withdrawal |
| 3 | +75.50 | deposit |
| 4 | -75.50 | reversal of entry 3 |

Balance = 1000.00 - 250.00 + 75.50 - 75.50 = **750.00**.
Balance after entry 2 was 750.00 as well, and the ledger proves how
it got there at every step.

## Double-entry variant

In double-entry bookkeeping every transaction posts at least two
rows whose amounts sum to zero (debit one account, credit another),
grouped by a `transaction_id`. The invariant
`SUM(amount) = 0` per transaction catches unbalanced postings, and
the sum over **all** accounts is always zero.

## Performance notes

- Summing millions of rows per balance check gets slow. Maintain a
  cached balance table updated in the same transaction as the insert,
  and periodically verify it against the ledger sum.
- Or store periodic snapshots (closing balance per day) and sum only
  entries after the latest snapshot.
- Index `(account_id, created_at)` for balance and history queries.

## Pitfalls

- Using `FLOAT` for money: use `NUMERIC`/`DECIMAL` exactly.
- Allowing `UPDATE`/`DELETE` through app permissions; revoke them so
  history is tamper-evident.
- Missing idempotency keys: retries then create duplicate money.
- Forgetting that concurrent withdrawals need a guard (check balance
  inside a serialisable transaction or lock the account row).

## Key Takeaways

- Ledgers are append-only; corrections are compensating entries.
- Balance is a `SUM` over signed amounts, auditable at any time.
- Unique references make posting safely retryable.
- Cache balances for speed, but the ledger stays the source of truth.
