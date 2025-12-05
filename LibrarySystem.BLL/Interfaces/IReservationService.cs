using LibrarySystem.BLL.DTOs.Reservation;
using LibrarySystem.DAL.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LibrarySystem.BLL.Interfaces
{
    public interface IReservationService
    {
        Task<IEnumerable<ReservationDto>> GetActiveReservationsForBookAsync(int bookId);
        Task<ReservationDto?> GetNextReservationForBookAsync(int bookId);
        Task CreateReservationAsync(int userId, int bookId);
        Task CancelReservationAsync(int reservationId, int userId);

        /// <summary>
        /// Promote the next active reservation for the given book into a Borrow.
        /// Returns the created Borrow's id if promoted, otherwise null.
        /// </summary>
        Task<int?> PromoteNextReservationToBorrowAsync(int bookId);
    }
}


