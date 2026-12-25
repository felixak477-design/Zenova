
using Android.Content;
using Android.Provider;
using Android.Database;
using Android.Graphics;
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
            var context = global::Android.App.Application.Context;
            var collection = MediaStore.Images.Media.ExternalContentUri;

            string[] projection =
            {
                MediaStore.Images.Media.InterfaceConsts.Id,
                MediaStore.Images.Media.InterfaceConsts.DisplayName,
                MediaStore.Images.Media.InterfaceConsts.DateAdded
            };

            string sortOrder =
                MediaStore.Images.Media.InterfaceConsts.DateAdded + " DESC";

            using ICursor? cursor = context.ContentResolver?.Query(
                collection, projection, null, null, sortOrder);

            if (cursor == null)
                return photos;

            int idColumn = cursor.GetColumnIndexOrThrow(
                MediaStore.Images.Media.InterfaceConsts.Id);

            int nameColumn = cursor.GetColumnIndexOrThrow(
                MediaStore.Images.Media.InterfaceConsts.DisplayName);

            int dateColumn = cursor.GetColumnIndexOrThrow(
                MediaStore.Images.Media.InterfaceConsts.DateAdded);

            while (cursor.MoveToNext() && photos.Count < 100)
            {
                long id = cursor.GetLong(idColumn);
                string name = cursor.GetString(nameColumn) ?? "Photo";
                long timestamp = cursor.GetLong(dateColumn);

                var photoUri = ContentUris.WithAppendedId(collection, id);

                string thumbnailPath = System.IO.Path.Combine(
                    FileSystem.CacheDirectory,
                    $"zenova_thumb_{id}.jpg");

                if (!File.Exists(thumbnailPath))
                {
                    using var firstStream =
                        context.ContentResolver?.OpenInputStream(photoUri);

                    if (firstStream == null)
                        continue;

                    var bounds = new BitmapFactory.Options
                    {
                        InJustDecodeBounds = true
                    };

                    BitmapFactory.DecodeStream(
                        firstStream, null, bounds);

                    int sampleSize = 1;

                    while (bounds.OutWidth / sampleSize > 300 ||
                           bounds.OutHeight / sampleSize > 300)
                    {
                        sampleSize *= 2;
                    }

                    using var secondStream =
                        context.ContentResolver?.OpenInputStream(photoUri);

                    if (secondStream == null)
                        continue;

                    var options = new BitmapFactory.Options
                    {
                        InSampleSize = sampleSize
                    };

                    using var bitmap = BitmapFactory.DecodeStream(
                        secondStream, null, options);

                    if (bitmap == null)
                        continue;

                    using var output = File.Create(thumbnailPath);

                    bitmap.Compress(
                        Bitmap.CompressFormat.Jpeg,
                        75,
                        output);
                }

                photos.Add(new GalleryPhoto
                {
                    Id = photoUri.ToString(),
                    Name = name,
                    DateAdded = DateTimeOffset
                        .FromUnixTimeSeconds(timestamp).LocalDateTime,
                    Thumbnail = ImageSource.FromFile(thumbnailPath)
                });
            }

            return photos;
        });
    }

    public async Task<FileResult?> GetFileResultAsync(GalleryPhoto photo)
    {
        if (string.IsNullOrWhiteSpace(photo.Id))
            return null;

        var context = global::Android.App.Application.Context;
        var uri = global::Android.Net.Uri.Parse(photo.Id);

        using var input =
            context.ContentResolver?.OpenInputStream(uri);

        if (input == null)
            throw new InvalidOperationException(
                "Unable to open the selected photo.");

        string extension = System.IO.Path.GetExtension(photo.Name);

        if (string.IsNullOrWhiteSpace(extension))
            extension = ".jpg";

        string fileName = $"zenova_{Guid.NewGuid():N}{extension}";

        string destination = System.IO.Path.Combine(
            FileSystem.CacheDirectory, fileName);

        await using (var output = File.Create(destination))
        {
            await input.CopyToAsync(output);
        }

        return new FileResult(destination);
    }
}
