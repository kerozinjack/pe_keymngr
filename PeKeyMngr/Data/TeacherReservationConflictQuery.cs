using Microsoft.EntityFrameworkCore;
using PeKeyMngr.Models;

namespace PeKeyMngr.Data
{
    public static class TeacherReservationConflictQuery
    {
        public static Task<Reservation?> FindConflictAsync(
            ApplicationDbContext context, string userId,
            DateTime start, DateTime end,
            Guid? excludedReservationId = null)
        {
            IQueryable<Reservation> conflicts = context.Reservations
                .Include(reservation => reservation.Room)
                .Where(reservation =>
                    !reservation.IsNoShow &&
                    reservation.RequestedBy.Id == userId &&
                    reservation.StartTime < end &&
                    reservation.EndTime > start);
            if (excludedReservationId is Guid reservationId)
            {
                conflicts = conflicts.Where(reservation =>
                    reservation.ReservationId != reservationId);
            }
            return conflicts
                .OrderBy(reservation => reservation.StartTime)
                .FirstOrDefaultAsync();
        }
    }
}