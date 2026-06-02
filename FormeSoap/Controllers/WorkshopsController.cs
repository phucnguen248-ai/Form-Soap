using System;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using FormeSoap.Data;
using FormeSoap.Models;
using FormeSoap.Services;

namespace FormeSoap.Controllers
{
    public class WorkshopsController : Controller
    {
        private readonly FormeSoapDbContext _context;
        private readonly IEmailSender _emailSender;

        public WorkshopsController(FormeSoapDbContext context, IEmailSender emailSender)
        {
            _context = context;
            _emailSender = emailSender;
        }

        // GET: Workshops
        public async Task<IActionResult> Index()
        {
            var workshops = await _context.Workshops
                .Where(w => w.IsActive)
                .ToListAsync();
            return View(workshops);
        }

        // GET: Workshops/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var workshop = await _context.Workshops
                .Include(w => w.Sessions)
                .FirstOrDefaultAsync(m => m.Id == id);

            if (workshop == null || !workshop.IsActive)
            {
                return NotFound();
            }

            // Only show future sessions that have available seats
            var availableSessions = workshop.Sessions
                .Where(s => s.StartTime > DateTime.Now && s.CurrentParticipants < s.MaxParticipants)
                .OrderBy(s => s.StartTime)
                .ToList();

            ViewBag.AvailableSessions = availableSessions;

            return View(workshop);
        }

        // GET: Workshops/Book/5 (sessionId)
        public async Task<IActionResult> Book(int? sessionId)
        {
            if (sessionId == null)
            {
                return NotFound();
            }

            var session = await _context.WorkshopSessions
                .Include(s => s.Workshop)
                .FirstOrDefaultAsync(s => s.Id == sessionId);

            if (session == null || !session.Workshop.IsActive || session.StartTime < DateTime.Now || session.CurrentParticipants >= session.MaxParticipants)
            {
                TempData["Error"] = "Ca học không tồn tại hoặc đã hết chỗ.";
                return RedirectToAction(nameof(Index));
            }

            var bookingModel = new WorkshopBooking
            {
                SessionId = session.Id,
                ParticipantsCount = 1
            };

            if (User.Identity != null && User.Identity.IsAuthenticated)
            {
                var userIdStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
                if (!string.IsNullOrEmpty(userIdStr) && int.TryParse(userIdStr, out int userId))
                {
                    var user = await _context.Users.FindAsync(userId);
                    if (user != null)
                    {
                        bookingModel.CustomerName = user.FullName;
                        bookingModel.CustomerPhone = user.PhoneNumber;
                        bookingModel.CustomerEmail = user.Email;
                    }
                }
            }

            ViewBag.Session = session;
            return View(bookingModel);
        }

