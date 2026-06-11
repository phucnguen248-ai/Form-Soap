using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using FormeSoap.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace FormeSoap.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin")]
    public class PageImagesController : Controller
    {
        private readonly IImageManager _imageManager;

        public PageImagesController(IImageManager imageManager)
        {
            _imageManager = imageManager;
        }

        public async Task<IActionResult> Index()
        {
            var images = await _imageManager.GetAllImagesAsync();
            return View(images);
        }

        public async Task<IActionResult> Edit(string id)
        {
            if (string.IsNullOrEmpty(id))
            {
                return NotFound();
            }

            var images = await _imageManager.GetAllImagesAsync();
            var image = images.FirstOrDefault(i => i.PageKey == id);

            if (image == null)
            {
                return NotFound();
            }

            return View(image);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(string id, IFormFile imageFile)
        {
            if (string.IsNullOrEmpty(id))
            {
                return NotFound();
            }

            var images = await _imageManager.GetAllImagesAsync();
            var pageImage = images.FirstOrDefault(i => i.PageKey == id);

            if (pageImage == null)
            {
                return NotFound();
            }

            if (imageFile == null || imageFile.Length == 0)
            {
                ModelState.AddModelError("imageFile", "Vui lòng chọn một file ảnh hợp lệ.");
                return View(pageImage);
            }

            // Validate extension
            var allowedExtensions = new[] { ".png", ".jpg", ".jpeg" };
            var extension = Path.GetExtension(imageFile.FileName).ToLowerInvariant();

            if (!allowedExtensions.Contains(extension))
            {
                ModelState.AddModelError("imageFile", "Chỉ chấp nhận các định dạng .png, .jpg, .jpeg.");
                return View(pageImage);
            }

            try
            {
                // Create directory if not exists
                var uploadsFolder = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "uploads", "page-images");
                if (!Directory.Exists(uploadsFolder))
                {
                    Directory.CreateDirectory(uploadsFolder);
                }

                // Generate unique filename
                var uniqueFileName = Guid.NewGuid().ToString() + extension;
                var filePath = Path.Combine(uploadsFolder, uniqueFileName);

                using (var fileStream = new FileStream(filePath, FileMode.Create))
                {
                    await imageFile.CopyToAsync(fileStream);
                }

                // Update database
                var newImageUrl = $"/uploads/page-images/{uniqueFileName}";
                await _imageManager.UpdateImageAsync(id, newImageUrl);

                TempData["SuccessMessage"] = "Cập nhật hình ảnh thành công!";
                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                ModelState.AddModelError("", "Có lỗi xảy ra trong quá trình upload: " + ex.Message);
                return View(pageImage);
            }
        }
    }
}
