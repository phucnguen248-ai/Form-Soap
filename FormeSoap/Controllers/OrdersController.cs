using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using FormeSoap.Data;

namespace FormeSoap.Controllers
{
    public class OrdersController : Controller
    {
        private readonly FormeSoapDbContext _context;

        public OrdersController(FormeSoapDbContext context)
        {
            _context = context;
        }

        public IActionResult Track()
        {
            return View();
        }

        [HttpPost]
        public IActionResult Track(int orderId, string phone)
        {
            var order = _context.Orders.FirstOrDefault(o => o.Id == orderId && o.CustomerPhone == phone);
            
            if (order != null)
            {
                HttpContext.Session.SetInt32("AllowedGuestOrderId", order.Id);
                return RedirectToAction(nameof(Details), new { id = order.Id });
            }

            TempData["Error"] = "Không tìm thấy đơn hàng với thông tin bạn cung cấp. Vui lòng kiểm tra lại mã đơn và số điện thoại.";
            return View();
        }

        [AllowAnonymous]
        public async Task<IActionResult> Details(int id)
        {
            var order = await _context.Orders
                .Include(o => o.OrderItems)
                .ThenInclude(oi => oi.Product)
                .FirstOrDefaultAsync(o => o.Id == id);

            if (order == null)
            {
                return NotFound();
            }

            // Security logic
            if (User.Identity != null && User.Identity.IsAuthenticated)
            {
                if (User.IsInRole("Admin"))
                {
                    return View(order);
                }
                
                var userIdStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
                if (int.TryParse(userIdStr, out int userId) && order.UserId == userId)
                {
                    return View(order);
                }
                
                return RedirectToAction("Index", "Home");
            }
            else
            {
                // Guest user
                var allowedGuestOrderId = HttpContext.Session.GetInt32("AllowedGuestOrderId");
                if (allowedGuestOrderId == id)
                {
                    return View(order);
                }
                
                return RedirectToAction("Track", "Orders");
            }

            return View(order);
        }

        [HttpGet]
        [AllowAnonymous]
        public async Task<IActionResult> Status(int id)
        {
            var order = await _context.Orders.FindAsync(id);
            if (order == null) return NotFound();

            if (User.Identity != null && User.Identity.IsAuthenticated)
            {
                if (!User.IsInRole("Admin"))
                {
                    var userIdStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
                    if (int.TryParse(userIdStr, out int userId) && order.UserId != userId)
                    {
                        return Unauthorized();
                    }
                }
            }
            else
            {
                var allowedGuestOrderId = HttpContext.Session.GetInt32("AllowedGuestOrderId");
                if (allowedGuestOrderId != id)
                {
                    return Unauthorized();
                }
            }

            return Json(new { status = order.Status, isPaid = order.IsPaid });
        }
    }
}
