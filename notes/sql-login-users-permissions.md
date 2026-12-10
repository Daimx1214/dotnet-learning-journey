# Logins, Users, and Permissions in SQL Server

SQL Server security has two layers that beginners often merge into one: a
login is a server-level identity used to connect, while a user is a
database-level identity that permissions attach to. One login maps to at
most one user per database.

## Creating a Login

SQL authentication logins carry their own password; Windows authentication
logins delegate to Active Directory or the local machine:

```sql
-- SQL authentication
CREATE LOGIN app_login WITH PASSWORD = 'Str0ng!Passw0rd';

-- Windows authentication
CREATE LOGIN [DOMAIN\service-account] FROM WINDOWS;
```

## Creating a Database User for the Login

A login alone cannot touch any database. Create a user inside each database
the login needs, mapped with `FOR LOGIN`:

```sql
USE MyAppDb;
CREATE USER app_user FOR LOGIN app_login;
```

The user name and login name do not have to match, though keeping them
aligned avoids confusion. Every database also has a `guest` user (disabled
by default in user databases) and the `dbo` user, which the database owner
and `sysadmin` members map to.

## Granting Permissions

Permissions follow a `GRANT` / `DENY` / `REVOKE` model at several scopes:
server, database, schema, and object.

```sql
USE MyAppDb;

-- Object level
GRANT SELECT, INSERT ON dbo.Products TO app_user;

-- Schema level (covers current and future objects)
GRANT EXECUTE ON SCHEMA::dbo TO app_user;

-- Explicit block that overrides grants
DENY DELETE ON dbo.Products TO app_user;

-- Remove a previous grant or deny
REVOKE INSERT ON dbo.Products FROM app_user;
```

`DENY` always wins over `GRANT`, including grants received through role
membership. `REVOKE` removes both a grant and a deny, returning to neutral.

## Connection Strings

The application connects as the login; SQL Server then resolves the matching
user in the target database:

```text
Server=localhost;Database=MyAppDb;User Id=app_login;Password=Str0ng!Passw0rd;TrustServerCertificate=True;
```

With Windows authentication the string uses `Integrated Security=True`
instead of a user name and password, and the process identity is the login.

## Pitfalls

- "Cannot open database requested by the login" usually means the login has
  no user in that database, or the database name is wrong.
- Restoring a database to another server orphans its users: the user exists
  but its SID no longer matches any login. Fix it with
  `ALTER USER app_user WITH LOGIN = app_login;`.
- Granting permissions directly to users instead of roles becomes
  unmaintainable; prefer role-based grants for anything beyond one-offs.
- The `sa` login and `sysadmin` role bypass all permission checks. Never let
  an application connect as `sa`.

## Key Takeaways

- Logins authenticate to the server; users hold permissions in a database.
- A login needs a mapped user in every database it uses.
- `DENY` overrides `GRANT`; `REVOKE` clears both back to neutral.
- Restored databases can orphan users — remap them with `ALTER USER`.
