using LibrarySystem.BLL.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

[ApiController]
[Authorize]
[Route("api/[controller]")]
public class BorrowsController : ControllerBase
{
    private readonly IBorrowService _borrowService;

    public BorrowsController(IBorrowService borrowService)
    {
        _borrowService = borrowService;
    }

    private int GetLoggedInUserId() =>
        int.Parse(User.Claims.First(c => c.Type == "UserId").Value);

    private bool IsAdmin() =>
        User.Claims.First(c => c.Type == "Role").Value == "Admin";

    [HttpGet]
    public async Task<IActionResult> GetAllBorrows()
    {
        if (IsAdmin())
        {
            var borrows = await _borrowService.GetAllBorrowsAsync();
            return Ok(borrows);
        }
        else
        {
            var userId = GetLoggedInUserId();
            var borrows = await _borrowService.GetAllBorrowsForUserAsync(userId);
            return Ok(borrows);
        }
    }

    [HttpGet("{borrowId}")]
    public async Task<IActionResult> GetBorrow(int borrowId)
    {
        var userId = GetLoggedInUserId();
        if (IsAdmin())
        {
            var borrow = await _borrowService.GetBorrowByIdAsync(borrowId);
            if (borrow == null) return NotFound();
            return Ok(borrow);
        }
        else
        {
            var borrow = await _borrowService.GetBorrowByIdForUserAsync(borrowId, userId);
            if (borrow == null) return NotFound();
            return Ok(borrow);
        }
    }

    [HttpPost("borrow/{bookId}")]
    public async Task<IActionResult> BorrowBook(int bookId)
    {
        var userId = GetLoggedInUserId();
        try
        {
            await _borrowService.BorrowBookAsync(userId, bookId);
            return Ok("Book borrowed successfully.");
        }
        catch (Exception ex)
        {
            return BadRequest(ex.Message);
        }
    }

    [HttpPost("return/{borrowId}")]
    public async Task<IActionResult> ReturnBook(int borrowId)
    {
        try
        {
            var userId = int.Parse(User.Claims.First(c => c.Type == "UserId").Value);
            var role = User.Claims.First(c => c.Type == "Role").Value;
            var isAdmin = role.Equals("Admin", StringComparison.OrdinalIgnoreCase);

            await _borrowService.ReturnBookAsync(borrowId, userId, isAdmin);
            return Ok("Book returned successfully.");
        }
        catch (UnauthorizedAccessException ex)
        {
            return Forbid(ex.Message);
        }
        catch (Exception ex)
        {
            return BadRequest(ex.Message);
        }
    }


    [HttpGet("overdue")]
    public async Task<IActionResult> GetOverdueBorrows([FromQuery] DateTime? asOf = null)
    {
        var date = asOf ?? DateTime.UtcNow;
        var userId = GetLoggedInUserId();
        if (IsAdmin())
        {
            var borrows = await _borrowService.GetOverdueBorrowsAsync(date);
            return Ok(borrows);
        }
        else
        {
            var borrows = await _borrowService.GetOverdueBorrowsForUserAsync(userId, date);
            return Ok(borrows);
        }
    }
}

