using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using FormeSoap.Data;
using FormeSoap.Extensions;
using FormeSoap.Models;
using FormeSoap.Models.ViewModels;
using FormeSoap.Services;
using PayOS;
using PayOS.Models.V2.PaymentRequests;

namespace FormeSoap.Controllers
{
    public class CheckoutController : Controller
    {
        private readonly FormeSoapDbContext _context;
        private readonly IEmailSender _emailSender;
        private readonly PayOSClient _payOSClient;
        private const string CartSessionKey = "Cart";

        public CheckoutController(FormeSoapDbContext context, IEmailSender emailSender, PayOSClient payOSClient)
        {
            _context = context;
            _emailSender = emailSender;
            _payOSClient = payOSClient;
        }

        public async Task<IActionResult> Index()
        {
            var cart = HttpContext.Session.Get<List<CartItem>>(CartSessionKey);
            if (cart == null || !cart.Any())
            {
                return RedirectToAction("Index", "Cart");
            }

            ViewBag.Cart = cart;
            ViewBag.Total = cart.Sum(c => c.Total);

            var checkoutModel = new CheckoutViewModel();

            if (User.Identity != null && User.Identity.IsAuthenticated)
            {
                var userIdStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
                if (!string.IsNullOrEmpty(userIdStr) && int.TryParse(userIdStr, out int userId))
                {
                    var user = await _context.Users.FindAsync(userId);
                    if (user != null)
                    {
                        checkoutModel.CustomerName = user.FullName;
                        checkoutModel.CustomerPhone = user.PhoneNumber;
                        checkoutModel.CustomerEmail = user.Email;
                        checkoutModel.DetailAddress = user.Address ?? "";
                    }
                }
            }

            return View(checkoutModel);
        }

        public class ApplyVoucherRequest
        {
            public string Code { get; set; } = string.Empty;
        }

