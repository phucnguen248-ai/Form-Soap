using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using FormeSoap.Data;
using Microsoft.AspNetCore.Authorization;

namespace FormeSoap.Controllers
{
    [Authorize(Roles = "Admin")]
    public class AdminWorkshopBookingsController : Controller
    {
        private readonly FormeSoapDbContext _context;

        public AdminWorkshopBookingsController(FormeSoapDbContext context)
        {
            _context = context;
        }

        // GET: AdminWorkshopBookings
        public async Task<IActionResult> Index()
        {
            var bookings = await _context.WorkshopBookings
                .Include(b => b.Session)
                .ThenInclude(s => s.Workshop)
                .OrderByDescending(b => b.BookingDate)
                .ToListAsync();

            return View(bookings);
        }

        // POST: AdminWorkshopBookings/UpdateStatus
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateStatus(int id, string newStatus)
        {
            var booking = await _context.WorkshopBookings
                .Include(b => b.Session)
                .FirstOrDefaultAsync(b => b.Id == id);

            if (booking == null)
            {
                return NotFound();
            }

            // If changing to Cancelled from a non-cancelled state, release slots
            if (newStatus == "Cancelled" && booking.Status != "Cancelled")
            {
                booking.Session.CurrentParticipants -= booking.ParticipantsCount;
                if (booking.Session.CurrentParticipants < 0)
                {
                    booking.Session.CurrentParticipants = 0;
                }
            }
            // If changing from Cancelled to another state, claim slots (assuming we don't strictly validate max limit here for admin override)
            else if (booking.Status == "Cancelled" && newStatus != "Cancelled")
            {
                booking.Session.CurrentParticipants += booking.ParticipantsCount;
            }

            booking.Status = newStatus;
            await _context.SaveChangesAsync();

            TempData["Success"] = $"Đã cập nhật trạng thái đơn #{booking.Id} thành: {newStatus}";
            return RedirectToAction(nameof(Index));
        }
    }
}
