using LibrarySystem.BLL.DTOs;
using LibrarySystem.BLL.DTOs.Reservation;
using LibrarySystem.BLL.Interfaces;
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
    public class ReservationService : IReservationService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ILogger<ReservationService> _logger;
        private readonly IEmailService _email;
        private readonly int _borrowPeriodDays;

        public ReservationService(
            IUnitOfWork unitOfWork,
            ILogger<ReservationService> logger,
            IEmailService email,
            IConfiguration config)
        {
            _unitOfWork = unitOfWork;
            _logger = logger;
            _email = email;
            _borrowPeriodDays = config.GetValue<int?>("Library:BorrowPeriodDays") ?? 14;
        }

        public async Task<IEnumerable<ReservationDto>> GetActiveReservationsForBookAsync(int bookId)
        {
            var reservations = await _unitOfWork.Reservations.GetActiveReservationsForBookAsync(bookId);
            return reservations.Select(r => new ReservationDto
            {
                Id = r.Id,
                UserId = r.UserId,
                UserName = r.User?.Name ?? string.Empty,
                BookId = r.BookId,
                BookTitle = r.Book?.Title ?? string.Empty,
                ReservationDate = r.ReservationDate,
                Status = r.Status
            }).ToList();
        }

        public async Task<ReservationDto?> GetNextReservationForBookAsync(int bookId)
        {
            var r = await _unitOfWork.Reservations.GetNextReservationForBookAsync(bookId);
            if (r == null) return null;

            return new ReservationDto
            {
                Id = r.Id,
                UserId = r.UserId,
                UserName = r.User?.Name ?? string.Empty,
                BookId = r.BookId,
                BookTitle = r.Book?.Title ?? string.Empty,
                ReservationDate = r.ReservationDate,
                Status = r.Status
            };
        }

        public async Task CreateReservationAsync(int userId, int bookId)
        {
            // validate user and book exist
            var user = await _unitOfWork.Users.GetByIdAsync(userId) ?? throw new InvalidOperationException("User not found");
            var books = await _unitOfWork.Books.GetAllWithIncludesAsync("Borrows");
            var book = books.FirstOrDefault(b => b.Id == bookId) ?? throw new InvalidOperationException("Book not found");

            // check availability: if copies available, user should borrow instead of reserve
            var activeBorrows = book.Borrows?.Count(b => b.ReturnDate == null) ?? 0;
            var available = Math.Max(0, book.TotalCopies - activeBorrows);
            if (available > 0) throw new InvalidOperationException("Book is available; borrow it directly instead of reserving.");

            // prevent duplicate active reservation for same user/book
            var existingReservation = (await _unitOfWork.Reservations.FindAsync(r =>
                    r.BookId == bookId && r.UserId == userId && r.Status == ReservationStatus.Active.ToString()))
                    .FirstOrDefault();
            if (existingReservation != null) throw new InvalidOperationException("You already have an active reservation for this book.");

            // prevent reserving if user already has this book borrowed
            var existingBorrow = (await _unitOfWork.Borrows.FindAsync(b =>
                    b.BookId == bookId && b.UserId == userId && b.ReturnDate == null))
                    .FirstOrDefault();
            if (existingBorrow != null) throw new InvalidOperationException("You already have this book borrowed.");

            var reservation = new Reservation
            {
                UserId = userId,
                BookId = bookId,
                ReservationDate = DateTime.UtcNow,
                Status = ReservationStatus.Active.ToString()
            };

            await _unitOfWork.Reservations.AddAsync(reservation);
            await _unitOfWork.CompleteAsync();

            // notify user (best-effort — do not fail the operation if email fails)
            try
            {
                await _email.SendEmailAsync(user.Email,
                    "Reservation Confirmed",
                    $"Your reservation for '{book.Title}' was created on {reservation.ReservationDate:yyyy-MM-dd} (UTC). We will notify you when it becomes available.");
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to send reservation confirmation to user {UserId} for reservation {ReservationId}", userId, reservation.Id);
            }
        }

        public async Task CancelReservationAsync(int reservationId, int userId)
        {
            var reservation = await _unitOfWork.Reservations.GetByIdAsync(reservationId);
            if (reservation == null)
                throw new InvalidOperationException("Reservation not found");

            // Ensure only the owner can cancel
            if (reservation.UserId != userId)
                throw new UnauthorizedAccessException("You cannot cancel someone else's reservation");

            if (reservation.Status == ReservationStatus.Fulfilled.ToString())
                throw new InvalidOperationException("Cannot cancel a fulfilled reservation.");

            reservation.Status = ReservationStatus.Canceled.ToString();
            _unitOfWork.Reservations.Update(reservation);
            await _unitOfWork.CompleteAsync();

            // optionally notify user
            try
            {
                var user = await _unitOfWork.Users.GetByIdAsync(reservation.UserId);
                var book = await _unitOfWork.Books.GetByIdAsync(reservation.BookId);
                if (user != null)
                {
                    await _email.SendEmailAsync(user.Email,
                        "Reservation Canceled",
                        $"Your reservation for '{book?.Title ?? "the book"}' was canceled.");
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to send reservation cancel notification for reservation {ReservationId}", reservationId);
            }
        }


        /// <summary>
        /// Promote the next active reservation for the given book into a borrow.
        /// Returns the created Borrow.Id if promoted, otherwise null.
        /// </summary>
        public async Task<int?> PromoteNextReservationToBorrowAsync(int bookId)
        {
            // Start transaction so promotion + borrow creation are atomic
            using var tx = await _unitOfWork.BeginTransactionAsync();
            try
            {
                var next = await _unitOfWork.Reservations.GetNextReservationForBookAsync(bookId);
                if (next == null || next.Status != ReservationStatus.Active.ToString())
                {
                    _logger.LogInformation("No active reservation to promote for book {BookId}", bookId);
                    return null;
                }

                // create the borrow
                var promotedBorrow = new Borrow
                {
                    UserId = next.UserId,
                    BookId = next.BookId,
                    BorrowDate = DateTime.UtcNow,
                    DueDate = DateTime.UtcNow.AddDays(_borrowPeriodDays)
                };

                await _unitOfWork.Borrows.AddAsync(promotedBorrow);

                // mark reservation fulfilled
                next.Status = ReservationStatus.Fulfilled.ToString();
                _unitOfWork.Reservations.Update(next);

                // persist both
                await _unitOfWork.CompleteAsync();

                // load user and book for notification content
                var user = await _unitOfWork.Users.GetByIdAsync(next.UserId);
                var book = await _unitOfWork.Books.GetByIdAsync(next.BookId);

                // Notify the user that reservation became a borrow (best-effort)
                try
                {
                    if (user != null)
                    {
                        await _email.SendEmailAsync(user.Email,
                            "Your reserved book is now checked out to you",
                            $"Good news — your reservation for '{book?.Title ?? "the book"}' was promoted to a borrow. " +
                            $"Borrowed on {promotedBorrow.BorrowDate:yyyy-MM-dd} (UTC). Due date: {promotedBorrow.DueDate:yyyy-MM-dd} (UTC).");
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Failed to send promotion email for reservation {ReservationId}", next.Id);
                }

                await tx.CommitAsync();

                _logger.LogInformation("Promoted reservation {ReservationId} to borrow {BorrowId}", next.Id, promotedBorrow.Id);
                return promotedBorrow.Id;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error promoting reservation for book {BookId}", bookId);
                try { await tx.RollbackAsync(); } catch { /* ignore */ }
                throw;
            }
        }
    }
}
