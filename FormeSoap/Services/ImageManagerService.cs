using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using FormeSoap.Data;
using FormeSoap.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.DependencyInjection;

namespace FormeSoap.Services
{
    public class ImageManagerService : IImageManager
    {
        private readonly IServiceProvider _serviceProvider;
        private readonly IMemoryCache _cache;
        private const string CACHE_KEY = "PageImagesCache";

        // Inject IServiceProvider to resolve DbContext within scoped/transient lifetimes
        // This is safe if ImageManagerService is registered as Singleton for caching,
        // but if it's Scoped, we can just inject DbContext directly.
        // Let's assume ImageManagerService is Scoped, so we can inject DbContext.
        private readonly FormeSoapDbContext _context;

        public ImageManagerService(FormeSoapDbContext context, IMemoryCache cache)
        {
            _context = context;
            _cache = cache;
        }

        public async Task<List<PageImage>> GetAllImagesAsync()
        {
            return await _context.PageImages.OrderBy(p => p.PageName).ToListAsync();
        }

        public string GetImage(string pageKey)
        {
            if (!_cache.TryGetValue(CACHE_KEY, out Dictionary<string, string> imagesDict))
            {
                // Fallback to synchronous load if cache misses (should rarely happen if initialized)
                imagesDict = _context.PageImages.ToDictionary(x => x.PageKey, x => x.ImageUrl);
                _cache.Set(CACHE_KEY, imagesDict, TimeSpan.FromHours(1));
            }

            if (imagesDict != null && imagesDict.TryGetValue(pageKey, out var imageUrl))
            {
                return imageUrl;
            }

            return string.Empty;
        }

        public async Task UpdateImageAsync(string pageKey, string newImageUrl)
        {
            var image = await _context.PageImages.FirstOrDefaultAsync(p => p.PageKey == pageKey);
            if (image != null)
            {
                image.ImageUrl = newImageUrl;
                image.UpdatedAt = DateTime.Now;
                _context.PageImages.Update(image);
                await _context.SaveChangesAsync();

                // Clear Cache
                _cache.Remove(CACHE_KEY);
            }
        }

        public async Task CreateIfNotExistsAsync(string pageKey, string pageName, string defaultImageUrl)
        {
            bool exists = await _context.PageImages.AnyAsync(p => p.PageKey == pageKey);
            if (!exists)
            {
                _context.PageImages.Add(new PageImage
                {
                    PageKey = pageKey,
                    PageName = pageName,
                    ImageUrl = defaultImageUrl,
                    UpdatedAt = DateTime.Now
                });
                await _context.SaveChangesAsync();
                
                // Clear Cache
                _cache.Remove(CACHE_KEY);
            }
        }
    }
}
