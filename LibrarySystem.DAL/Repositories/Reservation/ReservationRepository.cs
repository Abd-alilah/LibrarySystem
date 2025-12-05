using LibrarySystem.DAL.Data;
using LibrarySystem.DAL.Repositories;
using LibrarySystem.DAL.Models;
using Microsoft.EntityFrameworkCore;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace LibrarySystem.DAL.Repositories
{
    public class ReservationRepository : Generic.Repository<Reservation>, IReservationRepository
    {
        public ReservationRepository(LibraryContext context) : base(context)
        {
        }

        // Returns reservations for a book ordered by reservation time (earliest first).
        public async Task<IEnumerable<Reservation>> GetActiveReservationsForBookAsync(int bookId)
        {
            return await _dbSet
                .Where(r => r.BookId == bookId && r.Status == "Active") // only active
                .OrderBy(r => r.ReservationDate)                        // first come, first served
                .Include(r => r.User)                                   // include user info
                .ToListAsync();
        }

        public async Task<Reservation?> GetNextReservationForBookAsync(int bookId)
        {
            return await _dbSet
                .Where(r => r.BookId == bookId && r.Status == "Active") // only active reservations
                .OrderBy(r => r.ReservationDate)                        // first come, first served
                .Include(r => r.User)                                   // include user info
                .FirstOrDefaultAsync();                                 // get the next reservation or null
        }


        public async Task<IEnumerable<Reservation>> GetUserReservationsAsync(int userId)
        {
            return await _dbSet
                .Where(r => r.UserId == userId)               // <-- ensure UserId exists
                .OrderByDescending(r => r.ReservationDate)
                .Include(r => r.Book)                         // include book if needed
                .ToListAsync();
        }

        public async Task<int> GetReservationCountForBookAsync(int bookId)
        {
            return await _dbSet.CountAsync(r => r.BookId == bookId);
        }

        public async Task<int> GetReservationPositionAsync(int reservationId)
        {
            var target = await _dbSet
                .Where(r => r.Id == reservationId)
                .Select(r => new { r.BookId, r.ReservationDate })
                .FirstOrDefaultAsync();

            if (target == null)
                return -1; // not found

            // position = number of reservations for same book with earlier reservation date + 1
            var position = await _dbSet
                .Where(r => r.BookId == target.BookId && r.ReservationDate < target.ReservationDate)
                .CountAsync();

            return position + 1;
        }

        public async Task CancelReservationAsync(int reservationId)
        {
            var reservation = await _dbSet.FindAsync(reservationId);
            if (reservation == null)
                throw new Exception("Reservation not found");

            reservation.Status = "Canceled";
            _dbSet.Update(reservation);
            await _context.SaveChangesAsync();
        }


    }
}
