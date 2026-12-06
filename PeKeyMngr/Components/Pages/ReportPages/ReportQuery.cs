using Microsoft.EntityFrameworkCore;
using PeKeyMngr.Data;
using PeKeyMngr.Models;

namespace PeKeyMngr.Components.Pages.ReportPages
{
    public sealed record ReportRoom(Guid Id, string Name);

    public sealed record RoomUtilization(
        Guid RoomId, string RoomName, double TotalHours, double BookedHours,
        double MaintenanceHours, double NoShowHours, double FreeHours)
    {
        public double Utilization => TotalHours > MaintenanceHours
            ? BookedHours / (TotalHours - MaintenanceHours) * 100
            : 0;
    }

    public sealed record TrafficBucket(string Label, int Checkouts, int Returns);

    public sealed record TrafficReport(
        DateTime Start, DateTime End, int Reservations, int NonNoShowReservations,
        int NoShows, double MaintenanceHours, double AverageUtilization, int KeysOut,
        int Checkouts, int Returns, int IssueTickets, IReadOnlyList<TrafficBucket> Traffic,
        IReadOnlyList<RoomUtilization> Rooms);

    public static class ReportQuery
    {
        public static async Task<TrafficReport> GetAsync(
            ApplicationDbContext context, DateTime date, bool weekly, Guid? roomId)
        {
            DateTime day = date.Date;
            DateTime start = weekly ? day.AddDays(-((int)day.DayOfWeek + 6) % 7) : day;
            DateTime end = start.AddDays(weekly ? 7 : 1);
            DateTime utcStart = TimeZoneInfo.ConvertTimeToUtc(
                DateTime.SpecifyKind(start, DateTimeKind.Unspecified));
            DateTime utcEnd = TimeZoneInfo.ConvertTimeToUtc(
                DateTime.SpecifyKind(end, DateTimeKind.Unspecified));

            IQueryable<Room> roomQuery = context.Rooms.AsNoTracking();
            if (roomId.HasValue)
            {
                roomQuery = roomQuery.Where(room => room.RoomId == roomId.Value);
            }

            List<Room> rooms = (await roomQuery.ToListAsync())
                .OrderBy(room => room.Building)
                .ThenBy(room => room.Floor, FloorOrdering.Ascending)
                .ThenBy(room => room.RoomName)
                .ToList();
            List<Guid> roomIds = rooms.Select(room => room.RoomId).ToList();
            List<Reservation> reservations = await context.Reservations.AsNoTracking()
                .Include(reservation => reservation.Room)
                .Where(reservation => roomIds.Contains(reservation.Room.RoomId) &&
                    reservation.StartTime < end && reservation.EndTime > start)
                .ToListAsync();
            List<MaintenanceWindow> maintenance = await context.MaintenanceWindows.AsNoTracking()
                .Include(window => window.AffectedRooms)
                .Where(window => window.StartTime < end && window.EndTime > start &&
                    window.AffectedRooms.Any(room => roomIds.Contains(room.RoomId)))
                .ToListAsync();

            IQueryable<KeyTransaction> keyEvents = context.KeyTransactions.AsNoTracking();
            if (roomId.HasValue)
            {
                keyEvents = keyEvents.Where(transaction =>
                    transaction.Key.AssignedRooms.Any(room => room.RoomId == roomId.Value));
            }

            List<KeyTransaction> trafficEvents = await keyEvents
                .Where(transaction => transaction.Timestamp >= utcStart && transaction.Timestamp < utcEnd)
                .ToListAsync();
            DateTime nowUtc = DateTime.UtcNow;
            var latestEvents = await keyEvents.Where(transaction => transaction.Timestamp <= nowUtc)
                .Select(transaction => new
                {
                    transaction.Key.KeyId,
                    transaction.KeyTransactionId,
                    transaction.Timestamp,
                    transaction.Direction
                })
                .ToListAsync();
            int keysOut = latestEvents.GroupBy(transaction => transaction.KeyId)
                .Count(group => group.OrderByDescending(transaction => transaction.Timestamp)
                    .ThenByDescending(transaction => transaction.KeyTransactionId)
                    .First().Direction == TransactionDirection.Out);

            int tickets = await context.IssueTickets.AsNoTracking().CountAsync(ticket =>
                ticket.Timestamp >= start && ticket.Timestamp < end &&
                (!roomId.HasValue || ticket.AffectedRoom.RoomId == roomId.Value));

            List<RoomUtilization> utilization = rooms.Select(room =>
                CalculateRoom(room, start, end, reservations, maintenance)).ToList();
            double available = utilization.Sum(room => room.TotalHours - room.MaintenanceHours);
            double booked = utilization.Sum(room => room.BookedHours);
            List<(DateTime Local, TransactionDirection Direction)> localEvents = trafficEvents
                .Select(transaction => (
                    TimeZoneInfo.ConvertTimeFromUtc(
                        DateTime.SpecifyKind(transaction.Timestamp, DateTimeKind.Utc), TimeZoneInfo.Local),
                    transaction.Direction))
                .ToList();
            List<TrafficBucket> buckets = Enumerable.Range(0, weekly ? 7 : 12).Select(index =>
            {
                DateTime bucketStart = weekly ? start.AddDays(index) : start.AddHours(8 + index);
                DateTime bucketEnd = weekly ? bucketStart.AddDays(1) : bucketStart.AddHours(1);
                string label = weekly
                    ? bucketStart.ToString("dddd", System.Globalization.CultureInfo.GetCultureInfo("hu-HU"))
                    : bucketStart.ToString("HH:mm");
                return new TrafficBucket(label,
                    localEvents.Count(item => item.Local >= bucketStart && item.Local < bucketEnd &&
                        item.Direction == TransactionDirection.Out),
                    localEvents.Count(item => item.Local >= bucketStart && item.Local < bucketEnd &&
                        item.Direction == TransactionDirection.In));
            }).ToList();

            return new TrafficReport(start, end, reservations.Count,
                reservations.Count(reservation => !reservation.IsNoShow),
                reservations.Count(reservation => reservation.IsNoShow),
                utilization.Sum(room => room.MaintenanceHours),
                available > 0 ? booked / available * 100 : 0, keysOut,
                trafficEvents.Count(transaction => transaction.Direction == TransactionDirection.Out),
                trafficEvents.Count(transaction => transaction.Direction == TransactionDirection.In),
                tickets, buckets, utilization);
        }

