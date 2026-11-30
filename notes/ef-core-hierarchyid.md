# HierarchyId in EF Core and SQL Server (EF Core)

A `hierarchyid` is a SQL Server type that stores a node's position inside a tree — an org chart, a category tree, a folder structure — as a single compact value like `/1/3/2/`. It beats the two common alternatives: an adjacency list (`ParentId`) needs recursive CTEs for every subtree query, and a materialized path stored as a string has no type safety or built-in operations.

## Setting It Up in EF Core

`HierarchyId` is not in the core provider. Add the dedicated package and enable it on the SQL Server options:

```bash
dotnet add package Microsoft.EntityFrameworkCore.SqlServer.HierarchyId
```

```csharp
options.UseSqlServer(connectionString, o => o.UseHierarchyId());
```

Then map a property of type `HierarchyId` on your entity:

```csharp
public class Employee
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public HierarchyId Path { get; set; } = HierarchyId.GetRoot();
}
```

`HierarchyId.GetRoot()` returns `/`. A child is created with `GetDescendant`: `parent.Path.GetDescendant(null, null)` appends a new last segment below the parent. Passing existing siblings as arguments lets you insert between them instead of always appending at the end.

## Querying the Tree

The type exposes the tree operations as methods, and EF Core translates them to SQL:

```csharp
var ceo = HierarchyId.Parse("/1/");

// Everyone under the CEO, at any depth.
var reports = db.Employees
    .Where(e => e.Path.IsDescendantOf(ceo))
    .ToList();

// Direct reports only: level = CEO level + 1.
var directReports = db.Employees
    .Where(e => e.Path.IsDescendantOf(ceo) && e.Path.GetLevel() == ceo.GetLevel() + 1)
    .ToList();

// The manager of one employee: its parent node.
var managerPath = employee.Path.GetAncestor(1);
var manager = db.Employees.Single(e => e.Path == managerPath);
```

`IsDescendantOf` includes the node itself, so add `e.Path != ceo` when you want strictly below. `GetLevel()` returns the depth (root is 0), `GetAncestor(n)` walks `n` levels up, and `ToString()` gives the readable `/1/3/2/` form you can show in logs or an admin UI.

## Moving a Subtree

Re-parenting a node means rewriting the path of the node and every descendant. In SQL this is one `UPDATE` using `GetReparentedValue`:

```sql
-- Move the subtree rooted at @oldPath to become a child of @newParent.
UPDATE Employees
SET Path = Path.GetReparentedValue(@oldPath, @newParent)
WHERE Path.IsDescendantOf(@oldPath) = 1;
```

`GetReparentedValue` swaps the old prefix for the new one and keeps the rest of each path intact, so the internal shape of the moved subtree survives. Do the move in a transaction: a half-moved tree is worse than a failed move.

## Indexing for Tree Queries

A plain index on the `hierarchyid` column stores paths in depth-first order — perfect for "whole subtree" queries, which become a contiguous range scan. If you mostly ask "all nodes at level N" or "direct children of X", add a computed `Level` column and index it:

```sql
ALTER TABLE Employees ADD Level AS Path.GetLevel();

-- Depth-first index: subtree queries are range scans.
CREATE INDEX IX_Employees_Path ON Employees (Path);

-- Breadth-first index: level-by-level queries are fast.
CREATE INDEX IX_Employees_Level_Path ON Employees (Level, Path);
```

Depth-first (index on `Path` alone) is the usual default. Breadth-first (index on `Level, Path`) wins when you page through a tree level by level, for example rendering an org chart one row at a time.

## Key takeaways

- `hierarchyid` stores a tree position as one value (`/1/3/2/`); enable it with `Microsoft.EntityFrameworkCore.SqlServer.HierarchyId` and `UseHierarchyId()`.
- `IsDescendantOf` finds a whole subtree, `GetLevel` gives depth, `GetAncestor` walks up — all translate to SQL.
- Build children with `GetDescendant` and move subtrees with `GetReparentedValue` inside a transaction.
- Index `Path` for depth-first subtree scans; index `Level, Path` for breadth-first level queries.
- Prefer `hierarchyid` over a `ParentId` adjacency list when subtree and ancestor queries are frequent.
