# SQL Server Transparent Data Encryption (TDE)

Transparent Data Encryption (TDE) encrypts a SQL Server database **at rest**: the data files (`.mdf`, `.ndf`) and the transaction log (`.ldf`) are encrypted on disk. It is transparent because applications, queries, and connection strings do not change — SQL Server decrypts pages in memory as they are read and encrypts them as they are written. It protects against stolen disks, stolen backups, and detached files being read elsewhere. It does **not** protect data in memory, in transit (use TLS for that), or from a user who already has database access.

## What TDE Encrypts

- Database data files and log files on disk.
- Backups of the database — a backup of a TDE database is encrypted too, and can only be restored where the certificate is available.
- Database snapshots are not supported on TDE-encrypted databases.

```sql
-- Nothing here changes for the application. This query works identically
-- with or without TDE; encryption happens below the storage engine.
SELECT CustomerId, Email FROM dbo.Customers WHERE Country = 'PK';
```

## The Key Hierarchy

TDE uses a chain of keys, each protecting the next:

```text
Service Master Key (SMK)
  └─ Database Master Key (DMK) in master
       └─ Certificate (in master)
            └─ Database Encryption Key (DEK) in the user database
                 └─ encrypts the data and log files
```

- **Service Master Key**: created automatically at SQL Server install, protected by the Windows DPAPI / service account.
- **Database Master Key**: one per database, encrypted by the SMK. You create it in `master`.
- **Certificate**: created in `master`, protected by the DMK. This is the piece you must back up — lose it and the database is unrecoverable.
- **Database Encryption Key**: one per database, created in the user database, protected by the certificate. It does the actual page encryption.

## Setup Steps (T-SQL)

```sql
-- 1. Create the database master key in master (once per instance).
USE master;
GO
CREATE MASTER KEY ENCRYPTION BY PASSWORD = 'Use-A-Strong-Password-Here-123!';
GO

-- 2. Create a certificate in master, protected by the database master key.
CREATE CERTIFICATE TDECert
WITH SUBJECT = 'TDE Certificate for MyApp',
EXPIRY_DATE = '2031-12-01';
GO

-- 3. Create the database encryption key in the user database.
USE MyAppDb;
GO
CREATE DATABASE ENCRYPTION KEY
WITH ALGORITHM = AES_256
ENCRYPTION BY SERVER CERTIFICATE TDECert;
GO

-- 4. Turn encryption on. The background encryption scan starts now;
--    large databases take a while to fully encrypt.
ALTER DATABASE MyAppDb SET ENCRYPTION ON;
GO
```

## Checking Encryption Status

```sql
-- Percentage complete, encryption state, and which algorithm/certificate is in use.
SELECT
    DB_NAME(database_id) AS DatabaseName,
    encryption_state,
    percent_complete,
    key_algorithm,
    key_length,
    encryptor_thumbprint
FROM sys.dm_database_encryption_keys;

-- encryption_state values:
--   0 = no DEK, 1 = unencrypted, 2 = encryption in progress,
--   3 = encrypted, 4 = key change in progress, 5 = decryption in progress, 6 = protection change in progress.
```

```sql
-- Which databases have encryption enabled at the database level.
SELECT name, is_encrypted FROM sys.databases WHERE name = 'MyAppDb';
```

## The tempdb Caveat

Enabling TDE on **any** user database automatically encrypts `tempdb` too. That is by design — tempdb can hold copies of your data in temp tables and sorts — but it means:

- Every database on the instance shares the now-encrypted tempdb, with its small CPU cost.
- You cannot turn tempdb encryption off while any user database is TDE-encrypted.
- `tempdb` is re-created on every service restart, so its encryption is re-applied automatically.

## Backing Up and Restoring the Certificate

This is the step that causes real outages when skipped. A backup of a TDE database is useless without the certificate **and its private key**. Back them up immediately after creating the certificate, and store the files somewhere other than the database server.

```sql
USE master;
GO
-- Back up the certificate WITH its private key. Both files are required for restore.
BACKUP CERTIFICATE TDECert
TO FILE = 'D:\Backups\TDECert.cer'
WITH PRIVATE KEY (
    FILE = 'D:\Backups\TDECert.pvk',
    ENCRYPTION BY PASSWORD = 'Another-Strong-Password-456!'
);
GO
```

Restore on another instance:

```sql
USE master;
GO
-- The target instance needs its own database master key first.
CREATE MASTER KEY ENCRYPTION BY PASSWORD = 'Target-Instance-Password!';
GO
CREATE CERTIFICATE TDECert
FROM FILE = 'D:\Backups\TDECert.cer'
WITH PRIVATE KEY (
    FILE = 'D:\Backups\TDECert.pvk',
    DECRYPTION BY PASSWORD = 'Another-Strong-Password-456!'
);
GO
-- Now the TDE database backup can be restored.
RESTORE DATABASE MyAppDb FROM DISK = 'D:\Backups\MyAppDb.bak';
GO
```

If the certificate is lost, the encrypted database and all its backups are **permanently unreadable**. There is no recovery path.

## Performance Note

TDE's cost is CPU, not I/O: pages are decrypted on read and encrypted on write, in memory. Microsoft's guidance and real-world measurements put the overhead at roughly **3–5% CPU** for typical OLTP workloads. It is higher on write-heavy workloads and on servers already CPU-bound, and negligible on I/O-bound ones. The initial encryption scan is the expensive part — it reads and rewrites every page once — so enable TDE during a maintenance window for large databases.

## Key Takeaways

- TDE encrypts data and log files at rest, transparently: no application or query changes are needed.
- The key chain is service master key -> database master key -> certificate -> database encryption key.
- Setup is four statements: `CREATE MASTER KEY`, `CREATE CERTIFICATE`, `CREATE DATABASE ENCRYPTION KEY`, `ALTER DATABASE ... SET ENCRYPTION ON`.
- Monitor progress with `sys.dm_database_encryption_keys`; state 3 means fully encrypted.
- Enabling TDE on any user database also encrypts tempdb, and it stays encrypted until all user databases are decrypted.
- Back up the certificate with its private key immediately, off-server: without it, the database and its backups are unrecoverable.