        private static RoomUtilization CalculateRoom(
            Room room, DateTime start, DateTime end,
            List<Reservation> reservations, List<MaintenanceWindow> maintenance)
        {
            List<(DateTime Start, DateTime End, int Priority)> intervals = [];
            intervals.AddRange(maintenance
                .Where(window => window.AffectedRooms.Any(affected => affected.RoomId == room.RoomId))
                .Select(window => (window.StartTime, window.EndTime, 3)));
            intervals.AddRange(reservations.Where(reservation => reservation.Room.RoomId == room.RoomId)
                .Select(reservation => (reservation.StartTime, reservation.EndTime, reservation.IsNoShow ? 1 : 2)));
            double[] hours = new double[4];

            for (DateTime day = start; day < end; day = day.AddDays(1))
            {
                DateTime open = day.AddHours(8);
                DateTime close = day.AddHours(20);
                List<(DateTime Start, DateTime End, int Priority)> clipped = intervals
                    .Where(interval => interval.Start < close && interval.End > open)
                    .Select(interval => (
                        Start: interval.Start > open ? interval.Start : open,
                        End: interval.End < close ? interval.End : close,
                        interval.Priority))
                    .ToList();
                List<DateTime> points = clipped.SelectMany(interval => new[] { interval.Start, interval.End })
                    .Append(open)
                    .Append(close)
                    .Distinct()
                    .OrderBy(point => point)
                    .ToList();

                for (int i = 0; i < points.Count - 1; i++)
                {
                    DateTime from = points[i];
                    DateTime to = points[i + 1];
                    int priority = clipped.Where(interval => interval.Start < to && interval.End > from)
                        .Select(interval => interval.Priority)
                        .DefaultIfEmpty(0)
                        .Max();
                    hours[priority] += (to - from).TotalHours;
                }
            }

            return new RoomUtilization(room.RoomId,
                $"{room.Building} / {room.Floor} / {room.RoomName}",
                (end - start).TotalDays * 12, hours[2], hours[3], hours[1], hours[0]);
        }
    }
}
