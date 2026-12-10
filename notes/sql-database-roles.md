# Database Roles in SQL Server

Permissions in SQL Server are rarely granted to individual users one object
at a time. Instead, users are added to database roles, and permissions are
granted to the roles. This keeps access manageable as people join and leave
a project.

## Fixed Database Roles

Every database ships with built-in roles. The most commonly used are:

- `db_owner` — full control over the database.
- `db_datareader` — can `SELECT` from all tables and views.
- `db_datawriter` — can `INSERT`, `UPDATE`, and `DELETE` in all tables.
- `db_ddladmin` — can create, alter, and drop objects.
- `db_securityadmin` — can manage role membership and permissions.
- `db_backupoperator` — can back up the database.
- `db_denydatareader` / `db_denydatawriter` — explicitly block reads/writes,
  overriding grants from other roles.

```sql
USE MyAppDb;
ALTER ROLE db_datareader ADD MEMBER app_user;
ALTER ROLE db_datawriter ADD MEMBER app_user;
```

## Creating a Custom Role

Fixed roles are coarse. A custom role lets you grant exactly what an
application needs — for example, execute rights on stored procedures only:

```sql
USE MyAppDb;
CREATE ROLE app_executor;

GRANT EXECUTE ON SCHEMA::dbo TO app_executor;

ALTER ROLE app_executor ADD MEMBER app_user;
```

Granting at schema level covers current and future objects in that schema,
which avoids re-granting every time a procedure is added.

## Checking Membership and Permissions

```sql
-- Which roles does a user belong to?
SELECT r.name AS role_name
FROM sys.database_role_members AS m
JOIN sys.database_principals AS r ON r.principal_id = m.role_principal_id
JOIN sys.database_principals AS u ON u.principal_id = m.member_principal_id
WHERE u.name = 'app_user';

-- What can the current user do on a table?
SELECT * FROM sys.fn_my_permissions('dbo.Products', 'OBJECT');
```

`IS_MEMBER('db_owner')` returns 1 if the current user belongs to that role
in the current database, which is handy inside scripts and procedures.

## Removing Members and Dropping Roles

```sql
ALTER ROLE db_datawriter DROP MEMBER app_user;
DROP ROLE app_executor;  -- fails while the role still has members or owns objects
```

## Pitfalls

- `db_owner` is far more power than an application needs. An app login with
  `db_owner` turns a SQL injection bug into full database compromise.
- `db_datareader` includes future tables too — a new sensitive table is
  readable by everyone in the role the moment it is created.
- Deny beats grant: membership in `db_denydatareader` blocks reads even if
  another role grants them.
- Roles are per-database. Being `db_owner` in one database gives no rights
  in another; server-level power comes from server roles like `sysadmin`.

## Key Takeaways

- Grant permissions to roles, and add users to roles — never the reverse.
- Fixed roles like `db_datareader` are broad; custom roles allow least privilege.
- Schema-level grants cover future objects automatically.
- Deny roles override grants, and database roles never cross databases.
