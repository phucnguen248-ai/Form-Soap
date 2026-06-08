using System;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.AspNetCore.Http;

namespace FormeSoap.Models
{
    public class Product
    {
        public int Id { get; set; }
        
        public int CategoryId { get; set; }
        public Category Category { get; set; } = null!;

        public string Name { get; set; } = string.Empty;
        public string? Description { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal Price { get; set; }
        
        public int StockQuantity { get; set; }
        public string? ImageUrl { get; set; }
        
        [NotMapped]
        public IFormFile? ImageFile { get; set; }
        
        public bool IsPreOrder { get; set; } = false;
        
        public string? SkinType { get; set; }
        public string? ActiveIngredient { get; set; }
        public string? Benefit { get; set; }
        
        public bool IsActive { get; set; } = true;
        public int WeightGram { get; set; }
        
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}
