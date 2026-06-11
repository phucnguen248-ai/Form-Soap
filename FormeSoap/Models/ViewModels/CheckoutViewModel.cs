using System.ComponentModel.DataAnnotations;

namespace FormeSoap.Models.ViewModels
{
    public class CheckoutViewModel
    {
        [Required(ErrorMessage = "Vui lòng nhập họ và tên")]
        public string CustomerName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Vui lòng nhập số điện thoại")]
        public string CustomerPhone { get; set; } = string.Empty;

        public string? CustomerEmail { get; set; }

        [Required(ErrorMessage = "Vui lòng chọn Tỉnh/Thành phố")]
        public string ProvinceName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Vui lòng chọn Quận/Huyện")]
        public string DistrictName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Vui lòng chọn Phường/Xã")]
        public string WardName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Vui lòng nhập số nhà, tên đường")]
        public string DetailAddress { get; set; } = string.Empty;

        public string PaymentMethod { get; set; } = "COD";
    }
}
