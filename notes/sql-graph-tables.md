# SQL Server Graph Tables (SQL)

SQL Server graph tables model nodes and edges as first-class tables, so multi-hop questions — "friends of friends", "how is this account connected to that fraud ring" — become one `MATCH` clause instead of a chain of self-joins. They are still ordinary tables underneath: you can index them, constrain them, and query them with normal T-SQL alongside graph syntax.

## Creating Node and Edge Tables

A node table is a normal table marked `AS NODE`; an edge table is marked `AS EDGE` and gains three system columns automatically:

```sql
CREATE TABLE Person (
    PersonId INT PRIMARY KEY,
    Name NVARCHAR(100)
) AS NODE;

CREATE TABLE Knows (
    Since DATE
) AS EDGE;
```

Every node row gets an implicit `$node_id` (a JSON string like `{"type":"node","schema":"dbo","table":"Person","id":0}` that uniquely identifies the row). Every edge row gets `$edge_id`, plus `$from_id` and `$to_id` pointing at the two node rows it connects. You insert nodes with plain `INSERT`, and edges by referencing node ids:

```sql
INSERT INTO Person VALUES (1, 'Aisha'), (2, 'Bilal'), (3, 'Chen');

INSERT INTO Knows ($from_id, $to_id, Since)
SELECT p1.$node_id, p2.$node_id, '2023-05-01'
FROM Person p1, Person p2
WHERE p1.PersonId = 1 AND p2.PersonId = 2;
```

## MATCH: Pattern Queries

`MATCH` describes the shape of the path you want, with aliases bound to node and edge tables:

```sql
-- Friends of Aisha.
SELECT p2.Name
FROM Person p1, Knows k, Person p2
WHERE MATCH(p1-(k)->p2)
  AND p1.Name = 'Aisha';

-- Friends of friends (two hops), excluding Aisha herself.
SELECT DISTINCT p3.Name
FROM Person p1, Knows k1, Person p2, Knows k2, Person p3
WHERE MATCH(p1-(k1)->p2-(k2)->p3)
  AND p1.Name = 'Aisha'
  AND p3.Name <> 'Aisha';
```

The arrow direction matters: `(k)->` follows the edge from `$from_id` to `$to_id`, while `<-(k)-` walks it backwards. `MATCH` can also express triangles, diamonds, and branching patterns in a single clause — shapes that would need several self-joins in relational SQL.

## SHORTEST_PATH: Variable-Length Paths

When the hop count is not fixed, `SHORTEST_PATH` finds the shortest route between two nodes:

```sql
-- Shortest chain of introductions from Aisha to Chen.
SELECT p1.Name AS FromPerson, STRING_AGG(p2.Name, ' -> ') AS Path
FROM Person p1, Knows k, Person p2
WHERE MATCH(SHORTEST_PATH(p1(-(k)->p2)+))
  AND p1.Name = 'Aisha'
  AND p2.Name = 'Chen';
```

The `+` after the pattern means "one or more repetitions", and `{1,3}` limits it to one-to-three hops. `LAST_NODE` and `STRING_AGG` are handy companions: `STRING_AGG` turns the intermediate nodes into a readable path string. Use `SHORTEST_PATH` when you need reachability or distance, and fixed-length `MATCH` when you need exactly N hops.

## When Graphs Beat Joins

Graph tables win when the question is about *paths through* data rather than *rows in* data:

- Social and recommendation features ("people you may know", "customers who bought this also...").
- Fraud and investigation work (shared devices, shared addresses, money trails).
- Hierarchies and networks with variable depth: org charts, supply chains, dependency graphs.
- Any query where the number of joins depends on the data, not on the query — recursive CTEs can do this too, but `MATCH` reads far better.

Relational tables still win for flat reporting, aggregations, and anything where a fixed set of joins answers the question. A graph edge is also just a row: a `Knows` table with a million edges is still a million-row table, so index `$from_id` and `$to_id` (SQL Server creates these indexes for you on edge tables) and keep edge tables narrow.

## Key takeaways

- `AS NODE` and `AS EDGE` turn ordinary tables into a graph; edges link rows via `$from_id` / `$to_id`.
- `MATCH(p1-(k)->p2)` expresses a path pattern in one clause instead of chained self-joins.
- `SHORTEST_PATH` with `+` or `{1,3}` handles variable-length routes and reachability.
- Graph tables shine for multi-hop, variable-depth questions (social, fraud, networks); fixed joins still win for flat reporting.
- Edges are rows, so keep them narrow and let SQL Server's automatic edge indexes do their work.
