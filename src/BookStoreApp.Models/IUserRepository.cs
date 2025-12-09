using System.Collections.Generic;

namespace BookStoreApp.Models
{
    public interface IUserRepository
    {
        User? GetByUsername(string username);
        User? GetById(int id);
        void Create(User user);
        void Update(User user);
        List<User> GetAll();
    }
}
