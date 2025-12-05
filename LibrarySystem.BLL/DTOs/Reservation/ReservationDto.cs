using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LibrarySystem.BLL.DTOs.Reservation
{
    public class ReservationDto
    {
        public int Id { get; set; }
        public int BookId { get; set; }
        public string BookTitle { get; set; } = null!;
        public int UserId { get; set; }
        public string? UserName { get; set; } = null!;
        public DateTime ReservationDate { get; set; }
        public string Status { get; set; } = null!; // Active, Cancelled, Completed
    }


}
