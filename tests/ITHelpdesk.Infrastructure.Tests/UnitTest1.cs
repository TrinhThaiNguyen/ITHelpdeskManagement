
using ITHelpdesk.Infrastructure.Persistence;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace ITHelpdesk.Infrastructure.Tests;

public class EfUnitOfWorkTests
{
    [Fact]
    public async Task ExecuteInTransactionAsync_Commits_WhenOperationSucceeds()
    {
        await using var connection =
            new SqliteConnection("Data Source=:memory:");

        await connection.OpenAsync();

        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(connection)
            .Options;

        await using var context = new AppDbContext(options);

        await CreateProbeTableAsync(context);

        var unitOfWork = new EfUnitOfWork(context);

        await unitOfWork.ExecuteInTransactionAsync(async cancellationToken =>
        {
            await context.Database.ExecuteSqlRawAsync(
                "INSERT INTO TransactionProbe (Value) VALUES ('committed');",
                cancellationToken);
        });

        var count = await GetProbeCountAsync(connection);

        Assert.Equal(1L, count);
    }

    [Fact]
    public async Task ExecuteInTransactionAsync_RollsBack_WhenOperationThrows()
    {
        await using var connection =
            new SqliteConnection("Data Source=:memory:");

        await connection.OpenAsync();

        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(connection)
            .Options;

        await using var context = new AppDbContext(options);

        await CreateProbeTableAsync(context);

        var unitOfWork = new EfUnitOfWork(context);

        await Assert.ThrowsAsync<InvalidOperationException>(
            async () =>
            {
                await unitOfWork.ExecuteInTransactionAsync(
                    async cancellationToken =>
                    {
                        await context.Database.ExecuteSqlRawAsync(
                            "INSERT INTO TransactionProbe (Value) VALUES ('should rollback');",
                            cancellationToken);

                        throw new InvalidOperationException(
                            "Simulated operation failure.");
                    });
            });

        var count = await GetProbeCountAsync(connection);

        Assert.Equal(0L, count);
    }

    private static async Task CreateProbeTableAsync(AppDbContext context)
    {
        await context.Database.ExecuteSqlRawAsync(
            """
            CREATE TABLE TransactionProbe
            (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                Value TEXT NOT NULL
            );
            """);
    }

    private static async Task<long> GetProbeCountAsync(
        SqliteConnection connection)
    {
        await using var command = connection.CreateCommand();

        command.CommandText =
            "SELECT COUNT(*) FROM TransactionProbe;";

        var result = await command.ExecuteScalarAsync();

        return Convert.ToInt64(result);
    }
}
