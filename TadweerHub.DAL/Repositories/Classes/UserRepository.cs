using TadweerHub.DAL.Contexts;
using TadweerHub.DAL.Entities;
using TadweerHub.DAL.Enums;
using TadweerHub.DAL.Repositories.Interfaces;

namespace TadweerHub.DAL.Repositories.Classes
{
    public class UserRepository : GenericRepository<User>, IUserRepository
    {
        public UserRepository(TadweerHubDbContext context) : base(context)
        {
        }

        public bool EmailExists(string email)
        {
            return context.Users.Any(u => u.Email == email);
        }

        public User? GetByEmail(string email)
        {
            return context.Users.FirstOrDefault(u => u.Email == email);
        }

        public User? GetByPhone(string phone)
        {
            return context.Users.FirstOrDefault(u => u.PhoneNumber == phone);
        }

        public IReadOnlyList<User> GetByRole(UserRole role)
        {
            return context.Users.Where(u => u.Role == role).ToList();
        }

        public IReadOnlyList<User> GetByStatus(UserStatus status)
        {
            return context.Users.Where(u => u.Status == status).ToList();
        }

        public bool PhoneExists(string phone)
        {
            return context.Users.Any(u => u.PhoneNumber == phone);
        }
    }
}
