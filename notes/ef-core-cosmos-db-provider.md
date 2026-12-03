# EF Core Cosmos DB Provider

## What the Cosmos DB Provider Is

The EF Core Cosmos DB provider (`Microsoft.EntityFrameworkCore.Cosmos`) maps EF Core entities onto Azure Cosmos DB containers. Instead of tables, rows, and joins, you work with containers, items, and partition keys, while keeping the familiar `DbContext`, LINQ, and change-tracking API. It is a good fit when the application already uses Cosmos DB as its store and wants EF Core's mapping and querying on top, and a poor fit when the workload needs relational features such as joins across containers or multi-partition transactions.

Install it with `dotnet add package Microsoft.EntityFrameworkCore.Cosmos` and configure the context with an endpoint, a key, and a database name:

```csharp
protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
{
    optionsBuilder.UseCosmos(
        accountEndpoint: "https://my-account.documents.azure.com:443/",
        accountKey: "<account-key>",
        databaseName: "ShopDb");
}
```

In production the key belongs in configuration or Key Vault, never in source code.

## Container and Partition Key Mapping

Every entity maps to a container. By default the container name is the `DbSet` name, and the partition key is a property named `id` unless you configure otherwise. The partition key decides how items are physically distributed and is the single most important modelling decision: all reads and writes for one partition key value are cheap, while cross-partition queries cost more request units (RUs).

```csharp
protected override void OnModelCreating(ModelBuilder modelBuilder)
{
    modelBuilder.Entity<Order>(entity =>
    {
        entity.ToContainer("Orders");
        entity.HasPartitionKey(o => o.CustomerId);
        entity.HasKey(o => o.Id);
        entity.Property(o => o.Id).ToJsonProperty("id");
    });
}
```

Choose a partition key with high cardinality and even distribution — a customer id or tenant id, not a status field with three values. A hot partition (one key value receiving most of the traffic) throttles the whole container regardless of how much throughput you provision.

## Hierarchical Partition Keys

Cosmos DB supports up to three levels of partition keys, and EF Core 8 and later can map them. A hierarchical key like `(TenantId, CustomerId, OrderId)` lets the store narrow a query through the levels, so a query that filters on all three levels is a single-partition query.

```csharp
modelBuilder.Entity<Order>(entity =>
{
    entity.ToContainer("Orders");
    entity.HasPartitionKey(o => o.TenantId, o => o.CustomerId, o => o.OrderId);
});
```

Order matters: the first key is the coarsest grouping. Queries that filter only on the first level still benefit; queries that filter only on the third level do not, because the store cannot skip levels.

## Discriminator and Owned Entities

Cosmos DB has no tables, so inheritance is stored in a single container with a discriminator field that records the concrete type. EF Core writes the discriminator automatically for a hierarchy mapped to one container. Owned entities are stored as nested JSON inside the owning item rather than as separate items, which matches how document databases are meant to be used: data that is always read together lives in one document.

```csharp
// Inheritance: both types live in the "Products" container,
// distinguished by a discriminator property.
modelBuilder.Entity<Product>().ToContainer("Products");
modelBuilder.Entity<DigitalProduct>().HasBaseType<Product>();
modelBuilder.Entity<PhysicalProduct>().HasBaseType<Product>();

// Owned entity: Address is stored as nested JSON inside the Customer item.
modelBuilder.Entity<Customer>().OwnsOne(c => c.Address);
```

A `Customer` with an owned `Address` serialises to a single JSON document:

```json
{
  "id": "customer-1",
  "name": "Daim Ali",
  "Address": { "Street": "1 Main Road", "City": "Multan" }
}
```

## Querying and Change Tracking

LINQ queries translate to Cosmos DB SQL API queries. Point reads (lookup by `id` and partition key) are the cheapest operation; range and cross-partition queries cost more RUs and are subject to the container's throughput limit. `SaveChanges` writes each changed item as an individual operation, and EF Core tracks entities exactly as it does for relational providers, so the usual `Add`, `Update`, and `Remove` patterns work unchanged.

## Limitations

- **No migrations.** The provider does not generate migrations; containers are created on demand with the configured throughput, and schema changes are your responsibility.
- **No transactions across partitions.** A transaction (via `IDbContextTransaction`) only works within a single logical partition. Operations spanning partitions cannot be atomic.
- **No joins across containers.** LINQ queries run against one container; there is no equivalent of a relational join.
- **Limited query translation.** Some LINQ operators translate poorly or not at all, and raw SQL via `FromSqlRaw` is supported only in a limited form. Check the translation of anything unusual before relying on it.
- **No schema enforcement.** Cosmos DB is schemaless, so a document written by another application with different fields will not fail at write time; it fails (or silently maps to defaults) at read time.

## Key Takeaways

- The Cosmos DB provider maps entities to containers and items, keeping the `DbContext` and LINQ API while the store underneath is a document database.
- The partition key is the key modelling decision: pick a high-cardinality key, and use hierarchical partition keys when queries naturally filter through several levels.
- Inheritance is stored in one container with a discriminator, and owned entities are nested JSON inside the owning document.
- There are no migrations and no transactions across partitions; transactions only work within a single logical partition.
- Point reads by `id` and partition key are cheap, cross-partition queries cost more RUs, and there are no joins across containers.
