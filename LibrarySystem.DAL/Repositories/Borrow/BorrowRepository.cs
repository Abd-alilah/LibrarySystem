using LibrarySystem.DAL.Data;
using LibrarySystem.DAL.Models;
using LibrarySystem.DAL.Repositories.Generic;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LibrarySystem.DAL.Repositories
{
    public class BorrowRepository : Repository<Borrow>, IBorrowRepository
    {
        public BorrowRepository(LibraryContext context) : base(context)
        {
        }

        // Active borrows are those without a ReturnDate (adjust if your model differs)
        public async Task<IEnumerable<Borrow>> GetActiveBorrowsByUserAsync(int userId)
        {
            return await _dbSet
                .Where(b => b.UserId == userId && b.ReturnDate == null) // adjust field names if needed
                .Include(b => b.Book)
                .ToListAsync();
        }

        public async Task<IEnumerable<Borrow>> GetOverdueBorrowsAsync(DateTime asOfDate)
        {
            return await _dbSet
                .Where(b => b.DueDate < asOfDate && b.ReturnDate == null) // overdue only if not returned
                .Include(b => b.User)
                .Include(b => b.Book)
                .ToListAsync();
        }

        public async Task<Borrow?> GetByUserAndBookAsync(int userId, int bookId)
        {
            return await _dbSet
                .Where(b => b.UserId == userId && b.BookId == bookId && b.ReturnDate == null)
                .FirstOrDefaultAsync();
        }

        public async Task<int> GetActiveBorrowCountByUserAsync(int userId)
        {
            return await _dbSet.CountAsync(b => b.UserId == userId && b.ReturnDate == null);
        }

        public async Task<bool> IsBookCurrentlyBorrowedAsync(int bookId)
        {
            return await _dbSet.AnyAsync(b => b.BookId == bookId && b.ReturnDate == null);
        }
    }
}
