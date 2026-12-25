using Android.Content;
using Android.Provider;
using Android.Database;
using Zenova.Core.Services;
using Microsoft.Maui.Storage;

namespace Zenova.Android;

public class PhotoGalleryService : IPhotoGalleryService
{
    public async Task<IReadOnlyList<GalleryPhoto>> GetPhotosAsync()
    {
        return await Task.Run(() =>
        {
            var photos = new List<GalleryPhoto>();

            var context = Android.App.Application.Context;

            var collection =
                MediaStore.Images.Media.ExternalContentUri;

            string[] projection =
            {
                MediaStore.Images.Media.InterfaceConsts.Id,
                MediaStore.Images.Media.InterfaceConsts.DisplayName,
                MediaStore.Images.Media.InterfaceConsts.DateAdded
            };

            string sortOrder =
                MediaStore.Images.Media.InterfaceConsts.DateAdded +
                " DESC";

            using ICursor? cursor =
                context.ContentResolver?.Query(
                    collection,
                    projection,
                    null,
                    null,
                    sortOrder);

            if (cursor == null)
                return photos;

            int idColumn = cursor.GetColumnIndexOrThrow(
                MediaStore.Images.Media.InterfaceConsts.Id);

            int nameColumn = cursor.GetColumnIndexOrThrow(
                MediaStore.Images.Media.InterfaceConsts.DisplayName);

            int dateColumn = cursor.GetColumnIndexOrThrow(
                MediaStore.Images.Media.InterfaceConsts.DateAdded);

            while (cursor.MoveToNext())
            {
                long id = cursor.GetLong(idColumn);

                string name =
                    cursor.GetString(nameColumn) ?? "Photo";

                long timestamp = cursor.GetLong(dateColumn);

                var photoUri =
                    ContentUris.WithAppendedId(collection, id);

                var imageSource = ImageSource.FromStream(() =>
                {
                    var stream =
                        context.ContentResolver?.OpenInputStream(photoUri);

                    return stream ?? Stream.Null;
                });

                photos.Add(new GalleryPhoto
                {
                    Id = photoUri.ToString(),
                    Name = name,
                    DateAdded = DateTimeOffset
                        .FromUnixTimeSeconds(timestamp)
                        .LocalDateTime,
                    Thumbnail = imageSource
                });
            }

            return photos;
        });
    }

    // Convert the selected Android photo into a temporary file
    public async Task<FileResult?> GetFileResultAsync(
        GalleryPhoto photo)
    {
        if (string.IsNullOrWhiteSpace(photo.Id))
            return null;

        var context = Android.App.Application.Context;

        var uri = Android.Net.Uri.Parse(photo.Id);

        using var input =
            context.ContentResolver?.OpenInputStream(uri!);

        if (input == null)
            throw new InvalidOperationException(
                "Unable to open the selected photo.");

        string extension = Path.GetExtension(photo.Name);

        if (string.IsNullOrWhiteSpace(extension))
            extension = ".jpg";

        string fileName =
            $"zenova_{Guid.NewGuid():N}{extension}";

        string destination =
            Path.Combine(FileSystem.CacheDirectory, fileName);

        await using (var output = File.Create(destination))
        {
            await input.CopyToAsync(output);
        }

        return new FileResult(destination);
    }
}
