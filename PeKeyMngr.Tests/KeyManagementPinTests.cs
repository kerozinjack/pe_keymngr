using Microsoft.EntityFrameworkCore;
using Moq;
using PeKeyMngr.Data;
using PeKeyMngr.Models;

namespace PeKeyMngr.Tests
{
    public class KeyManagementPinTests : IAsyncLifetime
    {
        private readonly AuthorizationTestFixture fixture = new();

        public Task InitializeAsync() => fixture.InitializeAsync();
        public Task DisposeAsync() => fixture.DisposeAsync();

        [Theory]
        [InlineData(null, 1234, false, "A portásnak nincs beállított PIN kódja.")]
        [InlineData(1234, null, false, "Hibás portási PIN kód.")]
        [InlineData(1234, 4321, false, "Hibás portási PIN kód.")]
        [InlineData(1234, 1234, true, "A kulcskiadás sikeresen rögzítve.")]
        [InlineData(7, 7, true, "A kulcskiadás sikeresen rögzítve.")]
        public async Task IssueAsync_RequiresJanitorsPin(
            int? storedPin, int? suppliedPin, bool expectedSuccess, string expectedMessage)
        {
            ApplicationDbContext db = fixture.DbContext;
            ApplicationUser teacher = new()
            {
                UserName = "teacher",
                Roles = [new Role { RoleName = "teacher" }]
            };
            ApplicationUser janitor = new()
            {
                UserName = "janitor",
                AuthorizationCode = storedPin,
                Roles = [new Role { RoleName = "janitor" }]
            };
            Room room = new() { RoomId = Guid.NewGuid(), RoomName = "Room" };
            Key key = new() { KeyId = Guid.NewGuid(), KeyName = "Key", AssignedRooms = [room] };
            Reservation reservation = new()
            {
                ReservationId = Guid.NewGuid(),
                RequestedBy = teacher,
                Room = room,
                StartTime = DateTime.Now,
                EndTime = DateTime.Now.AddHours(1)
            };
            db.Reservations.Add(reservation);
            db.Keys.Add(key);
            db.Users.Add(janitor);
            await db.SaveChangesAsync();

            DbContextOptions<ApplicationDbContext> options = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseSqlite(db.Database.GetDbConnection())
                .Options;
            Mock<IDbContextFactory<ApplicationDbContext>> factory = new();
            factory.Setup(f => f.CreateDbContextAsync(It.IsAny<CancellationToken>()))
                .ReturnsAsync(() => new ApplicationDbContext(options, null));
            KeyManagementService service = new(factory.Object);

            KeyOperationResult result = await service.IssueAsync(
                reservation.ReservationId, key.KeyId, janitor.Id, suppliedPin);

            Assert.Equal(expectedSuccess, result.Success);
            Assert.Equal(expectedMessage, result.Message);
            Assert.Equal(expectedSuccess ? 1 : 0, await db.KeyTransactions.CountAsync());
        }

        [Fact]
        public async Task ReturnAsync_DoesNotRequirePin()
        {
            ApplicationDbContext db = fixture.DbContext;
            ApplicationUser teacher = new()
            {
                UserName = "teacher",
                Roles = [new Role { RoleName = "teacher" }]
            };
            ApplicationUser janitor = new()
            {
                UserName = "janitor",
                AuthorizationCode = 1234,
                Roles = [new Role { RoleName = "janitor" }]
            };
            Key key = new() { KeyId = Guid.NewGuid(), KeyName = "Key" };
            db.Users.AddRange(teacher, janitor);
            db.Keys.Add(key);
            db.KeyTransactions.Add(new KeyTransaction
            {
                KeyTransactionId = Guid.NewGuid(),
                Timestamp = DateTime.UtcNow.AddMinutes(-5),
                Direction = TransactionDirection.Out,
                Key = key,
                AuthorizedBy = janitor,
                Participant = teacher
            });
            await db.SaveChangesAsync();

            DbContextOptions<ApplicationDbContext> options = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseSqlite(db.Database.GetDbConnection())
                .Options;
            Mock<IDbContextFactory<ApplicationDbContext>> factory = new();
            factory.Setup(f => f.CreateDbContextAsync(It.IsAny<CancellationToken>()))
                .ReturnsAsync(() => new ApplicationDbContext(options, null));
            KeyManagementService service = new(factory.Object);

            KeyOperationResult result = await service.ReturnAsync(key.KeyId, janitor.Id);

            Assert.True(result.Success);
            Assert.Equal(2, await db.KeyTransactions.CountAsync());
        }
    }
}
