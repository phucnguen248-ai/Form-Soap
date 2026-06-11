using System;

namespace FormeSoap.Models
{
    public class UserVoucher
    {
        public int Id { get; set; }

        public int UserId { get; set; }
        public User? User { get; set; }

        public int VoucherId { get; set; }
        public Voucher? Voucher { get; set; }

        public DateTime UsedAt { get; set; } = DateTime.UtcNow;
    }
}
