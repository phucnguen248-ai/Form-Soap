using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace FormeSoap.Models
{
    public class WorkshopBooking
    {
        [Key]
        public int Id { get; set; }

        public int SessionId { get; set; }

        [ForeignKey("SessionId")]
        public WorkshopSession Session { get; set; } = null!;

        public int? UserId { get; set; }

        [ForeignKey("UserId")]
        public User? User { get; set; }

        [Required]
        [StringLength(100)]
        public string CustomerName { get; set; } = null!;

        [Required]
        [StringLength(20)]
        public string CustomerPhone { get; set; } = null!;

        [Required]
        [StringLength(100)]
        [EmailAddress]
        public string CustomerEmail { get; set; } = null!;

        public int ParticipantsCount { get; set; }

        public decimal TotalPrice { get; set; }

        [StringLength(50)]
        public string Status { get; set; } = "Pending";

        public DateTime BookingDate { get; set; } = DateTime.UtcNow;
    }
}
