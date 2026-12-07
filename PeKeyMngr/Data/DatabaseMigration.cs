using Microsoft.EntityFrameworkCore;

namespace PeKeyMngr.Data
{
    public static class DatabaseMigration
    {
        public static async Task MigrateAsync(ApplicationDbContext context, TimeSpan timeout)
        {
            using CancellationTokenSource cancellation = new(timeout);
            try
            {
                await context.Database.MigrateAsync(cancellation.Token);
            }
            catch (OperationCanceledException) when (cancellation.IsCancellationRequested)
            {
                throw new InvalidOperationException(
                    "Database migration timed out. Another instance may be migrating, or SQLite's __EFMigrationsLock may be stale.");
            }
        }
    }
}