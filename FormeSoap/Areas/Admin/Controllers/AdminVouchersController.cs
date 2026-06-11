using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using FormeSoap.Data;
using FormeSoap.Models;
using Microsoft.AspNetCore.Authorization;
using System;

namespace FormeSoap.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin")]
    public class AdminVouchersController : Controller
    {
        private readonly FormeSoapDbContext _context;

        public AdminVouchersController(FormeSoapDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            // Include UserVouchers to calculate UsageCount
            var vouchers = await _context.Vouchers
                .Include(v => v.UserVouchers)
                .OrderByDescending(v => v.Id)
                .ToListAsync();
            return View(vouchers);
        }

        public IActionResult Create()
        {
            // Default EndDate to a month from now
            var model = new Voucher 
            { 
                StartDate = DateTime.UtcNow, 
                EndDate = DateTime.UtcNow.AddMonths(1),
                IsActive = true
            };
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("Code,DiscountType,DiscountValue,MinOrderValue,StartDate,EndDate,IsAccountOnly,IsActive")] Voucher voucher)
        {
            if (ModelState.IsValid)
            {
                // Check if Code is unique
                if (await _context.Vouchers.AnyAsync(v => v.Code == voucher.Code))
                {
                    ModelState.AddModelError("Code", "Mã giảm giá này đã tồn tại.");
                    return View(voucher);
                }

                _context.Add(voucher);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }
            return View(voucher);
        }

        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null) return NotFound();

            var voucher = await _context.Vouchers.FindAsync(id);
            if (voucher == null) return NotFound();

            return View(voucher);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("Id,Code,DiscountType,DiscountValue,MinOrderValue,StartDate,EndDate,IsAccountOnly,IsActive")] Voucher voucher)
        {
            if (id != voucher.Id) return NotFound();

            if (ModelState.IsValid)
            {
                // Check uniqueness for other vouchers
                if (await _context.Vouchers.AnyAsync(v => v.Code == voucher.Code && v.Id != voucher.Id))
                {
                    ModelState.AddModelError("Code", "Mã giảm giá này đã tồn tại.");
                    return View(voucher);
                }

                try
                {
                    _context.Update(voucher);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!VoucherExists(voucher.Id)) return NotFound();
                    else throw;
                }
                return RedirectToAction(nameof(Index));
            }
            return View(voucher);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var voucher = await _context.Vouchers.FindAsync(id);
            if (voucher != null)
            {
                _context.Vouchers.Remove(voucher);
                await _context.SaveChangesAsync();
            }
            return RedirectToAction(nameof(Index));
        }

        private bool VoucherExists(int id)
        {
            return _context.Vouchers.Any(e => e.Id == id);
        }
    }
}
