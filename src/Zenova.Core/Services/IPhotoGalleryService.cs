using Microsoft.Maui.Storage;

namespace Zenova.Core.Services;

public interface IPhotoGalleryService
{
    Task<IReadOnlyList<GalleryPhoto>> GetPhotosAsync();

    Task<FileResult?> GetFileResultAsync(GalleryPhoto photo);
}

public class GalleryPhoto
{
    public string Id { get; set; } = "";

    public string Name { get; set; } = "";

    public DateTime DateAdded { get; set; }

    public ImageSource Thumbnail { get; set; } =
        ImageSource.FromFile("");
}
