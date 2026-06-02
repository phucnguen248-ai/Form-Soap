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

namespace FormeSoap.Controllers
{
    public class CheckoutController : Controller
    {
        private readonly FormeSoapDbContext _context;
        private readonly IEmailSender _emailSender;
        private const string CartSessionKey = "Cart";

        public CheckoutController(FormeSoapDbContext context, IEmailSender emailSender)
        {
            _context = context;
            _emailSender = emailSender;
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

            var orderModel = new Order();

            if (User.Identity != null && User.Identity.IsAuthenticated)
            {
                var userIdStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
                if (!string.IsNullOrEmpty(userIdStr) && int.TryParse(userIdStr, out int userId))
                {
                    var user = await _context.Users.FindAsync(userId);
                    if (user != null)
                    {
                        orderModel.CustomerName = user.FullName;
                        orderModel.CustomerPhone = user.PhoneNumber;
                        orderModel.CustomerEmail = user.Email;
                        orderModel.ShippingAddress = user.Address ?? "";
                    }
                }
            }

            return View(orderModel);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> PlaceOrder(Order orderForm)
        {
            var cart = HttpContext.Session.Get<List<CartItem>>(CartSessionKey);
            if (cart == null || !cart.Any())
            {
                return RedirectToAction("Index", "Cart");
            }

            if (string.IsNullOrWhiteSpace(orderForm.ShippingAddress) || 
                string.IsNullOrWhiteSpace(orderForm.CustomerName) || 
                string.IsNullOrWhiteSpace(orderForm.CustomerPhone))
            {
                TempData["Error"] = "Vui lòng nhập đầy đủ Tên, Số điện thoại và Địa chỉ giao hàng.";
                return RedirectToAction(nameof(Index));
            }

            var order = new Order
            {
                OrderDate = DateTime.UtcNow,
                ShippingAddress = orderForm.ShippingAddress,
                CustomerName = orderForm.CustomerName,
                CustomerPhone = orderForm.CustomerPhone,
                CustomerEmail = orderForm.CustomerEmail,
                PaymentMethod = "COD",
                Status = "Pending",
                TotalAmount = cart.Sum(c => c.Total)
            };

            if (User.Identity != null && User.Identity.IsAuthenticated)
            {
                var userIdStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
                if (int.TryParse(userIdStr, out int userId))
                {
                    order.UserId = userId;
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

            // Clear session cart
            HttpContext.Session.Remove(CartSessionKey);

            HttpContext.Session.SetInt32("AllowedGuestOrderId", order.Id);

            return RedirectToAction(nameof(Success), new { orderId = order.Id });
        }

        public IActionResult Success(int orderId)
        {
            ViewBag.OrderId = orderId;
            return View();
        }
    }
}
