# EF Core and SQL Server Vector Search

SQL Server 2025 added a native `vector` data type and vector distance
functions, and EF Core can map them so an application stores embeddings
next to relational data and searches by similarity in one query. This
note covers the shape of that support and where it stops.

## The vector type

A column is declared with a fixed dimension, for example `vector(1536)`
for a common embedding size. The dimension is part of the type, so a
column cannot mix embeddings from two models. In EF Core the property is
typically a `float[]` (or a provider vector type) configured with the
column type, and values are written as JSON-like arrays on the wire.

```csharp
public class Document
{
    public int Id { get; set; }
    public string Title { get; set; } = "";
    public float[] Embedding { get; set; } = [];
}

modelBuilder.Entity<Document>()
    .Property(d => d.Embedding)
    .HasColumnType("vector(1536)");
```

## Searching by distance

SQL Server exposes `VECTOR_DISTANCE(metric, a, b)` with metrics such as
`cosine`, `euclidean`, and `dot`. Smaller cosine distance means more
similar direction. In EF Core you either call a provider function in
LINQ (where supported) or drop to raw SQL with `FromSql` /
`SqlQuery`, parameterising the query vector.

```sql
SELECT TOP (10) Id, Title,
       VECTOR_DISTANCE('cosine', Embedding, @query) AS Distance
FROM Documents
ORDER BY Distance;
```

Ordering by the distance and taking `TOP (k)` is the standard
nearest-neighbour shape. Always filter first (tenant, category, date)
so similarity is computed over the subset you actually want.

## Indexes and scale

A plain scan computes the distance for every row, which is fine for
thousands of rows and painful for millions. SQL Server 2025 adds a
vector index (DiskANN-based) for approximate nearest-neighbour search;
it trades a little recall for a large speed-up. Approximate results
mean the true nearest row can occasionally be missed, which matters
if you later re-rank or audit results.

## Modelling rules

Embeddings are derived data: store the model name and version beside
them, because vectors from different models are not comparable.
Re-embedding a corpus is a migration, not an update. Keep the source
text so you can regenerate, and never edit a vector by hand.

## Pitfalls and complexity

- Dimension mismatch between the query vector and the column fails at
  runtime; validate before querying.
- Cosine distance needs non-zero vectors; an all-zero embedding gives
  meaningless similarity.
- Returning the embedding column in list queries wastes bandwidth;
  project only id, title, and distance.
- Exact search is O(n x d) per query; budget for an index or a
  dedicated vector store as n grows.

## Key Takeaways

- `vector(n)` fixes the dimension in the schema; one model per column.
- `VECTOR_DISTANCE('cosine', ...)` plus `ORDER BY ... TOP (k)` is the
  nearest-neighbour query shape.
- Filter relationally first, then rank by distance.
- Record the embedding model/version; vectors are not portable across
  models.
