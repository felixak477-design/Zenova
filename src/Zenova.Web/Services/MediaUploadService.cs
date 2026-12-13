using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.AspNetCore.Hosting;

namespace Zenova.Web.Services
{
    public sealed class MediaUploadService
    {
        private readonly IWebHostEnvironment _env;
        private const long MaxFileSizeBytes = 25 * 1024 * 1024; // 25 MB

        private static readonly string[] AllowedExtensions =
        [
            ".jpg", ".jpeg", ".png", ".webp",
            ".mp4", ".mov", ".webm",
            ".mp3", ".m4a", ".wav", ".ogg"
        ];

        public MediaUploadService(IWebHostEnvironment env)
        {
            _env = env;
        }

        public async Task<(bool Ok, string Message, string? RelativeUrl)> SaveUploadAsync(
            IBrowserFile? file,
            string folderCategory)
        {
            if (file == null)
            {
                return (false, "No file selected.", null);
            }

            string ext = Path.GetExtension(file.Name).ToLowerInvariant();
            if (!AllowedExtensions.Contains(ext))
            {
                return (false, $"Unsupported file type '{ext}'.", null);
            }

            if (file.Size > MaxFileSizeBytes)
            {
                return (false, "File exceeds the 25 MB limit.", null);
            }

            string safeCategory = new string(folderCategory
                .ToLowerInvariant()
                .Where(c => char.IsLetterOrDigit(c) || c == '-')
                .ToArray());
            if (string.IsNullOrWhiteSpace(safeCategory))
            {
                safeCategory = "general";
            }

            string webRoot = _env.WebRootPath;
            if (string.IsNullOrWhiteSpace(webRoot))
            {
                webRoot = Path.Combine(_env.ContentRootPath, "wwwroot");
            }

            string targetDir = Path.Combine(webRoot, "uploads", safeCategory);
            Directory.CreateDirectory(targetDir);

            string fileName = $"{Guid.NewGuid():N}{ext}";
            string fullPath = Path.Combine(targetDir, fileName);

            await using var stream = file.OpenReadStream(MaxFileSizeBytes);
            await using var outStream = new FileStream(fullPath, FileMode.Create);
            await stream.CopyToAsync(outStream);

            string relativeUrl = $"/uploads/{safeCategory}/{fileName}";
            return (true, "File uploaded.", relativeUrl);
        }
    }
}
