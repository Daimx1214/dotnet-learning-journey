# Dynamic Data Masking in SQL Server

Dynamic Data Masking (DDM) masks sensitive data at query time for users who do not have the `UNMASK` permission. The data stored on disk is unchanged; only what selected users see in query results is masked. It is a presentation-layer control, not encryption, and it pairs well with Row-Level Security for defence in depth.

## The Four Mask Functions

| Function | Behaviour | Example output |
| --- | --- | --- |
| `default()` | Type-dependent default: `XXXX` for strings, `0` for numbers, `1900-01-01` for dates | `XXXX` |
| `partial(prefix, padding, suffix)` | Shows the first `prefix` and last `suffix` characters, pads the middle | `daim****@example.com` style |
| `email()` | Shows the first character, then `XXX@XXXX.com` | `dXXX@XXXX.com` |
| `random(start, end)` | A random number in the range, different on each query | A value between 30000 and 90000 |

## Masking an Email Address

```sql
CREATE TABLE dbo.Customers
(
    CustomerId INT IDENTITY(1,1) PRIMARY KEY,
    FullName   NVARCHAR(100) MASKED WITH (FUNCTION = 'default()'),
    Email      NVARCHAR(100) MASKED WITH (FUNCTION = 'email()'),
    Phone      NVARCHAR(20)  MASKED WITH (FUNCTION = 'partial(2, "XXX-XXX", 2)'),
    CreditCard NVARCHAR(19)  MASKED WITH (FUNCTION = 'partial(0, "XXXX-XXXX-XXXX-", 4)'),
    Salary     DECIMAL(10,2) MASKED WITH (FUNCTION = 'random(30000, 90000)')
);
GO

INSERT INTO dbo.Customers (FullName, Email, Phone, CreditCard, Salary)
VALUES
    (N'Daim Ali', N'daim@example.com', N'03001234567', N'4111111111111111', 120000.00);
GO

-- As a user WITHOUT the UNMASK permission, the same SELECT returns masked values:
-- FullName: XXXX | Email: dXXX@XXXX.com | Phone: 03XXX-XXX67
-- CreditCard: XXXX-XXXX-XXXX-1111 | Salary: a random value between 30000 and 90000
SELECT FullName, Email, Phone, CreditCard, Salary
FROM dbo.Customers;
```

Notice how each mask fits its data: `email()` for email addresses, `partial()` for card numbers where the last four digits are genuinely useful, and `random()` for a salary where even the approximate value should not leak.

## Adding a Mask to an Existing Column

Masks can be added, changed, or removed without rebuilding the table:

```sql
-- Add a mask to an existing column.
ALTER TABLE dbo.Employees
ALTER COLUMN NationalId ADD MASKED WITH (FUNCTION = 'partial(3, "XXXXX", 2)');

-- Change the mask function on a column.
ALTER TABLE dbo.Employees
ALTER COLUMN NationalId ALTER MASKED WITH (FUNCTION = 'default()');

-- Remove the mask entirely.
ALTER TABLE dbo.Employees
ALTER COLUMN NationalId DROP MASKED;
```

## Controlling Who Sees Real Data

Masking applies to everyone except users with the `UNMASK` permission. Grant it only to roles that genuinely need the real values:

```sql
-- A reporting user sees masked data by default.
CREATE USER ReportReader WITHOUT LOGIN;
GRANT SELECT ON dbo.Customers TO ReportReader;

-- A payroll administrator needs the real salary figures.
CREATE USER PayrollAdmin WITHOUT LOGIN;
GRANT SELECT ON dbo.Customers TO PayrollAdmin;
GRANT UNMASK TO PayrollAdmin;
```

Test masking as the low-privilege user, not as `dbo` or `sysadmin`, because privileged accounts bypass masks entirely:

```sql
EXECUTE AS USER = 'ReportReader';
SELECT FullName, Email, Salary FROM dbo.Customers; -- masked
REVERT;

EXECUTE AS USER = 'PayrollAdmin';
SELECT FullName, Email, Salary FROM dbo.Customers; -- real values
REVERT;
```

## Limitations You Must Know

- **DDM is not encryption.** The real data sits in the table in plain text. Anyone with direct file access, a backup, or sufficient privileges reads it. For data at rest, use Transparent Data Encryption or Always Encrypted instead.
- **Privileged users see everything.** Members of `sysadmin`, `db_owner`, and anyone granted `UNMASK` bypass all masks. DDM protects against over-privileged application accounts and curious report readers, not against administrators.
- **Some columns cannot be masked.** Computed columns, columns using Always Encrypted, columns with a `FILESTREAM` attribute, and columns that are part of a full-text index cannot have a mask. A masked column also cannot be a key in a full-text index.
- **Dependencies break silently.** If a masked column participates in a view, a computed column, or a function, the mask may not apply in the way you expect; verify the actual output for each access path.
- **Masked data can still leak through logic.** A `WHERE Email = 'daim@example.com'` query still matches the real value even when the result is masked, so an attacker can probe values with boolean queries. Combine DDM with Row-Level Security and least-privilege access.

## Combining DDM with Row-Level Security

DDM answers "what values can this user see" while Row-Level Security answers "which rows can this user see". Together they form defence in depth: RLS restricts a regional manager to their own region's rows, and DDM ensures even those rows show masked emails and card numbers.

```sql
-- RLS predicate: a manager only sees their own region.
CREATE FUNCTION dbo.fn_RegionAccess(@RegionId INT)
RETURNS TABLE
WITH SCHEMABINDING
AS
RETURN SELECT 1 AS Access
WHERE @RegionId = CAST(SESSION_CONTEXT(N'RegionId') AS INT);

CREATE SECURITY POLICY dbo.RegionPolicy
ADD FILTER PREDICATE dbo.fn_RegionAccess(RegionId)
ON dbo.Customers
WITH (STATE = ON);
```

With both in place, a compromised reporting account can neither see other regions' rows nor read the real contact details of the rows it can see.

## Key Takeaways

- Dynamic Data Masking masks values at query time for users without `UNMASK`; the stored data is unchanged.
- The four mask functions are `default()`, `partial(prefix, padding, suffix)`, `email()`, and `random(start, end)`; pick the one that fits the data shape.
- Grant `UNMASK` only to roles that genuinely need real values, and always test masking as a low-privilege user.
- DDM is not encryption: `sysadmin` and `db_owner` bypass masks, and the real data is readable from backups or files.
- Computed columns, Always Encrypted columns, and full-text indexed columns cannot be masked.
- Combine DDM with Row-Level Security for defence in depth: RLS limits which rows are visible, DDM limits which values are visible.
