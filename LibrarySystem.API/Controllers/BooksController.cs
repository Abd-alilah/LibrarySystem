using LibrarySystem.BLL.DTOs.Book;
using LibrarySystem.DAL.Models;
using LibrarySystem.DAL.UnitOfWork;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class BooksController : ControllerBase
{
    private readonly IUnitOfWork _unitOfWork;

    public BooksController(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    [HttpGet]
    public async Task<IActionResult> GetAllBooks()
    {
        var books = await _unitOfWork.Books.GetAllWithIncludesAsync("Borrows");
        var result = books.Select(b => new
        {
            b.Id,
            b.Title,
            b.Author,
            b.TotalCopies,
            AvailableCopies = b.TotalCopies - (b.Borrows?.Count(bor => bor.ReturnDate == null) ?? 0)
        });
        return Ok(result);
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetBook(int id)
    {
        var book = (await _unitOfWork.Books.GetAllWithIncludesAsync("Borrows")).FirstOrDefault(b => b.Id == id);
        if (book == null) return NotFound();
        var available = book.TotalCopies - (book.Borrows?.Count(bor => bor.ReturnDate == null) ?? 0);
        return Ok(new
        {
            book.Id,
            book.Title,
            book.Author,
            book.TotalCopies,
            AvailableCopies = available
        });
    }

    [HttpPost]
    public async Task<IActionResult> AddBook([FromBody] BookCreateDto dto)
    {
        var book = new Book
        {
            Title = dto.Title,
            Author = dto.Author,
            TotalCopies = dto.TotalCopies,
            CategoryId = dto.CategoryId,
        };
        await _unitOfWork.Books.AddAsync(book);
        await _unitOfWork.CompleteAsync();
        return CreatedAtAction(nameof(GetBook), new { id = book.Id }, book);
    }

    


}
