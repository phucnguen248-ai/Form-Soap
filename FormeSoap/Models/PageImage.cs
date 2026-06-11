using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace FormeSoap.Models
{
    public class PageImage
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [StringLength(50)]
        public string PageKey { get; set; } = null!;

        [Required]
        [StringLength(100)]
        public string PageName { get; set; } = null!;

        [Required]
        [StringLength(500)]
        public string ImageUrl { get; set; } = null!;

        public DateTime UpdatedAt { get; set; } = DateTime.Now;
    }
}
