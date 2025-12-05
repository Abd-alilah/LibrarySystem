using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace LibrarySystem.DAL.Models;

[Table("Book")]
[Index("CategoryId", Name = "IX_Book_Category")]
public partial class Book
{
    [Key]
    public int Id { get; set; }

    [StringLength(200)]
    public string Title { get; set; } = null!;

    [StringLength(150)]
    public string Author { get; set; } = null!;

    [StringLength(50)]
    public string AvailabilityStatus { get; set; } = null!;

    public int TotalCopies { get; set; }

    public int CategoryId { get; set; }

    public byte[] RowVer { get; set; } = null!;

    [InverseProperty("Book")]
    public virtual ICollection<Borrow> Borrows { get; set; } = new List<Borrow>();

    [ForeignKey("CategoryId")]
    [InverseProperty("Books")]
    public virtual Category Category { get; set; } = null!;

    [InverseProperty("Book")]
    public virtual ICollection<Reservation> Reservations { get; set; } = new List<Reservation>();
}
