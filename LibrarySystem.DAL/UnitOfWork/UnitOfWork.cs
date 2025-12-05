using LibrarySystem.DAL.Data;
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
    public class UnitOfWork : IUnitOfWork
    {
        private readonly LibraryContext _context;

        public IRepository<Book> Books { get; private set; }
        public IBorrowRepository Borrows { get; private set; }
        public IReservationRepository Reservations { get; private set; }
        public IRepository<LibraryUser> Users { get; private set; }
        public IRepository<Category> Categories { get; private set; }

        public UnitOfWork(LibraryContext context)
        {
            _context = context;
            Books = new Repository<Book>(context);
            Borrows = new BorrowRepository(context);
            Reservations = new ReservationRepository(context);
            Users = new Repository<LibraryUser>(context);
            Categories = new Repository<Category>(context);
        }

        public async Task<int> CompleteAsync()
        {
            return await _context.SaveChangesAsync();
        }

        public void Dispose()
        {
            _context.Dispose();
        }

        public async Task<IDbContextTransaction> BeginTransactionAsync()
        {
            return await _context.Database.BeginTransactionAsync();
        }

    }

}
