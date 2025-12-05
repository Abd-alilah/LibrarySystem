using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace LibrarySystem.DAL.Models;

public enum ReservationStatus
{
    Active,
    Canceled,
    Fulfilled
}


[Table("Reservation")]
[Index("BookId", Name = "IX_Reservation_Book")]
[Index("UserId", Name = "IX_Reservation_User")]
public partial class Reservation
{
    [Key]
    public int Id { get; set; }

    [Column(TypeName = "datetime")]
    public DateTime ReservationDate { get; set; }

    [StringLength(50)]
    public string Status { get; set; } = ReservationStatus.Active.ToString();

    public int UserId { get; set; }

    public int BookId { get; set; }

    [ForeignKey("BookId")]
    [InverseProperty("Reservations")]
    public virtual Book Book { get; set; } = null!;

    [ForeignKey("UserId")]
    [InverseProperty("Reservations")]
    public virtual LibraryUser User { get; set; } = null!;
}
