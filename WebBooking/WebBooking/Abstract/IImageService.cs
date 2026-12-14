namespace WebBooking.Abstract;

public interface IImageService
{
    Task<string> SaveOptimizedImageAsync(IFormFile file);
    Task<string> SaveOptimizedImageAsync(string base64Image);
    Task<string> SaveImageFromUrlAsync(string imageUrl);
    Task RemoveImageAsync(string imageName);
}
