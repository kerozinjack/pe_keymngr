using PeKeyMngr.Components.Pages.ReportPages;
using PeKeyMngr.Data;
using PeKeyMngr.Models;

namespace PeKeyMngr.Tests
{
    public class ReportQueryTests : IAsyncLifetime
    {
        private readonly AuthorizationTestFixture fixture = new();

        public Task InitializeAsync() => fixture.InitializeAsync();
        public Task DisposeAsync() => fixture.DisposeAsync();

        // Daily utilization clips operating hours and resolves overlaps for the selected room.
        [Fact]
        public async Task DailyUtilization_ClipsAndPrioritizesOverlappingTime()
        {
            ApplicationDbContext db = fixture.DbContext;
            DateTime day = new(2024, 1, 15);
            Room room = NewRoom("A");
            Room otherRoom = NewRoom("B");
            ApplicationUser user = new() { UserName = "teacher" };
            db.Reservations.AddRange(
                Reservation(room, user, day.AddHours(7), day.AddHours(11)),
                Reservation(room, user, day.AddHours(10), day.AddHours(13)),
                Reservation(room, user, day.AddHours(12), day.AddHours(15), noShow: true),
                Reservation(otherRoom, user, day.AddHours(8), day.AddHours(20)));
            db.MaintenanceWindows.AddRange(
                Maintenance(room, day.AddHours(9), day.AddHours(10)),
                Maintenance(room, day.AddHours(9).AddMinutes(30), day.AddHours(11)));
            await db.SaveChangesAsync();

            TrafficReport report = await ReportQuery.GetAsync(db, day, false, room.RoomId);

            // Maintenance takes priority over booked time, which takes priority over no-show time.
            RoomUtilization row = Assert.Single(report.Rooms);
            Assert.Equal(12, row.TotalHours);
            Assert.Equal(3, row.BookedHours);
            Assert.Equal(2, row.MaintenanceHours);
            Assert.Equal(2, row.NoShowHours);
            Assert.Equal(5, row.FreeHours);
            Assert.Equal(30, row.Utilization);
            Assert.Equal(3, report.Reservations);
            Assert.Equal(2, report.NonNoShowReservations);
            Assert.Equal(1, report.NoShows);
            Assert.Equal(2, report.MaintenanceHours);
            Assert.Equal(30, report.AverageUtilization);
        }

        // A weekly report starts on Monday and handles a room fully covered by maintenance.
        [Fact]
        public async Task WeeklyUtilization_UsesMondayThroughSundayAndHandlesFullMaintenance()
        {
            ApplicationDbContext db = fixture.DbContext;
            DateTime monday = new(2024, 1, 15);
            Room room = NewRoom("A");
            db.MaintenanceWindows.Add(Maintenance(room, monday.AddDays(-1), monday.AddDays(8)));
            await db.SaveChangesAsync();

            TrafficReport report = await ReportQuery.GetAsync(db, monday.AddDays(2), true, null);

            Assert.Equal(monday, report.Start);
            Assert.Equal(monday.AddDays(7), report.End);
            RoomUtilization row = Assert.Single(report.Rooms);
            Assert.Equal(84, row.TotalHours);
            Assert.Equal(84, row.MaintenanceHours);
            Assert.Equal(0, row.FreeHours);
            Assert.Equal(0, row.Utilization);
            Assert.Equal(0, report.AverageUtilization);
            Assert.Equal(7, report.Traffic.Count);
        }

        // Multiday reservations count only operating hours; average utilization uses available capacity.
        [Fact]
        public async Task WeeklyUtilization_ClipsMultidayReservationsAndWeightsAvailableHours()
        {
            ApplicationDbContext db = fixture.DbContext;
            DateTime monday = new(2024, 1, 15);
            Room first = NewRoom("A");
            Room second = NewRoom("B");
            ApplicationUser user = new() { UserName = "teacher" };
            db.Reservations.Add(Reservation(first, user, monday.AddHours(19), monday.AddDays(1).AddHours(9)));
            db.MaintenanceWindows.Add(Maintenance(second, monday, monday.AddDays(7)));
            await db.SaveChangesAsync();

            TrafficReport report = await ReportQuery.GetAsync(db, monday, true, null);

            // Only 19:00-20:00 Monday and 08:00-09:00 Tuesday count as booked.
            RoomUtilization row = Assert.Single(report.Rooms, room => room.RoomId == first.RoomId);
            Assert.Equal(2, row.BookedHours);
            Assert.Equal(82, row.FreeHours);
            Assert.Equal(2d / 84 * 100, report.AverageUtilization, 6);
        }

