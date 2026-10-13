using System.Security.Claims;
using SmartLiving.Api.Common;

namespace SmartLiving.Api.Features.Maintenance;

/// <summary>Helpers for the maintenance controllers (FE-10 … FE-14).</summary>
public static class MaintenanceRequestExtensions
{
    /// <summary>User id (<c>sub</c>) and role (<c>role</c>) of the caller.</summary>
    public static MaintenanceActor GetMaintenanceActor(this ClaimsPrincipal user) =>
        new(user.GetUserId(), user.FindFirst("role")?.Value ?? string.Empty);

    /// <summary>Opens the uploaded files for the BLL and closes them once <paramref name="action"/> has finished.</summary>
    public static async Task<T> WithUploadsAsync<T>(this IEnumerable<IFormFile>? files,
        Func<IReadOnlyList<UploadedFile>, Task<T>> action)
    {
        var streams = new List<Stream>();
        try
        {
            var uploads = new List<UploadedFile>();
            foreach (var file in files ?? [])
            {
                var stream = file.OpenReadStream();
                streams.Add(stream);
                uploads.Add(new UploadedFile(file.FileName, file.ContentType ?? string.Empty, file.Length, stream));
            }
            return await action(uploads);
        }
        finally
        {
            foreach (var stream in streams)
            {
                await stream.DisposeAsync();
            }
        }
    }
}
