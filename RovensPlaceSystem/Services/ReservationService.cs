using RovensPlaceSystem.Data;
using RovensPlaceSystem.Models;
using Microsoft.EntityFrameworkCore;

namespace RovensPlaceSystem.Services
{
    public class ReservationService
    {
        private readonly RovensPlaceDbContext _database;

        public ReservationService(RovensPlaceDbContext database)
        {
            _database = database;
        }

        public async Task AddReservationAsync(Reservation reservation)
        {
            _database.Reservations.Add(reservation);
            await _database.SaveChangesAsync();
        }
        public async Task<List<Reservation>> GetReservationsAsync(bool archivedOnly = false)
        {
            return await _database.Reservations
                .Where(reservation => reservation.IsArchived == archivedOnly)
                .Include(reservation => reservation.AccommodationType)
                .OrderByDescending(reservation => reservation.CreatedAtUtc)
                .ToListAsync();
        }
        public async Task<bool> UpdateReservationStatusAsync(int reservationId, string newStatus)
        {
            var reservation = await _database.Reservations.FindAsync(reservationId);

            if (reservation is null)
            {
                return false;
            }

            if (reservation.IsArchived)
            {
                return false;
            }

            reservation.Status = newStatus;
            await _database.SaveChangesAsync();
            return true;
        }

        public async Task<bool> SetReservationArchivedAsync(int reservationId, bool isArchived)
        {
            var reservation = await _database.Reservations.FindAsync(reservationId);

            if (reservation is null)
            {
                return false;
            }

            if (isArchived && reservation.Status is not ("Approved" or "Declined" or "Cancelled" or "Completed"))
            {
                return false;
            }

            reservation.IsArchived = isArchived;
            await _database.SaveChangesAsync();
            return true;
        }
    }
}
