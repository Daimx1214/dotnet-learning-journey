# Many-to-Many Skip Navigations in EF Core

Since EF Core 5, many-to-many relationships can be modeled with
direct collection navigations on both sides, called skip navigations.
EF Core creates and manages the join table behind the scenes.

## The Basic Model

```csharp
public class Post
{
    public int Id { get; set; }
    public string Title { get; set; } = "";
    public List<Tag> Tags { get; set; } = new();
}

public class Tag
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public List<Post> Posts { get; set; } = new();
}
```

By convention EF Core creates a join table (named like `PostTag`)
with a composite key of the two foreign keys. Adding a tag to
`post.Tags` and saving inserts a join row; removing it deletes the
row. Queries read naturally.

```csharp
var posts = await db.Posts
    .Include(p => p.Tags)
    .Where(p => p.Tags.Any(t => t.Name == "csharp"))
    .ToListAsync();
```

## Customizing the Join Table

Use `UsingEntity` to name the table, rename columns, or add indexes
without giving up skip navigations.

```csharp
modelBuilder.Entity<Post>()
    .HasMany(p => p.Tags)
    .WithMany(t => t.Posts)
    .UsingEntity(j => j.ToTable("PostTags"));
```

## When You Need an Explicit Join Entity

The moment the relationship carries its own data, such as the date a
tag was applied or who applied it, promote the join table to a real
entity with its own class and two one-to-many relationships.

```csharp
public class PostTag
{
    public int PostId { get; set; }
    public Post Post { get; set; } = null!;
    public int TagId { get; set; }
    public Tag Tag { get; set; } = null!;
    public DateTime AppliedAt { get; set; }
}
```

You can keep skip navigations alongside the explicit entity by
configuring `UsingEntity<PostTag>` with the navigations, which gives
both convenient traversal and access to the payload.

## Pitfalls and When to Use

- The implicit join entity has no CLR type, so you cannot query or
  set payload columns until you define one explicitly.
- Adding the same pair twice violates the composite key; check
  membership before adding.
- Delete behavior on the join table is cascade by default, so
  deleting a post removes its join rows but not the tags.
- Self-referencing many-to-many (followers) needs explicit
  configuration to tell the two sides apart.

## Key Takeaways

- Skip navigations model many-to-many without a join class.
- EF Core creates and maintains the join table automatically.
- `UsingEntity` customizes the table while keeping the convenience.
- Payload data on the relationship requires an explicit join entity.
- Guard against duplicate pairs; the composite key enforces it.
