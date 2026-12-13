# SQL Server HASHBYTES

`HASHBYTES` computes a cryptographic hash of a value inside SQL Server and
returns it as `varbinary`. It is handy for change detection, deduplication,
and comparing large values cheaply — and the wrong tool for passwords.

## Syntax and Algorithms

```sql
SELECT HASHBYTES('SHA2_256', 'abc');
-- 0xBA7816BF8F01CFEA414140DE5DAE2223B00361A396177A9CB410FF61F20015AD
```

Supported algorithm names: `SHA2_256`, `SHA2_512`, and the legacy `MD5`,
`SHA1`, `SHA` (SHA-1). MD5 and SHA1 are deprecated and collision-prone; use
`SHA2_256` (32-byte output) or `SHA2_512` (64-byte output) for anything new.

Input can be `varchar`, `nvarchar`, or `varbinary`. Note that `'abc'` and
`N'abc'` hash differently, because the underlying bytes differ (UTF-16 for
`nvarchar`). Pick one representation and stay consistent.

## The 8000-Byte Limit

Input is limited to 8000 bytes. Passing a larger `varchar(max)` value
returns `NULL` rather than hashing a prefix:

```sql
SELECT HASHBYTES('SHA2_256', REPLICATE(CAST('a' AS varchar(max)), 8001));
-- NULL
```

For large content, hash in the application layer, or hash a stored
digest/chunking scheme — do not silently store the `NULL`.

## Output Format

The result is binary. For display or comparison as text, convert to hex
(style 2 = hex without the `0x` prefix):

```sql
SELECT CONVERT(varchar(64), HASHBYTES('SHA2_256', 'abc'), 2);
-- BA7816BF8F01CFEA414140DE5DAE2223B00361A396177A9CB410FF61F20015AD
```

Store hashes as `binary(32)` for SHA2_256, not as hex text: half the size,
and comparisons stay binary.

## Change Detection and Dedup

Store a hash of the columns you care about and compare hashes instead of
every column:

```sql
UPDATE t
SET RowHash = HASHBYTES('SHA2_256',
        CONCAT_WS('|', Name, Email, City))
FROM dbo.Customer AS t;
```

`CONCAT_WS` skips NULLs, which can make different rows collide in the
concatenation (`'a', NULL` vs `'a'`); include explicit NULL markers if that
distinction matters, e.g. `ISNULL(Email, '<null>')`. A unique index on the
hash column then enforces deduplication.

## Not for Passwords

A single fast SHA-256 pass is exactly what password cracking hardware
wants. Passwords need a salted, deliberately slow KDF (bcrypt, Argon2,
PBKDF2) computed in the application, with a unique salt per user.
`HASHBYTES` has no salt and no work factor — never store
`HASHBYTES('SHA2_256', @Password)`.

## Key Takeaways

- `HASHBYTES('SHA2_256', value)` returns a 32-byte `varbinary` digest.
- MD5/SHA1 are deprecated; SHA2_256/SHA2_512 are the current choices.
- Input over 8000 bytes returns `NULL` — check for it.
- `varchar` vs `nvarchar` inputs hash differently; be consistent.
- Great for change detection/dedup; never for passwords (use a salted KDF).
