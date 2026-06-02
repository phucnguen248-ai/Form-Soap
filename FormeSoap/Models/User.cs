using System;
using System.Collections.Generic;

namespace FormeSoap.Models
{
    public class User
    {
        public int Id { get; set; }
        public string FullName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string PasswordHash { get; set; } = string.Empty;
        public string? PhoneNumber { get; set; }
        public string Role { get; set; } = "Customer";
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public bool IsActive { get; set; } = true;

        public string? Address { get; set; }
        public string? Gender { get; set; }

        public ICollection<Order> Orders { get; set; } = new List<Order>();
    }
}
