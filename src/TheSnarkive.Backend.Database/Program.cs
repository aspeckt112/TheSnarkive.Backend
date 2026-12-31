using Microsoft.EntityFrameworkCore;

using TheSnarkive.Backend.Database;

// The Development AppHost waits for this one-shot migrator before starting the API.
string connectionString =
    Environment.GetEnvironmentVariable(DatabaseContextFactory.ConnectionVariable) ??
    throw new InvalidOperationException(
        $"Set {DatabaseContextFactory.ConnectionVariable} before running migrations.");

using var cancellation = new CancellationTokenSource();

Console.CancelKeyPress += (_, args) =>
{
    args.Cancel = true;
    cancellation.Cancel();
};

await using SnarkiveDbContext database = DatabaseContextFactory.Create(connectionString);

await database.Database.MigrateAsync(cancellation.Token);