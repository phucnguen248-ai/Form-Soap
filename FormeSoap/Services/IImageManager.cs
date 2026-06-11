using System.Collections.Generic;
using System.Threading.Tasks;
using FormeSoap.Models;

namespace FormeSoap.Services
{
    public interface IImageManager
    {
        Task<List<PageImage>> GetAllImagesAsync();
        string GetImage(string pageKey);
        Task UpdateImageAsync(string pageKey, string newImageUrl);
        Task CreateIfNotExistsAsync(string pageKey, string pageName, string defaultImageUrl);
    }
}
