using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using FormeSoap.Data;
using FormeSoap.Models;
using Microsoft.AspNetCore.Authorization;

namespace FormeSoap.Controllers
{
    [Authorize(Roles = "Admin")]
    public class AdminWorkshopsController : Controller
    {
        private readonly FormeSoapDbContext _context;

        public AdminWorkshopsController(FormeSoapDbContext context)
        {
            _context = context;
        }

        // GET: AdminWorkshops
        public async Task<IActionResult> Index()
        {
            return View(await _context.Workshops.ToListAsync());
        }

        // GET: AdminWorkshops/Create
        public IActionResult Create()
        {
            return View();
        }

        // POST: AdminWorkshops/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("Name,Description,Price,DurationMinutes,ImageUrl,IsActive")] Workshop workshop)
        {
            if (ModelState.IsValid)
            {
                _context.Add(workshop);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }
            return View(workshop);
        }

        // GET: AdminWorkshops/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var workshop = await _context.Workshops.FindAsync(id);
            if (workshop == null)
            {
                return NotFound();
            }
            return View(workshop);
        }

        // POST: AdminWorkshops/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("Id,Name,Description,Price,DurationMinutes,ImageUrl,IsActive")] Workshop workshop)
        {
            if (id != workshop.Id)
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(workshop);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!WorkshopExists(workshop.Id))
                    {
                        return NotFound();
                    }
                    else
                    {
                        throw;
                    }
                }
                return RedirectToAction(nameof(Index));
            }
            return View(workshop);
        }

        // POST: AdminWorkshops/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var workshop = await _context.Workshops.FindAsync(id);
            if (workshop != null)
            {
                _context.Workshops.Remove(workshop);
                await _context.SaveChangesAsync();
            }
            return RedirectToAction(nameof(Index));
        }

        private bool WorkshopExists(int id)
        {
            return _context.Workshops.Any(e => e.Id == id);
        }

        // GET: AdminWorkshops/ManageSessions/5
        public async Task<IActionResult> ManageSessions(int workshopId)
        {
            var workshop = await _context.Workshops
                .Include(w => w.Sessions)
                .FirstOrDefaultAsync(w => w.Id == workshopId);

            if (workshop == null)
            {
                return NotFound();
            }

            workshop.Sessions = workshop.Sessions.OrderBy(s => s.StartTime).ToList();
            return View(workshop);
        }

        // POST: AdminWorkshops/AddSession
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddSession(int workshopId, DateTime startTime, int maxParticipants)
        {
            var workshop = await _context.Workshops.FindAsync(workshopId);
            if (workshop == null)
            {
                return NotFound();
            }

            // Calculate Time Window
            DateTime endTime = startTime.AddMinutes(workshop.DurationMinutes);

            // Overlap Validation Logic
            bool isOverlapping = await _context.WorkshopSessions
                .Include(s => s.Workshop)
                .AnyAsync(s => s.WorkshopId == workshopId && 
                               startTime < s.StartTime.AddMinutes(s.Workshop.DurationMinutes) && 
                               endTime > s.StartTime);

            if (isOverlapping)
            {
                TempData["ErrorMessage"] = "Lỗi: Thời gian này bị trùng lặp với một ca học khác đang diễn ra!";
                return RedirectToAction(nameof(ManageSessions), new { workshopId = workshopId });
            }

            var session = new WorkshopSession
            {
                WorkshopId = workshopId,
                StartTime = startTime,
                MaxParticipants = maxParticipants,
                CurrentParticipants = 0
            };

            _context.WorkshopSessions.Add(session);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Thêm ca học thành công!";
            return RedirectToAction(nameof(ManageSessions), new { workshopId = workshopId });
        }

        // POST: AdminWorkshops/DeleteSession/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteSession(int sessionId)
        {
            var session = await _context.WorkshopSessions.FindAsync(sessionId);
            if (session == null)
            {
                return NotFound();
            }

            int workshopId = session.WorkshopId;
            _context.WorkshopSessions.Remove(session);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Đã xóa ca học!";
            return RedirectToAction(nameof(ManageSessions), new { workshopId = workshopId });
        }
    }
}
