using LibrarySystem.BLL.DTOs;
using LibrarySystem.BLL.DTOs.Book;
using LibrarySystem.BLL.Interfaces;
using LibrarySystem.DAL.Models;
using LibrarySystem.DAL.UnitOfWork;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace LibrarySystem.BLL.Services
{
    public class BookService : IBookService
    {
        private readonly IUnitOfWork _unitOfWork;

        public BookService(IUnitOfWork unitOfWork) => _unitOfWork = unitOfWork;

        public async Task<IEnumerable<BookDto>> GetAllBooksAsync()
        {
            var books = await _unitOfWork.Books.GetAllWithIncludesAsync("Category,Borrows");
            return books.Select(MapToDto).ToList();
        }

        public async Task<BookDto?> GetBookByIdAsync(int id)
        {
            var books = await _unitOfWork.Books.GetAllWithIncludesAsync("Category,Borrows");
            var book = books.FirstOrDefault(b => b.Id == id);
            return book == null ? null : MapToDto(book);
        }

        public async Task AddBookAsync(BookCreateDto dto)
        {
            var book = new Book
            {
                Title = dto.Title,
                Author = dto.Author,
                CategoryId = dto.CategoryId,
                TotalCopies = dto.TotalCopies
            };

            await _unitOfWork.Books.AddAsync(book);
            await _unitOfWork.CompleteAsync();
        }

        public async Task UpdateBookAsync(int id, BookUpdateDto dto)
        {
            var book = await _unitOfWork.Books.GetByIdAsync(id);
            if (book == null) throw new InvalidOperationException("Book not found");

            book.Title = dto.Title;
            book.Author = dto.Author;
            book.CategoryId = dto.CategoryId;
            book.TotalCopies = dto.TotalCopies;

            _unitOfWork.Books.Update(book);
            await _unitOfWork.CompleteAsync();
        }

        public async Task DeleteBookAsync(int id)
        {
            await _unitOfWork.Books.DeleteAsync(id);
            await _unitOfWork.CompleteAsync();
        }

        public async Task<IEnumerable<BookDto>> SearchBooksAsync(string keyword)
        {
            var books = await _unitOfWork.Books.FindAsync(b =>
                b.Title.Contains(keyword) || b.Author.Contains(keyword));

            // ensure Category loaded (repo method may not include it)
            foreach (var book in books)
            {
                if (book.Category == null)
                    book.Category = await _unitOfWork.Categories.GetByIdAsync(book.CategoryId);
            }

            return books.Select(MapToDto).ToList();
        }

        public async Task<IEnumerable<BookDto>> FilterBooksByCategoryAsync(int categoryId)
        {
            var books = await _unitOfWork.Books.FindAsync(b => b.CategoryId == categoryId);

            foreach (var book in books)
            {
                if (book.Category == null)
                    book.Category = await _unitOfWork.Categories.GetByIdAsync(book.CategoryId);
            }

            return books.Select(MapToDto).ToList();
        }

        #region Helpers

        private BookDto MapToDto(Book b)
        {
            var activeBorrows = b.Borrows?.Count(x => x.ReturnDate == null) ?? 0;
            var available = Math.Max(0, b.TotalCopies - activeBorrows);

            return new BookDto
            {
                Id = b.Id,
                Title = b.Title,
                Author = b.Author,
                CategoryName = b.Category?.Name ?? string.Empty,
                AvailableCopies = available
            };
        }

        #endregion
    }
}
