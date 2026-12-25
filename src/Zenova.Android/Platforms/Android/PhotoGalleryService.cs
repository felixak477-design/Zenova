using Android.Content;
using Android.Provider;
using Android.Database;
using Android.Graphics;
using Android.OS;
using Android.Content.PM;
using Zenova.Core.Services;

namespace Zenova.Android;

public class PhotoGalleryService : IPhotoGalleryService
{
    public async Task<IReadOnlyList<GalleryPhoto>> GetPhotosAsync()
    {
        return await Task.Run(() =>
        {
            var photos = new List<GalleryPhoto>();

            var context = Android.App.Application.Context;

            var collection = MediaStore.Images.Media.ExternalContentUri;

            string[] projection =
            {
                MediaStore.Images.Media.InterfaceConsts.Id,
                MediaStore.Images.Media.InterfaceConsts.DisplayName,
                MediaStore.Images.Media.InterfaceConsts.DateAdded
            };

            string sortOrder =
                MediaStore.Images.Media.InterfaceConsts.DateAdded +
                " DESC";

            using ICursor? cursor = context.ContentResolver?.Query(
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

                string name = cursor.GetString(nameColumn) ?? "Photo";

                long timestamp = cursor.GetLong(dateColumn);

                var photoUri = ContentUris.WithAppendedId(
                    collection,
                    id);

                var imageSource = ImageSource.FromStream(() =>
                {
                    var stream = context.ContentResolver!
                        .OpenInputStream(photoUri);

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
}
