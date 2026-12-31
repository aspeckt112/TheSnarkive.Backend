using Microsoft.EntityFrameworkCore;

using TheSnarkive.Backend.Database.Configurations;
using TheSnarkive.Backend.Database.Entities;

namespace TheSnarkive.Backend.Database;

/// <summary>Defines the PostgreSQL schema managed by EF Core migrations.</summary>
public sealed class SnarkiveDbContext(DbContextOptions<SnarkiveDbContext> options) : DbContext(options)
{
    /// <summary>Gets the raw episodes imported from the feed.</summary>
    public DbSet<RawEpisode> RawEpisodes { get; private set; } = null!;

    /// <inheritdoc />
    protected override void OnModelCreating(ModelBuilder modelBuilder) =>
        modelBuilder.ApplyConfiguration(new RawEpisodeConfiguration());
}