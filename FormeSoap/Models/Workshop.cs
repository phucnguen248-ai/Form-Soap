using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.AspNetCore.Http;

namespace FormeSoap.Models
{
    public class Workshop
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [StringLength(200)]
        public string Name { get; set; } = null!;

        public string? Description { get; set; }

        public decimal? Price { get; set; }

        public int DurationMinutes { get; set; }

        [StringLength(500)]
        public string? ImageUrl { get; set; }

        [NotMapped]
        public IFormFile? ImageFile { get; set; }

        public bool IsActive { get; set; } = true;

        public ICollection<WorkshopSession> Sessions { get; set; } = new List<WorkshopSession>();
    }
}
