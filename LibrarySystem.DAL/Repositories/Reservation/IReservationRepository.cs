using LibrarySystem.DAL.Repositories;
using LibrarySystem.DAL.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LibrarySystem.DAL.Repositories
{
    public interface IReservationRepository : Generic.IRepository<Reservation>
    {
        Task<IEnumerable<Reservation>> GetActiveReservationsForBookAsync(int bookId);
        Task<Reservation?> GetNextReservationForBookAsync(int bookId);
        Task<IEnumerable<Reservation>> GetUserReservationsAsync(int userId);
        Task<int> GetReservationCountForBookAsync(int bookId);
        Task<int> GetReservationPositionAsync(int reservationId);
    }
}
