using Microsoft.EntityFrameworkCore;
using PeKeyMngr.Components.Pages.MaintenanceWindowPages;
using PeKeyMngr.Data;
using PeKeyMngr.Models;

namespace PeKeyMngr.Tests
{
    public class ReservationConflictQueryTests : IAsyncLifetime
    {
        private readonly AuthorizationTestFixture fixture = new();

        public Task InitializeAsync() => fixture.InitializeAsync();
        public Task DisposeAsync() => fixture.DisposeAsync();

        [Fact]
        public async Task FindAsync_ReturnsOnlyOverlapsInSelectedRooms()
        {
            ApplicationDbContext db = fixture.DbContext;
            DateTime start = new(2030, 5, 1, 10, 0, 0);
            DateTime end = start.AddHours(1);
            Room selectedRoom = new() { RoomId = Guid.NewGuid(), RoomName = "Selected" };
            Room otherRoom = new() { RoomId = Guid.NewGuid(), RoomName = "Other" };
            ApplicationUser teacher = new() { UserName = "teacher" };
            Reservation overlap = Reservation(selectedRoom, teacher, start.AddMinutes(-30), start.AddMinutes(30));
            Reservation inside = Reservation(selectedRoom, teacher, start.AddMinutes(15), end);
            Reservation endsAtStart = Reservation(selectedRoom, teacher, start.AddHours(-1), start);
            Reservation startsAtEnd = Reservation(selectedRoom, teacher, end, end.AddHours(1));
            Reservation otherRoomOverlap = Reservation(otherRoom, teacher, start, end);
            Reservation noShow = Reservation(selectedRoom, teacher, start, end);
            noShow.IsNoShow = true;
            db.Reservations.AddRange(overlap, inside, endsAtStart, startsAtEnd, otherRoomOverlap, noShow);
            await db.SaveChangesAsync();

            List<ReservationConflict> conflicts =
                await ReservationConflictQuery.FindAsync(db, [selectedRoom.RoomId], start, end);

            Assert.Equal(
                new[] { overlap.ReservationId, inside.ReservationId }.OrderBy(id => id),
                conflicts.Select(conflict => conflict.ReservationId).OrderBy(id => id));
            Assert.All(conflicts, conflict =>
            {
                Assert.Equal("Selected", conflict.RoomName);
                Assert.Equal("teacher", conflict.Requester);
            });
        }

        [Fact]
        public async Task DeleteAsync_RemovesOnlySpecifiedReservations()
        {
            ApplicationDbContext db = fixture.DbContext;
            Room room = new() { RoomId = Guid.NewGuid(), RoomName = "Room" };
            ApplicationUser teacher = new() { UserName = "teacher" };
            DateTime start = new(2030, 5, 1, 10, 0, 0);
            Reservation remove = Reservation(room, teacher, start, start.AddHours(1));
            Reservation keep = Reservation(room, teacher, start, start.AddHours(1));
            db.Reservations.AddRange(remove, keep);
            await db.SaveChangesAsync();
            List<ReservationConflict> conflicts =
                await ReservationConflictQuery.FindAsync(db, [room.RoomId], start, start.AddHours(1));

            bool deleted = await ReservationConflictQuery.DeleteAsync(
                db, conflicts.Where(conflict => conflict.ReservationId == remove.ReservationId).ToList());

            Assert.True(deleted);
            Assert.Equal(keep.ReservationId, (await db.Reservations.AsNoTracking().SingleAsync()).ReservationId);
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
