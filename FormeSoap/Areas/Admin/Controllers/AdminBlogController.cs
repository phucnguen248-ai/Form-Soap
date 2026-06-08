using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using FormeSoap.Data;
using FormeSoap.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Hosting;

namespace FormeSoap.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin")]
    public class AdminBlogController : Controller
    {
        private readonly FormeSoapDbContext _context;
        private readonly IWebHostEnvironment _hostEnvironment;

        public AdminBlogController(FormeSoapDbContext context, IWebHostEnvironment hostEnvironment)
        {
            _context = context;
            _hostEnvironment = hostEnvironment;
        }

        // GET: Admin/AdminBlog
        public async Task<IActionResult> Index()
        {
            return View(await _context.BlogPosts.OrderByDescending(b => b.CreatedAt).ToListAsync());
        }

        // GET: Admin/AdminBlog/Create
        public IActionResult Create()
        {
            return View();
        }

        // POST: Admin/AdminBlog/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("Title,Content,ThumbnailUrl,ThumbnailFile,IsPublished")] BlogPost blogPost)
        {
            if (blogPost.ThumbnailFile != null)
            {
                var allowedExtensions = new[] { ".jpg", ".jpeg", ".png" };
                var extension = Path.GetExtension(blogPost.ThumbnailFile.FileName).ToLowerInvariant();

                if (!allowedExtensions.Contains(extension) || !blogPost.ThumbnailFile.ContentType.StartsWith("image/"))
                {
                    ModelState.AddModelError("ThumbnailFile", "Vui lòng chỉ tải lên file hình ảnh định dạng JPG, JPEG hoặc PNG.");
                }
            }

            if (ModelState.IsValid)
            {
                blogPost.CreatedAt = DateTime.Now;

                if (blogPost.ThumbnailFile != null)
                {
                    string wwwRootPath = _hostEnvironment.WebRootPath;
                    string fileName = Guid.NewGuid().ToString() + Path.GetExtension(blogPost.ThumbnailFile.FileName);
                    string uploadPath = Path.Combine(wwwRootPath, @"images\blog");
                    
                    if (!Directory.Exists(uploadPath))
                    {
                        Directory.CreateDirectory(uploadPath);
                    }

                    using (var fileStream = new FileStream(Path.Combine(uploadPath, fileName), FileMode.Create))
                    {
                        await blogPost.ThumbnailFile.CopyToAsync(fileStream);
                    }

                    blogPost.ThumbnailUrl = @"/images/blog/" + fileName;
                }

                _context.Add(blogPost);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }
            return View(blogPost);
        }

        // GET: Admin/AdminBlog/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var blogPost = await _context.BlogPosts.FindAsync(id);
            if (blogPost == null)
            {
                return NotFound();
            }
            return View(blogPost);
        }

        // POST: Admin/AdminBlog/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("Id,Title,Content,ThumbnailUrl,ThumbnailFile,CreatedAt,IsPublished")] BlogPost blogPost)
        {
            if (id != blogPost.Id)
            {
                return NotFound();
            }

            if (blogPost.ThumbnailFile != null)
            {
                var allowedExtensions = new[] { ".jpg", ".jpeg", ".png" };
                var extension = Path.GetExtension(blogPost.ThumbnailFile.FileName).ToLowerInvariant();

                if (!allowedExtensions.Contains(extension) || !blogPost.ThumbnailFile.ContentType.StartsWith("image/"))
                {
                    ModelState.AddModelError("ThumbnailFile", "Vui lòng chỉ tải lên file hình ảnh định dạng JPG, JPEG hoặc PNG.");
                }
            }

            if (ModelState.IsValid)
            {
                try
                {
                    if (blogPost.ThumbnailFile != null)
                    {
                        string wwwRootPath = _hostEnvironment.WebRootPath;
                        string fileName = Guid.NewGuid().ToString() + Path.GetExtension(blogPost.ThumbnailFile.FileName);
                        string uploadPath = Path.Combine(wwwRootPath, @"images\blog");

                        if (!Directory.Exists(uploadPath))
                        {
                            Directory.CreateDirectory(uploadPath);
                        }

                        // Delete old image
                        if (!string.IsNullOrEmpty(blogPost.ThumbnailUrl))
                        {
                            var oldImagePath = Path.Combine(wwwRootPath, blogPost.ThumbnailUrl.TrimStart('/'));
                            if (System.IO.File.Exists(oldImagePath))
                            {
                                System.IO.File.Delete(oldImagePath);
                            }
                        }

                        using (var fileStream = new FileStream(Path.Combine(uploadPath, fileName), FileMode.Create))
                        {
                            await blogPost.ThumbnailFile.CopyToAsync(fileStream);
                        }

                        blogPost.ThumbnailUrl = @"/images/blog/" + fileName;
                    }

                    _context.Update(blogPost);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!BlogPostExists(blogPost.Id))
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
            return View(blogPost);
        }

        // POST: Admin/AdminBlog/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var blogPost = await _context.BlogPosts.FindAsync(id);
            if (blogPost != null)
            {
                if (!string.IsNullOrEmpty(blogPost.ThumbnailUrl))
                {
                    var oldImagePath = Path.Combine(_hostEnvironment.WebRootPath, blogPost.ThumbnailUrl.TrimStart('/'));
                    if (System.IO.File.Exists(oldImagePath))
                    {
                        System.IO.File.Delete(oldImagePath);
                    }
                }

                _context.BlogPosts.Remove(blogPost);
                await _context.SaveChangesAsync();
            }
            return RedirectToAction(nameof(Index));
        }

        private bool BlogPostExists(int id)
        {
            return _context.BlogPosts.Any(e => e.Id == id);
        }
    }
}