        // Traffic uses local reporting periods and filters events and tickets by the selected room.
        [Fact]
        public async Task Traffic_UsesLocalPeriodAndFiltersByCurrentlyAssignedRoom()
        {
            ApplicationDbContext db = fixture.DbContext;
            DateTime day = new(2024, 1, 15);
            Room room = NewRoom("A");
            Room otherRoom = NewRoom("B");
            ApplicationUser user = new() { UserName = "teacher" };
            Key key = new()
            {
                KeyId = Guid.NewGuid(), KeyName = "Key", AssignedRooms = [room, otherRoom]
            };
            Key otherKey = new()
            {
                KeyId = Guid.NewGuid(), KeyName = "Other", AssignedRooms = [otherRoom]
            };
            // Event converts local times to UTC, the next-day event belongs only to the weekly period.
            db.KeyTransactions.AddRange(
                Event(key, user, day.AddHours(8), TransactionDirection.Out),
                Event(key, user, day.AddHours(9), TransactionDirection.In),
                Event(key, user, day.AddDays(1), TransactionDirection.Out),
                Event(otherKey, user, day.AddHours(8), TransactionDirection.Out));
            db.IssueTickets.AddRange(
                new IssueTicket
                {
                    TicketId = Guid.NewGuid(), AffectedRoom = room, ReportedBy = user, Timestamp = day.AddHours(10)
                },
                new IssueTicket
                {
                    TicketId = Guid.NewGuid(), AffectedRoom = otherRoom, ReportedBy = user,
                    Timestamp = day.AddHours(10)
                });
            await db.SaveChangesAsync();

            TrafficReport report = await ReportQuery.GetAsync(db, day, false, room.RoomId);

            Assert.Equal(1, report.Checkouts);
            Assert.Equal(1, report.Returns);
            Assert.Equal(1, report.KeysOut);
            Assert.Equal(1, report.IssueTickets);
            Assert.Equal(1, report.Traffic[0].Checkouts);
            Assert.Equal(1, report.Traffic[1].Returns);
            Assert.Equal(12, report.Traffic.Count);
            TrafficReport weekly = await ReportQuery.GetAsync(db, day.AddDays(5), true, room.RoomId);
            Assert.Equal(1, weekly.Traffic[0].Checkouts);
            Assert.Equal(1, weekly.Traffic[0].Returns);
            Assert.Equal(1, weekly.Traffic[1].Checkouts);
        }

        private static Room NewRoom(string name) =>
            new() { RoomId = Guid.NewGuid(), RoomName = name, Building = "I", Floor = "1" };

        private static Reservation Reservation(
            Room room, ApplicationUser user, DateTime start, DateTime end, bool noShow = false) =>
            new()
            {
                ReservationId = Guid.NewGuid(), Room = room, RequestedBy = user,
                StartTime = start, EndTime = end, IsNoShow = noShow
            };

        private static MaintenanceWindow Maintenance(Room room, DateTime start, DateTime end) =>
            new() { MaintenanceWindowId = Guid.NewGuid(), StartTime = start, EndTime = end, AffectedRooms = [room] };

        private static KeyTransaction Event(
            Key key, ApplicationUser user, DateTime local, TransactionDirection direction) =>
            new()
            {
                KeyTransactionId = Guid.NewGuid(), Key = key, Participant = user, AuthorizedBy = user,
                Timestamp = TimeZoneInfo.ConvertTimeToUtc(local), Direction = direction
            };
    }
}
