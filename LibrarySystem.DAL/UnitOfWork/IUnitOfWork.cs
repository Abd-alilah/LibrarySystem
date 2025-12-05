using LibrarySystem.DAL.Models;
using LibrarySystem.DAL.Repositories;
using LibrarySystem.DAL.Repositories.Generic;
using Microsoft.EntityFrameworkCore.Storage;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LibrarySystem.DAL.UnitOfWork
{
    public interface IUnitOfWork : IDisposable
    {
        IRepository<Book> Books { get; }
        IBorrowRepository Borrows { get; }
        IReservationRepository Reservations { get; }
        IRepository<LibraryUser> Users { get; }
        IRepository<Category> Categories { get; }
        Task<IDbContextTransaction> BeginTransactionAsync();
        Task<int> CompleteAsync(); // commits all changes
    }
}
