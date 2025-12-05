using LibrarySystem.BLL.DTOs.Book;
using LibrarySystem.DAL.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LibrarySystem.BLL.Interfaces
{
    public interface IBookService
    {
        Task<IEnumerable<BookDto>> GetAllBooksAsync();
        Task<BookDto?> GetBookByIdAsync(int id);
        Task AddBookAsync(BookCreateDto dto);
        Task UpdateBookAsync(int id, BookUpdateDto dto);
        Task DeleteBookAsync(int id);
        Task<IEnumerable<BookDto>> SearchBooksAsync(string keyword);
        Task<IEnumerable<BookDto>> FilterBooksByCategoryAsync(int categoryId);
    }


}
