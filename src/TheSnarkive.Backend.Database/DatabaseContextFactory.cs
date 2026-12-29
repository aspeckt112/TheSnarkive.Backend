using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace TheSnarkive.Backend.Database;

/// <summary>Creates contexts for the migration runner and EF design-time tools.</summary>
public sealed class DatabaseContextFactory : IDesignTimeDbContextFactory<SnarkiveDbContext>
{
    internal const string ConnectionVariable = "ConnectionStrings__thesnarkive";

    /// <summary>Creates a context configured for the supplied PostgreSQL database.</summary>
    public static SnarkiveDbContext Create(string connectionString) =>
        new(new DbContextOptionsBuilder<SnarkiveDbContext>().UseNpgsql(connectionString).Options);

    /// <inheritdoc />
    public SnarkiveDbContext CreateDbContext(string[] args) =>
        Create(Environment.GetEnvironmentVariable(ConnectionVariable) ?? string.Empty);
}