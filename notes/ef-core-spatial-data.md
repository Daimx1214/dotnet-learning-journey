# Spatial Data with EF Core and NetTopologySuite

"Find stores within 5 km" needs geometry types, not two double columns and
hope. EF Core supports spatial data through NetTopologySuite (NTS): you map
properties as NTS `Point`, `Polygon`, etc., and the database does distance
and containment math with a spatial index.

## Setup per Provider

Spatial support is a provider plug-in package:

- SQL Server: `Microsoft.EntityFrameworkCore.SqlServer.NetTopologySuite`,
  enabled with `.UseSqlServer(conn, o => o.UseNetTopologySuite())`
- PostgreSQL/PostGIS: `Npgsql.EntityFrameworkCore.PostgreSQL.NetTopologySuite`,
  enabled with `.UseNpgsql(conn, o => o.UseNetTopologySuite())`
- SQLite/SpatiaLite and MySQL have their own equivalents.

## Modelling a Point — and the Order Trap

```csharp
using NetTopologySuite;
using NetTopologySuite.Geometries;

public class Store
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public Point Location { get; set; } = default!;
}

var factory = NtsGeometryServices.Instance.CreateGeometryFactory(srid: 4326);
// Multan, Pakistan: latitude 30.1575, longitude 71.5249
var multan = factory.CreatePoint(new Coordinate(x: 71.5249, y: 30.1575));
```

The trap: NTS `Coordinate(x, y)` means **(longitude, latitude)** — X is
east-west, Y is north-south — the opposite of the "lat, lng" order every
maps UI shows. Swapping them puts Multan at latitude 71.5 in the far north
instead of Pakistan, and every query returns nothing. SRID 4326 is WGS 84, the GPS latitude/longitude
system; every geometry in a column must share the same SRID or comparisons
fail.

## Querying: Distance and Contains

```csharp
var nearby = await db.Stores
    .Where(s => s.Location.Distance(multan) <= 5000)
    .OrderBy(s => s.Location.Distance(multan))
    .ToListAsync();
```

`Distance`, `Contains`, `Intersects`, `Within` and friends translate to the
database's spatial functions. Whether the `5000` means metres or degrees
depends on the column type (next section) — this is the second classic trap.

## Geography vs Geometry

- **Geography** models the curved Earth; distances come back in metres.
  This is what you want for lat/lng "near me" features. SQL Server maps NTS
  types to `geography` when the SRID is 4326 by default.
- **Geometry** is flat-plane math; with SRID 4326 its units are degrees, so
  `Distance <= 5000` matches the whole planet and `Distance <= 0.05` is
  roughly 5.5 km (1 degree of latitude ≈ 111.2 km, verified: 0.05 × 111.2
  ≈ 5.6 km). PostGIS `geometry` behaves this way; use `geography` or
  `ST_DWithin` with geography casts for metre-accurate radius searches.

Pick deliberately in the model, e.g. `HasColumnType("geography")` on SQL
Server, and make sure the query constant matches the unit.

## Indexes

Without a spatial index, distance queries scan every row computing geometry
math. Create one in the model/migration:

```csharp
modelBuilder.Entity<Store>()
    .HasIndex(s => s.Location)
    .HasMethod("GIST");   // PostGIS; SQL Server uses CREATE SPATIAL INDEX
```

Then radius and bounding-box predicates can use the index instead of a scan.

## Pitfalls

- **Lat/lng swapped** in `Coordinate(x, y)` — always (longitude, latitude).
- **Missing SRID:** geometries created without SRID 4326 will not compare
  against 4326 columns; always use a factory configured with the SRID.
- **Unit confusion:** degrees vs metres depending on geography/geometry.
- **Client evaluation:** spatial methods only translate on providers with
  spatial support; on unsupported ones they throw instead of silently
  running in memory.

## Key Takeaways

- EF Core spatial = NetTopologySuite types + a provider plug-in package.
- `Coordinate(x, y)` is (longitude, latitude), SRID 4326 for GPS data.
- Geography gives metres, geometry gives degrees — choose on purpose, and
  add a spatial index before querying by distance at scale.
