using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using FormeSoap.Data;
using Microsoft.AspNetCore.Authorization;
using FormeSoap.Models.ViewModels;

namespace FormeSoap.Controllers
{
    [Authorize(Roles = "Admin")]
    public class AdminController : Controller
    {
        private readonly FormeSoapDbContext _context;

        public AdminController(FormeSoapDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            var totalProducts = await _context.Products.CountAsync();
            var totalOrders = await _context.Orders.CountAsync();
            
            // Assuming TotalRevenue is calculated from completed orders
            var totalRevenue = await _context.Orders
                .Where(o => o.Status == "Completed" || o.Status == "Đã giao hàng")
                .SumAsync(o => o.TotalAmount);

            var recentOrders = await _context.Orders
                .OrderByDescending(o => o.OrderDate)
                .Take(5)
                .ToListAsync();

            var viewModel = new AdminDashboardViewModel
            {
                TotalProducts = totalProducts,
                TotalOrders = totalOrders,
                TotalRevenue = totalRevenue,
                RecentOrders = recentOrders
            };

            return View(viewModel);
        }
    }
}
