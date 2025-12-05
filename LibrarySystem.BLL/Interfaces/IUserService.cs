using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using LibrarySystem.DAL.Models;

namespace LibrarySystem.BLL.Interfaces
{
    public interface IUserService
    {
        Task<IEnumerable<LibraryUser>> GetAllUsersAsync();
        Task<LibraryUser?> GetUserByIdAsync(int id);
        Task UpdateUserAsync(LibraryUser user);
        Task DeleteUserAsync(int id);
    }
}
