using LibrarySystem.BLL.DTOs.Borrow;
using LibrarySystem.DAL.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LibrarySystem.BLL.Interfaces
{
    public interface IBorrowService
    {
        Task<IEnumerable<BorrowDto>> GetAllBorrowsAsync();
        Task<BorrowDto?> GetBorrowByIdAsync(int id);
        Task BorrowBookAsync(int userId, int bookId);
        Task ReturnBookAsync(int borrowId, int? currentUserId = null, bool isAdmin = false);
        Task<IEnumerable<BorrowDto>> GetOverdueBorrowsAsync(DateTime asOfDate);
        Task<IEnumerable<BorrowDto>> GetAllBorrowsForUserAsync(int userId);
        Task<BorrowDto?> GetBorrowByIdForUserAsync(int borrowId, int userId);
        Task<IEnumerable<BorrowDto>> GetOverdueBorrowsForUserAsync(int userId, DateTime asOfDate);
    }

}