        [HttpPost]
        public async Task<IActionResult> ApplyVoucher([FromBody] ApplyVoucherRequest request)
        {
            if (request == null || string.IsNullOrEmpty(request.Code))
                return Json(new { success = false, message = "Vui lòng nhập mã giảm giá." });

            var cart = HttpContext.Session.Get<List<CartItem>>(CartSessionKey);
            if (cart == null || !cart.Any())
                return Json(new { success = false, message = "Giỏ hàng của bạn đang trống." });

            var totalOrderValue = cart.Sum(c => c.Total);

            var voucher = await _context.Vouchers.FirstOrDefaultAsync(v => v.Code == request.Code);
            
            if (voucher == null || !voucher.IsActive || voucher.StartDate > DateTime.Now || voucher.EndDate < DateTime.Now)
                return Json(new { success = false, message = "Mã giảm giá này đã hết hạn hoặc không tồn tại." });

            if (totalOrderValue < voucher.MinOrderValue)
                return Json(new { success = false, message = $"Đơn hàng của bạn chưa đạt mức tối thiểu {voucher.MinOrderValue:N0}đ để sử dụng mã này." });

            int? userId = null;
            if (User.Identity != null && User.Identity.IsAuthenticated)
            {
                var userIdStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
                if (int.TryParse(userIdStr, out int parsedId))
                {
                    userId = parsedId;
                }
            }

            if (voucher.IsAccountOnly && userId == null)
                return Json(new { success = false, message = "Mã giảm giá này chỉ dành riêng cho thành viên. Vui lòng đăng nhập để sử dụng." });

            if (userId.HasValue)
            {
                var hasUsed = await _context.UserVouchers.AnyAsync(uv => uv.UserId == userId.Value && uv.VoucherId == voucher.Id);
                if (hasUsed)
                    return Json(new { success = false, message = "Bạn đã sử dụng mã giảm giá này rồi." });
            }

            decimal discountAmount = 0;
            if (voucher.DiscountType == DiscountType.FixedAmount)
            {
                discountAmount = voucher.DiscountValue;
            }
            else if (voucher.DiscountType == DiscountType.Percentage)
            {
                discountAmount = totalOrderValue * (voucher.DiscountValue / 100m);
            }

            if (discountAmount > totalOrderValue)
                discountAmount = totalOrderValue;

            HttpContext.Session.SetString("AppliedVoucherCode", voucher.Code);
            HttpContext.Session.SetString("DiscountAmount", discountAmount.ToString());

            return Json(new { success = true, discountAmount = discountAmount, newTotal = totalOrderValue - discountAmount });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> PlaceOrder(CheckoutViewModel model)
        {
            var cart = HttpContext.Session.Get<List<CartItem>>(CartSessionKey);
            if (cart == null || !cart.Any())
            {
                return RedirectToAction("Index", "Cart");
            }

            if (!ModelState.IsValid)
            {
                TempData["Error"] = "Vui lòng nhập đầy đủ thông tin giao hàng.";
                ViewBag.Cart = cart;
                ViewBag.Total = cart.Sum(c => c.Total);
                return View("Index", model);
            }

            var fullShippingAddress = $"{model.DetailAddress}, {model.WardName}, {model.DistrictName}, {model.ProvinceName}";

            decimal totalAmount = cart.Sum(c => c.Total);
            decimal discountAmount = 0;
            string? appliedVoucherCode = HttpContext.Session.GetString("AppliedVoucherCode");
            
            if (!string.IsNullOrEmpty(appliedVoucherCode))
            {
                var discStr = HttpContext.Session.GetString("DiscountAmount");
                if (decimal.TryParse(discStr, out decimal disc))
                {
                    discountAmount = disc;
                    totalAmount -= discountAmount;
                    if (totalAmount < 0) totalAmount = 0;
                }
            }

            var order = new Order
            {
                OrderDate = DateTime.UtcNow,
                ShippingAddress = fullShippingAddress,
                CustomerName = model.CustomerName,
                CustomerPhone = model.CustomerPhone,
                CustomerEmail = model.CustomerEmail,
                PaymentMethod = string.IsNullOrEmpty(model.PaymentMethod) ? "COD" : model.PaymentMethod,
                Status = "Pending",
                TotalAmount = totalAmount,
                AppliedVoucherCode = appliedVoucherCode,
                DiscountAmount = discountAmount
            };

            if (User.Identity != null && User.Identity.IsAuthenticated)
            {
                var userIdStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
                if (int.TryParse(userIdStr, out int userId))
                {
                    order.UserId = userId;

                    if (!string.IsNullOrEmpty(appliedVoucherCode))
                    {
                        var voucher = await _context.Vouchers.FirstOrDefaultAsync(v => v.Code == appliedVoucherCode);
                        if (voucher != null)
                        {
                            var uv = new UserVoucher
                            {
                                UserId = userId,
                                VoucherId = voucher.Id,
                                UsedAt = DateTime.UtcNow
                            };
                            _context.UserVouchers.Add(uv);
                        }
                    }
                }
            }

            _context.Orders.Add(order);
            await _context.SaveChangesAsync(); // Generate OrderId

            foreach (var item in cart)
            {
                var orderItem = new OrderItem
                {
                    OrderId = order.Id,
                    ProductId = item.ProductId,
                    Quantity = item.Quantity,
                    Price = item.Price
                };
                _context.OrderItems.Add(orderItem);

                var product = await _context.Products.FindAsync(item.ProductId);
                if (product != null)
                {
                    product.StockQuantity -= item.Quantity;
                    if (product.StockQuantity < 0)
                    {
                        product.StockQuantity = 0;
                    }
                }
            }

            await _context.SaveChangesAsync();

            if (!string.IsNullOrEmpty(order.CustomerEmail))
            {
                var htmlMessage = $@"
                    <div style='font-family: Arial, sans-serif; max-width: 600px; margin: 0 auto; padding: 20px; border: 1px solid #ddd; border-radius: 8px;'>
                        <h2 style='text-align: center; color: #333;'>CẢM ƠN BẠN ĐÃ ĐẶT HÀNG!</h2>
                        <p>Xin chào <strong>{order.CustomerName}</strong>,</p>
                        <p>Đơn hàng <strong>#{order.Id}</strong> của bạn đã được hệ thống ghi nhận thành công.</p>
                        <p><strong>Tổng tiền thanh toán (COD):</strong> <span style='color: #d63384; font-weight: bold; font-size: 1.1em;'>{order.TotalAmount:N0} đ</span></p>
                        <p><strong>Địa chỉ giao hàng:</strong> {order.ShippingAddress}</p>
                        <hr style='border-top: 1px dashed #ccc; margin: 20px 0;' />
                        <p style='text-align: center; margin-top: 30px;'>
                            <a href='http://localhost:5087/Orders/Track' style='background: #333; color: white; padding: 12px 25px; text-decoration: none; border-radius: 5px; font-weight: bold;'>TRA CỨU ĐƠN HÀNG</a>
                        </p>
                        <p style='font-size: 12px; color: #888; text-align: center; margin-top: 30px;'>Đây là email gửi tự động từ hệ thống FORMÉ SOAP, vui lòng không trả lời.</p>
                    </div>";

                await _emailSender.SendEmailAsync(order.CustomerEmail, $"Xác nhận đơn hàng #{order.Id} - FORMÉ SOAP", htmlMessage);
            }

            // Clear session cart and voucher
            HttpContext.Session.Remove(CartSessionKey);
            HttpContext.Session.Remove("AppliedVoucherCode");
            HttpContext.Session.Remove("DiscountAmount");

            HttpContext.Session.SetInt32("AllowedGuestOrderId", order.Id);

            if (order.PaymentMethod == "PayOS")
            {
                var domain = $"{Request.Scheme}://{Request.Host}";
                long orderCode = long.Parse(DateTimeOffset.Now.ToString("yyMMddHHmm") + order.Id);
                long expiredAt = DateTimeOffset.Now.AddMinutes(5).ToUnixTimeSeconds();
                
                var items = cart.Select(c => new PaymentLinkItem { Name = c.ProductName, Quantity = c.Quantity, Price = (int)c.Price }).ToList();
                
                var paymentData = new CreatePaymentLinkRequest {
                    OrderCode = orderCode,
                    Amount = (int)order.TotalAmount,
                    Description = $"Thanh toan don {order.Id}",
                    Items = items,
                    CancelUrl = $"{domain}/Orders/Details/{order.Id}",
                    ReturnUrl = $"{domain}/Orders/Details/{order.Id}",
                    ExpiredAt = (int)expiredAt
                };

                try
                {
                    var createPayment = await _payOSClient.PaymentRequests.CreateAsync(paymentData);
                    
                    order.PaymentLinkId = createPayment.PaymentLinkId;
                    order.CheckoutUrl = createPayment.CheckoutUrl;
                    order.PaymentExpiredAt = DateTime.UtcNow.AddMinutes(5);
                    
                    await _context.SaveChangesAsync();
                    
                    return Redirect(createPayment.CheckoutUrl);
                }
                catch (Exception ex)
                {
                    TempData["Error"] = "Lỗi khi tạo mã thanh toán: " + ex.Message;
                    return RedirectToAction("Details", "Orders", new { id = order.Id });
                }
            }

            return RedirectToAction(nameof(Success), new { orderId = order.Id });
        }

        public IActionResult Success(int orderId)
        {
            ViewBag.OrderId = orderId;
            return View();
        }
    }
}
