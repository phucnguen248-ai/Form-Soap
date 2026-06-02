using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace FormeSoap.Models
{
    public class WorkshopSession
    {
        [Key]
        public int Id { get; set; }

        public int WorkshopId { get; set; }

        [ForeignKey("WorkshopId")]
        public Workshop Workshop { get; set; } = null!;

        public DateTime StartTime { get; set; }

        public int MaxParticipants { get; set; }

        public int CurrentParticipants { get; set; }

        public ICollection<WorkshopBooking> Bookings { get; set; } = new List<WorkshopBooking>();
    }
}
