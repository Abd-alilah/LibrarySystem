using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LibrarySystem.BLL.DTOs.Book
{
    public class BookDto
    {
        public int Id { get; set; }
        public string Title { get; set; } = null!;
        public string Author { get; set; } = null!;
        public string CategoryName { get; set; } = null!;
        public int TotalCopies { get; set; }
        public int AvailableCopies { get; set; }
        public bool IsAvailable => AvailableCopies > 0;
    }

    public class BookCreateDto
    {
        public string Title { get; set; } = null!;
        public string Author { get; set; } = null!;
        public int CategoryId { get; set; }
        public int TotalCopies { get; set; }
    }

    public class BookUpdateDto : BookCreateDto { }

}
