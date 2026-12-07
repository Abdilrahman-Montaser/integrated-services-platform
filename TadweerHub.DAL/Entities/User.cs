using Microsoft.AspNetCore.Identity;
using System.ComponentModel.DataAnnotations.Schema;
using TadweerHub.DAL.Enums;

namespace TadweerHub.DAL.Entities
{
    public class User : IdentityUser<int>
    {
        [NotMapped]
        public int UserId { get => Id; set => Id = value; }
        public UserRole Role { get; set; }
        public string FullName { get; set; } = string.Empty;
        [NotMapped]
        public string Phone { get => PhoneNumber ?? string.Empty; set => PhoneNumber = value; }
        public UserStatus Status { get; set; }
        public DateTime CreatedAt { get; set; }

    }
}
