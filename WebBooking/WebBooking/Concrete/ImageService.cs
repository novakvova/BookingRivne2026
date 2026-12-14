using SkiaSharp;
using WebBooking.Abstract;

namespace WebBooking.Concrete;

/// <summary>
/// Зберігає зображення у форматі WebP у кількох розмірах (ImageSizes з appsettings)
/// у теці ImagesDir. Файли: {guid}_{size}.webp; повертається лише guid.
/// </summary>
public class ImageService(IConfiguration configuration,
    IHttpClientFactory httpClientFactory,
    ILogger<ImageService> logger) : IImageService
{
    private const int Quality = 80;
    private const string Extension = ".webp";

    public async Task<string> SaveOptimizedImageAsync(IFormFile file)
    {
        if (file is null || file.Length == 0)
            throw new ArgumentException("Файл зображення порожній", nameof(file));

        using var ms = new MemoryStream();
        await using (var stream = file.OpenReadStream())
        {
            await stream.CopyToAsync(ms);
        }

        return await SaveOptimizedImageAsync(ms.ToArray());
    }

    public async Task<string> SaveOptimizedImageAsync(string base64Image)
    {
        if (string.IsNullOrWhiteSpace(base64Image))
            throw new ArgumentException("Base64-рядок зображення порожній", nameof(base64Image));

        // Підтримуємо як "data:image/png;base64,....", так і чистий base64
        var commaIndex = base64Image.IndexOf(',');
        var base64Data = commaIndex >= 0 ? base64Image[(commaIndex + 1)..] : base64Image;

        byte[] imageBytes;
        try
        {
            imageBytes = Convert.FromBase64String(base64Data);
        }
        catch (FormatException ex)
        {
            throw new ArgumentException("Некоректний base64-рядок зображення", nameof(base64Image), ex);
        }

        if (imageBytes.Length == 0)
            throw new ArgumentException("Base64-рядок не містить даних зображення", nameof(base64Image));

        return await SaveOptimizedImageAsync(imageBytes);
    }

    public async Task<string> SaveImageFromUrlAsync(string imageUrl)
    {
        var httpClient = httpClientFactory.CreateClient();
        var imageBytes = await httpClient.GetByteArrayAsync(imageUrl);
        return await SaveOptimizedImageAsync(imageBytes);
    }

    public Task RemoveImageAsync(string imageName)
    {
        if (string.IsNullOrWhiteSpace(imageName))
            throw new ArgumentException("Ім'я зображення не може бути порожнім", nameof(imageName));

        var folderPath = GetFolderPath();
        var sizes = GetSizes();
        var deletedCount = 0;

        foreach (var size in sizes)
        {
            var filePath = Path.Combine(folderPath, $"{imageName}_{size}{Extension}");
            if (!File.Exists(filePath))
            {
                logger.LogWarning("Файл {FilePath} не знайдено", filePath);
                continue;
            }

            try
            {
                File.Delete(filePath);
                deletedCount++;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                logger.LogError(ex, "Не вдалося видалити файл {FilePath}", filePath);
            }
        }

        logger.LogInformation("Видалено {DeletedCount} з {TotalCount} файлів для зображення {ImageName}",
            deletedCount, sizes.Count, imageName);

        return Task.CompletedTask;
    }

    /// <summary>Спільна логіка збереження для байтів із будь-якого джерела.</summary>
    private async Task<string> SaveOptimizedImageAsync(byte[] imageBytes)
    {
        var folderPath = GetFolderPath();
        Directory.CreateDirectory(folderPath);

        var sizes = GetSizes();
        var imageName = Guid.NewGuid().ToString();

        await Task.WhenAll(sizes.Select(size => SaveSizeAsync(
            imageBytes,
            size,
            Path.Combine(folderPath, $"{imageName}_{size}{Extension}"))));

        logger.LogInformation("Фото ({Original} КБ) збережено у {Count} розмірах",
            imageBytes.Length / 1024, sizes.Count);

        return imageName;
    }

    private static async Task SaveSizeAsync(byte[] imageBytes, int maxSize, string path)
    {
        using var original = SKBitmap.Decode(imageBytes)
            ?? throw new InvalidOperationException("Не вдалося розпізнати зображення");

        using var resized = ResizeIfNeeded(original, maxSize, maxSize);
        using var image = SKImage.FromBitmap(resized);
        using var data = image.Encode(SKEncodedImageFormat.Webp, Quality);

        await using var stream = new FileStream(path, FileMode.Create, FileAccess.Write,
            FileShare.None, 81920, useAsync: true);
        await data.AsStream().CopyToAsync(stream);
    }

    private static SKBitmap ResizeIfNeeded(SKBitmap source, int maxWidth, int maxHeight)
    {
        var ratio = Math.Min((double)maxWidth / source.Width, (double)maxHeight / source.Height);
        if (ratio >= 1.0)
            return source.Copy();

        var newWidth = (int)Math.Round(source.Width * ratio);
        var newHeight = (int)Math.Round(source.Height * ratio);

        return source.Resize(
                   new SKImageInfo(newWidth, newHeight),
                   new SKSamplingOptions(SKFilterMode.Linear, SKMipmapMode.None))
               ?? throw new InvalidOperationException("Не вдалося змінити розмір зображення");
    }

    private string GetFolderPath()
    {
        var folder = configuration["ImagesDir"] ?? "images";
        return Path.Combine(Directory.GetCurrentDirectory(), folder);
    }

    private List<int> GetSizes()
        => configuration.GetRequiredSection("ImageSizes").Get<List<int>>()
           ?? throw new InvalidOperationException("ImageSizes не задано в конфігурації");
}