        // POST: Workshops/ConfirmBooking
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ConfirmBooking(int SessionId, string CustomerName, string CustomerPhone, string CustomerEmail, int ParticipantsCount)
        {
            var session = await _context.WorkshopSessions
                .Include(s => s.Workshop)
                .FirstOrDefaultAsync(s => s.Id == SessionId);

            if (session == null || session.StartTime < DateTime.Now)
            {
                TempData["Error"] = "Ca học không hợp lệ hoặc đã diễn ra.";
                return RedirectToAction(nameof(Index));
            }

            if (ParticipantsCount <= 0)
            {
                TempData["Error"] = "Số lượng người tham gia không hợp lệ.";
                return RedirectToAction(nameof(Book), new { sessionId = SessionId });
            }

            // Strict Validation for Overbooking
            if (session.CurrentParticipants + ParticipantsCount > session.MaxParticipants)
            {
                int availableSeats = session.MaxParticipants - session.CurrentParticipants;
                TempData["Error"] = $"Rất tiếc, ca học này chỉ còn {availableSeats} chỗ trống.";
                return RedirectToAction(nameof(Book), new { sessionId = SessionId });
            }

            if (string.IsNullOrWhiteSpace(CustomerName) || string.IsNullOrWhiteSpace(CustomerPhone) || string.IsNullOrWhiteSpace(CustomerEmail))
            {
                TempData["Error"] = "Vui lòng nhập đầy đủ thông tin liên hệ.";
                return RedirectToAction(nameof(Book), new { sessionId = SessionId });
            }

            // Anti-Spam Logic
            var upcomingBookingsCount = await _context.WorkshopBookings
                .Include(b => b.Session)
                .Where(b => (b.CustomerPhone == CustomerPhone || b.CustomerEmail == CustomerEmail)
                            && b.Session.StartTime > DateTime.Now
                            && b.Status != "Cancelled")
                .SumAsync(b => b.ParticipantsCount);

            if (upcomingBookingsCount + ParticipantsCount > 5)
            {
                TempData["Error"] = "Số điện thoại/Email này đã đạt giới hạn đặt chỗ tối đa (5 chỗ) cho các ca học sắp tới.";
                return RedirectToAction(nameof(Book), new { sessionId = SessionId });
            }

            var booking = new WorkshopBooking
            {
                SessionId = session.Id,
                CustomerName = CustomerName,
                CustomerPhone = CustomerPhone,
                CustomerEmail = CustomerEmail,
                ParticipantsCount = ParticipantsCount,
                TotalPrice = (session.Workshop.Price ?? 0) * ParticipantsCount,
                Status = "Confirmed",
                BookingDate = DateTime.UtcNow
            };

            if (User.Identity != null && User.Identity.IsAuthenticated)
            {
                var userIdStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
                if (int.TryParse(userIdStr, out int userId))
                {
                    booking.UserId = userId;
                }
            }

            session.CurrentParticipants += ParticipantsCount;
            _context.WorkshopBookings.Add(booking);
            
            await _context.SaveChangesAsync();

            try
            {
                string priceDisplay = booking.TotalPrice > 0 ? booking.TotalPrice.ToString("N0") + " đ" : "Miễn phí";
                string htmlMessage = $@"
                    <div style='font-family: Arial, sans-serif; max-width: 600px; margin: 0 auto; padding: 20px; border: 1px solid #ddd; border-radius: 8px;'>
                        <h2 style='text-align: center; color: #333;'>XÁC NHẬN ĐẶT CHỖ WORKSHOP</h2>
                        <p>Xin chào <strong>{CustomerName}</strong>,</p>
                        <p>Bạn đã đăng kí thành công vé tham gia Workshop tại FORMÉ SOAP.</p>
                        <ul style='list-style-type: none; padding: 0;'>
                            <li style='margin-bottom: 10px;'><strong>Khóa học:</strong> {session.Workshop.Name}</li>
                            <li style='margin-bottom: 10px;'><strong>Thời gian:</strong> {session.StartTime.ToString("dd/MM/yyyy HH:mm")}</li>
                            <li style='margin-bottom: 10px;'><strong>Số lượng khách:</strong> {ParticipantsCount} người</li>
                            <li style='margin-bottom: 10px;'><strong>Tổng thanh toán:</strong> <span style='color: #d63384; font-weight: bold;'>{priceDisplay}</span></li>
                        </ul>
                        <p style='text-align: center; margin-top: 30px;'>Cảm ơn bạn đã lựa chọn FORMÉ SOAP. Hẹn gặp lại bạn tại lớp học!</p>
                    </div>";

                await _emailSender.SendEmailAsync(CustomerEmail, $"Xác nhận đặt chỗ Workshop - FORMÉ SOAP", htmlMessage);
            }
            catch (Exception)
            {
                // Log error but don't stop the booking flow
            }

            return RedirectToAction(nameof(Success), new { bookingId = booking.Id });
        }

        // GET: Workshops/Success/5
        public async Task<IActionResult> Success(int bookingId)
        {
            var booking = await _context.WorkshopBookings
                .Include(b => b.Session)
                .ThenInclude(s => s.Workshop)
                .FirstOrDefaultAsync(b => b.Id == bookingId);

            if (booking == null)
            {
                return NotFound();
            }

            return View(booking);
        }
    }
}
