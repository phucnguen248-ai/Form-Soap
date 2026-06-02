using System.Collections.Generic;

namespace FormeSoap.Models.ViewModels
{
    public class UserProfileViewModel
    {
        public User User { get; set; } = null!;
        public List<Order> Orders { get; set; } = new List<Order>();
        public List<WorkshopBooking> WorkshopBookings { get; set; } = new List<WorkshopBooking>();
    }
}
