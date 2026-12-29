using Microsoft.EntityFrameworkCore;

using TheSnarkive.Backend.Database.Configurations;

namespace TheSnarkive.Backend.Database;

/// <summary>Defines the PostgreSQL schema managed by EF Core migrations.</summary>
public sealed class SnarkiveDbContext(DbContextOptions<SnarkiveDbContext> options) : DbContext(options)
{
    /// <inheritdoc />
    protected override void OnModelCreating(ModelBuilder modelBuilder) =>
        modelBuilder.ApplyConfiguration(new ExampleItemConfiguration());
}