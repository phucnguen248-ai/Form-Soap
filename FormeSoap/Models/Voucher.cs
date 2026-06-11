using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace FormeSoap.Models
{
    public enum DiscountType
    {
        FixedAmount,
        Percentage
    }

    public class Voucher
    {
        public int Id { get; set; }

        [Required]
        [StringLength(50)]
        public string Code { get; set; } = string.Empty;

        public DiscountType DiscountType { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal DiscountValue { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal MinOrderValue { get; set; }

        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }

        public bool IsAccountOnly { get; set; } = false;
        public bool IsActive { get; set; } = true;

        public ICollection<UserVoucher> UserVouchers { get; set; } = new List<UserVoucher>();
    }
}
