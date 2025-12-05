using LibrarySystem.BLL.DTOs;
using LibrarySystem.BLL.DTOs.Borrow;
using LibrarySystem.BLL.Interfaces;
using LibrarySystem.BLL.Interfaces;
using LibrarySystem.DAL.Models;
using LibrarySystem.DAL.Models;
using LibrarySystem.DAL.UnitOfWork;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace LibrarySystem.BLL.Services
{
    public class BorrowService : IBorrowService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ILogger<BorrowService> _logger;
        private readonly IEmailService _email;
        private readonly int _borrowPeriodDays;
        private readonly IReservationService _reservationService;


        public BorrowService(IUnitOfWork unitOfWork,ILogger<BorrowService> logger,IEmailService email,IReservationService reservationService,IConfiguration config)
        {
            _unitOfWork = unitOfWork;
            _logger = logger;
            _email = email;
            _reservationService = reservationService;
            _borrowPeriodDays = config.GetValue<int?>("Library:BorrowPeriodDays") ?? 14;
        }


        public async Task<IEnumerable<BorrowDto>> GetAllBorrowsAsync()
        {
            var borrows = await _unitOfWork.Borrows.GetAllWithIncludesAsync("User,Book");
            return borrows.Select(b => new BorrowDto
            {
                Id = b.Id,
                UserId = b.UserId,
                UserName = b.User?.Name ?? string.Empty,
                BookId = b.BookId,
                BookTitle = b.Book?.Title ?? string.Empty,
                BorrowDate = b.BorrowDate,
                DueDate = b.DueDate,
                ReturnDate = b.ReturnDate
            }).ToList();
        }

        public async Task<BorrowDto?> GetBorrowByIdAsync(int id)
        {
            var borrows = await _unitOfWork.Borrows.GetAllWithIncludesAsync("User,Book");
            var b = borrows.FirstOrDefault(x => x.Id == id);
            if (b == null) return null;

            return new BorrowDto
            {
                Id = b.Id,
                UserId = b.UserId,
                UserName = b.User?.Name ?? string.Empty,
                BookId = b.BookId,
                BookTitle = b.Book?.Title ?? string.Empty,
                BorrowDate = b.BorrowDate,
                DueDate = b.DueDate,
                ReturnDate = b.ReturnDate
            };
        }

        public async Task BorrowBookAsync(int userId, int bookId)
        {
            using var tx = await _unitOfWork.BeginTransactionAsync();
            try
            {
                // load the book using existing include method (no GetByIdWithIncludesAsync assumed)
                var books = await _unitOfWork.Books.GetAllWithIncludesAsync("Borrows");
                var book = books.FirstOrDefault(b => b.Id == bookId);
                if (book == null) throw new InvalidOperationException("Book not found");

                var activeBorrows = book.Borrows?.Count(b => b.ReturnDate == null) ?? 0;
                var available = Math.Max(0, book.TotalCopies - activeBorrows);
                if (available <= 0) throw new InvalidOperationException("No copies available");

                var existing = (await _unitOfWork.Borrows.FindAsync(b => b.UserId == userId && b.BookId == bookId && b.ReturnDate == null))
                               .FirstOrDefault();
                if (existing != null) throw new InvalidOperationException("User already has this book borrowed");

                var borrow = new Borrow
                {
                    UserId = userId,
                    BookId = bookId,
                    BorrowDate = DateTime.UtcNow,
                    DueDate = DateTime.UtcNow.AddDays(_borrowPeriodDays)
                };

                var user = await _unitOfWork.Users.GetByIdAsync(userId) ?? throw new InvalidOperationException("User not found");

                await _unitOfWork.Borrows.AddAsync(borrow);
                await _unitOfWork.CompleteAsync(); // persist first

                _logger.LogInformation("Created borrow {BorrowId} for user {UserId} and book {BookId}", borrow.Id, userId, bookId);

                try
                {
                    await _email.SendEmailAsync(user.Email,
                        "Book Borrowed Successfully",
                        $"You have borrowed '{book.Title}'.\nDue date: {borrow.DueDate:yyyy-MM-dd} (UTC).");
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Failed to send borrow notification for borrow {BorrowId}", borrow.Id);
                    // do not rollback DB for email failures
                }

                await tx.CommitAsync();
            }
            catch
            {
                try { await tx.RollbackAsync(); } catch { /* ignore */ }
                throw;
            }
        }

        public async Task ReturnBookAsync(int borrowId, int? currentUserId = null, bool isAdmin = false)
        {
            using var tx = await _unitOfWork.BeginTransactionAsync();

            try
            {
                var borrow = await _unitOfWork.Borrows.GetByIdAsync(borrowId);
                if (borrow == null) throw new InvalidOperationException("Borrow not found");

                // JWT / ownership check
                if (!isAdmin && currentUserId.HasValue && borrow.UserId != currentUserId.Value)
                    throw new UnauthorizedAccessException("You can only return your own borrows.");

                if (borrow.ReturnDate != null)
                {
                    _logger.LogInformation("Borrow {BorrowId} already returned", borrowId);
                    return;
                }

                // mark returned
                borrow.ReturnDate = DateTime.UtcNow;
                _unitOfWork.Borrows.Update(borrow);

                // persist the return so the book becomes available
                await _unitOfWork.CompleteAsync();

                // commit the return transaction BEFORE promoting a reservation
                await tx.CommitAsync();

                _logger.LogInformation("Borrow {BorrowId} marked returned for book {BookId}", borrowId, borrow.BookId);

                // Now call reservation service to promote next reservation (separated responsibility)
                try
                {
                    var promotedBorrowId = await _reservationService.PromoteNextReservationToBorrowAsync(borrow.BookId);
                    if (promotedBorrowId.HasValue)
                    {
                        _logger.LogInformation("Reservation promoted to borrow {BorrowId} after return of borrow {OrigBorrowId}", promotedBorrowId.Value, borrowId);
                    }
                    else
                    {
                        _logger.LogInformation("No reservation to promote for book {BookId} after return of borrow {BorrowId}", borrow.BookId, borrowId);
                    }
                }
                catch (Exception ex)
                {
                    // Promotion/email failures should not undo the return. Log and optionally alert/monitor.
                    _logger.LogError(ex, "Failed to promote reservation for book {BookId} after return of borrow {BorrowId}", borrow.BookId, borrowId);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error returning borrow {BorrowId}", borrowId);
                try { await tx.RollbackAsync(); } catch { /* ignore */ }
                throw;
            }
        }



        public async Task<IEnumerable<BorrowDto>> GetOverdueBorrowsAsync(DateTime asOfDate)
        {
            var overdue = await _unitOfWork.Borrows.FindAsync(b => b.DueDate < asOfDate && b.ReturnDate == null);
            var list = overdue.ToList();
            foreach (var b in list)
            {
                if (b.User == null) b.User = await _unitOfWork.Users.GetByIdAsync(b.UserId);
                if (b.Book == null) b.Book = await _unitOfWork.Books.GetByIdAsync(b.BookId);
            }

            return list.Select(b => new BorrowDto
            {
                Id = b.Id,
                UserId = b.UserId,
                UserName = b.User?.Name ?? string.Empty,
                BookId = b.BookId,
                BookTitle = b.Book?.Title ?? string.Empty,
                BorrowDate = b.BorrowDate,
                DueDate = b.DueDate,
                ReturnDate = b.ReturnDate
            }).ToList();
        }

        public async Task<IEnumerable<BorrowDto>> GetAllBorrowsForUserAsync(int userId)
        {
            var borrows = await _unitOfWork.Borrows.FindAsync(b => b.UserId == userId);
            foreach (var b in borrows)
            {
                if (b.Book == null) b.Book = await _unitOfWork.Books.GetByIdAsync(b.BookId);
                if (b.User == null) b.User = await _unitOfWork.Users.GetByIdAsync(b.UserId);
            }

            return borrows.Select(b => new BorrowDto
            {
                Id = b.Id,
                UserId = b.UserId,
                UserName = b.User?.Name ?? string.Empty,
                BookId = b.BookId,
                BookTitle = b.Book?.Title ?? string.Empty,
                BorrowDate = b.BorrowDate,
                DueDate = b.DueDate,
                ReturnDate = b.ReturnDate
            }).ToList();
        }

        public async Task<BorrowDto?> GetBorrowByIdForUserAsync(int borrowId, int userId)
        {
            var borrow = await _unitOfWork.Borrows.GetByIdAsync(borrowId);
            if (borrow == null || borrow.UserId != userId) return null;

            if (borrow.Book == null) borrow.Book = await _unitOfWork.Books.GetByIdAsync(borrow.BookId);
            if (borrow.User == null) borrow.User = await _unitOfWork.Users.GetByIdAsync(borrow.UserId);

            return new BorrowDto
            {
                Id = borrow.Id,
                UserId = borrow.UserId,
                UserName = borrow.User?.Name ?? string.Empty,
                BookId = borrow.BookId,
                BookTitle = borrow.Book?.Title ?? string.Empty,
                BorrowDate = borrow.BorrowDate,
                DueDate = borrow.DueDate,
                ReturnDate = borrow.ReturnDate
            };
        }

        public async Task<IEnumerable<BorrowDto>> GetOverdueBorrowsForUserAsync(int userId, DateTime asOfDate)
        {
            var borrows = await _unitOfWork.Borrows.FindAsync(b => b.UserId == userId && b.DueDate < asOfDate && b.ReturnDate == null);
            foreach (var b in borrows)
            {
                if (b.Book == null) b.Book = await _unitOfWork.Books.GetByIdAsync(b.BookId);
                if (b.User == null) b.User = await _unitOfWork.Users.GetByIdAsync(b.UserId);
            }

            return borrows.Select(b => new BorrowDto
            {
                Id = b.Id,
                UserId = b.UserId,
                UserName = b.User?.Name ?? string.Empty,
                BookId = b.BookId,
                BookTitle = b.Book?.Title ?? string.Empty,
                BorrowDate = b.BorrowDate,
                DueDate = b.DueDate,
                ReturnDate = b.ReturnDate
            }).ToList();
        }

    }
}
