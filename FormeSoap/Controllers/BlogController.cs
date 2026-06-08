using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using FormeSoap.Data;

namespace FormeSoap.Controllers
{
    public class BlogController : Controller
    {
        private readonly FormeSoapDbContext _context;

        public BlogController(FormeSoapDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            var posts = await _context.BlogPosts
                .Where(b => b.IsPublished)
                .OrderByDescending(b => b.CreatedAt)
                .AsNoTracking()
                .ToListAsync();

            return View(posts);
        }

        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var post = await _context.BlogPosts
                .AsNoTracking()
                .FirstOrDefaultAsync(m => m.Id == id && m.IsPublished);

            if (post == null)
            {
                return NotFound();
            }

            return View(post);
        }
    }
}
