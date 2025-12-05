using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace LibrarySystem.DAL.Models;

[Table("Borrow")]
[Index("BookId", Name = "IX_Borrow_Book")]
[Index("UserId", Name = "IX_Borrow_User")]
public partial class Borrow
{
    [Key]
    public int Id { get; set; }

    [Column(TypeName = "datetime")]
    public DateTime BorrowDate { get; set; }

    [Column(TypeName = "datetime")]
    public DateTime DueDate { get; set; }

    [Column(TypeName = "datetime")]
    public DateTime? ReturnDate { get; set; }

    [Column(TypeName = "decimal(10, 2)")]
    public decimal? FineAmount { get; set; }

    public int UserId { get; set; }

    public int BookId { get; set; }

    [ForeignKey("BookId")]
    [InverseProperty("Borrows")]
    public virtual Book Book { get; set; } = null!;

    [ForeignKey("UserId")]
    [InverseProperty("Borrows")]
    public virtual LibraryUser User { get; set; } = null!;
}
