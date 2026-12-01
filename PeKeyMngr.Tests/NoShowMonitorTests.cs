using System.Reflection;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using PeKeyMngr.Data;
using PeKeyMngr.Models;

namespace PeKeyMngr.Tests
{
    public class NoShowMonitorTests : IAsyncLifetime
    {
        private readonly AuthorizationTestFixture fixture = new();

        public Task InitializeAsync() => fixture.InitializeAsync();
        public Task DisposeAsync() => fixture.DisposeAsync();

        [Fact]
        public async Task CheckReservations_MarksOnlyOverdueReservationsWithoutKeyAtDeadline()
        {
            ApplicationDbContext db = fixture.DbContext;
            DateTime now = DateTime.Now;
            DateTime start = now.AddMinutes(-30);
            DateTime end = now.AddHours(1);
            ApplicationUser teacher = new() { UserName = "teacher" };
            ApplicationUser otherUser = new() { UserName = "other" };
            Room room = new() { RoomId = Guid.NewGuid(), RoomName = "Room" };
            Room otherRoom = new() { RoomId = Guid.NewGuid(), RoomName = "Other room" };
            Reservation uncollected = Reservation(room, teacher, start, end);
            Reservation collected = Reservation(otherRoom, teacher, start, end);
            Reservation withinGrace = Reservation(room, teacher, now.AddMinutes(-2), end);
            Reservation otherPersonsKey = Reservation(otherRoom, otherUser, start, end);
            db.Reservations.AddRange(uncollected, collected, withinGrace, otherPersonsKey);

            Key key = new() { KeyId = Guid.NewGuid(), KeyName = "Other room key", AssignedRooms = [otherRoom] };
            db.KeyTransactions.Add(new KeyTransaction
            {
                KeyTransactionId = Guid.NewGuid(),
                Key = key,
                Participant = teacher,
                AuthorizedBy = otherUser,
                Direction = TransactionDirection.Out,
                Timestamp = start.AddMinutes(5).ToUniversalTime()
            });
            await db.SaveChangesAsync();

            var options = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseSqlite(db.Database.GetDbConnection())
                .Options;
            using ServiceProvider services = new ServiceCollection()
                .AddScoped(_ => new ApplicationDbContext(options, null))
                .BuildServiceProvider();
            NoShowMonitorService monitor = new(
                services.GetRequiredService<IServiceScopeFactory>(),
                new ConfigurationBuilder().Build(),
                NullLogger<NoShowMonitorService>.Instance);
            MethodInfo check = typeof(NoShowMonitorService).GetMethod(
                "CheckReservationsAsync", BindingFlags.Instance | BindingFlags.NonPublic)
                ?? throw new InvalidOperationException("No-show check method not found.");

            Task checkTask = (Task)(check.Invoke(monitor, [15, CancellationToken.None])
                ?? throw new InvalidOperationException("No-show check did not return a task."));
            await checkTask;

            Dictionary<Guid, bool> states = await db.Reservations.AsNoTracking()
                .ToDictionaryAsync(reservation => reservation.ReservationId, reservation => reservation.IsNoShow);
            Assert.True(states[uncollected.ReservationId]);
            Assert.False(states[collected.ReservationId]);
            Assert.False(states[withinGrace.ReservationId]);
            Assert.True(states[otherPersonsKey.ReservationId]);
        }

        private static Reservation Reservation(Room room, ApplicationUser teacher, DateTime start, DateTime end) =>
            new()
            {
                ReservationId = Guid.NewGuid(),
                Room = room,
                RequestedBy = teacher,
                StartTime = start,
                EndTime = end
            };
    }
}
