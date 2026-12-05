# SQL Server Error Handling

A stored procedure that moves money, updates stock, or inserts an order
with its line items must either finish completely or change nothing.
SQL Server gives you `TRY...CATCH`, `THROW`, and transaction state
functions to make that guarantee — but only if you use them together
correctly.

## TRY...CATCH Basics

`TRY...CATCH` catches errors that occur inside the `TRY` block. The
`CATCH` block can inspect the error, roll back, log, and re-throw.

```sql
BEGIN TRY
    INSERT INTO Orders (Id, Total) VALUES (1, 100);
    INSERT INTO OrderLines (OrderId, ProductId, Qty) VALUES (1, 42, 2);
END TRY
BEGIN CATCH
    SELECT ERROR_NUMBER() AS ErrorNumber,
           ERROR_MESSAGE() AS ErrorMessage,
           ERROR_LINE() AS ErrorLine,
           ERROR_PROCEDURE() AS ErrorProcedure;
    THROW; -- re-throw the original error to the caller
END CATCH
```

The error functions only return values inside the `CATCH` block — outside
it they return `NULL`. `THROW` with no arguments re-throws the exact
error that was caught, preserving its number, message and severity.

## THROW vs RAISERROR

`THROW` is the modern way to raise an error; `RAISERROR` is the legacy
one. Both have a place, but `THROW` should be the default in new code.

```sql
-- THROW: message, error number must be 50000+, state 0-255
THROW 50001, 'Order total must be positive.', 1;

-- RAISERROR: same idea, older syntax; severity 11-19 reaches CATCH
RAISERROR('Order total must be positive.', 16, 1);

-- RAISERROR with formatting, like printf
RAISERROR('Product %d is out of stock (have %d, need %d).', 16, 1,
          42, 3, 10);
```

Differences that matter: `THROW` always uses severity 16 and always
terminates the batch, while `RAISERROR` with severity 10 or below is
just an informational message that does not enter the `CATCH` block.
`THROW` also reports the correct line number; `RAISERROR` reports the
line of the `RAISERROR` call itself. Use `THROW` for new validation
errors, and keep `RAISERROR` only where you need its formatting or its
severity control.

## ERROR_NUMBER, ERROR_MESSAGE and Friends

Inside `CATCH`, these functions describe the error that was caught:

| Function | Returns |
|---|---|
| `ERROR_NUMBER()` | The SQL Server error number (e.g. 547, 2627, 50001) |
| `ERROR_MESSAGE()` | The error text |
| `ERROR_SEVERITY()` | Severity (11–19 = user-correctable, 20+ = fatal) |
| `ERROR_STATE()` | The state code (helps distinguish same-number errors) |
| `ERROR_LINE()` | Line number in the procedure where it failed |
| `ERROR_PROCEDURE()` | Procedure name, or `NULL` for ad-hoc batches |

```sql
BEGIN CATCH
    INSERT INTO ErrorLog (ErrorNumber, ErrorMessage, LoggedAt)
    VALUES (ERROR_NUMBER(), ERROR_MESSAGE(), SYSUTCDATETIME());
    THROW;
END CATCH
```

Capture these values into variables or a log table immediately — the
moment you run another statement, some of them can change. And always
re-throw (`THROW;`) unless you genuinely handled the error: swallowing
an error silently is how data corruption starts.

## Transactions and Errors: XACT_STATE

The critical question in a `CATCH` block is: **is the transaction still
alive?** `XACT_STATE()` answers it:

| Value | Meaning |
|---|---|
| `1` | A transaction is active and can be committed |
| `0` | No transaction is active |
| `-1` | A transaction is active but doomed — it can only be rolled back |

A doomed transaction (`-1`) happens after errors such as a deadlock
victim (1205) or a severity-19+ error: SQL Server has already decided
the transaction cannot commit, and any further write fails until you
roll back. The safe pattern checks `XACT_STATE()` before deciding:

```sql
CREATE PROCEDURE dbo.PlaceOrder
    @OrderId int, @Total decimal(18,2)
AS
BEGIN
    SET NOCOUNT ON;
    BEGIN TRY
        BEGIN TRANSACTION;
        INSERT INTO Orders (Id, Total) VALUES (@OrderId, @Total);
        INSERT INTO OrderLines (OrderId, ProductId, Qty)
            VALUES (@OrderId, 42, 2);
        COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        IF XACT_STATE() <> 0
            ROLLBACK TRANSACTION; -- works for both 1 and -1
        THROW;
    END CATCH
END;
```

`SET XACT_ABORT ON` is a useful companion: with it on, any run-time
error automatically rolls back the transaction, so you cannot
accidentally continue writing after an error in a long procedure.

## Common Error Numbers Worth Knowing

| Number | Meaning | Typical cause |
|---|---|---|
| 2627 | Unique key / PK violation | Duplicate insert |
| 547 | Check or FK constraint violation | Bad reference or value |
| 1205 | Deadlock victim | Two transactions locking in opposite order |
| 8152 | String or binary data truncated | Value too long for the column |
| 8114 | Error converting data type | Bad cast |
| 208 | Invalid object name | Typo in a table name |
| 50000+ | User-defined | Your own `THROW` |

For a deadlock (1205), the right response is usually to retry the whole
transaction a few times — it is a scheduling conflict, not a data error.
For 2627 or 547, retrying will fail again: the data is wrong.

## Worked Example: Transfer That Cannot Half-Complete

Move 100 from account 1 to account 2. The debit must never land
without the credit, and a negative balance must be rejected:

```sql
CREATE PROCEDURE dbo.Transfer
    @From int, @To int, @Amount decimal(18,2)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    BEGIN TRY
        BEGIN TRANSACTION;

        UPDATE Accounts SET Balance -= @Amount WHERE Id = @From;
        IF (SELECT Balance FROM Accounts WHERE Id = @From) < 0
            THROW 50002, 'Insufficient funds.', 1;

        UPDATE Accounts SET Balance += @Amount WHERE Id = @To;
        COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        IF XACT_STATE() <> 0 ROLLBACK TRANSACTION;
        THROW;
    END CATCH
END;
```

Trace it with balances A1 = 150, A2 = 50, transfer 100: debit leaves
A1 = 50 (not negative), credit makes A2 = 150, commit. Balances sum
200 before and after — money is conserved. Transfer 200 instead: debit
leaves A1 = -50, the `THROW` fires, `CATCH` rolls back, both balances
stay 150 and 50. Either both updates land or neither does.

## Key Takeaways

- `TRY...CATCH` with `THROW;` at the end is the standard shape: log
  the error, roll back, and re-throw — never swallow an error silently.
- The `ERROR_*` functions only have values inside the `CATCH` block;
  capture them into variables or a log table immediately.
- `THROW` is the modern raise: severity 16, correct line number, and
  it always terminates the batch. `RAISERROR` survives only for its
  formatting and severity control.
- Check `XACT_STATE()` in the `CATCH` block: `-1` means the transaction
  is doomed and can only roll back; `1` means it can still commit.
- `SET XACT_ABORT ON` makes any run-time error roll the transaction
  back automatically — use it in procedures that write.
- Deadlocks (1205) deserve a retry; constraint violations (2627, 547)
  deserve a fix to the data, not a retry.
