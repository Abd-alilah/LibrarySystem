using LibrarySystem.DAL.Repositories.Generic;
using LibrarySystem.DAL.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LibrarySystem.DAL.Repositories
{
    public interface IBorrowRepository : IRepository<Borrow>
    {
        Task<IEnumerable<Borrow>> GetActiveBorrowsByUserAsync(int userId);
        Task<IEnumerable<Borrow>> GetOverdueBorrowsAsync(DateTime asOfDate);
        Task<Borrow?> GetByUserAndBookAsync(int userId, int bookId);
        Task<int> GetActiveBorrowCountByUserAsync(int userId);
        Task<bool> IsBookCurrentlyBorrowedAsync(int bookId);
    }

}
