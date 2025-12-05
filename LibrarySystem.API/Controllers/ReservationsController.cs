using LibrarySystem.BLL.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

[ApiController]
[Authorize]
[Route("api/[controller]")]
public class ReservationsController : ControllerBase
{
    private readonly IReservationService _reservationService;

    public ReservationsController(IReservationService reservationService)
    {
        _reservationService = reservationService;
    }

    private int GetLoggedInUserId() =>
        int.Parse(User.Claims.First(c => c.Type == "UserId").Value);

    private bool IsAdmin() =>
        User.Claims.First(c => c.Type == "Role").Value == "Admin";

    [HttpGet("book/{bookId}")]
    public async Task<IActionResult> GetActiveReservations(int bookId)
    {
        var reservations = await _reservationService.GetActiveReservationsForBookAsync(bookId);
        if (!IsAdmin())
        {
            var userId = GetLoggedInUserId();
            reservations = reservations.Where(r => r.UserId == userId);
        }
        return Ok(reservations);
    }

    [HttpPost("reserve/{bookId}")]
    public async Task<IActionResult> CreateReservation(int bookId)
    {
        var userId = GetLoggedInUserId();
        try
        {
            await _reservationService.CreateReservationAsync(userId, bookId);
            return Ok("Reservation created successfully.");
        }
        catch (Exception ex)
        {
            return BadRequest(ex.Message);
        }
    }

    [HttpPost("cancel/{reservationId}")]
    public async Task<IActionResult> CancelReservation(int reservationId)
    {
        var userId = GetLoggedInUserId();
        var isAdmin = IsAdmin();

        try
        {
            if (isAdmin)
            {
                // Admin can cancel without restriction
                await _reservationService.CancelReservationAsync(reservationId, 0);
            }
            else
            {
                await _reservationService.CancelReservationAsync(reservationId, userId);
            }
            return Ok("Reservation canceled successfully.");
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

    [HttpPost("promote/{bookId}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> PromoteNextReservation(int bookId)
    {
        try
        {
            var borrowId = await _reservationService.PromoteNextReservationToBorrowAsync(bookId);
            if (borrowId.HasValue)
                return Ok($"Reservation promoted to borrow {borrowId.Value}");
            return Ok("No active reservation to promote.");
        }
        catch (Exception ex)
        {
            return BadRequest(ex.Message);
        }
    }
}

